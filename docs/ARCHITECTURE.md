# ARCHITECTURE

Arquitectura técnica de Sigil. Complementa a [SOUL.md](SOUL.md) (el porqué) y a los [ADRs](adr/) (el porqué de cada decisión puntual). Este documento describe el *cómo*.

## Vista de contexto

```
                                   ┌──────────────────────┐
  Administrador ──── Angular ────► │      Sigil.Api       │
  (crea plantillas,               │  (ASP.NET Core)      │
   emite documentos)              └─────────┬────────────┘
                                            │
  Público ───── QR / upload PDF ───► /verify/{id}  (público, read-only)
                                            │
                                  ┌─────────▼────────────┐
                                  │     PostgreSQL       │
                                  └──────────────────────┘
```

Dos tipos de usuario, deliberadamente asimétricos:

- **Administrador** (autenticado): gestiona plantillas, publica versiones, emite documentos.
- **Verificador** (anónimo): llega por un QR o con un PDF en mano. Solo lectura, solo el endpoint de verificación.

## Estructura de la solución (Clean Architecture)

```
src/
├── Sigil.Rendering/        ← Librería PURA. El corazón.
├── Sigil.Domain/           ← Entidades, invariantes, excepciones de dominio
├── Sigil.Application/      ← Casos de uso, interfaces de puertos
├── Sigil.Infrastructure/   ← EF Core, repositorios, generador de QR, reloj
└── Sigil.Api/              ← Controllers, DTOs, auth, composición (DI)
```

**Regla de dependencias** (Artículo I de la Constitución):

```
Api ──► Application ──► Domain
 │           │
 └──► Infrastructure ──► Application, Domain
                │
Rendering ◄─────┘   (Rendering no depende de NADIE del sistema)
```

`Sigil.Rendering` es un caso especial: no es una "capa" de la aplicación sino una librería independiente que `Application` consume a través de una interfaz (`IPdfRenderer`) implementada en `Infrastructure` como un adaptador delgado. Esto permite publicarla como NuGet y testearla en total aislamiento.

### Responsabilidades por proyecto

| Proyecto | Contiene | Prohibido |
|---|---|---|
| `Sigil.Rendering` | Modelos del árbol, `RenderContext`, `NodeRenderer`, `PdfGenerator`, `StyleCatalog`, validación de binds, derivación de schema | DB, HTTP, DI obligatorio, config de app |
| `Sigil.Domain` | `Template`, `TemplateVersion`, `IssuedDocument`, value objects (`DocumentId`, `Sha256Hash`), excepciones tipadas | Referencias a EF, ASP.NET, Rendering |
| `Sigil.Application` | Casos de uso (`PublishTemplateVersion`, `IssueDocument`, `VerifyDocument`…), interfaces (`ITemplateRepository`, `IPdfRenderer`, `IClock`) | Implementaciones concretas de infraestructura |
| `Sigil.Infrastructure` | `DbContext`, repositorios, adaptador de Rendering, generación de QR, hashing | Lógica de negocio |
| `Sigil.Api` | Endpoints, DTOs request/response, mapeo, autenticación, Swagger | Lógica de negocio; acceso directo a DbContext |

## Modelo de datos

Tres tablas. La simplicidad aquí es intencional.

```
Template
├── Id            (uuid)
├── Name
├── DraftJson     (jsonb)   ← borrador mutable
├── CreatedAt / UpdatedAt

TemplateVersion                     ★ INMUTABLE tras insertarse
├── Id            (uuid)
├── TemplateId    (fk)
├── VersionNumber (int, secuencial por plantilla)
├── Json          (jsonb)   ← plantilla congelada
├── StylesJson    (jsonb)   ← catálogo de estilos congelado (ADR-0006)
├── JsonHash      (sha-256 de Json + StylesJson — candado de integridad interna)
├── PublishedAt

IssuedDocument                      ★ INMUTABLE tras insertarse
├── Id              (string no adivinable, ej. "SGL-7K2M-9QX4-D1FP")
├── TemplateVersionId (fk)
├── DataSnapshot    (jsonb)   ← los datos exactos usados
├── PdfHash         (sha-256 del PDF generado)
├── RendererVersion (string)  ← versión de Sigil.Rendering que produjo ese hash (ADR-0006)
├── IssuedAt
├── IssuedBy
```

