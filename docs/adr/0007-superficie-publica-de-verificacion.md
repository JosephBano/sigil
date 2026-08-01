# ADR-0007: Superficie pública de verificación — veredictos matizados, límites de uso y exposición de datos

- **Estado:** Aceptado
- **Fecha:** 2026-08-01
- **Decisores:** Mantenedor

## Contexto

[ADR-0002](0002-verificacion-por-hash-sin-blockchain.md) fijó el mecanismo de verificación. Este ADR resuelve tres huecos de la **superficie pública** que ese ADR no cubrió, y que comparten una raíz: el verificador es anónimo, no autenticado, y potencialmente hostil.

**1. Un veredicto binario miente por omisión.** `POST /api/verify/hash` hashea el PDF entrante completo. Cualquier cosa que toque el archivo por el camino —un cliente de correo que lo reescribe, una firma con Adobe, "imprimir a PDF", una herramienta de compresión— cambia los bytes y produce "no coincide". Con un veredicto de dos estados, ese caso es indistinguible de una falsificación. En la práctica sería el resultado más frecuente, y entrenaría a los usuarios a desconfiar del sistema, no del documento.

**2. `GET /api/verify/{id}/pdf` regenera el PDF bajo demanda.** Es una operación CPU-bound, anónima y sin autenticación: un bucle trivial agota el servidor. Ni el Artículo VII ni ARCHITECTURE lo contemplaban.

**3. `/verify/{id}` muestra el documento completo a cualquiera que tenga el ID.** Es intencional y necesario —es el punto entero del QR—, pero el `DataSnapshot` puede contener datos personales, y el ID viaja impreso en papel que circula sin control. No había ninguna línea sobre qué se expone ni sobre qué se registra de quien consulta.

## Opciones consideradas

Para el veredicto (problema 1):

1. **Veredicto de tres estados**, distinguiendo coincidencia exacta / no encontrado / ID conocido con bytes distintos, más ruta a la verificación visual.
2. **Veredicto binario** (coincide / no coincide). Máxima simplicidad y máxima ambigüedad; es lo que había.
3. **Hash del contenido en vez del archivo** (normalizar el PDF, o hashear solo el flujo de texto extraído). Sobrevive a re-guardados, pero deja de ser una prueba criptográfica del artefacto: dos PDFs visualmente distintos podrían normalizar al mismo hash. Rompe la garantía a cambio de comodidad.

Para los límites (problema 2):

1. **Rate limiting por IP en los endpoints públicos + caché de la regeneración.**
2. **Sin límites**, confiando en que el ID no es adivinable. La no-adivinabilidad impide enumerar, no impide martillear un ID conocido.
3. **Autenticar la verificación.** Destruye el caso de uso: el verificador es un desconocido con un papel en la mano.

## Decisión

### Veredicto de tres estados (opción 1)

`POST /api/verify/hash` responde uno de:

| Veredicto | Significado |
|---|---|
| `Match` | El hash del PDF entrante coincide exactamente con el registrado en una emisión. Prueba criptográfica. |
| `NotFound` | Ningún documento emitido tiene ese hash, y no se aportó un ID que exista. |
| `AlteredOrReprocessed` | Se aportó (o se leyó del PDF) un `DocumentId` que **sí** existe, pero los bytes no coinciden con los registrados. |

El tercer estado es el importante, y su mensaje debe ser honesto sobre la ambigüedad: *este ID corresponde a un documento emitido, pero el archivo no es byte a byte el original — puede haber sido alterado, o simplemente reprocesado al firmarlo, imprimirlo o reenviarlo. Compáralo con el documento oficial.* Y a continuación, el enlace a `/verify/{id}`.

Se descarta la opción 3: el valor de `PdfHash` es ser una prueba criptográfica del artefacto exacto. Normalizarlo lo convierte en una heurística disfrazada de prueba, y eso viola el valor de honestidad sobre los límites (SOUL.md).

### Rate limiting y caché (opción 1)

- Los tres endpoints públicos van tras un rate limiter por IP (`Microsoft.AspNetCore.RateLimiting`, ventana fija). La regeneración de PDF lleva el límite más estricto, por ser la más cara.
- El PDF regenerado se cachea por `DocumentId`. Es cacheable de forma trivial y permanente: la entrada es inmutable por construcción (versión + snapshot congelados, ADR-0006), así que la caché nunca puede quedar obsoleta.
- Superar el límite responde `429` con `Retry-After`. Nunca un error genérico: el verificador legítimo que ha recargado tres veces merece saber qué pasa.

### Exposición de datos

- `/verify/{id}` expone **solo** lo emitido bajo ese ID: el documento y sus metadatos de emisión. Jamás borradores, otras plantillas, otros documentos, ni la identidad del emisor más allá de lo que la propia plantilla imprima.
- **El ID es la credencial.** Quien tiene el ID ve el documento; es el modelo de un código de seguimiento de paquetería, y es deliberado. La entropía del ID es lo que impide el descubrimiento (Artículo VII.22).
- **Consecuencia que hay que asumir y documentar para quien despliegue Sigil:** no se deben emitir con Sigil documentos cuyo contenido no pueda mostrarse a quien porte el ID. Si un caso de uso necesita documentos con datos sensibles verificables, la respuesta correcta es un modo de verificación que confirme la existencia y el hash **sin** renderizar el contenido — no recortar el contenido a mano.
- El log de accesos a verificación guarda ID consultado y timestamp; **no** guarda la IP más allá de lo que el rate limiter necesita en memoria. Un registro de quién verificó qué documento es un dato sensible que no aporta nada a la promesa del proyecto.

## Consecuencias

- ✅ El caso frecuente (PDF reprocesado de buena fe) deja de parecer un fraude; la confianza en el veredicto sube porque el veredicto dice la verdad.
- ✅ El endpoint público deja de ser un amplificador de carga trivial, y la caché lo vuelve barato sin riesgo de servir datos viejos.
- ✅ Queda escrito, para quien despliegue Sigil, qué garantiza y qué expone la verificación pública.
- ❌ Tres estados es más superficie que dos: más ramas en el cliente, más texto que redactar con cuidado y más tests.
- ❌ El rate limiting por IP es burdo tras un NAT o un proxy corporativo: varios verificadores legítimos comparten cuota. Aceptado frente a la alternativa (autenticar, que mata el caso de uso).
- ❌ La caché de regeneración crece con el número de documentos consultados; necesitará una política de expiración por tamaño, no por antigüedad (la entrada nunca caduca por sí sola).
- 🔄 Revisar si: (a) aparece un caso de uso real con datos sensibles → diseñar el modo "verificar sin renderizar"; (b) el rate limiting por IP genera falsos positivos medibles → evaluar proof-of-work ligero o un límite por ID consultado en vez de por origen.
