# SOUL — El alma de Sigil

Este documento explica por qué existe el proyecto, qué valores lo guían y qué es deliberadamente **no** es. Cuando haya dudas sobre si construir algo o cómo construirlo, este documento es la primera referencia.

## La historia de origen

Sigil nace de una observación en el trabajo real: los informes y documentos oficiales siguen siempre la misma estructura, pero se producen a mano, sin trazabilidad. Cuando un documento vuelve —firmado, impreso, escaneado— no hay forma confiable de saber si es el que realmente se emitió.

Y nace también de un segundo motivo, igual de legítimo: **aprender**. Sigil es el proyecto donde su autor practica cómo se construye software de verdad: con arquitectura limpia, tests, revisión de código, documentación y disciplina open source. El proyecto es el vehículo; el aprendizaje es parte del destino.

Ambos motivos son ciudadanos de primera clase. Ninguna decisión debe avergonzarse de existir "solo por aprender", pero toda decisión debe poder justificarse ante el problema real.

## La promesa central

> **Un documento emitido por Sigil es reproducible y verificable para siempre.**

Todo lo demás se deriva de esta frase:

- Las versiones publicadas son **inmutables**, porque sin inmutabilidad no hay reproducibilidad.
- Las versiones publicadas son **autocontenidas**: congelan todo lo que determina el render, estilos incluidos. Una sola dependencia hacia configuración viva convertiría la reproducibilidad en una cuestión de suerte.
- La generación es **determinística**, porque sin determinismo el hash no significa nada.
- La fuente de verdad es **plantilla + datos**, no el PDF; el PDF es un artefacto derivado que siempre se puede regenerar.
- La verificación es **honesta sobre sus límites**: un PDF digital se valida criptográficamente; un papel impreso solo puede compararse contra el registro oficial por un humano. Y cuando un PDF no coincide, Sigil dice que *no coincide*, no que sea falso: pudo haber sido reprocesado de buena fe. Sigil nunca afirma más de lo que puede garantizar — ni en un sentido ni en el otro.

## Valores

### 1. Calidad sin ceremonia
Sigil aspira a tener "todo": tests, CI, revisión de PRs, documentación completa. Pero cada práctica debe ganarse su lugar por el valor que aporta, no por aparecer en una lista de buenas prácticas. Un switch de seis casos no necesita un patrón Visitor. Tres tablas no necesitan CQRS con event sourcing. El anti-overkill es un valor activo, no una excusa para la pereza.

### 2. El núcleo es una librería, el sistema es un envoltorio
El motor de renderizado (`Sigil.Rendering`) es una función pura: plantilla + datos + estilos → bytes. Sin base de datos, sin HTTP, sin framework. Esto lo hace testeable, publicable como NuGet independiente y comprensible en aislamiento. El API y el frontend son orquestación alrededor de ese núcleo.

### 3. Fallar ruidosamente
Un documento oficial con un campo silenciosamente vacío es exactamente el tipo de error que Sigil existe para prevenir. Los binds que no resuelven, los tipos de nodo desconocidos y los datos inválidos detienen la generación con errores claros y completos — nunca se degrada en silencio.

### 4. La documentación es parte del producto
Toda decisión de arquitectura tiene un ADR. Todo término del dominio está en el glosario. Todo cambio de comportamiento actualiza la documentación en el mismo PR. Un proyecto open source sin documentación no es open source: es código público.

### 5. Honestidad sobre el alcance
Sigil es mantenido por una persona. El roadmap refleja eso: fases pequeñas, terminables, cada una dejando el proyecto en un estado usable. Mejor un MVP sólido que una v2 imaginaria.

## Lo que Sigil NO es

- **No es un editor WYSIWYG de documentos.** El editor visual drag & drop es una meta de largo plazo (v2+), no el fundamento. En el MVP, las plantillas se definen como JSON.
- **No es un gestor documental (DMS).** Sigil emite y verifica; no organiza carpetas, ni gestiona permisos documentales complejos, ni indexa contenido.
- **No es blockchain.** La verificación se basa en hashes SHA-256 y un registro central confiable. Es suficiente, auditable y comprensible.
- **No es un generador de documentos "infalsificables" en papel.** Con papel, Sigil garantiza algo más humilde y más honesto: el registro oficial existe y es consultable en segundos vía QR.
- **No compite con Word.** Compite con el caos de versiones de Word.

## Cómo usar este documento

Ante una propuesta de feature o de cambio arquitectónico, pregúntate en orden:

1. ¿Sirve a la promesa central (reproducibilidad y verificabilidad)?
2. ¿Está dentro de lo que Sigil es, o cae en la lista de lo que no es?
3. ¿Es la solución más simple que resuelve el problema real?
4. ¿Puede una sola persona mantenerla?

Si alguna respuesta es "no", la carga de la prueba está en la propuesta.
