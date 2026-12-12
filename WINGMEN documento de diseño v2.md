# Flores y Plomería: documento de diseño del juego (v2)

> El juego se llamaba **WINGMEN**. El nuevo nombre viene del rótulo falso de la Van: "Flores y Plomería, Hnos. López: destapamos su corazón".

Juego cooperativo online de comedia en 3D y primera persona para 2 a 6 jugadores. Un jugador tiene una cita a ciegas y el resto del equipo lo ayuda en secreto desde una camioneta y desde dentro del restaurante. En cada cita alguien sabotea a escondidas: un jugador o un NPC.

> **Cambios frente a la v1:** pasa de web a juego 3D en Unity; la conversación funciona con opciones y contrarreloj; el Galán es fijo; se agregan los medidores de sospecha y cansancio; la victoria pasa a ser una segunda cita; se definen la duración y la rejugabilidad.

> **Actualización (diciembre 2026, v1.3):** este documento ya describe lo que hay en el juego. Lo que cambió respecto al plan original:
> - **18 citas** en lugar de 3 (fichas en [personajes.md](personajes.md)).
> - **Puestos fijos por rol** elegidos en la sala: Galán, Wingman, Ayudante, Chef, Mesero, DJ y Cliente de la barra.
> - El **Saboteador** pasó a ser el **Impostor**: existe en cualquier partida, puede ser un jugador o un NPC, y se vota al final.
> - El Galán también puede **hablar al micrófono**, y ella contesta **con voz**.
> - **Antojos**: ella pide cosas que el equipo compra en las tiendas del barrio.
> - El mapa creció: calle con tráfico, tiendas, gasolinera y parque.
> - Hay versión para **celular** (Android e iPhone) con controles táctiles.
> - Los personajes son de **recortes de papel**.

## 1. Resumen

- **Género:** cooperativo de comedia con rol oculto, en primera persona, con chat de voz por proximidad.
- **Plataforma:** Windows, Android e iPhone (con controles táctiles y soporte para control). Steam y consolas, más adelante.
- **Jugadores:** 2 a 6, en una sala con código de 6 números. Por ahora solo en la misma red WiFi (falta configurar Relay para jugar por internet). También hay modo **Practicar** para uno solo.
- **Vibes:** cooperativos caóticos con amigos: caricatura de barrio mexicano, personajes de **recortes de papel** (piezas planas con orilla blanca y caras dibujadas), voz por proximidad y mucho grito. El arte, los personajes y el estilo visual son propios de Flores y Plomería.
- **Objetivo del equipo:** que ella termine la noche contenta, **le dé su número al Galán y acepte una segunda cita**.
- **Victoria perfecta (secreta):** si la química está al máximo, ella propone seguir la noche por un postre en otro lado.
- **Cómo se pierde:** ella se va (paciencia en cero o red flags llenas) o descubre la operación (sospecha llena: se arma el escándalo y sale en la primera plana). Al final, el equipo gana puntos extra si adivina quién era el Impostor.
- **Duración:** 15 a 20 minutos por partida.

## 2. Escenario

El mapa propuesto está en [mapa.svg](mapa.svg).

### La Van (base de operaciones)

Camioneta polarizada estacionada afuera del restaurante:

- Monitores con las **cámaras del restaurante**.
- **Audio en vivo** de la mesa de la cita.
- **Laptop del Ayudante** con el expediente.
- **Radio** para hablar con el audífono del Galán.
- **Hielera** con café y bebidas energéticas.
- **Binoculares** para ver la mesa por la ventana sin depender de las cámaras.
- **Pizarrón** para las votaciones del equipo.

La Van está estacionada **frente a la ventana**: desde ahí se ve la mesa de la cita, pero ella también puede ver la Van si alguien se asoma mucho.

### El restaurante

