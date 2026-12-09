// Menú principal de Flores y Plomería: el restaurante de fondo con tomas lentas de cámara,
// el logo, la música de bossa y los botones para jugar, unirse, practicar, configurar o salir.
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class MenuPrincipal : MonoBehaviour
{
    enum Pantalla { Principal, Wingman }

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
    RolJugador rolElegido = RolJugador.Wingman;
    Camera camMenu, camPrincipal;
    AudioSource musica;
    float volumenMusica = 1f;
    float inicio;
    bool activo = true;

    Texture2D blanco, degradado, logo;
    GUIStyle estilo, campo;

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
        if (activo && Red.I.Modo != ModoJuego.Ninguno) Salir();
        if (activo) MoverCamara();

        // La música suena en el menú y se apaga poco a poco al empezar la partida.
        volumenMusica = Mathf.MoveTowards(volumenMusica, activo ? 1f : 0f, Time.deltaTime / 2.5f);
        float entrada = Mathf.Clamp01((Time.time - inicio) / 1.5f);
        musica.volume = Config.Musica * volumenMusica * entrada * 0.8f;
        if (!activo && volumenMusica <= 0f && musica.isPlaying) musica.Stop();

        if (activo && pantalla == Pantalla.Wingman && Input.GetKeyDown(KeyCode.Escape) && !PanelConfig.Abierto)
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
        if (!activo) return;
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

        // Oscurecer el lado izquierdo para que se lea el menú
        GUI.DrawTexture(new Rect(0, 0, Mathf.Min(W * 0.62f, 820), H), degradado);
        Caja(new Rect(0, H - 60, W, 60), new Color(0, 0, 0, 0.35f), 0);

        float x = 70, ancho = 470;
        if (logo)
        {
            float flota = Mathf.Sin(Time.time * 1.3f) * 4f;
            float alto = ancho * logo.height / logo.width;
            GUI.DrawTexture(new Rect(x - 10, 26 + flota, ancho + 20, alto + 20 * logo.height / logo.width), logo);
        }
        else Texto(new Rect(x, 60, ancho, 120), "FLORES Y PLOMERÍA", 46, new Color(1f, 0.89f, 0.48f), TextAnchor.MiddleCenter, Fuentes.Titulo);

        float y = 330;
        string ocupado = Red.I.Ocupado;
        if (ocupado != "")
        {
            float puntos = Mathf.Repeat(Time.time * 2, 3);
            Texto(new Rect(x, y + 40, ancho, 50), ocupado.TrimEnd('.') + new string('.', 1 + (int)puntos), 24,
                  new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
        }
        else if (pantalla == Pantalla.Principal) BotonesPrincipales(x, y, ancho);
        else PantallaWingman(x, 262, ancho);

        if (!string.IsNullOrEmpty(Red.I.Error))
            Texto(new Rect(x, H - 120, ancho, 50), Red.I.Error, 15, new Color(1f, 0.6f, 0.6f), TextAnchor.MiddleCenter);

        Texto(new Rect(24, H - 60, W - 48, 60), "Una cita a ciegas. Un equipo escondido. Cero presión.", 15,
              new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft);
        Texto(new Rect(24, H - 60, W - 48, 60), Version, 13, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleRight);
    }

    void BotonesPrincipales(float x, float y, float ancho)
    {
        if (Boton(new Rect(x, y, ancho, 64), "Ser el Galán", "Creas la sala y vas a la cita", new Color(0.85f, 0.15f, 0.4f)))
            Red.I.CrearSala();
        y += 76;
        if (Boton(new Rect(x, y, ancho, 64), "Unirme al equipo", "Wingman, Ayudante o Cliente de la barra", new Color(0.15f, 0.45f, 0.75f)))
            pantalla = Pantalla.Wingman;
        y += 76;
        if (Boton(new Rect(x, y, ancho, 50), "Practicar solo", "", new Color(1, 1, 1, 0.14f)))
            Red.I.IniciarSolo();
        y += 60;
        float mitad = (ancho - 10) / 2;
        if (Boton(new Rect(x, y, mitad, 50), "Configuración", "", new Color(1, 1, 1, 0.14f)))
            PanelConfig.I.Abrir();
        if (Boton(new Rect(x + mitad + 10, y, mitad, 50), "Salir", "", new Color(1, 1, 1, 0.14f)))
            Application.Quit();
    }

    void PantallaWingman(float x, float y, float ancho)
    {
        Caja(new Rect(x, y, ancho, 394), new Color(0.08f, 0.1f, 0.2f, 0.85f), 16);
        Texto(new Rect(x + 24, y + 14, ancho - 48, 30), "<b>Código de sala</b>", 20, Color.white, TextAnchor.MiddleLeft);
        Texto(new Rect(x + 24, y + 42, ancho - 48, 24), "Pídeselo al Galán. Sin internet, escribe su IP.", 14,
              new Color(1, 1, 1, 0.65f), TextAnchor.MiddleLeft);

        GUI.SetNextControlName("codigo");
        codigo = GUI.TextField(new Rect(x + 24, y + 76, ancho - 48, 54), codigo, 40, campo);
        if (GUI.GetNameOfFocusedControl() != "codigo" && codigo == "") GUI.FocusControl("codigo");

        var e = Event.current;
        bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
        // Rol que quieres (si ya está ocupado, el Galán te da otro)
        Texto(new Rect(x + 24, y + 140, ancho - 48, 24), "<b>¿Qué quieres ser?</b>", 15, Color.white, TextAnchor.MiddleLeft);
        var roles = new[] { (RolJugador.Wingman, "Wingman", "La consola de la Van: ves y oyes la cita"),
                            (RolJugador.Ayudante, "Ayudante", "Descifras el expediente en la laptop"),
                            (RolJugador.Chef, "Chef", "Cocinas lo de la cita: ni crudo ni quemado"),
                            (RolJugador.Mesero, "Mesero", "Solo tú le llevas los platillos a la cita"),
                            (RolJugador.DJ, "DJ", "Música y luces desde tu cabina"),
                            (RolJugador.Cliente, "Cliente", "Te sientas en la barra, cerquita de la cita") };
        float bw = (ancho - 48 - 16) / 3f;
        for (int i = 0; i < roles.Length; i++)
        {
            var r = new Rect(x + 24 + (i % 3) * (bw + 8), y + 168 + (i / 3) * 76, bw, 70);
            bool sel = rolElegido == roles[i].Item1;
            bool encima = r.Contains(e.mousePosition);
            Caja(r, sel ? new Color(0.95f, 0.7f, 0.2f) : encima ? new Color(1, 1, 1, 0.22f) : new Color(1, 1, 1, 0.1f), 12);
            Texto(new Rect(r.x, r.y + 8, r.width, 26), roles[i].Item2, 18, sel ? Color.black : Color.white, TextAnchor.MiddleCenter, Fuentes.Titulo);
            Texto(new Rect(r.x + 6, r.y + 32, r.width - 12, 38), roles[i].Item3, 11, sel ? new Color(0, 0, 0, 0.8f) : new Color(1, 1, 1, 0.7f), TextAnchor.UpperCenter);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { rolElegido = roles[i].Item1; Sonidos.I?.Pop(); }
        }

        if (Boton(new Rect(x + 24, y + 324, ancho - 48 - 130, 54), "Entrar", "", new Color(0.15f, 0.45f, 0.75f)) || enter)
        {
            if (enter) e.Use();
            Red.I.Unirse(codigo, rolElegido);
        }
        if (Boton(new Rect(x + ancho - 24 - 120, y + 324, 120, 54), "Volver", "", new Color(1, 1, 1, 0.14f)))
            pantalla = Pantalla.Principal;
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
            campo.normal.textColor = campo.focused.textColor = campo.hover.textColor = Color.white;
        }
    }

    bool Boton(Rect r, string titulo, string sub, Color c)
    {
        bool encima = r.Contains(Event.current.mousePosition) && !PanelConfig.Abierto;
        var rr = encima ? new Rect(r.x + 8, r.y, r.width, r.height) : r;
        Caja(new Rect(rr.x + 4, rr.y + 5, rr.width, rr.height), new Color(0, 0, 0, 0.35f), 14);
        Caja(rr, encima ? Color.Lerp(c, Color.white, 0.18f) : c, 14);
        if (sub == "")
            Texto(rr, titulo, 20, Color.white, TextAnchor.MiddleCenter, Fuentes.Titulo);
        else
        {
            Texto(new Rect(rr.x + 22, rr.y + 6, rr.width - 44, 30), titulo, 22, Color.white, TextAnchor.MiddleLeft, Fuentes.Titulo);
            Texto(new Rect(rr.x + 22, rr.y + 34, rr.width - 44, 24), sub, 14, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft);
        }
        if (PanelConfig.Abierto) return false;
        bool clic = GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (clic) Sonidos.I?.Pop();
        return clic;
    }

    void Caja(Rect r, Color c, float radio) =>
        GUI.DrawTexture(r, blanco, ScaleMode.StretchToFill, true, 0, c, 0, radio);

    void Texto(Rect r, string t, int tam, Color c, TextAnchor a, Font fuente = null)
    {
        estilo.font = fuente ? fuente : Fuentes.Texto;
        estilo.fontStyle = fuente == Fuentes.Titulo ? FontStyle.Bold : FontStyle.Normal;
        estilo.fontSize = tam;
        estilo.alignment = a;
        estilo.normal.textColor = c;
        GUI.Label(r, t, estilo);
    }
}
