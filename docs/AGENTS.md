# AGENTS.md — Guía para asistentes de IA

Contexto operativo para agentes de codificación (Claude Code, Copilot, etc.) que trabajen en este repositorio. Léelo completo antes de tocar código. Los humanos también pueden leerlo: es el resumen ejecutivo de cómo se trabaja aquí.

## Qué es este proyecto

Sigil: plantillas de documentos como árboles JSON versionados → generación determinística de PDF (QuestPDF) → emisión con ID único y verificación por hash/QR. Backend .NET 8 con Clean Architecture, frontend Angular. Lee [SOUL.md](SOUL.md) para la filosofía y [GLOSSARY.md](GLOSSARY.md) para el vocabulario — **usa exactamente esos términos** al nombrar clases, métodos y variables.

## Comandos

```bash
dotnet build                                   # compilar todo
dotnet test                                    # toda la suite
dotnet test tests/Sigil.Rendering.Tests        # solo el motor (rápido, sin infraestructura)
dotnet format --verify-no-changes              # lint (CI lo exige)
cd client && ng serve                          # frontend en desarrollo
cd client && ng test                           # tests del frontend
```

Los tests de integración usan Testcontainers: requieren Docker corriendo.

## Mapa del código

| Quiero tocar… | Voy a… |
|---|---|
| Cómo se renderiza un nodo, binds, estilos | `src/Sigil.Rendering/` |
| Entidades, invariantes, excepciones de dominio | `src/Sigil.Domain/` |
| Un caso de uso (publicar, emitir, verificar) | `src/Sigil.Application/` |
| EF Core, repositorios, QR, hashing | `src/Sigil.Infrastructure/` |
| Endpoints, DTOs, auth | `src/Sigil.Api/` |
| UI | `client/` |

## Reglas duras (violaciones = PR rechazado)

Son resumen de [CONSTITUTION.md](CONSTITUTION.md); ante duda, la Constitución manda.

1. **Dependencias hacia adentro.** `Domain` no referencia nada. `Sigil.Rendering` no referencia NADA del sistema (ni DB, ni HTTP, ni DI). Si tu cambio necesita romper esto, detente y pregunta. Hay tests que lo comprueban (`PurityTests`, `DependencyRuleTests`): si uno falla, quita la dependencia — no relajes el test.
2. **Jamás mutar una `TemplateVersion` o un `IssuedDocument` existente.** Ni con código, ni con migraciones. No crees endpoints/métodos de update para estas entidades.
3. **La emisión y la regeneración usan los estilos congelados de la versión** (`version.StylesJson`), nunca el catálogo vivo. Solo la *previsualización* usa el catálogo vivo. Confundirlos rompe la reproducibilidad de todo el historial (ADR-0006).
4. **No degradar errores en silencio.** Un bind sin resolver lanza `BindResolutionException` con el path; nunca renderices string vacío como fallback. La validación pre-render reporta TODOS los errores de una vez.
5. **No romper el determinismo.** Nada de `DateTime.Now`/`DateTime.UtcNow` ni `Guid.NewGuid()` dentro de `Sigil.Rendering`; todo valor variable entra por parámetro. Las fuentes son recursos embebidos, nunca del sistema. El test de determinismo (doble render → mismo hash) debe pasar siempre.
6. **No introducir patrones o paquetes pesados sin ADR.** Nada de MediatR, AutoMapper, CQRS, colas, microservicios "porque es buena práctica". La Constitución exige justificar complejidad, no simplicidad.
7. **El veredicto de verificación tiene tres estados, no dos.** No colapses `AlteredOrReprocessed` en "no válido": un PDF reprocesado de buena fe es el caso más frecuente, y tratarlo como fraude es mentir (ADR-0007).
8. **Tests en el mismo PR.** Lógica nueva → tests. Bug → primero el test que lo reproduce.
9. **Docs en el mismo PR.** Si cambias comportamiento, actualiza el doc afectado. Concepto nuevo → primero al GLOSSARY.

## Convenciones

- C#: convenciones estándar .NET + `.editorconfig` del repo. Nullable habilitado, warnings como errores. Preferir `record` para modelos inmutables (todo el árbol de plantilla lo es).
- Excepciones tipadas del dominio; nunca `throw new Exception(...)`.
- Commits: [Conventional Commits](https://www.conventionalcommits.org/) — `feat(rendering): add table node`, `fix(api): reject issuing from drafts`.
- Ramas: `feature/...`, `fix/...`, `docs/...` desde `develop` (ver [CONTRIBUTING.md](../CONTRIBUTING.md)).
- Idioma: código e identificadores en inglés; documentación en español (por ahora; se traducirá en Fase 5).

## Al testear el renderizado

- Unit tests puros para binds/validación/schema: sin PDF de por medio.
- Cambios visuales: los snapshots con Verify fallarán mostrando el diff — es lo esperado. Revisa el diff visual y aprueba el snapshot **solo si el cambio es intencional** (`*.received.*` → `*.verified.*`). Nunca apruebes snapshots a ciegas para poner el CI en verde.
- Si tocas cualquier cosa del pipeline de render, corre el test de determinismo localmente antes del PR.

## Trampas conocidas

- QuestPDF mete timestamps en los metadatos del PDF por defecto → ya se fijan explícitamente desde la fecha de emisión; no lo "arregles".
- QuestPDF requiere configurar `LicenseType.Community` al inicio; ya está hecho en la fachada.
- Los datos de entrada se manejan como `JsonElement` deliberadamente (su forma la define cada plantilla); no los conviertas a clases tipadas.
- El `Id` de `IssuedDocument` es string con formato propio, no un `Guid` — no lo cambies a Guid "por consistencia".
- `TemplateVersion.StylesJson` **duplica** el catálogo en cada versión. Es intencional (ADR-0006); no lo "normalices" a una FK hacia un catálogo compartido.
- `JsonHash` cubre `Json` **y** `StylesJson`. Si tocas cómo se calcula, ambos entran.
- Los nombres de test van en `snake_case` a propósito; CA1707 está desactivado solo bajo `tests/`.
- `dotnet format --verify-no-changes` es parte del CI. Córrelo antes del PR: falla el build entero por un espacio.

## Qué hacer si una instrucción del usuario contradice este documento

Señálalo explícitamente antes de proceder. Puede que el usuario quiera enmendar la Constitución (válido, requiere ADR) o puede que no haya visto la regla. No apliques silenciosamente ninguna de las dos opciones.
