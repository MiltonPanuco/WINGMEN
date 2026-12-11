// Menú principal de Flores y Plomería: el restaurante de fondo con tomas lentas de cámara,
// el logo, la música de bossa y los botones para jugar, unirse, practicar, configurar o salir.
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class MenuPrincipal : MonoBehaviour
{
    enum Pantalla { Principal, Unirse }

    // Tomas de la cámara del menú: de dónde a dónde se mueve y a qué mira.
    static readonly (Vector3 desde, Vector3 hasta, Vector3 mira)[] Tomas =
    {
        (new Vector3(2.0f, 2.3f, 8.6f), new Vector3(4.2f, 2.0f, 8.4f), new Vector3(6.6f, 0.9f, 2.6f)),
        (new Vector3(10.6f, 1.5f, 5.4f), new Vector3(9.6f, 1.35f, 4.5f), new Vector3(6.6f, 1.0f, 2.6f)),
        (new Vector3(1.3f, 1.7f, 3.2f), new Vector3(1.3f, 2.0f, 6.4f), new Vector3(8.0f, 1.0f, 5.0f)),
    };
    const float DuracionToma = 11f;
    const float Fundido = 0.6f;
    static string Version => "Versión " + Application.version;

    Pantalla pantalla = Pantalla.Principal;
    string codigo = "";
    Camera camMenu, camPrincipal;
    AudioSource musica;
    float volumenMusica = 1f;
    float inicio;
    bool activo = true;
    static int cuadroVisible = -10;
    public static bool Visible => Time.frameCount - cuadroVisible <= 2;   // para los controles táctiles

    Texture2D blanco, degradado, logo;
    GUIStyle estilo, campo, campoChico;

    void Start()
    {
        inicio = Time.time;
        musica = gameObject.AddComponent<AudioSource>();
        musica.clip = Resources.Load<AudioClip>("musica_menu");
        musica.loop = true;
        musica.spatialBlend = 0;
        musica.volume = 0;
        musica.Play();
        logo = Resources.Load<Texture2D>("logo_menu");

        if (Red.I.Modo == ModoJuego.Ninguno) CrearCamara();
        else activo = false; // arrancó desde la línea de comandos directo a la partida
    }

    void CrearCamara()
    {
        camPrincipal = Camera.main;
        var go = new GameObject("Camara del menu");
        camMenu = go.AddComponent<Camera>();
        if (camPrincipal)
        {
            camMenu.CopyFrom(camPrincipal);
            camPrincipal.enabled = false;
        }
        camMenu.fieldOfView = 55f;
        camMenu.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        MoverCamara();
    }

    void Salir()
    {
        activo = false;
        if (camMenu) Destroy(camMenu.gameObject);
        if (camPrincipal) camPrincipal.enabled = true;
    }

    void Update()
    {
        if (activo && Red.I.Modo != ModoJuego.Ninguno && !Red.I.EnSala) Salir();
        if (!activo && Red.I.EnSala) { activo = true; inicio = Time.time; CrearCamara(); }   // de vuelta a la sala
        if (activo && Red.I.EnSala && pantalla == Pantalla.Unirse) pantalla = Pantalla.Principal;
        if (activo) MoverCamara();

        // La música suena en el menú y se apaga poco a poco al empezar la partida.
        volumenMusica = Mathf.MoveTowards(volumenMusica, activo ? 1f : 0f, Time.deltaTime / 2.5f);
        float entrada = Mathf.Clamp01((Time.time - inicio) / 1.5f);
        musica.volume = Config.Musica * volumenMusica * entrada * 0.8f;
        if (!activo && volumenMusica <= 0f && musica.isPlaying) musica.Stop();

        if (activo && pantalla == Pantalla.Unirse && Teclas.Abajo(KeyCode.Escape) && !PanelConfig.Abierto)
            pantalla = Pantalla.Principal;
    }

    void MoverCamara()
    {
        if (!camMenu) return;
        float t = (Time.time - inicio) / DuracionToma;
        var toma = Tomas[(int)t % Tomas.Length];
        float k = Mathf.SmoothStep(0, 1, t - Mathf.Floor(t));
        var pos = Vector3.Lerp(toma.desde, toma.hasta, k);
        camMenu.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(toma.mira - pos));
    }

    // ================= INTERFAZ =================
    void OnGUI()
    {
        if (!activo || PanelProgreso.Abierto) return;
        cuadroVisible = Time.frameCount;
        GUI.depth = -10;
        Preparar();

        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720;

        // Fundido a negro entre tomas y al arrancar
        float t = (Time.time - inicio) / DuracionToma;
        float enToma = (t - Mathf.Floor(t)) * DuracionToma;
        float negro = Mathf.Max(1f - Mathf.Clamp01(enToma / Fundido), 1f - Mathf.Clamp01((DuracionToma - enToma) / Fundido));
        if (Time.time - inicio < Fundido) negro = 1f - (Time.time - inicio) / Fundido;
        if (negro > 0) Caja(new Rect(0, 0, W, H), new Color(0, 0, 0, negro), 0);

        if (Red.I.EnSala)
        {
            PantallaSala(W, H);
            if (!string.IsNullOrEmpty(Red.I.Error))
                Texto(new Rect(60, H - 84, W - 120, 30), Red.I.Error, 15, new Color(1f, 0.6f, 0.6f), TextAnchor.MiddleCenter);
            Texto(new Rect(24, H - 50, W - 48, 50), Version, 13, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleRight);
            return;
        }

        // ===== El logo flota a la izquierda sobre el restaurante; a la derecha, los mosaicos del menú =====
        // Viñeta suave en las orillas (el restaurante se sigue viendo en medio)
        GUI.DrawTexture(new Rect(0, 0, Mathf.Min(W * 0.55f, 700), H), degradado);
        Caja(new Rect(0, 0, W, H), new Color(0.06f, 0.02f, 0.06f, 0.25f), 0);

        float anchoCarta = 460, xCarta = Mathf.Max(W * 0.5f + 20, W - anchoCarta - 70);
        float xLogo = 60, anchoLogo = Mathf.Min(460, xCarta - 110);
        if (logo)
        {
            float flota = Mathf.Sin(Time.time * 1.3f) * 5f;
            float alto = anchoLogo * logo.height / logo.width;
            GUI.DrawTexture(new Rect(xLogo, H / 2 - alto / 2 - 40 + flota, anchoLogo, alto), logo);
        }
        else Texto(new Rect(xLogo, H / 2 - 100, anchoLogo, 120), "FLORES Y PLOMERÍA", 46, new Color(1f, 0.89f, 0.48f), TextAnchor.MiddleCenter, Fuentes.Titulo);
        Texto(new Rect(xLogo, H / 2 + 120, anchoLogo, 30), "Una cita a ciegas. Un equipo escondido. Cero presión.", 15,
              new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter);

        string ocupado = Red.I.Ocupado;
        if (ocupado != "")
        {
            float puntos = Mathf.Repeat(Time.time * 2, 3);
            Texto(new Rect(xCarta, H / 2 - 25, anchoCarta, 50), ocupado.TrimEnd('.') + new string('.', 1 + (int)puntos), 24,
                  new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
        }
        else if (pantalla == Pantalla.Principal) Carta(xCarta, anchoCarta, H);
        else PantallaUnirse(xCarta, 150, anchoCarta);

        if (!string.IsNullOrEmpty(Red.I.Error))
            Texto(new Rect(xLogo, H - 110, anchoLogo, 50), Red.I.Error, 15, new Color(1f, 0.6f, 0.6f), TextAnchor.MiddleCenter);
        Texto(new Rect(24, H - 40, W - 48, 30), Version, 12, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleLeft);
    }

    // El menú principal: mosaicos de colores (dos grandes para jugar con amigos, dos medianos, y dos chiquitos abajo)
    float[] brillo = new float[6];
    void Carta(float x, float ancho, float H)
    {
        var items = new (string nombre, string desc, string icono, Color color, bool oscuro, System.Action hacer)[]
        {
            ("Crear sala", "Tú eres el Galán. Tus amigos entran con un código", "♥", new Color(0.93f, 0.24f, 0.45f), false, () => Red.I.CrearSala()),
            ("Unirme con código", "Wingman, Chef, Mesero o DJ: lo eliges en la sala", "#", new Color(0.09f, 0.55f, 0.55f), false, () => { pantalla = Pantalla.Unirse; codigo = ""; }),
            ("Practicar solo", "Tú y tu cita", "1", new Color(0.99f, 0.76f, 0.2f), true, () => Red.I.IniciarSolo()),
            ("Tienda", "Ropa y mejoras", "$", new Color(0.5f, 0.27f, 0.66f), false, () => PanelProgreso.Abrir()),
            ("Configuración", null, null, Color.clear, false, () => PanelConfig.I.Abrir()),
            ("Salir", null, null, Color.clear, false, () => Application.Quit()),
        };
        float alto = 112 * 2 + 96 + 46 + 12 * 2 + 18;
        float y0 = H / 2 - alto / 2 - 6;
        var rects = new Rect[6];
        rects[0] = new Rect(x, y0, ancho, 112);
        rects[1] = new Rect(x, y0 + 124, ancho, 112);
        float mitad = (ancho - 12) / 2;
        rects[2] = new Rect(x, y0 + 248, mitad, 96);
        rects[3] = new Rect(x + mitad + 12, y0 + 248, mitad, 96);
        rects[4] = new Rect(x, y0 + 362, mitad, 46);
        rects[5] = new Rect(x + mitad + 12, y0 + 362, mitad, 46);

        var raton = Event.current.mousePosition;
        bool libre = !PanelConfig.Abierto;
        for (int i = 0; i < items.Length; i++)
        {
            var it = items[i];
            var r0 = rects[i];
            bool sobre = libre && r0.Contains(raton);
            brillo[i] = Mathf.MoveTowards(brillo[i], sobre ? 1 : 0, Time.unscaledDeltaTime * 7);
            float b = Mathf.SmoothStep(0, 1, brillo[i]);
            // entrada escalonada al abrir el menú
            float entra = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.time - inicio - 0.35f - i * 0.07f) / 0.45f));
            var r = new Rect(r0.x + (1 - entra) * 60, r0.y - 4 * b, r0.width, r0.height);
            var antes = GUI.color; GUI.color = new Color(1, 1, 1, entra);

            if (it.icono == null)
            {
                // Botones chiquitos: vidrio oscuro con texto
                Caja(r, new Color(0.08f, 0.03f, 0.08f, 0.55f + 0.2f * b), 23);
                Caja(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), new Color(1, 1, 1, 0.06f + 0.08f * b), 22);
                Caja(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(0.12f, 0.05f, 0.11f, 0.85f), 21);
                Texto(r, it.nombre, 16, new Color(1, 1, 1, 0.8f + 0.2f * b), TextAnchor.MiddleCenter, Fuentes.Titulo);
            }
            else
            {
                bool grande = r.height > 100;
                // Sombra, mosaico y brillo de arriba
                Caja(new Rect(r.x, r.y + 6 + 4 * b, r.width, r.height), new Color(0, 0, 0, 0.32f + 0.1f * b), 20);
                Caja(new Rect(r.x, r.y + 4, r.width, r.height), Color.Lerp(it.color, Color.black, 0.28f), 20);
                Caja(r, Color.Lerp(it.color, Color.white, 0.08f * b), 20);
                Caja(new Rect(r.x + 6, r.y + 5, r.width - 12, r.height * 0.42f), new Color(1, 1, 1, 0.1f), 16);
                var tinta = it.oscuro ? new Color(0.25f, 0.1f, 0.05f) : Color.white;
                // Icono grande y tenue que se asoma por la orilla
                GUI.BeginGroup(r);
                Texto(new Rect(r.width - (grande ? 130 : 86), grande ? -26 : -18, 150, grande ? 170 : 130), it.icono, grande ? 150 : 104,
                      new Color(tinta.r, tinta.g, tinta.b, 0.13f), TextAnchor.MiddleCenter, Fuentes.Titulo);
                GUI.EndGroup();
                // Círculo con el icono
                float d = grande ? 64 : 40;
                var c = new Rect(r.x + (grande ? 20 : 16), r.y + (r.height - d) / 2, d, d);
                Caja(c, new Color(1, 1, 1, it.oscuro ? 0.5f : 0.22f), d / 2);
                Texto(c, it.icono, grande ? 30 : 22, tinta, TextAnchor.MiddleCenter, Fuentes.Titulo);
                float tx = c.xMax + (grande ? 16 : 12);
                Texto(new Rect(tx, r.y + (grande ? 26 : 18), r.width - tx + r.x - 16, 32), it.nombre, grande ? 26 : 17, tinta, TextAnchor.MiddleLeft, Fuentes.Titulo);
                Texto(new Rect(tx, r.y + (grande ? 60 : 50), r.width - tx + r.x - 16, 26), it.desc, grande ? 14 : 13,
                      new Color(tinta.r, tinta.g, tinta.b, 0.82f), TextAnchor.MiddleLeft);
                // Flechita que aparece al pasar el ratón
                if (b > 0.02f && grande) Texto(new Rect(r.xMax - 50 + 6 * (1 - b), r.y, 30, r.height), "→", 24, new Color(tinta.r, tinta.g, tinta.b, b), TextAnchor.MiddleCenter, Fuentes.Titulo);
            }
            GUI.color = antes;
            if (libre && entra > 0.9f && Estilo.Clic(r0)) { Sonidos.I?.Pop(); it.hacer(); return; }
        }
    }

    void BotonesPrincipales(float x, float y, float ancho)
    {
        if (Boton(new Rect(x, y - 30, ancho, 64), "Crear sala", "Tú eres el Galán · tus amigos entran con un código", new Color(0.85f, 0.15f, 0.4f)))
            Red.I.CrearSala();
        if (Boton(new Rect(x, y + 46, ancho, 64), "Unirme con código", "Wingman, Chef, Mesero, DJ...: lo eliges en la sala", new Color(0.15f, 0.45f, 0.75f)))
        { pantalla = Pantalla.Unirse; codigo = ""; }
        y += 126;
        float mitad = (ancho - 10) / 2;
        if (Boton(new Rect(x, y, mitad, 50), "Practicar solo", "", new Color(1, 1, 1, 0.14f)))
            Red.I.IniciarSolo();
        if (Boton(new Rect(x + mitad + 10, y, mitad, 50), "Tienda y personaje", "", new Color(0.95f, 0.65f, 0.15f, 0.9f)))
            PanelProgreso.Abrir();
        y += 60;
        if (Boton(new Rect(x, y, mitad, 50), "Configuración", "", new Color(1, 1, 1, 0.14f)))
            PanelConfig.I.Abrir();
        if (Boton(new Rect(x + mitad + 10, y, mitad, 50), "Salir", "", new Color(1, 1, 1, 0.14f)))
            Application.Quit();
    }

    // Escribir el código de la sala (o una IP, para los que saben)
    void PantallaUnirse(float x, float y, float ancho)
    {
        if (Ui.Panel(new Rect(x, y - 20, ancho, 380), "Unirme con código", "Los números que le salen al Galán · misma red WiFi", true)) { pantalla = Pantalla.Principal; return; }
        y += 46;

        GUI.SetNextControlName("codigo");
        string antes = codigo;
        codigo = GUI.TextField(new Rect(x + 24, y + 78, ancho - 48, 70), codigo, 40, campo);
        if (codigo != antes && codigo.Length > 0 && !codigo.Contains(".") && !codigo.Contains(":"))
        {
            // Solo números (si no es una IP)
            var sb = new System.Text.StringBuilder();
            foreach (char c in codigo) if (char.IsDigit(c)) sb.Append(c);
            codigo = sb.ToString();
            if (codigo.Length > 6) codigo = codigo.Substring(0, 6);
        }
        if (GUI.GetNameOfFocusedControl() != "codigo" && GUI.GetNameOfFocusedControl() != "nombre" && codigo == "") GUI.FocusControl("codigo");

        Texto(new Rect(x + 24, y + 162, 150, 40), "Tu nombre", 17, Estilo.Tinta, TextAnchor.MiddleLeft, Fuentes.Titulo);
        GUI.SetNextControlName("nombre");
        string n = GUI.TextField(new Rect(x + 150, y + 162, ancho - 174, 40), Config.Nombre, 16, campoChico);
        if (n != Config.Nombre) Config.SetNombre(n);

        var e = Event.current;
        bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
        bool puede = codigo.Trim().Length >= 4;
        if (Ui.Boton(new Rect(x + 24, y + 226, ancho - 48, 58), puede ? "Entrar a la sala" : "Escribe el código", Ui.Tipo.Principal, null, false, puede && !PanelConfig.Abierto) || enter && puede)
        {
            if (enter) e.Use();
            Red.I.Unirse(codigo, RolJugador.Wingman);
        }
    }

    // ================= SALA DE ESPERA =================
    static readonly (RolJugador rol, string nombre, string que)[] RolesSala =
    {
        (RolJugador.Wingman, "Wingman", "En la Van: ves la cita y le soplas al Galán"),
        (RolJugador.Ayudante, "Ayudante", "Descifras el expediente y haces mandados"),
        (RolJugador.Chef, "Chef", "Cocinas lo de la cita: ni crudo ni quemado"),
        (RolJugador.Mesero, "Mesero", "Solo tú le llevas los platillos"),
        (RolJugador.DJ, "DJ", "Música y luces desde tu cabina"),
        (RolJugador.Cliente, "Cliente", "En la barra, cerquita de la cita"),
    };

    void PantallaSala(float W, float H)
    {
        Caja(new Rect(0, 0, W, H), new Color(0.05f, 0.02f, 0.07f, 0.55f), 0);
        var red = Red.I;
        bool host = red.Modo == ModoJuego.Galan;
        var info = host ? red.InfoLocal() : red.Info;
        bool conectando = !host && info == null;

        // Regresar (cerrar la sala si eres el Galán; salir de ella si no)
        if (!PanelConfig.Abierto && Ui.BotonRegresar(new Vector2(14, 12), host ? "Cerrar sala" : "Salir")) { red.VolverAlMenu(); return; }

        // ---- Izquierda: el código y quién está ----
        float x = 60, ancho = Mathf.Min(520, W * 0.42f), y = 62;
        Caja(new Rect(x, y, ancho, 196), new Color(0.85f, 0.15f, 0.4f, 0.95f), 18);
        Texto(new Rect(x + 26, y + 14, ancho - 52, 26), "SALA DE ESPERA", 18, new Color(1, 0.9f, 0.6f), TextAnchor.MiddleLeft, Fuentes.Titulo);
        string cod = info != null ? info.codigo : "····";
        Texto(new Rect(x, y + 40, ancho, 96), string.Join(" ", cod.ToCharArray()), 76, Color.white, TextAnchor.MiddleCenter, Fuentes.Titulo);
        Texto(new Rect(x + 26, y + 136, ancho - 52, 50),
              conectando ? "Conectando con el Galán..." :
              host ? "Tus amigos: <b>Unirme con código</b> y escriben este número.\n<size=12>Misma red WiFi · IP: " + string.Join("  ", Red.IPsLocales()) + "</size>"
                   : "Estás en la sala. Elige tu rol y dale a <b>¡Listo!</b>", 15, Color.white, TextAnchor.UpperCenter);

        y += 214;
        Caja(new Rect(x, y, ancho, H - y - 90), new Color(0.08f, 0.06f, 0.12f, 0.88f), 16);
        Texto(new Rect(x + 24, y + 12, ancho - 48, 26), "JUGADORES", 16, new Color(1, 0.8f, 0.9f), TextAnchor.MiddleLeft, Fuentes.Titulo);
        ulong yo = Unity.Netcode.NetworkManager.Singleton ? Unity.Netcode.NetworkManager.Singleton.LocalClientId : 0;
        if (info != null)
        {
            float fy = y + 46;
            foreach (var j in info.jugadores)
            {
                bool soyYo = host ? (RolJugador)j.rol == RolJugador.Galan : j.id == (long)yo && (RolJugador)j.rol != RolJugador.Galan;
                var fila = new Rect(x + 16, fy, ancho - 32, 44);
                Caja(fila, soyYo ? new Color(1, 1, 1, 0.16f) : new Color(1, 1, 1, 0.06f), 10);
                Caja(new Rect(fila.x + 12, fila.y + 14, 16, 16), (RolJugador)j.rol == RolJugador.Galan ? new Color(0.95f, 0.35f, 0.55f) : j.listo ? new Color(0.4f, 0.9f, 0.5f) : new Color(1, 1, 1, 0.3f), 8);
                Texto(new Rect(fila.x + 40, fila.y, fila.width - 220, 44), j.nombre + (soyYo ? "  <size=12>(tú)</size>" : ""), 18, Color.white, TextAnchor.MiddleLeft);
                Texto(new Rect(fila.xMax - 200, fila.y, 120, 44), Cuerpos.NombreRol((RolJugador)j.rol), 15, new Color(1, 0.85f, 0.5f), TextAnchor.MiddleRight, Fuentes.Titulo);
                Texto(new Rect(fila.xMax - 76, fila.y, 66, 44), (RolJugador)j.rol == RolJugador.Galan ? "" : j.listo ? "<color=#7CFC9A>listo</color>" : "<color=#FFFFFF77>...</color>", 14, Color.white, TextAnchor.MiddleRight);
                fy += 50;
                if (fy > H - 150) break;
            }
            if (info.jugadores.Length <= 1)
                Texto(new Rect(x + 24, fy + 6, ancho - 48, 40), "Esperando a tu equipo... (puedes empezar solo y se unen después)", 14, new Color(1, 1, 1, 0.55f), TextAnchor.UpperLeft);
        }

        // ---- Derecha: ajustes (Galán) o elegir rol (compañeros) ----
        float x2 = x + ancho + 30, ancho2 = Mathf.Min(560, W - x2 - 50), y2 = 62;
        Caja(new Rect(x2, y2, ancho2, H - y2 - 90), new Color(0.08f, 0.06f, 0.12f, 0.9f), 16);
        if (host) AjustesHost(x2, y2, ancho2, H);
        else ElegirRol(x2, y2, ancho2, H, info, yo);
    }

    void AjustesHost(float x, float y, float ancho, float H)
    {
        Texto(new Rect(x + 24, y + 14, ancho - 48, 30), "AJUSTES DE LA SALA", 18, new Color(1, 0.8f, 0.9f), TextAnchor.MiddleLeft, Fuentes.Titulo);
        Texto(new Rect(x + 24, y + 42, ancho - 48, 22), "Solo el Galán los cambia. Tu equipo los ve.", 13, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft);
        var a = AjustesSala.Actual;
        float fy = y + 76;
        a.dificultad = Selector(new Rect(x + 24, fy, ancho - 48, 50), "Dificultad", AjustesSala.DescDificultad[Mathf.Clamp(a.dificultad, 0, 2)], AjustesSala.NombresDificultad, a.dificultad); fy += 60;
        a.impostor = Interruptor(new Rect(x + 24, fy, ancho - 48, 50), "Impostor", "Alguien sabotea la cita y al final votan", a.impostor); fy += 60;
        a.antojos = Interruptor(new Rect(x + 24, fy, ancho - 48, 50), "Antojos", "Ella pide cosas y alguien va a comprarlas", a.antojos); fy += 60;
        a.eventos = Interruptor(new Rect(x + 24, fy, ancho - 48, 50), "Eventos", "El ex, el mariachi, el apagón...", a.eventos); fy += 60;
        a.tiempo = Selector(new Rect(x + 24, fy, ancho - 48, 50), "Tiempo para contestar", a.tiempo == 1 ? "+5 s por pregunta" : a.tiempo == 2 ? "-2 s: para expertos" : "El de cada cita", AjustesSala.NombresTiempo, a.tiempo); fy += 60;
        a.dinero = Selector(new Rect(x + 24, fy, ancho - 48, 50), "Dinero en la cartera", $"Empiezas con ${Progreso.DineroInicial}", AjustesSala.NombresDinero, a.dinero); fy += 60;

        float by = H - 90 - 82;
        if (Boton(new Rect(x + 24, by, ancho - 48 - 160, 62), "¡Empezar!", "", new Color(0.85f, 0.15f, 0.4f)))
            Red.I.EmpezarPartida();
        if (Boton(new Rect(x + ancho - 24 - 150, by, 150, 62), "Cerrar sala", "", new Color(1, 1, 1, 0.14f)))
            Red.I.VolverAlMenu();
    }

    void ElegirRol(float x, float y, float ancho, float H, InfoSala info, ulong yo)
    {
        var red = Red.I;
        Texto(new Rect(x + 24, y + 14, ancho - 48, 30), "ELIGE TU ROL", 18, new Color(1, 0.8f, 0.9f), TextAnchor.MiddleLeft, Fuentes.Titulo);
        float bw = (ancho - 48 - 12) / 2f;
        var e = Event.current;
        for (int i = 0; i < RolesSala.Length; i++)
        {
            var rr = RolesSala[i];
            var r = new Rect(x + 24 + (i % 2) * (bw + 12), y + 54 + (i / 2) * 84, bw, 76);
            string quien = "";
            if (info != null)
                foreach (var j in info.jugadores)
                    if ((RolJugador)j.rol == rr.rol && j.id != (long)yo) quien = j.nombre;
            bool mio = red.RolAsignado && red.MiRol == rr.rol;
            bool libre = quien == "" || rr.rol == RolJugador.Cliente;
            bool encima = r.Contains(e.mousePosition) && libre && !PanelConfig.Abierto;
            Caja(r, mio ? new Color(0.95f, 0.7f, 0.2f) : !libre ? new Color(1, 1, 1, 0.04f) : encima ? new Color(1, 1, 1, 0.2f) : new Color(1, 1, 1, 0.09f), 12);
            Texto(new Rect(r.x + 14, r.y + 8, r.width - 28, 28), rr.nombre, 20, mio ? Color.black : libre ? Color.white : new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft, Fuentes.Titulo);
            Texto(new Rect(r.x + 14, r.y + 36, r.width - 28, 36), libre ? rr.que : "Lo tiene " + quien, 12, mio ? new Color(0, 0, 0, 0.75f) : new Color(1, 1, 1, libre ? 0.7f : 0.4f), TextAnchor.UpperLeft);
            if (libre && !mio && !PanelConfig.Abierto && Estilo.Clic(r)) { Sonidos.I?.Pop(); red.CambiarRol(rr.rol); }
        }
        // Lo que puso el Galán
        if (info != null && info.ajustes != null)
        {
            var a = info.ajustes;
            string t = $"Ajustes del Galán:  Impostor {(a.impostor ? "sí" : "no")} · Antojos {(a.antojos ? "sí" : "no")} · Eventos {(a.eventos ? "sí" : "no")} · Tiempo {AjustesSala.NombresTiempo[Mathf.Clamp(a.tiempo, 0, 2)]} · Dinero {AjustesSala.NombresDinero[Mathf.Clamp(a.dinero, 0, 2)]}";
            Texto(new Rect(x + 24, y + 312, ancho - 48, 44), t, 13, new Color(1, 1, 1, 0.6f), TextAnchor.UpperLeft);
        }
        float by = H - 90 - 82;
        bool listo = red.YoListo;
        if (Boton(new Rect(x + 24, by, ancho - 48 - 160, 62), !red.RolAsignado ? "Esperando rol..." : listo ? "✓ ¡Listo!  (quitar)" : "¡Estoy listo!", "",
                  listo ? new Color(0.25f, 0.6f, 0.35f) : new Color(0.15f, 0.45f, 0.75f)) && red.RolAsignado)
            red.AlternarListo();
        if (Boton(new Rect(x + ancho - 24 - 150, by, 150, 62), "Salir", "", new Color(1, 1, 1, 0.14f)))
            red.VolverAlMenu();
    }

    bool Interruptor(Rect r, string nombre, string sub, bool valor)
    {
        Texto(new Rect(r.x, r.y, r.width - 130, 28), nombre, 18, Color.white, TextAnchor.MiddleLeft);
        Texto(new Rect(r.x, r.y + 26, r.width - 130, 22), sub, 12, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft);
        var b = new Rect(r.xMax - 116, r.y + 6, 116, 38);
        Caja(b, valor ? new Color(0.25f, 0.6f, 0.35f) : new Color(1, 1, 1, 0.12f), 19);
        Texto(b, valor ? "Sí" : "No", 17, Color.white, TextAnchor.MiddleCenter, Fuentes.Titulo);
        if (!PanelConfig.Abierto && Estilo.Clic(b)) { Sonidos.I?.Pop(); return !valor; }
        return valor;
    }

    int Selector(Rect r, string nombre, string sub, string[] opciones, int valor)
    {
        Texto(new Rect(r.x, r.y, r.width - 200, 28), nombre, 18, Color.white, TextAnchor.MiddleLeft);
        Texto(new Rect(r.x, r.y + 26, r.width - 200, 22), sub, 12, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft);
        var b = new Rect(r.xMax - 190, r.y + 6, 190, 38);
        Caja(b, new Color(1, 1, 1, 0.12f), 19);
        Texto(b, "‹  " + opciones[Mathf.Clamp(valor, 0, opciones.Length - 1)] + "  ›", 16, Color.white, TextAnchor.MiddleCenter, Fuentes.Titulo);
        if (!PanelConfig.Abierto && Estilo.Clic(b)) { Sonidos.I?.Pop(); return (valor + 1) % opciones.Length; }
        return valor;
    }

    // ================= DIBUJO =================
    void Preparar()
    {
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (!degradado)
        {
            degradado = new Texture2D(256, 1) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 256; i++)
            {
                float a = Mathf.Pow(1f - i / 255f, 1.4f) * 0.9f;
                degradado.SetPixel(i, 0, new Color(0.09f, 0.03f, 0.09f, a));
            }
            degradado.Apply();
        }
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
            campo = new GUIStyle(GUI.skin.textField) { font = Fuentes.Titulo, fontStyle = FontStyle.Bold, fontSize = 30, alignment = TextAnchor.MiddleCenter };
            campo.normal.textColor = campo.focused.textColor = campo.hover.textColor = Estilo.Vino;
            campo.fontSize = 40;
            campoChico = new GUIStyle(GUI.skin.textField) { font = Fuentes.Texto, fontSize = 18, alignment = TextAnchor.MiddleLeft };
            campoChico.normal.textColor = campoChico.focused.textColor = campoChico.hover.textColor = Estilo.Tinta;
            foreach (var c in new[] { campo, campoChico })
            {
                c.normal.background = c.focused.background = c.hover.background = Estilo.Blanco;
                c.padding = new RectOffset(12, 12, 4, 4);
            }
        }
    }

    // Botones del kit (Ui). El color viejo dice el tipo; los transparentes son "Oscuro" (van sobre fondo oscuro).
    bool Boton(Rect r, string titulo, string sub, Color c)
    {
        Ui.Tipo t = c.a < 0.5f ? Ui.Tipo.Oscuro
                  : c.r > 0.9f && c.g > 0.5f ? Ui.Tipo.Secundario
                  : c.g > 0.5f && c.r < 0.4f ? Ui.Tipo.Exito
                  : c.b > 0.6f ? Ui.Tipo.Azul
                  : Ui.Tipo.Principal;
        return Ui.Boton(r, titulo, t, sub == "" ? null : sub, false, !PanelConfig.Abierto);
    }

    void Caja(Rect r, Color c, float radio) =>
        GUI.DrawTexture(r, blanco, ScaleMode.StretchToFill, true, 0, c, 0, radio);

    void Texto(Rect r, string t, int tam, Color c, TextAnchor a, Font fuente = null)
    {
        estilo.font = fuente ? fuente : Fuentes.Texto;
        // En el celular Fuentes.Titulo ya es Inter SemiBold (sin negrita falsa) y el tamaño se ajusta a Inter
        estilo.fontStyle = fuente == Fuentes.Titulo && !Estilo.FuentesPropias ? FontStyle.Bold : FontStyle.Normal;
        estilo.fontSize = Estilo.Tam(tam, false);
        estilo.alignment = a;
        estilo.normal.textColor = c;
        GUI.Label(r, Estilo.Glifos(t), estilo);
    }
}