- **Mesa de la cita** junto a la ventana. Ella se sienta **mirando hacia la puerta y el pasillo**, así que ve a todo el que entra.
- **Mesas con NPCs** y un par de mesas libres para que un jugador se siente como "cliente".
- **Barra** con bancos: otro lugar para espiar haciéndose pasar por cliente. De ahí salen las bebidas.
- **Cabina del DJ** con tornamesa: de ahí salen la música y las luces (ya no hay rocola física).
- **Baños M y H** con un pasillo donde se hace la fila. **Ella no ve el pasillo:** es el punto de reunión secreto.
- **Cocina** con uniformes de mesero, un chef NPC y una **puerta trasera** al callejón.
- **Cuarto de luces y fusibles** dentro de la cocina.
- **4 cámaras** en las esquinas del comedor.

### El barrio

- **Avenida con tráfico**, cruces con cebras y semáforos. Los peatones esperan a los autos y los autos frenan por los peatones.
- **Tiendas a las que se entra:** Abarrotes Don Chuy, la Tiendita 24 horas y Flores Doña Lupe. Ahí se compran los antojos de ella.
- **Gasolinera** y **parque** con fuente y juegos (columpios, sube y baja, carrusel) que se pueden usar.
- Muchas cosas se usan con E: puertas, llaves de agua, luces, los juegos del parque, los baños.

### Dos rutas para entrar

| Ruta | Tiempo | Riesgo |
| --- | --- | --- |
| **Puerta principal** | Rápida (4 s desde la Van) | Ella te ve entrar y cruzar el comedor |
| **Callejón y cocina** | Lenta (10 s desde la Van) | No te ve, pero el chef puede correrte si no traes uniforme |

Ir de la Van al baño y regresar deja el puesto vacío **22 a 30 segundos**.

## 3. Puestos

El Galán es el anfitrión de la partida y es fijo. Los demás eligen su rol en la sala de espera. Aun así, las estaciones (consola de la Van, laptop, cocina y cabina del DJ) las puede usar cualquiera que llegue a ellas, y cambiarse de lugar le toma el tiempo de caminar.

| Rol | Dónde | Qué hace |
| --- | --- | --- |
| **Galán** (fijo) | Mesa de la cita | Es el único que habla con ella: elige respuestas o le habla al micrófono. No ve el expediente. |
| **Wingman** | La Van | Ve la cita por las cámaras y le sopla al Galán por el audífono. Puede manejar la Van. |
| **Ayudante** | Van (laptop) y calle | Descifra el expediente y hace los mandados de los antojos. |
| **Chef** | Cocina | Cocina lo de la cita con recetas: lavar, picar, cocinar al punto, emplatar y dejar en el pase. |
| **Mesero** | Comedor | Solo él le lleva los platillos a la cita. |
| **DJ** | Cabina | Música y luces. Un buen rayón le da risa a ella; muchos la cansan. |
| **Cliente de la barra** | Barra | Espía de cerca sin levantar sospechas, mientras no se pegue a la mesa. |
| **Impostor** (secreto) | Cualquier lugar | Un jugador o un NPC que sabotea a escondidas. Ver la sección 6. |

En el restaurante también trabajan NPCs (cocineros y meseros) que hacen lo que no haga nadie del equipo.

### Reglas de movimiento

- Mientras alguien camina de un lugar a otro, **su puesto queda vacío**.
- Si nadie está en la radio, el Galán está solo.
- Entrar al restaurante sin disfraz o con prisa sube la **sospecha** de ella.

### Con 2 y 3 jugadores

- **2 jugadores:** Galán + Wingman, que corre entre la Van, la cocina y las tiendas.
- **3 o más:** se reparten los roles. El caos lo ponen los eventos (el ex, el mariachi, el vendedor de rosas, el apagón) y el Impostor.

### Ajustes de la sala

