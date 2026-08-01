# ADR-0004: Versionado draft mutable → versión publicada inmutable

- **Estado:** Aceptado
- **Fecha:** 2026-07-27
- **Decisores:** Mantenedor

## Contexto

Las plantillas necesitan historial de versiones, y la promesa central del proyecto ("un documento emitido es reproducible para siempre") exige que la versión con la que se emitió un documento no pueda cambiar jamás. A la vez, editar una plantilla debe ser fluido: nadie quiere generar ruido de versiones por corregir un typo.

## Opciones consideradas

1. **Draft mutable + publicación explícita que crea versiones inmutables.** Se edita libremente un borrador; "publicar" congela una `TemplateVersion` secuencial. Solo se emite desde versiones publicadas.
2. **Cada guardado crea una versión.** Historial exhaustivo, pero cientos de versiones-basura por typos, sin distinción entre "trabajo en progreso" y "apto para emitir".
3. **Versionado tipo Git (commits, ramas, merges) sobre las plantillas.** Máxima potencia, complejidad desproporcionada para el problema: las plantillas las edita una persona a la vez y el historial lineal basta.
4. **Una sola versión mutable con updated_at.** El más simple — y destruye la promesa central: un documento emitido ayer podría no coincidir con "su" plantilla hoy.

## Decisión

**Opción 1.** El modelo es:

- `Template` contiene `DraftJson`, editable sin restricciones ni efectos secundarios.
- **Publicar** valida el borrador (estructura, nodos conocidos, styleRefs existentes) y crea una `TemplateVersion` con número secuencial, JSON congelado y `JsonHash` (SHA-256 del JSON normalizado) como candado de integridad interna: cualquier mutación posterior, incluso un UPDATE manual en la DB, sería detectable.
- Las emisiones referencian exclusivamente `TemplateVersion`; emitir desde un borrador está prohibido a nivel de caso de uso (Artículo II de la Constitución).
- Corregir una versión publicada = publicar la siguiente. No existe código de mutación de versiones.

## Consecuencias

- ✅ La reproducibilidad eterna queda garantizada estructuralmente, no por disciplina.
- ✅ El flujo editar/publicar coincide con el modelo mental común (borrador → oficial).
- ✅ Historial limpio: cada versión es un estado deliberado, no un autosave.
- ❌ Sin historial fino del borrador entre publicaciones (aceptado: el borrador es trabajo en progreso; si doliera, se añadiría autosave-history sin tocar el modelo de versiones).
- ❌ Las versiones viejas se acumulan para siempre (aceptado y deseado: son la memoria del sistema; pesan KB).
- 🔄 Revisar si: surgiera edición colaborativa simultánea de borradores — haría falta bloqueo o merge, sin afectar la inmutabilidad de lo publicado.
