# ADR-0001: Plantillas como árbol JSON declarativo; editor visual pospuesto

- **Estado:** Aceptado
- **Fecha:** 2026-07-27
- **Decisores:** Mantenedor

## Contexto

Sigil necesita representar plantillas de documentos con estructura jerárquica (secciones anidadas, listas, secciones repetibles, bloques de firma) y contenido variable. La visión de largo plazo incluye un editor visual drag & drop, pero un editor así es un proyecto entero en sí mismo, y el proyecto lo mantiene una sola persona.

## Opciones consideradas

1. **Árbol JSON declarativo como formato canónico; editor visual después (v2).** El motor consume JSON; cualquier editor futuro produce ese mismo JSON.
2. **Editor visual primero, formato interno acoplado al editor.** Experiencia de usuario inmediata, pero el formato queda condicionado por el framework de UI y el MVP se retrasa meses.
3. **Formato basado en documentos reales (DOCX con placeholders, estilo plantillas de Word).** Familiar, pero hereda toda la complejidad del formato DOCX, dificulta el versionado semántico y el determinismo, y ata a herramientas de terceros.
4. **HTML/CSS como formato de plantilla.** Expresivo, pero demasiado abierto: imposible validar estructuralmente, derivar schemas de datos o garantizar render determinístico simple.

## Decisión

**Opción 1.** La plantilla es un árbol JSON de nodos tipados (`type` como discriminador), con separación estricta entre contenido fijo (`content`), contenido variable (`bind`) y estilos referenciados (`styleRef` hacia un catálogo central). Nodos del MVP: `header`, `paragraph`, `field`, `section`, `repeater`, `signatureBlock`.

Razones: (a) el JSON es validable, versionable, diffeable y hasheable — todo lo que la promesa de inmutabilidad necesita; (b) permite derivar automáticamente el schema de datos recorriendo los binds, lo que habilita validación pre-render y formularios autogenerados; (c) desacopla el motor de cualquier editor: el drag & drop de v2 será solo un productor más del mismo formato; (d) hace la herramienta atractiva para uso programático (generar plantillas por código), relevante como proyecto open source.

## Consecuencias

- ✅ MVP alcanzable por una persona; el motor es el centro de gravedad, no la UI.
- ✅ El schema derivado sale casi gratis y alimenta la validación y el frontend.
- ✅ El editor visual futuro no requiere migrar formato.
- ❌ Barrera de entrada en el MVP: crear plantillas exige escribir JSON (mitigado en Fase 4 con editor Monaco + validación en vivo + previsualización).
- ❌ Cada tipo de nodo nuevo exige tocar modelo + validación + renderer + docs (aceptado: mantiene el vocabulario de nodos deliberadamente pequeño).
- 🔄 Revisar si: el conjunto de nodos crece tanto que el JSON manual se vuelve impracticable antes de que exista el editor visual.