El anfitrión puede prender o apagar el Impostor, los antojos y los eventos, y elegir:
- **Dificultad:** fácil, media o difícil. Cambia los segundos, el dinero y cuánto pesan los aciertos y los errores.
- **Tiempo:** normal, relajado (+5 s) o apurado (−2 s).
- **Dinero:** normal, generoso (+$400) o codo (−$300).

## 4. La conversación

Es el centro del juego. Funciona por rondas:

1. Ella dice algo o pregunta algo ("¿y qué música te gusta?").
2. Al Galán le salen **3 o 4 respuestas** y tiene **10 segundos** para elegir (7 en la fase 3). Si se acaba el tiempo, contesta algo incómodo y baja la paciencia.
3. **La respuesta correcta depende del expediente**, que el Galán no ve. La información tiene que pasar de la laptop (Ayudante) al Wingman y del Wingman al Galán por el audífono.
4. El Galán puede usar un **comodín** ("jaja, buena pregunta…") para ganar 5 segundos, a cambio de un poco de paciencia.
5. Hay respuestas **graciosas o absurdas**: suman poca química pero dan risa, y a veces ella las ama si en su expediente dice que le gusta el humor raro.
6. La respuesta elegida aparece en un globo de texto. **Leerla en voz alta es opcional**, pero los amigos lo oyen por proximidad y ahí está la gracia.
7. **Con micrófono:** el Galán puede decir su respuesta en voz alta. El juego la entiende (Whisper, en la computadora) y la clasifica como uno de los tipos de respuesta. Ella contesta **con voz**, y su boca sigue el volumen.
8. **Iniciativa (tecla I o diciéndolo):** sin que ella pregunte, el Galán puede contar un chiste, decir una adivinanza, contar una anécdota, echarle un cumplido o proponer un brindis. Cómo le cae depende de su humor y su expediente. Repetir lo mismo cansa.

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
- *(Idea, no está en el juego)* **El Impostor** podría mandar **alertas falsas** desde su celular hackeado: chambas que parecen reales pero no pagan nada y solo hacen que el Galán se distraiga.

**Modo improvisación con IA (programado, sin publicar):** el Galán habla libremente y una IA responde como ella. La IA nunca decide los medidores directamente: clasifica lo que se dijo y el juego aplica las reglas. El código ya está en el juego (`IaCita.cs`) y en `ServidorIA`, pero el servidor no está publicado ni tiene clave, así que por ahora no funciona.

### Antojos

A media cita a ella se le antoja algo: chocolates rellenos, flores, helado, papitas con limón, un peluche, mentas, un globo de corazón o un refresco de vidrio. Alguien del equipo tiene que salir a comprarlo a la tienda correcta (cada tienda vende cosas distintas y a distinto precio) y llevárselo.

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

- **18 citas**, cada una con su personalidad, voz, paciencia, tiempo para contestar, gusto por el humor y lo cursi, una regla especial y dos preguntas propias: Valeria, Renata, Mariana, Sofía, Lupita, Daniela, Ximena, Camila, Paola, Fernanda, Andrea, Gaby, Jimena, Karla, Natalia, Esperanza, Teresa y Yuridia. Fichas completas en [personajes.md](personajes.md).
- En cada cita salen al azar **preguntas generales** (rompehielos, "¿qué prefieres?", adivinanzas, preguntas profundas), así que dos citas con la misma persona no se sienten igual.
- **El expediente se arma al azar** en cada partida a partir de una lista de rasgos (le gusta el sushi o lo odia, es fan del rock o del reguetón, su ex era músico o contador). Así no se lo aprenden de memoria.

## 6. El Impostor (antes "Saboteador")

### Cómo funciona ahora

