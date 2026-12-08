# WINGMEN: documento de diseño del juego

Juego cooperativo online de comedia para 2 a 6 jugadores. Un jugador tiene una cita a ciegas con un personaje de IA y el resto del equipo lo ayuda en secreto desde una camioneta y desde dentro del restaurante.

## 1. Resumen

- **Género:** cooperativo con rol oculto, comedia, simulación de caos.
- **Jugadores:** 2 a 6.
- **Inspiración:** Scam With Your Friends (conversaciones con IA como mecánica central, partidas por jornadas y evaluación al final).
- **Objetivo del equipo:** llegar al final de la noche con ella cómoda y que invite al Galán a seguir la cita en su casa. La partida termina ahí con un fade a negro, sin contenido explícito.
- **Cómo se pierde:** las red flags se llenan, su paciencia llega a cero, o el Saboteador logra hundir la cita.

## 2. Escenario

### La Van (base de operaciones)

Camioneta polarizada estacionada afuera del restaurante. Desde aquí se ve y se escucha todo:

- Pantallas con las **cámaras del restaurante**.
- **Audio en vivo** de la conversación.
- **Expediente de ella** (gustos, manías, su ex, cosas que odia), que el Detective va revelando poco a poco.
- Chat privado y **audífono** para hablar con el Galán.

### El restaurante

Zona donde alguien puede entrar físicamente. Tiene la mesa de la cita, mesas cercanas, la barra, la cocina y el **baño**. Quien entra puede:

- Hacerse pasar por mesero y llevar platos, bebidas o postre.
- Cambiar la mesa, mover objetos o provocar eventos.
- Ser visto por ella, lo que sube su sospecha.

## 3. Roles y puestos

Los roles no son personas fijas: son **puestos con herramientas** y cualquier jugador puede ocupar uno y cambiar.

| Puesto | Dónde | Qué hace |
| --- | --- | --- |
| **Galán** | Mesa de la cita | Es el único que habla con ella, por voz o texto. |
| **Wingman** | Van o restaurante | Le susurra respuestas al Galán por el audífono y el chat privado. |
| **Detective** | Van | Maneja el expediente de ella, rastrea señales y revisa cámaras. |
| **Mesero** | Restaurante | Dispara eventos del lugar: postre, copa que se cae, mesa nueva. |
| **Saboteador (secreto)** | Cualquier lugar | Parece del equipo, pero gana si la cita fracasa. |

### Movimiento entre puestos

- Cambiar de puesto o de lugar (de la Van al restaurante y viceversa) **tarda unos segundos**.
- Mientras alguien se mueve, **su puesto queda vacío** y el equipo pierde esa herramienta.
- Si alguien entra al restaurante, **ella puede verlo** y eso sube su sospecha.

## 4. El Saboteador y su celular hackeado

Tiene un celular potente con el que puede:

- Cambiar la **música** del lugar para arruinar el ambiente o forzar un momento incómodo.
- Cambiar las **luces**.
- Meter **interferencia** entre el Wingman y el Galán: la voz se corta, se distorsiona o llega con retraso.

**Límites para que sea justo:**

- Cada ataque gasta **batería**, que se recarga con el tiempo, así que no puede abusar.
- Cada ataque deja un **rastro de señal** visible en las pantallas de la Van.
- El Detective puede **rastrear la señal** y el equipo puede **acusar** a alguien. Si se equivocan, pierden tiempo o ánimo.

## 5. Mecánica del baño

Los jugadores también son humanos y tienen que ir al baño, lo que los obliga a descuidar sus puestos.

