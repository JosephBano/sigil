# ADR-0005: `Sigil.Rendering` como librería pura, fuera de las capas de la aplicación

- **Estado:** Aceptado
- **Fecha:** 2026-07-27
- **Decisores:** Mantenedor

## Contexto

El motor de renderizado (árbol JSON + datos + estilos → bytes de PDF) es el corazón técnico del proyecto y su pieza más valiosa como open source. Hay que decidir dónde vive dentro de la Clean Architecture: ¿es parte del dominio, de la infraestructura, o algo distinto?

## Opciones consideradas

1. **Librería independiente, pura, fuera de las capas; consumida vía interfaz (`IPdfRenderer`) con un adaptador delgado en Infrastructure.**
2. **Dentro de `Infrastructure`.** Ortodoxo ("QuestPDF es un detalle de infraestructura"), pero entierra la pieza más valiosa del proyecto entre repositorios y DbContexts, y dificulta publicarla como paquete.
3. **Dentro de `Domain`/`Application`.** El render *es* lógica central, pero arrastraría la dependencia de QuestPDF hacia el interior, violando la regla de dependencias.
4. **Servicio/microservicio separado con API propia.** Aislamiento máximo, complejidad operativa injustificable para el problema (anti-overkill, Artículo I).

## Decisión

**Opción 1.** `Sigil.Rendering` es un proyecto hermano, no una capa:

- **Cero dependencias del sistema:** ni DB, ni HTTP, ni configuración de aplicación, ni contenedor de DI obligatorio. Solo QuestPDF y la base de .NET.
- **Cero fuentes de no-determinismo internas:** nada de `DateTime.Now` ni `Guid.NewGuid()` dentro de la librería; todo valor variable (fecha de emisión, ID de documento, URL de verificación) entra por parámetro.
- API pública mínima: `PdfGenerator.Generate(template, data, styles, issuanceInfo) → byte[]`, más la validación de binds y la derivación de schema como funciones expuestas.
- `Application` la consume a través de `IPdfRenderer`; `Infrastructure` aporta el adaptador de una línea. El sistema podría cambiar de motor sin tocar casos de uso (en la práctica no se espera, pero la costura es gratis).

## Consecuencias

- ✅ Testeable en aislamiento total: la suite del motor corre en milisegundos, sin Docker ni fixtures.
- ✅ Publicable como NuGet independiente (Fase 5) — el mayor activo open source del proyecto.
- ✅ El determinismo es auditable: la superficie donde podría colarse no-determinismo es una sola librería pequeña.
- ✅ Fuerza la separación limpia desde el día uno; imposible "colar" un acceso a DB en el render.
- ❌ Una indirección más (`IPdfRenderer` + adaptador) que en la opción 2 (costo trivial y asumido).
- ❌ Disciplina permanente: cada PR que toque Rendering debe vigilar que no entren dependencias (vigilado por el checklist de PR y AGENTS.md).
- 🔄 Revisar si: el motor necesitara recursos externos en runtime (p. ej. imágenes remotas en nodos `image` futuros) — resolver pasando los bytes como parte de los datos, nunca haciendo I/O dentro de la librería.
