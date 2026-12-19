# GLOSSARY — Lenguaje ubicuo de Sigil

Estos términos se usan **con este significado exacto** en el código, la documentación, los commits y las conversaciones del proyecto. Si el código nombra algo distinto a como lo nombra el glosario, el código está mal (Artículo VI de la Constitución).

## Plantillas

**Plantilla (`Template`)**
La entidad raíz. Tiene un nombre, un borrador editable y cero o más versiones publicadas. Una plantilla *no* se usa directamente para emitir documentos; sus versiones publicadas sí.

**Borrador (`Draft`)**
El JSON de plantilla en estado editable. Se modifica libremente sin generar versiones. No se puede emitir desde un borrador.

**Versión de plantilla (`TemplateVersion`)**
Una fotografía inmutable del borrador en el momento de publicar. Tiene número secuencial (v1, v2…), el JSON de la plantilla congelado, el **catálogo de estilos congelado** (`StylesJson`) y el hash de ambos. Es **autocontenida**: todo lo que determina el render está dentro. Es la unidad desde la que se emiten documentos y la que garantiza reproducibilidad eterna.

**Publicar (`Publish`)**
El acto de convertir el borrador actual —junto con el catálogo de estilos vigente— en una nueva `TemplateVersion` inmutable.

## Estructura de una plantilla

**Nodo (`Node`)**
Cada elemento del árbol JSON de una plantilla. Todo nodo tiene un `type` que determina sus propiedades y cómo se renderiza. Nodos del MVP: `header`, `paragraph`, `field`, `section`, `repeater`, `signatureBlock`.

**Sección (`Section`)**
Nodo agrupador con título opcional y una lista de nodos hijos. Da estructura jerárquica al documento.

**Repetidor (`Repeater`)**
Nodo que renderiza sus hijos una vez por cada elemento de un array de los datos de entrada. Dentro de un repetidor, los binds con prefijo `item.` resuelven contra el elemento actual.

**Bloque de firmas (`SignatureBlock`)**
Nodo visual con líneas de firma y etiquetas (Elaborado por, Aprobado por…). Es solo presentación; no implica firma digital.

**Bind**
Referencia declarada en un nodo hacia una clave de los datos de entrada (`"bind": "titulo_informe"`). Soporta paths anidados con puntos y el scope `item.` dentro de repetidores. Un bind que no resuelve detiene la generación (nunca se renderiza vacío en silencio).

**Contexto de render (`RenderContext`)**
Resuelve los binds contra el JSON raíz o contra el elemento actual para `item.`. Un repetidor anidado resuelve su propio bind desde el contexto padre antes de que sus hijos reciban el nuevo elemento. Los binds sin `item.` siempre se resuelven desde la raíz.

**Validación pre-render (`BindValidator`)**
Recorre el árbol de plantilla y reúne todos los errores de binds detectables, en orden de nodos y filas. Un campo requiere un valor existente y no nulo; la interpretación del valor corresponde al render. Un repetidor requiere un array: si falta o es inválido, se indica una vez y no se evalúan sus hijos; un array vacío no tiene hijos que validar. Cada diagnóstico indica el bind, su ruta en los datos y su ruta en la plantilla.

**Contenido fijo (`Content`)**
Texto que pertenece a la plantilla misma (no varía entre documentos), en contraposición al contenido variable que llega por bind.

**Referencia de estilo (`StyleRef`)**
Nombre con el que un nodo apunta a un estilo del catálogo (`"styleRef": "h1-corporativo"`). Los nodos nunca llevan estilos inline.

**Catálogo de estilos (`StyleCatalog`)**
Colección de estilos nombrados (fuente, tamaño, negrita, color, espaciados). Existen dos y **no son intercambiables**:

- **Catálogo vivo** — el editable. Vive en la configuración de la aplicación. Lo usan la edición de borradores y la *previsualización*. Cambiarlo afecta a lo que se publique de aquí en adelante.
- **Catálogo congelado (`StylesJson`)** — la copia que quedó dentro de una `TemplateVersion` al publicar. Lo usan la *emisión* y la *regeneración*. Nunca cambia.