- Cada jugador tiene un **medidor de vejiga** que sube con el tiempo y más rápido si consume bebidas.
- El equipo pide café y bebidas energéticas para mantenerse alerta, pero eso acelera el medidor.
- Cuando el medidor se llena, la pantalla empieza a **temblar, nublarse o distraer** al jugador, y le cuesta más usar sus herramientas.
- Si lo ignora, hay **accidente**: penalización de ánimo para el equipo y burla de todos en el chat.
- El **baño del restaurante** es la única solución, así que quien va a la Van no puede resolverlo ahí. Hay que cruzar, entrar y a veces **hacer fila** si otro jugador o un NPC lo ocupa.
- Mientras alguien está en el baño, **su puesto queda desatendido**. Es el momento perfecto para que el Saboteador actúe.
- El Mesero puede, a propósito o por accidente, **servirle más bebidas** a un compañero, como sabotaje o como broma.

## 6. Ella (el personaje de IA)

- Tiene personalidad, gustos, límites y sentido del humor propios.
- Reacciona de verdad: la honestidad, la atención genuina y el humor le suben el interés. Las mentiras evidentes, la presión y las groserías se lo bajan.
- **Tres medidores visibles:** química, paciencia y red flags.
- Si se siente incómoda, puede irse y la partida termina.
- Al final de la noche, si se siente cómoda, puede invitar al Galán a seguir la velada. Esa es la condición de victoria.

### Prompt base (ejemplo)

> Eres Valeria, 28 años, diseñadora, sarcástica y con buen humor. Estás en una cita a ciegas. Respondes siempre en personaje, en 1 a 3 frases. Te gustan \[gustos del expediente\], odias \[red flags\]. Tu interés sube con humor, atención genuina y honestidad; baja con mentiras evidentes, presión o groserías. Si pasan las fases y te sientes cómoda, al final puedes invitar a la persona a seguir la noche en tu casa. Si te sientes incómoda, puedes irte. Devuelve JSON: `{"respuesta": "...", "quimica": -5 a +5, "paciencia": -5 a +5, "red_flags": 0 a +3}`.

## 7. Estructura de la partida

1. **Fase 1: llegada.** Casi todos en la Van, revisando el expediente. Los medidores de vejiga apenas empiezan.
2. **Fase 2: cena.** Alguien se infiltra al restaurante, el Saboteador empieza a atacar y las bebidas ya pasan factura.
3. **Fase 3: postre.** Caos total: baños, interferencias, decisiones rápidas y el cierre de la noche.

## 8. Notas técnicas

### Stack

- **Frontend:** React + TypeScript.
- **Backend:** Django + Django Channels (WebSockets).
- **IA:** un LLM rápido con prompt de personaje que devuelve JSON con la respuesta y los cambios de medidores.
- **Voz:** Web Speech API para empezar, con texto como respaldo.

### Modelo de datos (borrador)

- `Partida`: sala, fase, medidores de ella, estado.
- `Jugador`: usuario, `ubicacion` (van / restaurante / baño / mesa), `puesto` activo, `vejiga`.
- `Evento`: tipo (música, luces, interferencia, mesero), origen, cooldown.
- `Personaje`: prompt, expediente y personalidad de ella.

### Tiempo real

- Una sala de WebSocket por partida con **canales privados por puesto**: el chat del Wingman y el expediente del Detective solo llegan a su dueño.
- Los eventos del Saboteador viajan como mensajes de sistema con **cooldown y batería**.
- La interferencia es un efecto en el cliente del Galán sobre los mensajes del Wingman (texto con ruido o retardo).
- Cada mensaje del Galán va al LLM con el historial y el prompt de ella; el backend suma los medidores y dispara eventos.

### Riesgos

- **Latencia y costo de la IA:** usar un modelo rápido y barato, y limitar la duración de la partida.
- **Contenido:** mantener el cierre como fade a negro, sin nada explícito, y moderar las entradas de los jugadores.

## 9. Siguientes pasos

1. Esqueleto del proyecto: modelos, WebSocket y pantalla del Galán.
2. Ficha de 3 personajes distintos para la cita, cada uno con su expediente.
3. Prototipo mínimo: una cita 1 a 1 por texto con medidores, sin roles.
4. Salas multijugador con puestos y movimiento.
5. Saboteador, baño, voz y progresión.
