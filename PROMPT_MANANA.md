Proyecto: "Flores y Plomería", un juego cooperativo de citas en Unity 6 (6000.6.12f1, URP).
- Carpeta: C:\dev\Juego\WingmenUnity. El ejecutable sale en C:\dev\Juego\Build\FloresYPlomeria.exe.
- Contéstame en español.
- No hagas commit ni push sin preguntarme.
- Nunca pongas claves de API tú: yo la pego en F1.
- Al terminar, deja Unity abierto.

Cómo se construye:
- Para compilar en modo batch, primero cierra Unity: `taskkill //F //IM Unity.exe`.
- Si cambiaste la escena o el editor: `-executeMethod ConstructorEscena.Construir`.
- Para armar el juego: `-executeMethod Compilar.Windows`.
- Capturas del editor: `-executeMethod Capturas.Tomar`. Se guardan en C:\dev\Juego\Capturas.

Banderas para probar el juego:
- `-wingmen-host -wingmen-auto`: partida automática como Galán.
- `-wingmen-cliente 127.0.0.1 -wingmen-rol <wingman|ayudante|cliente|chef|mesero|dj>`: entrar como compañero.
- `-wingmen-captura <png> -wingmen-segundos N`: toma una captura a los N segundos.
- `-wingmen-fin`: termina la cita rápido para ver el periódico.

Prueba cada cosa en el juego con capturas antes de decir que ya quedó.

Haz TODO esto. Antes de tocar nada, revisa el código y arma un plan. Empieza por lo que rompe el juego.

LO QUE YO PEDÍ
1. No me agarra el micrófono. Revisa Voz.cs, OidoWhisper.cs, Config.Microfono, los permisos de Windows y qué dispositivo elige. Agrega en F1 una barra de nivel para probar el micrófono.
2. El ex que llega a media cita también lo tienen que ver los compañeros. Ahora el muñeco solo existe en la computadora del Galán (CitaExtras.cs, EventoEx): hay que sincronizarlo por red.
3. Un impostor, difícil de descubrir. Uno del equipo (o alguien de la computadora) sabotea la cita a escondidas, y al final se vota quién era. El sabotaje tiene que ser sutil: dar malos consejos, quemar la comida, poner música que ella odia.
4. La van no se maneja bien: arregla Manejo.cs (física, giro, frenado, cámara). Mejora los autos de decoración de afuera: que tengan forma de auto de verdad, llantas, faros, que algunos circulen.
5. Antojos de la cita. Ella dice cosas como "se me antojan unos chocolates" o "unas flores", y el equipo tiene que conseguirlo y traerlo a la mesa.
   - Puede comprarse afuera, en tiendas de la calle, o en el restaurante, donde sale más barato.
   - En el restaurante no hay de todo.
   - Si llega a tiempo, sube la química.
6. Los letreros del baño (damas y caballeros) no están donde van: ponlos sobre las puertas correctas.
7. La tornamesa del DJ no se puede mover: que se pueda usar, rayar el disco, cambiar de canción desde ahí, y que ella reaccione.

LO QUE SUGERIÓ CLAUDE
8. Jugar por internet: Unity Relay con código de sala, para no depender de la IP ni de abrir puertos.
9. Volver a entrar si alguien se desconecta a media cita, sin perder su rol.
10. Menú de pausa con ESC: continuar, opciones, cambiar de rol, volver al menú, salir.
11. Voz y sonidos de ella: balbuceos tipo "Animal Crossing" mientras sale el texto, distintos según su personalidad. También risas, suspiros y sonidos al servir la comida.
12. Animaciones: sentarse de verdad, gestos al hablar, reacciones cuando le sirven, caminar menos rígido.
13. Más citas distintas: nuevos personajes con historia y gustos raros, y que cada cita cambie más.
14. Progreso entre citas. Guardar dinero y reputación del Galán. Desbloquear ropa, mejoras de la van y del restaurante.
15. Si la sospecha llega al máximo, ella descubre al wingman: una escena graciosa con chisme en el restaurante, y sale en el periódico.
16. IA para cuando se publique. Prepara un servidor intermedio opcional, para que el juego use mi propia clave sin que cada jugador pegue la suya, con un límite de gasto. Deja el camino listo, sin activar nada que cobre.
17. Control de Xbox y subtítulos de todo lo que se dice por el audífono y en la cita.

Al final dame:
- Un resumen corto de qué quedó y cómo lo probaste.
- Qué no pudiste probar.
- Capturas.
