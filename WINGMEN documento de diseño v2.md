# Flores y Plomería: documento de diseño del juego (v2)

> El juego se llamaba **WINGMEN**. El nuevo nombre viene del rótulo falso de la Van: "Flores y Plomería, Hnos. López: destapamos su corazón".

Juego cooperativo online de comedia en 3D y primera persona para 2 a 6 jugadores. Un jugador tiene una cita a ciegas y el resto del equipo lo ayuda en secreto desde una camioneta y desde dentro del restaurante. Si hay suficientes jugadores, uno de ellos es un saboteador.

> **Cambios frente a la v1:** pasa de web a juego 3D en Unity; la conversación funciona con opciones y contrarreloj, sin IA; el Galán es fijo; el Saboteador solo aparece desde 4 jugadores; se agregan los medidores de sospecha y cansancio; la victoria pasa a ser una segunda cita; se definen la acusación, la duración y la rejugabilidad.

## 1. Resumen

- **Género:** cooperativo de comedia con rol oculto, en primera persona, con chat de voz por proximidad.
- **Plataforma:** PC (Steam) primero. Consolas solo si el juego funciona bien.
- **Jugadores:** 2 a 6. El Saboteador aparece desde 4.
- **Vibes:** cooperativos caóticos con amigos: gráficos estilizados low-poly, voz por proximidad, física torpe y mucho grito. El arte, los personajes y el estilo visual son propios de Flores y Plomería.
- **Objetivo del equipo:** que ella termine la noche contenta, **le dé su número al Galán y acepte una segunda cita**.
- **Victoria perfecta (secreta):** si la química está al máximo, ella propone seguir la noche por un postre en otro lado.
- **Cómo se pierde:** ella se va (paciencia en cero o red flags llenas), descubre la operación (sospecha llena) o gana el Saboteador.
- **Duración:** 15 a 20 minutos por partida.

## 2. Escenario

El mapa propuesto está en [mapa.svg](mapa.svg).

### La Van (base de operaciones)

Camioneta polarizada estacionada afuera del restaurante:

- Monitores con las **cámaras del restaurante**.
- **Audio en vivo** de la mesa de la cita.
- **Laptop del Detective** con el expediente y sus minijuegos.
- **Radio** para hablar con el audífono del Galán.
- **Hielera** con café y bebidas energéticas.
- **Binoculares** para ver la mesa por la ventana sin depender de las cámaras.
- **Pizarrón** para las votaciones del equipo.

La Van está estacionada **frente a la ventana**: desde ahí se ve la mesa de la cita, pero ella también puede ver la Van si alguien se asoma mucho.

### El restaurante

- **Mesa de la cita** junto a la ventana. Ella se sienta **mirando hacia la puerta y el pasillo**, así que ve a todo el que entra.
- **Mesas con NPCs** y un par de mesas libres para que un jugador se siente como "cliente".
- **Barra** con bancos: otro lugar para espiar haciéndose pasar por cliente. De ahí salen las bebidas.
- **Rocola** (la música que el Saboteador puede cambiar).
- **Baños M y H** con un pasillo donde se hace la fila. **Ella no ve el pasillo:** es el punto de reunión secreto.
- **Cocina** con uniformes de mesero, un chef NPC y una **puerta trasera** al callejón.
- **Cuarto de luces y fusibles** dentro de la cocina.
- **4 cámaras** en las esquinas del comedor.

### Dos rutas para entrar

| Ruta | Tiempo | Riesgo |
| --- | --- | --- |
| **Puerta principal** | Rápida (4 s desde la Van) | Ella te ve entrar y cruzar el comedor |
| **Callejón y cocina** | Lenta (10 s desde la Van) | No te ve, pero el chef puede correrte si no traes uniforme |

Ir de la Van al baño y regresar deja el puesto vacío **22 a 30 segundos**.

## 3. Puestos

