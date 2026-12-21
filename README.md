# Sigil

> Plantillas de documentos versionadas, generación determinística de PDF y verificación de autenticidad por identificador único.

Sigil es un sistema open source para definir plantillas de documentos como estructuras declarativas (JSON), generar PDFs a partir de ellas con datos dinámicos, y emitir cada documento con un **identificador único verificable**. Cualquier persona que reciba un documento —digital o impreso— puede comprobar contra el registro oficial que corresponde exactamente a lo que se emitió.

## ¿Por qué existe?

En muchas organizaciones los documentos oficiales (informes, certificados, actas) siguen plantillas fijas, pero se producen a mano en Word: sin control de versiones de la plantilla, sin registro de qué se emitió, y sin forma de validar que un documento que llega de vuelta es auténtico. Sigil resuelve las tres cosas:

1. **Plantillas como datos, no como documentos.** Una plantilla es un árbol JSON de componentes (encabezados, secciones, listas repetibles, bloques de firma) con estilos referenciados desde un catálogo central.
2. **Versionado inmutable.** Las plantillas se editan como borrador y se *publican* como versiones congeladas y autocontenidas. Un documento emitido referencia para siempre la versión exacta con la que se generó.
3. **Emisión registrada y verificable.** Cada documento generado recibe un ID único y un código QR de verificación. El sistema guarda plantilla + datos + hash del PDF, lo que permite validar un PDF digital criptográficamente o regenerar el original para comparar contra una copia impresa.

## Características

- 🧩 Plantillas declarativas en JSON con componentes anidables y secciones repetibles (`repeater`)
- 🎨 Catálogo de estilos centralizado (`styleRef`) — reestila publicando una versión nueva, sin reescribir plantillas
- 📄 Generación de PDF determinística con [QuestPDF](https://www.questpdf.com/): misma versión + mismos datos = mismo hash
- 🔢 Derivación automática del schema de datos requerido por cada plantilla
- 🗂️ Versionado draft → publicación, con versiones inmutables **y autocontenidas** (congelan plantilla *y* estilos)
- 🔏 Emisión con ID único, hash SHA-256 registrado y QR apuntando al endpoint público de verificación
- ✅ Verificación digital con veredicto honesto de tres estados, y verificación asistida para documentos impresos

> Sobre el reestilado: cambiar el catálogo afecta a lo que se publique de aquí en adelante, **nunca retroactivamente** a los documentos ya emitidos. Un informe de 2024 debe seguir viéndose como en 2024 — ver [ADR-0006](docs/adr/0006-version-autocontenida-estilos-y-motor.md).

## Stack

| Capa | Tecnología |
|---|---|
| Motor de renderizado | .NET 8, QuestPDF (librería pura, sin dependencias de infraestructura) |
| Backend | ASP.NET Core Web API, Clean Architecture |
| Persistencia | EF Core + PostgreSQL |
| Frontend | Angular |
| Tests | xUnit, Verify (snapshot testing visual de PDFs) |

## Estructura del repositorio

```
sigil/
├── docs/                    # Toda la documentación del proyecto
│   ├── SOUL.md              # Visión y filosofía
│   ├── CONSTITUTION.md      # Principios de ingeniería no negociables
│   ├── ROADMAP.md           # Fases y estado del proyecto
│   ├── ARCHITECTURE.md      # Arquitectura, modelo de datos y flujos
│   ├── GLOSSARY.md          # Lenguaje ubicuo del dominio
│   ├── AGENTS.md            # Guía para asistentes de IA que trabajen en el repo
│   └── adr/                 # Registros de decisiones de arquitectura
├── src/
│   ├── Sigil.Rendering/     # Librería pura: árbol JSON + datos → PDF bytes
│   ├── Sigil.Domain/        # Entidades y reglas de negocio
│   ├── Sigil.Application/   # Casos de uso
│   ├── Sigil.Infrastructure/# EF Core, almacenamiento, servicios externos
│   └── Sigil.Api/           # ASP.NET Core Web API
├── tests/
│   ├── Sigil.Rendering.Tests/
│   ├── Sigil.Application.Tests/
│   └── Sigil.Api.IntegrationTests/
├── client/                  # Aplicación Angular (llega en Fase 4)
├── .github/workflows/ci.yml # Build + lint + tests, y el test de determinismo aparte
├── Directory.Build.props    # Ajustes compartidos: nullable, warnings como errores
├── Sigil.sln
├── LICENSE
└── CONTRIBUTING.md
```

## Quick start

El backend ya compila y sus tests pasan. Los endpoints llegan en la Fase 2 y el frontend en la Fase 4 (ver [ROADMAP](docs/ROADMAP.md)).

```bash
dotnet restore
dotnet build
dotnet test                            # toda la suite
dotnet format --verify-no-changes      # lint, igual que en CI

dotnet run --project src/Sigil.Api     # Swagger en /swagger, health en /health
```

Los tests de integración usan Testcontainers a partir de la Fase 2: requieren Docker corriendo.

## Demo: validar los datos de un informe

La [plantilla de ejemplo](examples/inspection-report.template.json) describe un informe ficticio.
`TemplateParser.Parse(json)` convierte la plantilla en un árbol tipado e inmutable;
`BindValidator.Validate(template, data)` recibe los datos como `JsonElement` y devuelve
todos los errores de binds en una sola llamada. Por ejemplo, los
[datos incompletos de la demo](examples/inspection-report.incomplete-data.json) producen:

- `$.inspection.site`: falta la propiedad.
- `$.inspection.findings[1].description`: falta la descripción de la segunda fila.
- `$.inspection.findings[2].description`: la descripción de la tercera fila es nula.

Cada error también indica la ruta del bind en la plantilla. Ejecuta la demo sin API, Docker ni base de datos:

```bash
dotnet test tests/Sigil.Rendering.Tests --filter FullyQualifiedName~BindValidatorTests
```

La demo todavía no aplica estilos, genera PDFs ni verifica emisiones.

## Documentación

Empieza por [SOUL.md](docs/SOUL.md) para entender qué es y qué no es este proyecto, y [ARCHITECTURE.md](docs/ARCHITECTURE.md) para el diseño técnico. Toda decisión relevante está registrada en [docs/adr/](docs/adr/).

## Estado

🟡 **Fase 0 — fundaciones.** El esqueleto, el CI y la documentación están en pie. El primer paso del motor, la lectura de plantillas JSON, ya está disponible; la generación de PDF todavía no. Ver el [ROADMAP](docs/ROADMAP.md) para el plan de fases.

## Licencia

[MIT](LICENSE).