Reestilar significa editar el catálogo vivo y **publicar una versión nueva**; nunca aplica retroactivamente a lo ya emitido.

**Schema derivado (`Derived schema`)**
La descripción de qué datos requiere una plantilla, obtenida automáticamente recorriendo el árbol y recolectando los binds. Se usa para validar datos antes de generar y para autogenerar el formulario de emisión en el frontend.

## Emisión y verificación

**Emitir (`Issue`)**
Generar un documento oficial: validar datos, asignar ID único, renderizar el PDF con ID y QR, calcular su hash y registrar todo en `IssuedDocument`. Emitir es distinto de *previsualizar* (que genera un PDF sin registro ni validez).

**Documento emitido (`IssuedDocument`)**
El registro inmutable de una emisión: ID, versión de plantilla usada, snapshot de datos, hash del PDF y metadatos (fecha, emisor). Nota: es el *registro*, no el archivo PDF — el PDF no se almacena.

**ID de documento (`DocumentId`)**
Identificador único, no secuencial y no adivinable de un documento emitido (formato legible tipo `SGL-7K2M-9QX4-D1FP`, apto para transcribirse desde papel).

**Snapshot de datos (`DataSnapshot`)**
Copia exacta del JSON de datos con el que se emitió un documento. Junto con la versión de plantilla, permite regenerar el documento original.

**Hash del PDF (`PdfHash`)**
SHA-256 de los bytes del PDF generado en la emisión. Es la prueba criptográfica para verificación digital.

**Versión del motor (`RendererVersion`)**
La versión de `Sigil.Rendering` que produjo el PDF cuyo hash se registró en una emisión. Se guarda en el `IssuedDocument` porque sin ella un hash que no cuadra es indistinguible de una falsificación: permite separar "el PDF fue alterado" de "el motor cambió desde la emisión".

**Verificación digital**
Validar un archivo PDF entrante calculando su hash y comparándolo con el registrado.

**Veredicto (`VerificationVerdict`)**
El resultado de una verificación digital. Tiene **tres** estados, nunca dos:

- `Match` — el hash coincide exactamente con el de una emisión. Prueba criptográfica.
- `NotFound` — ninguna emisión tiene ese hash ni ese ID.
- `AlteredOrReprocessed` — el ID existe, pero los bytes no son los registrados. El documento pudo ser alterado, o simplemente reprocesado al firmarlo, imprimirlo o reenviarlo. El sistema no distingue ambos casos y **no debe pretender distinguirlos**: ofrece la verificación visual.

**Verificación visual**
Validar un documento impreso: por su ID, el sistema muestra/regenera el documento oficial y un humano compara. El sistema afirma "esto es lo que se emitió con ese ID", nunca "tu papel es auténtico".

**Regeneración**
Volver a producir el PDF de un documento emitido a partir de versión de plantilla + catálogo congelado de esa versión + snapshot de datos. Posible porque los tres son inmutables y la generación es determinística.

**Determinismo**
Propiedad garantizada por el motor: misma versión de plantilla (que incluye sus estilos congelados) + mismos datos + misma versión del motor = bytes idénticos, y por tanto mismo hash. Protegida por el "test sagrado" (Artículo II).

**Autocontenida**
Dicho de una `TemplateVersion`: que lleva dentro todo lo que determina su render, sin depender de ninguna configuración viva. Es la propiedad que convierte la reproducibilidad en una garantía estructural en vez de una cuestión de disciplina.

**QR de verificación**
Código QR impreso en el pie de cada documento emitido, apuntando a la URL pública `/verify/{id}`.

## Motor de renderizado

**Renderizador (`Sigil.Rendering`)**
La librería pura que transforma plantilla + datos + estilos en bytes de PDF. Sin base de datos, sin HTTP.

**Contexto de render (`RenderContext`)**
Objeto que viaja durante el renderizado con los datos raíz, el scope de item actual (si se está dentro de un repetidor) y el catálogo de estilos.

**Previsualizar (`Preview`)**
Generar un PDF desde un borrador con datos de prueba, sin ID, sin registro y sin validez oficial. Para diseñar plantillas.