Decisiones clave:

- **No se almacena el PDF.** Fuente de verdad = versión + snapshot de datos. El PDF se regenera bajo demanda (ver ADR-0002).
- **Una versión publicada es autocontenida** (ADR-0006): congela la plantilla *y* el catálogo de estilos. Sin esto, editar un `styleRef` del catálogo alteraría la regeneración de todos los documentos históricos, y la promesa central quedaría en manos de la disciplina en vez de la estructura. El `JsonHash` cubre ambos campos, así que el candado de integridad abarca todo lo que determina el render.
- **`RendererVersion` hace diagnosticable un hash que no cuadra**: distingue "el PDF fue alterado" de "el motor cambió desde la emisión".
- **`Id` de `IssuedDocument` no secuencial**, con formato legible para escribirse a mano desde un papel, y con suficiente entropía para impedir enumeración. **El ID es la credencial de lectura** del documento (ver ADR-0007).
- `jsonb` en PostgreSQL permite indexar/consultar dentro de plantillas y snapshots si algún día hace falta, sin comprometerse hoy.

### El catálogo de estilos, vivo y congelado

Hay dos catálogos y conviene no confundirlos:

| | Catálogo vivo | Catálogo congelado |
|---|---|---|
| Dónde vive | Configuración de la aplicación (Fase 1: JSON fijo; Fase 6: editable desde la UI) | `TemplateVersion.StylesJson` |
| Quién lo usa | Edición de borradores y **previsualización** | **Emisión** y **regeneración** |
| Mutable | Sí | Jamás |

Reestilar sigue siendo barato —se edita el catálogo vivo y se publica una versión nueva— pero deja de aplicarse retroactivamente a lo ya emitido. Un documento de 2024 debe seguir viéndose como en 2024.

## Flujos principales

### Publicar una versión

```
PUT /api/templates/{id}/draft        (editar cuantas veces quieras)
POST /api/templates/{id}/publish
  1. Validar estructura del DraftJson (deserialización tipada, nodos conocidos, styleRefs existentes)
  2. VersionNumber = último + 1
  3. StylesJson = snapshot del catálogo de estilos vigente   ← ADR-0006
  4. JsonHash = SHA256(Json normalizado + StylesJson normalizado)
  5. Insertar TemplateVersion (transacción)
```

### Emitir un documento

```
POST /api/documents/issue { templateVersionId, data }
  1. Derivar schema de la versión y validar `data` contra él (todos los errores de una vez)
  2. Generar DocumentId
  3. Renderizar: PdfGenerator.Generate(version.Json, data, version.StylesJson, issuanceInfo)
     ├── estilos: SIEMPRE los congelados en la versión, nunca el catálogo vivo (ADR-0006)
     └── issuanceInfo = { DocumentId, IssuedAt, VerifyUrl } → pie de página con ID + QR
  4. PdfHash = SHA256(pdfBytes)
  5. Insertar IssuedDocument con PdfHash + RendererVersion (transacción); si falla, no se entrega el PDF
  6. Devolver el PDF al cliente
```

### Verificar

```
POST /api/verify/hash        (digital)   → recibe PDF, calcula SHA-256, busca coincidencia, veredicto
GET  /verify/{id}            (visual)    → página pública: metadatos de emisión + documento oficial
GET  /api/verify/{id}/pdf                → regenera el PDF oficial desde versión + snapshot (cacheado)
```

Los tres son públicos, anónimos y de solo lectura. Su contrato está fijado en [ADR-0007](adr/0007-superficie-publica-de-verificacion.md); lo esencial:

**El veredicto digital tiene tres estados, no dos.** Un veredicto binario haría indistinguible una falsificación de un PDF simplemente reprocesado (firmado, reimpreso, reenviado por un cliente de correo que lo reescribe) — que es el caso *más frecuente* en la práctica:

| Veredicto | Significado | Qué se le ofrece al usuario |
|---|---|---|
| `Match` | El hash coincide exactamente. Prueba criptográfica. | — |
| `NotFound` | Ninguna emisión tiene ese hash ni ese ID. | — |
| `AlteredOrReprocessed` | El ID existe, pero los bytes no son los registrados. | Enlace a `/verify/{id}` para comparación humana |