El Galán es fijo toda la partida. Los demás puestos son herramientas en un lugar del mapa: cualquier jugador puede llegar y usarlas, y cambiarse de puesto le toma el tiempo de caminar de un lugar a otro.

| Puesto | Dónde | Qué hace |
| --- | --- | --- |
| **Galán** (fijo) | Mesa de la cita | Es el único que habla con ella y elige las respuestas. No ve el expediente. |
| **Wingman** | Van (radio) o restaurante | Le pasa información y consejos al Galán por el audífono. |
| **Detective** | Van (laptop) | Desbloquea el expediente con minijuegos y vigila las cámaras y el rastro de señal. |
| **Mesero** | Restaurante | Lleva pedidos y dispara eventos: postre, copa que se cae, cambio de mesa. |
| **Saboteador** (secreto, desde 4 jugadores) | Cualquier lugar | Parece del equipo, pero gana si la cita fracasa. Nunca le toca ser Galán. |

### Reglas de movimiento

- Mientras alguien camina de un lugar a otro, **su puesto queda vacío**.
- Si nadie está en la radio, el Galán está solo.
- Entrar al restaurante sin disfraz o con prisa sube la **sospecha** de ella.

### Con 2 y 3 jugadores

- **2 jugadores:** Galán + un ayudante que hace de Wingman, Detective y Mesero a la vez, corriendo entre la Van y el restaurante.
- **3 jugadores:** Galán + dos ayudantes. El caos lo ponen eventos aleatorios y NPCs (un ex que aparece, un violinista insistente).

## 4. La conversación (sin IA)

Es el centro del juego. Funciona por rondas:

1. Ella dice algo o pregunta algo ("¿y qué música te gusta?").
2. Al Galán le salen **3 o 4 respuestas** y tiene **10 segundos** para elegir (7 en la fase 3). Si se acaba el tiempo, contesta algo incómodo y baja la paciencia.
3. **La respuesta correcta depende del expediente**, que el Galán no ve. La información tiene que pasar del Detective al Wingman y del Wingman al Galán por el audífono.
4. El Galán puede usar un **comodín** ("jaja, buena pregunta…") para ganar 5 segundos, a cambio de un poco de paciencia.
5. Hay respuestas **graciosas o absurdas**: suman poca química pero dan risa, y a veces ella las ama si en su expediente dice que le gusta el humor raro.
6. La respuesta elegida aparece en un globo de texto. **Leerla en voz alta es opcional**, pero los amigos lo oyen por proximidad y ahí está la gracia.

### Ritmo

| Fase | Preguntas | Cada cuánto |
| --- | --- | --- |
| 1. Llegada | 4 | cada 50 s aprox. |
| 2. Cena | 6 | cada 60 s aprox. |
| 3. Postre | 4 + la despedida | cada 50 s aprox. |

Entre preguntas, ella **platica sola** (anécdotas, quejas, comentarios del lugar). Ahí van escondidos datos útiles para preguntas futuras, y el Galán debe **prestar atención** (ver abajo).

### Tipos de momento

- **Preguntas** sobre gustos, trabajo, familia, su ex.
- **Trampas:** preguntas donde la respuesta "obvia" es una red flag.
- **Reacciones** a eventos del restaurante: se cayó una copa, cambió la música, pasó el mismo mesero tres veces.
- **Momentos de atención:** ella cuenta algo importante ("…y por eso ya no hablo con mi hermana"). El Galán tiene unos segundos para **asentir** (una tecla). Si lo hace, sube la química; si estaba en el celular, lo nota.
- **Momentos especiales:** pedir del menú, el brindis, la cuenta y la despedida.

### Señas del Galán

El audífono solo transmite en un sentido: el Galán no puede hablarle al equipo sin que ella lo oiga. Para pedir ayuda usa **señas** con una rueda de gestos, que el equipo ve por las cámaras o los binoculares:

| Seña | Significa |
| --- | --- |
| Rascarse la oreja | "¡Ayuda, no sé qué contestar!" |
| Tocar la copa | "Repítemelo" |
| Acomodarse la servilleta | "Necesito ir al baño a hablar" |
| Pulgar arriba bajo la mesa | "Todo va bien" |

Si hace demasiadas señas seguidas, a ella le parece raro y sube un poco la sospecha.

### Números de los medidores (punto de partida para balancear)

Todos los medidores van de 0 a 100, menos las red flags, que son 5 casillas.

| Situación | Química | Paciencia | Red flags | Sospecha |
| --- | --- | --- | --- | --- |
| **Valores iniciales** | 30 | 70 | 0 | 0 |
| Respuesta acertada (coincide con el expediente) | +10 | +5 | | |
| Respuesta neutral | +2 | | | |
| Respuesta graciosa (le gusta el humor raro) | +6 | +3 | | |
| Respuesta graciosa (no le gusta) | | −5 | | |
| Respuesta trampa | −5 | | +1 | |
| Se acaba el tiempo | | −10 | | |
| Comodín | | −5 | | |
| Asentir en un momento de atención | +4 | | | |
| Ignorar un momento de atención | | −5 | | |
| Galán ausente (baño) | | −1 por segundo | | |
| Pedir algo que le gusta | +8 | | | |
| Pedir algo que odia | | | +1 | |
| Demasiadas señas seguidas | | | | +5 |

**Final de la noche (la despedida):**

- Química **90 o más:** victoria perfecta, ella propone seguir la noche por un postre en otro lado.
- Química **60 o más:** victoria, te da su número y acepta una segunda cita.
- Química **menos de 60:** derrota, "me la pasé bien… cuídate".

**Ella habla con voz:** diálogos grabados o con texto a voz, más subtítulos.

## 4b. El celular del Galán y el dinero

### El dinero

- El Galán llega con **$800** en la cartera.
- Con eso **pide del menú**: bebidas, entradas, platos fuertes, vino caro, postre, flores del vendedor ambulante o un violinista para la mesa.
- Lo que pide importa: si coincide con lo que le gusta a ella (según el expediente), sube la química. Lo caro suma más, pero cuesta más.
- **Al final llega la cuenta.** Si no alcanza para pagar: red flag inmediata y ella paga la cuenta de mala gana, lo que casi siempre arruina la despedida.
- El Mesero puede conseguir cosas **"gratis"** de la cocina (un postre, una copa), pero si el chef NPC lo cacha, lo corren del restaurante un rato.

### El celular vibra

Durante la cita, al Galán le llegan **alertas** al celular. Son chambitas rápidas para ganar dinero:

- "Tu jefe: ¿me mandas el reporte? Te pago la hora extra" (+$150)
- "Alguien quiere comprar tu bici usada" (+$200)
- "Cliente: ¿me haces la cotización ya?" (+$100)

Cada alerta es un **minijuego de 5 a 10 segundos** en la pantalla del celular (escribir un código, aceptar un trato, arrastrar un archivo). Si no la atiende, la alerta expira.

**El problema:** si ella ve al Galán con el celular, **se enoja**:

- Celular mientras ella habla: −3 de paciencia por segundo.
- Celular durante un momento de atención o una pregunta: −10 de paciencia y posible red flag.

**El trabajo en equipo:** el equipo en la Van ve cuándo es seguro ("ahorita está viendo el menú", "se fue al baño, ¡ahora!") y se lo avisa al Galán por el audífono. **Ella también va al baño** una o dos veces por partida, lo que abre una ventana para usar el celular y hacer cambios.

**Alertas trampa:**

- **Su mamá le marca.** Si cuelga, nada pasa; si contesta, pierde tiempo, pero a algunas personajes les parece tierno.
- **Su ex le escribe.** Si ella alcanza a ver la pantalla, red flag.
- **El Saboteador** puede mandar **alertas falsas** desde su celular hackeado: chambas que parecen reales pero no pagan nada y solo hacen que el Galán se distraiga.

