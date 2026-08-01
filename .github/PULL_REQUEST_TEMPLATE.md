<!--
  Reviewer checklist lives at the bottom. Per CONTRIBUTING.md, the author reviews their
  own PR with at least a few hours of distance — ideally the next day.
-->

## Qué

<!-- Qué cambia, en una o dos frases. -->

## Por qué

<!-- El problema que resuelve. Enlaza el issue si existe: Closes #123 -->

## Cómo probarlo

<!-- Pasos concretos: comandos, endpoints, qué debería verse. -->

## Alcance

- [ ] Este PR hace **una** cosa (si hace tres, se parte)

---

## Checklist del revisor

Del checklist de [CONTRIBUTING.md](../CONTRIBUTING.md).

- [ ] Respeta la [CONSTITUTION](../docs/CONSTITUTION.md): dependencias hacia adentro, inmutabilidad, errores ruidosos, sin overkill
- [ ] Hay tests que cubren la lógica nueva. Si es un bug: existe el test que lo reproduce
- [ ] Se corrió el test de determinismo si se tocó el pipeline de render
- [ ] Los nombres usan el vocabulario del [GLOSSARY](../docs/GLOSSARY.md)
- [ ] La documentación afectada se actualizó **en este mismo PR**
- [ ] Si la decisión condiciona el futuro: hay un ADR nuevo en `docs/adr/`
- [ ] Los snapshots visuales aprobados corresponden a cambios intencionales (nunca aprobados a ciegas para poner el CI en verde)
- [ ] **Bloqueante:** no hay secretos, cadenas de conexión ni datos reales commiteados

### Si este PR toca `Sigil.Rendering`

- [ ] No se introdujo ninguna dependencia de DB, HTTP, configuración o DI (ADR-0005)
- [ ] No hay `DateTime.Now` / `DateTime.UtcNow` / `Guid.NewGuid()` dentro de la librería
- [ ] Las fuentes siguen siendo recursos embebidos, no del sistema