**Los endpoints públicos van tras rate limiting por IP**, y el más caro (regeneración de PDF) lleva el límite más estricto: es una operación CPU-bound y anónima. El PDF regenerado se cachea por `DocumentId` — la entrada es inmutable por construcción, así que la caché nunca puede quedar obsoleta. Exceso de peticiones responde `429` con `Retry-After`, nunca un error genérico.

**El ID es la credencial de lectura.** Quien tiene el ID ve el documento; es el modelo de un código de seguimiento de paquetería, y es deliberado (la entropía del ID es lo que impide el descubrimiento). Consecuencia que hay que asumir al desplegar Sigil: **no emitas con Sigil documentos cuyo contenido no pueda mostrarse a quien porte el ID.** El log de verificación guarda ID y timestamp, no la IP del verificador.

Nota sobre la regeneración: el `PdfHash` registrado en la emisión es el que valida PDFs digitales entrantes. La regeneración para verificación visual **no exige** igualdad byte a byte con aquel hash (aunque el test de determinismo la persigue); su propósito es mostrar el contenido oficial. Esta distinción nos libera del determinismo perfecto entre versiones del motor (ver ADR-0002), y `RendererVersion` permite saber cuándo esa diferencia es esperable.

## El motor de renderizado por dentro

Detallado en su propio contexto; resumen del pipeline:

```
JSON plantilla ─► Deserialización polimórfica (discriminador "type")
              ─► Validación estructural
JSON datos    ─► Validación de binds contra schema derivado   ← falla aquí, no a mitad del render
              ─► NodeRenderer (recorrido recursivo, switch por tipo)
                   ├── RenderContext: resolución de binds, scope de repeater, StyleCatalog
                   └── QuestPDF (Column/Row/Text) + fuentes embebidas + metadatos fijados
              ─► byte[] PDF
```

Nodos MVP: `header`, `paragraph`, `field`, `section`, `repeater`, `signatureBlock`.

## Frontend (Angular)

Aplicación SPA de administración + una ruta pública de verificación. Piezas notables:

- **Formulario de emisión autogenerado**: consume el schema derivado del endpoint y construye el formulario dinámicamente (Reactive Forms), incluyendo `FormArray` para repeaters. Es la característica que hace que el sistema sea usable sin conocer el JSON.
- **Editor de plantillas v1**: editor de código JSON (Monaco) con validación en vivo contra el API y panel de previsualización del PDF. El drag & drop es v2 y generará el mismo JSON (ver ADR-0001).
- La página de verificación es públicamente accesible y no requiere la SPA completa cargada con permisos de administración.

## Testing (mapa)

| Qué | Dónde | Cómo |
|---|---|---|
| Binds, validación, schema | `Sigil.Rendering.Tests` | xUnit puro |
| Render visual | `Sigil.Rendering.Tests` | PDF → imagen (PDFtoImage) → snapshot con Verify |
| Determinismo | `Sigil.Rendering.Tests` | Doble generación → hashes idénticos (test sagrado) |
| Casos de uso | `Sigil.Application.Tests` | xUnit + dobles de las interfaces |
| Flujos HTTP | `Sigil.Api.IntegrationTests` | `WebApplicationFactory` + Testcontainers (PostgreSQL real) |

## Decisiones registradas

| ADR | Decisión |
|---|---|
| [0001](adr/0001-plantillas-como-arbol-json.md) | Plantillas como árbol JSON declarativo; editor visual pospuesto a v2 |
| [0002](adr/0002-verificacion-por-hash-sin-blockchain.md) | Verificación por hash + regeneración; sin blockchain; no se almacena el PDF |
| [0003](adr/0003-questpdf-como-motor-de-render.md) | QuestPDF como motor de generación |
| [0004](adr/0004-versionado-draft-publicada.md) | Modelo draft mutable / versión publicada inmutable |
| [0005](adr/0005-renderizador-como-libreria-pura.md) | `Sigil.Rendering` como librería pura sin dependencias del sistema |
| [0006](adr/0006-version-autocontenida-estilos-y-motor.md) | Versión publicada autocontenida: snapshot de estilos + `RendererVersion` en la emisión |
| [0007](adr/0007-superficie-publica-de-verificacion.md) | Verificación pública: veredicto de tres estados, rate limiting, el ID como credencial |
