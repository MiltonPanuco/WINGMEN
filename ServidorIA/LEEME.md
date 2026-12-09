# Servidor de IA (opcional)

El juego funciona sin esto. Sirve para que **los jugadores no tengan que pegar su propia clave**: el juego le pregunta a
este servidor y el servidor le pregunta a Claude con **tu** clave, con topes para que no se dispare el gasto.

**Ahora mismo no está activado nada de paga**: no tiene clave, no está publicado en ningún lado y el juego no lo usa
hasta que pongas su dirección.

## Qué hace
- Guarda la clave en el servidor (variable `ANTHROPIC_API_KEY`), nunca dentro del juego.
- **Tope diario** de tokens para todos juntos (`LIMITE_TOKENS_DIA`). Al llegar, responde "se acabó por hoy" y el juego usa sus respuestas normales.
- **Límite por jugador**: por minuto y por día, contado por instalación del juego y por IP.
- Fuerza el modelo y el `max_tokens`: el juego no puede pedir uno más caro ni respuestas más largas.

## Probarlo sin gastar
```
npm install
npm run prueba
```
`prueba.js` lo levanta en modo prueba (no llama a la API) y revisa que fuerce el modelo y que bloquee al pasarse del límite.

## Activarlo (cuando tú decidas)
1. Copia `.env.ejemplo` a `.env` y pon tu clave y tu tope diario (revisa los precios en https://platform.claude.com).
2. `npm install` y `npm start`. Para que otros lo usen hay que subirlo a un hosting con HTTPS (Render, Railway, un VPS...).
3. En el juego: crea `WingmenUnity/Assets/StreamingAssets/servidor_ia.txt` con la URL (por ejemplo `https://mi-servidor.com`),
   o pon la variable de entorno `WINGMEN_IA_URL`. Si el jugador pega su propia clave en F1, esa tiene prioridad.
