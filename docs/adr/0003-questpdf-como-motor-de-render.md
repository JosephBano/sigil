# ADR-0003: QuestPDF como motor de generación de PDF

- **Estado:** Aceptado
- **Fecha:** 2026-07-27
- **Decisores:** Mantenedor

## Contexto

El formato de salida de Sigil es PDF. Se necesita una librería .NET que: (a) componga documentos jerárquicos (el árbol de nodos debe mapear naturalmente), (b) permita generación determinística (control de metadatos y fuentes), (c) corra en Linux sin dependencias del sistema, (d) tenga licencia compatible con un proyecto open source.

## Opciones consideradas

1. **QuestPDF.** API fluida de composición jerárquica (Column/Row/Text) — mapeo casi 1:1 con el árbol de nodos. Licencia Community gratuita para proyectos open source / bajo umbral de ingresos. Control de metadatos y fuentes embebidas. Activamente mantenida.
2. **HTML + Chromium headless (Puppeteer/Playwright).** Máxima expresividad visual, pero: dependencia pesada de un navegador en el servidor, determinismo byte a byte muy difícil de garantizar entre versiones de Chromium, y todo el trabajo de layout se delega a un motor que no controlamos.
3. **iText / iTextSharp.** Potente y maduro, pero licencia AGPL (viral para quien adopte la librería) o comercial — incompatible con la meta de que `Sigil.Rendering` sea un NuGet adoptable libremente.
4. **PdfSharp / MigraDoc.** Licencia MIT, pero API de más bajo nivel: habría que construir a mano el sistema de layout (flujo de texto, saltos de página, composición anidada) que QuestPDF ya resuelve.

## Decisión

**Opción 1: QuestPDF**, configurada con `LicenseType.Community`, con dos disciplinas obligatorias para el determinismo (Artículo II de la Constitución):

- Fuentes tipográficas **embebidas como recursos** del proyecto y registradas vía `FontManager.RegisterFont()`; prohibido depender de fuentes del sistema operativo.
- Metadatos del documento (`CreationDate`, `ModifiedDate`, etc.) **fijados explícitamente** desde la fecha de emisión pasada por parámetro; nunca desde el reloj del sistema durante el render.

## Consecuencias

- ✅ El mapeo árbol de nodos → API de composición es directo; el `NodeRenderer` queda pequeño y legible.
- ✅ Corre en contenedores Linux sin instalar nada del sistema.
- ✅ Determinismo alcanzable y testeable (test de round-trip de hash).
- ❌ Cambiar de versión de QuestPDF puede alterar el render byte a byte (mitigado: ADR-0002 desacopla la verificación visual del hash original; actualizar QuestPDF exige correr la suite de snapshots).
- ❌ Dependencia de la vigencia de la licencia Community (riesgo bajo; señal de revisión si cambia el modelo de licenciamiento).
- 🔄 Revisar si: se necesitara fidelidad visual tipo web (CSS complejo) que la composición de QuestPDF no alcance — reevaluar opción 2 asumiendo su costo en determinismo.