**Modo improvisación con IA (futuro, opcional):** el Galán habla libremente por micrófono y una IA responde como ella. Solo después de que el juego base funcione. La IA nunca decide los medidores directamente: clasifica lo que se dijo y el juego aplica las reglas.

## 5. Ella

### Medidores

| Medidor | Sube con | Si se llena o se vacía |
| --- | --- | --- |
| **Química** | Respuestas acertadas, humor que le gusta, detalles bien hechos | Al máximo: posible victoria perfecta |
| **Paciencia** | Baja con silencios, tiempo agotado, ausencias del Galán | En cero: se va |
| **Red flags** | Respuestas trampa, mentiras, groserías | Llenas: se va |
| **Sospecha** | Gritos cerca de la mesa, el mismo mesero muchas veces, gente rara mirando | Llena: descubre todo ("¿me están grabando?") y se pierde |

### Qué percibe

- **Voz por proximidad:** si un jugador habla fuerte cerca de su mesa, ella lo oye. Hay que susurrar.
- **Caras repetidas:** si el mismo "mesero" o "cliente" pasa demasiadas veces, sube la sospecha.
- **Eventos:** reacciona a la música, las luces, las copas que se caen y el postre.

### Personajes y rejugabilidad

- **3 personajes** al inicio, cada una con su personalidad, voz, banco de diálogos y una regla especial: **Valeria** (sarcástica, detecta mentiras), **Renata** (chef con prisa, juzga lo que pides) y **Mariana** (dulce, pero nota todo lo raro). Fichas completas en [personajes.md](personajes.md).
- **El expediente se arma al azar** en cada partida a partir de una lista de rasgos (le gusta el sushi o lo odia, es fan del rock o del reguetón, su ex era músico o contador). Así no se lo aprenden de memoria.

## 6. El Saboteador

Solo existe con 4 o más jugadores, y nunca es el Galán.

**Herramientas:**

- **Mentir:** su arma principal. Puede pasarle información falsa al Galán por la radio o al Wingman.
- **Celular hackeado:**
  - Cambiar la **música** del restaurante.
  - Cambiar las **luces**.
  - Meter **interferencia en la radio:** la voz del Wingman llega cortada, distorsionada o con retraso. Esta distorsión es real, se aplica sobre el audio del chat de voz.
  - Mandar **alertas falsas** al celular del Galán para distraerlo.
- **Servir bebidas de más** a sus compañeros si está de mesero, para llenarles la vejiga.

**Límites:**

- Cada ataque del celular gasta **batería**, que se recarga lento.
- Cada ataque deja un **rastro de señal** en los monitores de la Van que el Detective puede seguir.

### Acusación

- Cualquier jugador puede convocar una **votación** desde la Van. Durante la votación el Galán está solo en la mesa.
- **Si aciertan:** el Saboteador pierde el celular y queda encerrado en la Van sin herramientas.
- **Si fallan:** el acusado inocente se queda 30 segundos sin poder usar su puesto, y el equipo pierde ánimo (menos tiempo en las respuestas del Galán por un rato).
- Solo se puede acusar **2 veces por partida**.

## 7. Vejiga y cansancio

Los dos medidores se jalan en sentido contrario: si tomas bebidas aguantas despierto pero vas más al baño, y si no tomas nada no vas al baño pero te cansas.

### Cansancio

- Sube con el tiempo.
- Con cansancio alto, las herramientas se ponen torpes: cámaras borrosas, el jugador camina lento, la laptop responde con retraso.
- **Se baja tomando café o bebidas energéticas.**

### Vejiga

- Sube con el tiempo y mucho más rápido con cada bebida.
- Cuando está casi llena, la pantalla tiembla, se nubla y el jugador camina chistoso.
- Si se llena: **accidente**. Penalización de ánimo para el equipo y un anuncio vergonzoso para todos.
- **El único baño está en el restaurante.** Los de la Van tienen que cruzar, entrar (lo que puede subir la sospecha) y a veces hacer fila detrás de NPCs.

