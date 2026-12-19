# ROADMAP

Principio rector: **cada fase termina con el proyecto en un estado usable y demostrable**. Las fases son secuenciales; dentro de cada fase, los ítems son aproximadamente ordenados. Una fase no se abre hasta cerrar la anterior (excepto documentación, que es transversal).

Estado: 🔵 pendiente · 🟡 en progreso · ✅ completada

---

## Fase 0 — Fundaciones 🟡

*Objetivo: repositorio profesional desde el día uno.*

- [x] Documentación fundacional (README, SOUL, CONSTITUTION, ARCHITECTURE, GLOSSARY, AGENTS, CONTRIBUTING, ADRs iniciales)
- [x] Repositorio git con licencia MIT, `.gitignore`, `.editorconfig`
- [x] Solución .NET con la estructura de proyectos de ARCHITECTURE.md (proyectos vacíos compilando)
- [x] Analizadores: `Directory.Build.props` con nullable habilitado, warnings como errores, y `dotnet format` en CI
- [x] CI con GitHub Actions: build + lint + test, con el test de determinismo como job propio
- [x] Plantillas de PR e issues
- [x] Tests que hacen cumplir la regla de dependencias (Artículo I) en CI, no en el checklist del revisor
- [ ] Publicar en GitHub y proteger `main` **y** `develop`: PR obligatorio, CI obligatorio, sin push directo
- [ ] Crear la rama `develop` como destino por defecto de los PR

**Demo de cierre:** un PR de juguete que pasa por todo el pipeline.

> Los dos ítems abiertos requieren la interfaz de GitHub; todo lo demás ya está en el repo y verificado en local (`dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` en verde).

---

## Fase 1 — El motor (`Sigil.Rendering`) 🔵

*Objetivo: la librería pura completa. Es la fase más importante del proyecto.*

Se parte en dos mitades porque es, con diferencia, la fase más grande: la primera no produce ni un byte de PDF y es testeable en milisegundos; la segunda es donde entra QuestPDF.

### Fase 1a — El modelo, sin PDF de por medio 🟡

- [x] Modelos del árbol de plantilla (records polimórficos con discriminador `type`)
- [x] Deserialización y validación estructural del JSON de plantilla
- [ ] `StyleCatalog` v1 (JSON fijo) y `ApplyStyle`
- [x] `RenderContext` con resolución de binds (paths anidados, scope de `item.`)
- [x] Validación completa de binds pre-render (reporta todos los faltantes de una vez)
- [ ] Derivación automática del schema de datos de una plantilla
- [ ] Suite completa de unit tests (binds, validación, schema)

**Demo de cierre 1a:** dada una plantilla de ejemplo, el motor dice exactamente qué datos necesita, y con datos incompletos enumera *todos* los binds que faltan con su path.

### Fase 1b — El render y el determinismo

- [ ] `NodeRenderer` con los 6 nodos del MVP: `header`, `paragraph`, `field`, `section`, `repeater`, `signatureBlock`
- [ ] `PdfGenerator.Generate(template, data, styles, issuanceInfo)` — fachada pública
- [ ] Determinismo: fuentes embebidas, metadatos controlados, **test de round-trip de hash** marcado `[Trait("Category", "Determinism")]` (el job de CI ya lo espera)
- [ ] Hacer estricto el job `determinism` del CI: hoy `--filter` sale con 0 cuando no encuentra nada, así que debe fallar si detecta **cero** tests de determinismo — de lo contrario un typo en el trait silenciaría el test sagrado sin que nadie se enterase
- [ ] Versión del motor expuesta por la librería, para que la emisión pueda registrarla (ADR-0006)
- [ ] Snapshot testing visual con Verify + PDFtoImage

**Demo de cierre 1b:** un test de consola genera un informe de ejemplo completo (con secciones, repeater y firmas) y su hash es estable entre ejecuciones.

---

## Fase 2 — API y persistencia 🔵

*Objetivo: el ciclo de vida de plantillas funcionando vía HTTP.*

- [ ] Entidades de dominio: `Template`, `TemplateVersion` (con `StylesJson`)
- [ ] EF Core + PostgreSQL, migraciones
- [ ] Casos de uso: crear plantilla, editar borrador, publicar versión, listar, obtener versión
- [ ] Publicar congela plantilla **y** catálogo de estilos; `JsonHash` = SHA-256 de ambos normalizados (ADR-0006)
- [ ] Endpoints REST correspondientes + validación de entrada
- [ ] Endpoint de previsualización: genera PDF desde el borrador con datos de prueba (sin emitir)
- [ ] Endpoint que expone el schema de datos derivado de una versión
- [ ] Tests de integración del flujo crear → editar → publicar
- [ ] OpenAPI/Swagger documentado

