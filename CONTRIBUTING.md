# CONTRIBUTING

Cómo se trabaja en Sigil. Aplica igual al mantenedor que a contribuidores externos: el proyecto se autoimpone la misma disciplina que pediría a otros.

## Flujo de ramas (Gitflow simplificado)

```
main      ── solo releases etiquetadas; siempre desplegable
develop   ── integración; todo PR apunta aquí
feature/* ── una feature por rama, corta vida
fix/*     ── correcciones
docs/*    ── cambios solo de documentación
release/* ── preparación de release (solo cuando haga falta)
hotfix/*  ── arreglos urgentes sobre main (raros)
```

Reglas:

- **Nada llega a `develop` ni `main` sin PR** (ambas ramas protegidas, CI obligatorio).
- Ramas cortas: si una feature lleva más de ~1 semana de vida, probablemente hay que partirla.
- `main` recibe merges solo desde `release/*` o `hotfix/*`, siempre con tag de versión semántica (`v0.3.0`).

> Nota honesta: para un solo desarrollador, gitflow completo es más ceremonia de la necesaria — se adopta deliberadamente como práctica de aprendizaje (ver SOUL.md). Si la ceremonia empieza a estorbar más de lo que enseña, se simplificará a trunk-based con un ADR.

## Commits

Formato [Conventional Commits](https://www.conventionalcommits.org/):

```
feat(rendering): add repeater node with item scope
fix(api): prevent issuing documents from draft templates
docs(adr): record decision on hash-based verification
test(rendering): add determinism round-trip test
refactor(application): extract bind validation to shared service
chore(ci): add dotnet format check
```

Scopes válidos: `rendering`, `domain`, `application`, `infrastructure`, `api`, `client`, `ci`, `adr`, o el nombre del doc afectado. Cuerpo del commit para el *porqué* cuando no sea obvio.

## Pull Requests

### Ciclo (incluido el auto-review)

1. Abrir el PR con la plantilla completa (qué, por qué, cómo probarlo).
2. CI en verde: build + tests + `dotnet format`.
3. **Revisión con distancia:** el autor revisa su propio PR *no antes de unas horas después de abrirlo* — idealmente al día siguiente. Se revisa en la vista de diff de GitHub, como si fuera código ajeno, dejando comentarios reales.
4. Resolver comentarios (sí, los propios) y mergear con squash.

Esto suena raro para una persona sola; funciona sorprendentemente bien. La distancia temporal convierte al autor en revisor.

### Checklist del revisor

- [ ] ¿El cambio respeta la [CONSTITUTION](docs/CONSTITUTION.md)? (dependencias hacia adentro, inmutabilidad, errores ruidosos, sin overkill)
- [ ] ¿Hay tests que cubren la lógica nueva? ¿El bug corregido tiene test que lo reproduce?
- [ ] ¿Se corrió el test de determinismo si se tocó el pipeline de render?
- [ ] Si el cambio renderiza: ¿usa los estilos **congelados** de la versión, y no el catálogo vivo? (solo la previsualización usa el vivo)
- [ ] ¿Los nombres usan el vocabulario del [GLOSSARY](docs/GLOSSARY.md)?
- [ ] ¿La documentación afectada se actualizó en este mismo PR? ¿Hace falta un ADR?
- [ ] ¿Los snapshots visuales aprobados corresponden a cambios intencionales?
- [ ] ¿El PR hace UNA cosa? (si hace tres, se parte)
- [ ] ¿Hay secretos, cadenas de conexión o datos reales commiteados? (bloqueante)

## Tests

- `dotnet test` completo debe pasar antes de abrir el PR (los de integración requieren Docker a partir de la Fase 2).
- `dotnet format --verify-no-changes` también: en CI un espacio de más rompe el build.
- Los tests que hacen cumplir la regla de dependencias (`PurityTests`, `DependencyRuleTests`) no se relajan nunca. Si uno falla, la dependencia se quita.
- Lógica nueva sin tests = PR incompleto. No hay porcentaje de cobertura obligatorio; hay criterio: lo que puede romperse en silencio, se testea.
- Snapshots visuales: aprobar solo diffs intencionales, nunca para "poner el CI en verde".

## Documentación

- Cambio de comportamiento → doc actualizado en el mismo PR.
- Decisión con alternativas y consecuencias a futuro → ADR nuevo en `docs/adr/` (copiar `0000-plantilla-adr.md`).
- Término nuevo del dominio → primero al GLOSSARY, después al código.

## ADRs: ¿cuándo escribir uno?

Escribe un ADR si respondes sí a cualquiera:

- ¿Hubo al menos dos opciones razonables y elegiste una?
- ¿Deshacer esto en seis meses sería caro?
- ¿Un contribuidor nuevo preguntaría "¿por qué está hecho así?"

Los ADRs no se editan para cambiar una decisión: se escribe uno nuevo que la reemplaza (`Superseded by ADR-00XX`).

## Releases

Versionado semántico. `CHANGELOG.md` generado a partir de los commits convencionales. Cada release: tag en `main` + notas + (desde Fase 5) publicación del paquete NuGet de `Sigil.Rendering`.

## Contribuidores externos

¡Bienvenidos! Antes de un PR grande, abre un issue para discutir el enfoque — el [ROADMAP](docs/ROADMAP.md) y el [anti-roadmap](docs/ROADMAP.md#anti-roadmap) explican qué encaja y qué no. Los issues `good first issue` son el mejor punto de entrada.