### El Galán también va al baño

- Puede decir "ahorita vengo" y levantarse. La paciencia de ella baja mientras no está.
- En el baño se puede juntar con el Wingman **en persona** para planear sin radio y sin interferencia.

## 8. Estructura de la partida

| Fase | Duración aprox. | Qué pasa |
| --- | --- | --- |
| **1. Llegada** | 3 a 4 min | Casi todos en la Van. El Detective empieza a desbloquear el expediente. Preguntas fáciles. |
| **2. Cena** | 6 a 8 min | Alguien entra al restaurante, empiezan los eventos y el Saboteador ataca. Las bebidas ya pasan factura. |
| **3. Postre** | 4 a 6 min | Caos total: baños, interferencias, preguntas trampa y la despedida, donde se decide si da su número. |

**Evaluación final:** pantalla de resultados con los medidores, momentos destacados (el peor comentario, el accidente, quién era el Saboteador) y una calificación de la cita.

## 9. Notas técnicas

### Stack

- **Motor:** Unity 6 (versión LTS), programado en C#. Render pipeline URP.
- **Arte:** low-poly estilizado. Al inicio con packs de modelos (Synty, Kenney) y después con arte propio.
- **Multijugador:** anfitrión-cliente (un jugador hospeda la partida). Candidatos: **FishNet** o **Netcode for GameObjects**, con **Steam** para conexión e invitaciones (Facepunch.Steamworks).
- **Voz por proximidad:** candidatos **Dissonance** o **Vivox**. Se necesita un canal de radio aparte, donde se aplica la interferencia del Saboteador.
- **Diálogos:** archivos de datos (ScriptableObjects o JSON) con preguntas, respuestas y etiquetas de rasgos, para escribir contenido sin tocar código.
- **Sin servidor propio** mientras no exista el modo con IA.

### Modelo de datos (borrador)

- `Partida`: fase, tiempo restante, medidores de ella, dinero del Galán, cuenta acumulada, estado.
- `Alerta`: texto, minijuego, pago, duración, si es falsa o trampa.
- `ItemMenu`: nombre, precio, rasgo relacionado, efecto en química.
- `Jugador`: rol (Galán, ayudante o Saboteador), ubicación, puesto activo, vejiga, cansancio.
- `Personaje`: nombre, voz, personalidad y banco de diálogos.
- `Rasgo`: categoría (comida, música, ex…) y valor. El expediente de cada partida es una lista de rasgos al azar.
- `Pregunta`: texto, categoría, respuestas posibles.
- `Respuesta`: texto, rasgo del que depende, efecto en química, paciencia, red flags y sospecha.
- `Evento`: tipo (música, luces, interferencia, copa, postre), origen, costo de batería, rastro.

### Riesgos

- **Alcance:** 3D multijugador con voz es difícil para un primer juego. Se construye por pasos y se prueba la diversión antes de agregar sistemas.
- **Multijugador:** se debe meter pronto (desde el paso 3), porque agregarlo tarde obliga a rehacer código.
- **Contenido:** la cita es romántica pero nunca explícita. Así el juego puede entrar a cualquier tienda.

## 10. Siguientes pasos

1. **Aprender lo básico de Unity:** instalarlo, moverse en el editor, una escena simple.
2. **Un jugador:** caminar en primera persona por un restaurante low-poly.
3. **La cita:** sentarse a la mesa y conversar con opciones, contrarreloj y los cuatro medidores.
4. **Multijugador mínimo:** Galán y Wingman conectados, con radio de voz.
5. **La Van:** cámaras, laptop del Detective y expediente al azar.
6. **Baño, vejiga, cansancio y Mesero.**
7. **Saboteador, acusación y pantalla de resultados.**
8. **Contenido:** 3 personajes completos y pruebas con amigos.