**Demo de cierre:** con `curl` o Swagger: creo plantilla, la publico, descargo un PDF de previsualización.

---

## Fase 3 — Emisión y verificación 🔵

*Objetivo: la promesa central del proyecto, completa.*

- [ ] **Autenticación mínima de administración** (API key o JWT simple), *antes* de la primera emisión
- [ ] Entidad `IssuedDocument` (id no adivinable, snapshot de datos, hash del PDF, `RendererVersion`, metadatos de emisión)
- [ ] Caso de uso de emisión: validar datos contra schema → generar ID → renderizar con los estilos **congelados de la versión** y con ID + QR en el pie → hashear → registrar → devolver PDF
- [ ] Generación del QR apuntando a `/verify/{id}`
- [ ] Endpoint público de verificación digital con **veredicto de tres estados** (`Match` / `NotFound` / `AlteredOrReprocessed`), con enlace a la verificación visual en el tercer caso (ADR-0007)
- [ ] Endpoint público de verificación visual: por ID, regenera/muestra el documento oficial emitido
- [ ] Rate limiting en los tres endpoints públicos (el más estricto en la regeneración de PDF) + caché del PDF regenerado por `DocumentId`
- [ ] Página pública mínima de verificación (puede ser server-rendered simple; el front Angular llega en Fase 4)
- [ ] Tests de integración: emitir → verificar (hash correcto, PDF alterado, ID inexistente, ID válido con bytes distintos, exceso de peticiones → 429)

**Demo de cierre:** emito un documento, lo imprimo, escaneo el QR con el teléfono y veo el original en pantalla. Subo el PDF alterado y el sistema responde `AlteredOrReprocessed` explicando la diferencia, no un "no válido" a secas.

> **Por qué la autenticación se adelanta aquí y no espera a la Fase 4:** `IssuedDocument.IssuedBy` forma parte de un registro que por constitución no se corrige nunca (Artículo II.4). Emitir documentos antes de saber quién emite significa grabar un emisor falso en una tabla inmutable.

---

## Fase 4 — Frontend Angular 🔵

*Objetivo: usable por humanos sin tocar JSON a mano (excepto la plantilla misma).*

- [ ] Proyecto Angular, estructura, y la UI de la autenticación ya existente en el API (Fase 3)
- [ ] Listado y detalle de plantillas con historial de versiones
- [ ] Editor de plantillas v1: editor de JSON con validación en vivo y previsualización del PDF al lado
- [ ] **Formulario de emisión autogenerado** desde el schema derivado (incluye repeaters como listas dinámicas)
- [ ] Registro de documentos emitidos, con búsqueda por ID
- [ ] Página de verificación pública pulida (reemplaza la mínima de Fase 3)

**Demo de cierre:** flujo completo sin salir del navegador: edito plantilla → publico → lleno formulario → descargo PDF emitido → verifico.

---

## Fase 5 — Pulido open source 🔵

*Objetivo: que alguien externo pueda adoptarlo en una tarde.*

- [ ] `Sigil.Rendering` publicado como paquete NuGet
- [ ] Docker Compose para levantar todo el sistema con un comando
- [ ] Guía de inicio rápido con una plantilla de ejemplo realista
- [ ] CHANGELOG, versionado semántico, primera release etiquetada
- [ ] Traducción de la documentación al inglés (el estándar de facto en OSS)
- [ ] Issues etiquetados `good first issue` para invitar contribuciones

---

## Fase 6+ — Horizonte (sin compromiso)

Ideas que existen pero **no** son promesas. Cada una requerirá su ADR:

- Editor visual drag & drop que genera el mismo JSON (la "v2" soñada)
- Nodos adicionales: `table`, `image`, saltos de página, encabezado/pie repetidos
- Catálogo de estilos editable desde la UI (temas) — habilitado sin riesgo por ADR-0006: editar el catálogo ya no puede alterar el historial emitido
- Modo "verificar sin renderizar" para documentos con datos sensibles (ADR-0007)
- Firma digital criptográfica del hash de emisión
- Multi-tenant / espacios de trabajo
- Salida adicional a DOCX

---

## Anti-roadmap

Cosas decididas como **fuera de alcance** (ver SOUL.md): blockchain, gestor documental completo, WYSIWYG como fundamento del MVP, microservicios.
