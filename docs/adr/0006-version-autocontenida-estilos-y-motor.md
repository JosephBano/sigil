# ADR-0006: Una versión publicada es autocontenida — snapshot de estilos y registro de la versión del motor

- **Estado:** Aceptado
- **Fecha:** 2026-08-01
- **Decisores:** Mantenedor

## Contexto

[ADR-0004](0004-versionado-draft-publicada.md) congela el JSON de la plantilla al publicar, y [ADR-0002](0002-verificacion-por-hash-sin-blockchain.md) declara que la fuente de verdad es *plantilla + datos*, con el PDF como artefacto regenerable. Pero al revisar el diseño aparecieron dos fugas por las que el resultado de una regeneración puede cambiar aunque el JSON congelado sea idéntico:

**1. El catálogo de estilos no está congelado.** Los nodos no llevan estilos inline: llevan `styleRef` hacia un catálogo central ([ADR-0001](0001-plantillas-como-arbol-json.md)), y el README ofrecía explícitamente "cambiar la imagen corporativa sin tocar plantillas". La Fase 6 del ROADMAP contemplaba además un catálogo editable desde la UI. Consecuencia: modificar el estilo `h1-corporativo` altera la regeneración de **todos** los documentos históricos. El JSON estaría congelado; la resolución de sus `styleRef`, no. Esto contradice de frente la promesa central de SOUL.md.

**2. La versión del motor no se registra.** El determinismo se define como "misma versión de plantilla + mismos datos + **misma versión del motor** = mismos bytes". El último factor no se persistía en ninguna parte, así que dado un documento de hace dos años era imposible saber con qué motor reproducirlo, ni diagnosticar por qué un hash no cuadra.

Restricción: cualquier arreglo debe llegar **antes** de que existan `TemplateVersion` o `IssuedDocument` reales. Después sería una migración retroactiva sobre tablas declaradas inmutables — exactamente lo que este diseño existe para evitar.

## Opciones consideradas

1. **Snapshot del catálogo dentro de la `TemplateVersion` al publicar; la versión queda autocontenida (JSON + estilos).** La regeneración resuelve `styleRef` contra el catálogo congelado, nunca contra el vivo.
2. **Catálogo como entidad propia, versionada e inmutable; `TemplateVersion` la referencia por FK.** Permite compartir un catálogo entre plantillas y auditar su historia por separado. Coste: una cuarta tabla, un segundo ciclo de publicación y un join más en cada render.
3. **Aceptar que los estilos son mutables** y documentar que la regeneración garantiza el *contenido* oficial, no la apariencia histórica. Cero cambios de modelo, pero el `PdfHash` registrado deja de ser reproducible tras cualquier cambio de tema, y la promesa central de SOUL.md queda matizada a la baja.
4. **Volver a estilos inline en los nodos.** Elimina el problema de raíz, y con él el valor entero del catálogo: ya no se puede reestilar nada sin reescribir plantillas.

## Decisión

**Opción 1**, más el registro explícito de la versión del motor en cada emisión.

`TemplateVersion` gana una columna `StylesJson` (jsonb): al publicar, el catálogo de estilos vigente se congela junto al JSON de la plantilla. `JsonHash` pasa a calcularse sobre **ambos** (JSON de plantilla + StylesJson normalizados), de modo que el candado de integridad cubre todo lo que determina el render.

`IssuedDocument` gana una columna `RendererVersion` (string): la versión de `Sigil.Rendering` que produjo el PDF cuyo hash se registró.

Se descarta la opción 2 por el Artículo I.3 (la simplicidad es un requisito): compartir catálogos entre plantillas no es un problema que hoy tengamos, y una cuarta tabla con su propio ciclo de publicación es complejidad comprada a crédito. Si el reestilado masivo de muchas plantillas llegara a doler, la opción 2 sigue siendo alcanzable desde aquí sin romper nada: `StylesJson` puede pasar a poblarse desde una `StyleCatalogVersion` compartida, y las versiones ya publicadas seguirían siendo válidas tal cual.

Se descarta la opción 3 porque degrada la promesa que da razón de ser al proyecto. Se descarta la 4 porque tira el catálogo entero.

### Lo que esto cambia en la práctica

- **Publicar** congela plantilla + estilos. Una `TemplateVersion` es un artefacto renderizable completo, sin dependencias externas vivas.
- **Reestilar** sigue siendo posible y sigue siendo barato: se edita el catálogo y se publica una versión nueva. Lo que ya no ocurre es que el cambio se aplique **retroactivamente** a lo emitido.
- El catálogo vivo (el que se edita) queda como insumo del borrador y de las publicaciones futuras. La previsualización usa el catálogo vivo; la emisión y la regeneración, el congelado.
- `Sigil.Rendering` recibe el catálogo por parámetro y jamás lo busca por sí mismo — coherente con ADR-0005.

## Consecuencias

- ✅ La reproducibilidad pasa a estar garantizada estructuralmente y no por disciplina: una versión publicada es autocontenida.
- ✅ El `JsonHash` cubre ahora todo lo que afecta al render, no solo una parte.
- ✅ `RendererVersion` hace diagnosticable un hash que no cuadra: se distingue "el PDF fue alterado" de "el motor cambió desde la emisión".
- ✅ Habilita sin miedo el catálogo editable de la Fase 6: editarlo ya no puede dañar el historial.
- ❌ Los estilos se duplican en cada versión publicada (KB por versión; irrelevante frente al beneficio).
- ❌ Un cambio de imagen corporativa exige republicar las plantillas que deban adoptarlo. Es el coste directo de la inmutabilidad, y es el comportamiento correcto: un documento de 2024 debe seguir viéndose como en 2024.
- ❌ No se puede reestilar en masa "todas las plantillas de golpe" con un solo UPDATE. Si esto llegara a hacer falta, es una operación de republicación por lotes, no una mutación.
- 🔄 Revisar si: (a) el número de plantillas crece hasta que republicar por un cambio de tema sea operativamente doloroso → evaluar la opción 2 (catálogo versionado compartido); (b) apareciera necesidad de un "modo apariencia actual" para regeneraciones visuales → sería un endpoint distinto y explícito, nunca el comportamiento por defecto.
