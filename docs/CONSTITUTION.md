# CONSTITUTION — Principios de ingeniería de Sigil

Estas son las reglas no negociables del proyecto. Cambiar cualquiera de ellas requiere un ADR que explique por qué, y actualizar este documento en el mismo PR. Si el código y la constitución entran en conflicto, el código está mal.

## Artículo I — Arquitectura

1. **Las dependencias apuntan hacia adentro.** `Domain` no conoce a nadie. `Application` conoce solo a `Domain`. `Infrastructure` y `Api` conocen a `Application` y `Domain`. Nunca al revés. Ninguna entidad de dominio referencia EF Core, ASP.NET ni ningún paquete de infraestructura.
2. **`Sigil.Rendering` es una librería pura.** Recibe plantilla + datos + estilos, devuelve bytes. Prohibido introducirle dependencias de base de datos, HTTP, configuración de aplicación o inyección de dependencias obligatoria. Debe poder usarse con `dotnet add package` y una sola llamada.
3. **La simplicidad es un requisito, no una carencia.** No se introducen patrones (CQRS, mediator, event sourcing, microservicios, colas) sin un ADR que demuestre un problema real que resuelven. La configuración por defecto del proyecto es: monolito modular, llamadas directas, síncronas.

## Artículo II — Inmutabilidad y determinismo

4. **Una `TemplateVersion` publicada no se modifica jamás.** Ni por código, ni por migración, ni por script manual. Corregir una plantilla significa publicar una versión nueva. No existe ningún endpoint, método ni caso de uso que mute una versión publicada.
5. **Una versión publicada es autocontenida.** Congela todo lo que determina el render: el JSON de la plantilla **y** el catálogo de estilos vigente al publicar (`StylesJson`). La emisión y la regeneración resuelven los `styleRef` contra el catálogo congelado de la versión, **nunca** contra el catálogo vivo. Un `styleRef` que se resolviera contra configuración mutable convertiría la reproducibilidad en una cuestión de suerte (ver [ADR-0006](adr/0006-version-autocontenida-estilos-y-motor.md)).
6. **La generación de PDF es determinística.** Misma versión de plantilla + mismos datos + misma versión del motor = mismo hash. Las fuentes van embebidas como recursos del proyecto (nunca fuentes del sistema). Los metadatos del PDF (fechas de creación/modificación) se fijan explícitamente desde la fecha de emisión, nunca desde `DateTime.Now` en el render.
7. **Cada emisión registra la versión del motor que la produjo** (`RendererVersion`). Sin ese dato, un hash que no cuadra es indistinguible de una falsificación.
8. **El test de determinismo es sagrado.** Existe un test que genera el mismo documento dos veces y compara hashes. Si falla, no se mergea nada hasta arreglarlo. Es el guardián de la promesa central del proyecto.
9. **Los documentos se emiten solo desde versiones publicadas.** Nunca desde borradores.

## Artículo III — Manejo de errores

10. **Fallar ruidosamente, fallar temprano, fallar completo.** La validación de binds ocurre *antes* de renderizar y reporta **todos** los problemas de una vez, no el primero. Un bind sin resolver, un nodo desconocido o un estilo inexistente lanzan excepciones tipadas con el path exacto del problema. Prohibido renderizar contenido vacío como fallback silencioso.
11. **Las excepciones del dominio son tipadas.** `BindResolutionException`, `UnsupportedNodeException`, `TemplateValidationException`, etc. Nada de `throw new Exception("error")`.

## Artículo IV — Testing

12. **Todo PR lleva tests.** Lógica nueva → tests nuevos. Bug corregido → test que reproduce el bug primero.
13. **Pirámide honesta.** Unit tests para binds, validación, derivación de schema y casos de uso. Snapshot testing visual (PDF → imagen → comparación con Verify) para el renderizado. Tests de integración para los endpoints críticos (publicar, emitir, verificar).
14. **Los tests del renderizador no dependen de infraestructura.** Si un test de `Sigil.Rendering` necesita una base de datos, el diseño está roto.

## Artículo V — Flujo de trabajo

15. **Nada llega a `main` ni a `develop` sin pasar por PR.** Incluso siendo un solo desarrollador. Ambas ramas están protegidas. El PR se auto-revisa con al menos unas horas de distancia (idealmente al día siguiente), usando el checklist de [CONTRIBUTING.md](../CONTRIBUTING.md).
16. **CI en verde es condición de merge.** Build + tests + linters. Sin excepciones "porque es un cambio chiquito".
17. **Commits convencionales.** Formato [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `chore:`). El historial es documentación.

## Artículo VI — Documentación

18. **Toda decisión de arquitectura tiene un ADR.** Si hubo que elegir entre alternativas y la elección condiciona el futuro, se registra en `docs/adr/` con el formato del [ADR-0000](adr/0000-plantilla-adr.md).
19. **El glosario es ley del lenguaje.** El código usa los términos del [GLOSSARY.md](GLOSSARY.md) tal como están definidos. Si un concepto nuevo aparece, primero se nombra en el glosario, luego se codifica.
20. **La documentación se actualiza en el mismo PR que el cambio.** Un PR que cambia comportamiento y no toca docs está incompleto.

## Artículo VII — Seguridad y datos

21. **Los endpoints de verificación son públicos, anónimos y de solo lectura.** Muestran lo emitido; jamás exponen borradores, otras plantillas ni datos de otros documentos.
22. **Los hashes son SHA-256 o superior.** El ID de documento emitido no es secuencial ni adivinable (evitar enumeración de documentos emitidos).
23. **El ID de un documento emitido es su credencial de lectura.** Quien porta el ID puede ver el documento: eso es el propósito del QR, no un defecto. Corolario que obliga a quien despliegue Sigil: **no se emiten con Sigil documentos cuyo contenido no pueda mostrarse a quien porte el ID.** Si hiciera falta, se diseña un modo de verificación que confirme existencia y hash sin renderizar contenido — nunca se recorta el contenido a mano (ver [ADR-0007](adr/0007-superficie-publica-de-verificacion.md)).
24. **Todo endpoint público lleva rate limiting, y las operaciones caras llevan el límite más estricto.** La regeneración de un PDF es CPU-bound y anónima: sin límite es un amplificador de carga trivial. El resultado de una regeneración se cachea por `DocumentId` — es seguro cachearlo para siempre, porque su entrada es inmutable por construcción.
25. **El log de verificación no perfila a quien verifica.** Se registra el ID consultado y el timestamp; no la IP más allá de lo que el rate limiter necesite en memoria. Un registro de quién consultó qué documento es un dato sensible que no aporta nada a la promesa del proyecto.
26. **Ningún secreto en el repositorio.** Cadenas de conexión y claves van por configuración de entorno o `dotnet user-secrets`. El repo es público desde el diseño: se asume que todo lo commiteado lo lee cualquiera.

## Enmiendas

| Fecha | Artículo | Cambio | ADR |
|---|---|---|---|
| — | — | Versión inicial | — |
| 2026-08-01 | II | Nuevas cláusulas 5 y 7: una versión publicada congela también el catálogo de estilos; cada emisión registra `RendererVersion`. Renumeración en cascada de las cláusulas 8-26. | [0006](adr/0006-version-autocontenida-estilos-y-motor.md) |
| 2026-08-01 | VII | Nuevas cláusulas 23, 24 y 25: el ID como credencial de lectura, rate limiting obligatorio en endpoints públicos, y no perfilar a quien verifica. | [0007](adr/0007-superficie-publica-de-verificacion.md) |
| 2026-08-01 | V | Cláusula 15: la protección por PR se extiende explícitamente a `develop`, no solo a `main`. | — |
