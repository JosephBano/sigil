# ADR-0002: Verificación por hash y regeneración; sin blockchain; el PDF no se almacena

- **Estado:** Aceptado
- **Fecha:** 2026-07-27
- **Decisores:** Mantenedor

## Contexto

Cada documento emitido debe poder verificarse después: digitalmente (llega un archivo PDF) o físicamente (llega un papel impreso con un ID visible). Hay que decidir qué se almacena como prueba y qué mecanismo sustenta cada tipo de verificación. Restricción clave: un papel impreso no puede hashearse; su verificación es necesariamente una comparación humana contra el registro oficial.

## Opciones consideradas

1. **Registro central: hash SHA-256 del PDF + versión de plantilla + snapshot de datos. El PDF no se almacena; se regenera bajo demanda.**
2. **Almacenar el PDF completo de cada emisión.** Prueba directa, pero el almacenamiento crece linealmente con cada documento, duplica la fuente de verdad (¿manda el PDF o los datos?) y no aporta garantías adicionales sobre la opción 1.
3. **Anclar hashes en una blockchain.** Aporta no-repudio frente a un operador malicioso del propio sistema, a cambio de enorme complejidad operativa. El modelo de amenaza real de Sigil (falsificación por terceros, no por el operador) no lo requiere.
4. **Firma digital PKI de cada PDF.** Verificación offline posible, pero exige gestión de certificados y no resuelve el caso del papel impreso. Queda como extensión futura compatible (firmar el hash), no como fundamento.

## Decisión

**Opción 1.** El registro de emisión (`IssuedDocument`) guarda: ID único no adivinable, referencia a la `TemplateVersion` inmutable, snapshot exacto de los datos, hash SHA-256 del PDF generado y metadatos de emisión. La fuente de verdad es **plantilla + datos**; el PDF es un artefacto derivado regenerable.

Flujos resultantes:

- **Verificación digital:** hash del PDF entrante vs. hash registrado → veredicto automático.
- **Verificación visual (papel):** el ID (tecleado o vía QR impreso en el documento) lleva a una página pública que muestra el documento oficial regenerado → comparación humana. El sistema afirma "esto es lo que se emitió", nunca "tu papel es auténtico".

Matiz importante: la regeneración para verificación visual **no exige** igualdad byte a byte con el PDF original (aunque el test de determinismo la persigue). El hash registrado en la emisión sirve para validar PDFs digitales; la regeneración sirve para mostrar el contenido oficial. Esto desacopla la promesa de verificación de la fragilidad del determinismo perfecto entre versiones futuras del motor.

## Consecuencias

- ✅ Almacenamiento mínimo (KB por emisión, no MB); la DB escala trivialmente.
- ✅ Verificación digital criptográficamente sólida y comprensible por cualquiera.
- ✅ Honestidad sobre el papel: el QR reduce la verificación física a segundos sin prometer imposibles.
- ❌ La regeneración fiel depende de conservar compatibilidad de render hacia atrás; cambios visuales del motor deben ser conscientes de las emisiones históricas.
- ❌ Sin protección contra un operador del sistema malicioso con acceso a la DB (mitigación parcial: `JsonHash` de versiones como candado de integridad; mitigación futura: firma digital del hash como extensión).
- 🔄 Revisar si: aparece un requisito real de no-repudio frente al operador, o de verificación offline — entonces evaluar firma digital (opción 4) como capa adicional, no como reemplazo.