- Se prende o se apaga en los ajustes de la sala, y funciona con **cualquier número de jugadores**.
- Puede ser **un jugador del equipo** (le llega un aviso secreto) o **un NPC**: Toño el mesero, Beto el cocinero, Doña Lupe la de las flores o el señor de la barra. Siempre hay sospechosos NPC en la lista, para que nunca sea obvio. Nunca es el Galán.
- **Sabotajes sutiles**, que cualquiera podría haber hecho "sin querer":
  - echarle **chile de más** al próximo platillo;
  - poner **la música que ella odia**;
  - **bajar los fusibles**;
  - **susurrarle al Galán un mal consejo** por el audífono, como si fuera el Wingman (tecla G, o una ficha en el celular).
- Con poca gente es más difícil vigilar, así que el Impostor espera más entre sabotajes.
- **Votación al final**, antes del periódico: todos votan quién fue (el Galán con las teclas de números). Si le atinan, puntos para el equipo.

### Ideas del diseño original que no están en el juego

Se quedan como ideas para después. **Herramientas:**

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

> **Todavía no está en el juego.** Los baños existen y se usan (lavarse, secarse, jalarle, la fila), pero no hay medidores de vejiga ni de cansancio. Queda como diseño para después.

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
| **1. Llegada** | 3 a 4 min | El Wingman y el Ayudante en la Van empiezan a descifrar el expediente. Preguntas fáciles. |
| **2. Cena** | 6 a 8 min | Ella pide de la carta, el Chef cocina, el Mesero sirve, empiezan los eventos, los antojos y los sabotajes del Impostor. |
| **3. Postre** | 4 a 6 min | Caos total: preguntas trampa, la cuenta y la despedida, donde se decide si da su número. |

**Evaluación final:** votación del Impostor y luego un **periódico** con la nota de la noche: medidores, momentos memorables (el peor comentario, el platillo quemado, quién era el Impostor) y puntos por rol. Si ella descubrió al equipo, el escándalo sale en la primera plana.

## 9. Notas técnicas

### Stack

Así está hecho hoy:

- **Motor:** Unity 6 (6000.6), C#, URP con un sombreado de caricatura propio. La escena la arma código del editor (`ConstructorEscena.Construir`).
- **Arte:**
  - Personajes de **recortes de papel** hechos por código (`Munecos.cs`), con caras dibujadas.
  - Escenario con modelos CC0 de **KayKit** (restaurante, muebles, ciudad) y **Tiny Treats** (baño, parque, juegos), con material de caricatura.
- **Multijugador:** anfitrión-cliente con **Netcode for GameObjects**. El Galán es el anfitrión y manda el estado del mundo a todos. Para unirse hay un código de sala de 6 números (incluye la IP de la casa) y búsqueda en la red local. **Falta Relay** para jugar por internet: hay que vincular el proyecto a Unity Cloud.
- **Voz:** chat de voz propio por proximidad, con filtro de radio para el audífono. El micrófono del Galán se entiende con Whisper, dentro de la computadora.
- **Voz de ella:** voces de Windows (texto a voz). En el celular, solo subtítulos.
- **Diálogos:** en código C# (`Datos.cs`, `DatosExtra.cs`), con preguntas, respuestas y tipos.
- **Celular:** controles táctiles (joystick, arrastrar para mirar, fichas que se tocan) y fuente Inter.
- **IA:** `ServidorIA` está escrito, pero no publicado.

### Modelo de datos (borrador original)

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

Ya hecho: restaurante y barrio, la cita con sus medidores, multijugador con roles, la Van, el expediente, la cocina, el DJ, el Impostor, el periódico final, las 18 citas y la versión para celular.

Lo que sigue:

1. **Relay:** vincular el proyecto a Unity Cloud para jugar por internet, no solo en el mismo WiFi.
2. **Probar en teléfonos reales** (Android e iPhone).
3. **Probar a mano:** control de Xbox, la voz con filtro de radio, la Van y el DJ.
4. **Publicar `ServidorIA`** si se quiere el modo con IA.
5. **Vejiga y cansancio** (sección 7), si se quieren.
6. **Más contenido:** citas hombres o de cualquier género, personaje secreto.
7. **Instalador y firma del exe**, y después Steam.
