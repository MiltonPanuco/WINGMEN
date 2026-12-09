// Configuración del jugador: volúmenes, sensibilidad del mouse, pantalla completa y calidad.
// Se guarda en PlayerPrefs. El panel se abre desde el menú principal o con F1 durante el juego.
using UnityEngine;

public static class Config
{
    public static float General { get; private set; }
    public static float Musica { get; private set; }
    public static float Efectos { get; private set; }
    public static float Sensibilidad { get; private set; }
    public static bool PantallaCompleta { get; private set; }
    public static int Calidad { get; private set; }   // 0 baja, 1 media, 2 alta

    public static readonly string[] NombresCalidad = { "Baja", "Media", "Alta" };
    static readonly string[] NivelesUnity = { "Low", "High", "Ultra" };

    static bool cargada;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Cargar()
    {
        if (cargada) return;
        cargada = true;
        General = PlayerPrefs.GetFloat("cfg_general", 0.9f);
        Musica = PlayerPrefs.GetFloat("cfg_musica", 0.6f);
        Efectos = PlayerPrefs.GetFloat("cfg_efectos", 0.8f);
        Sensibilidad = PlayerPrefs.GetFloat("cfg_sensibilidad", 2f);
        PantallaCompleta = PlayerPrefs.GetInt("cfg_completa", 0) == 1;
        Calidad = PlayerPrefs.GetInt("cfg_calidad", 2);
        AplicarAudio();
        AplicarCalidad();
        if (!Application.isEditor) AplicarPantalla();
    }

    public static void Restablecer()
    {
        foreach (var k in new[] { "cfg_general", "cfg_musica", "cfg_efectos", "cfg_sensibilidad", "cfg_completa", "cfg_calidad" })
            PlayerPrefs.DeleteKey(k);
        cargada = false;
        Cargar();
        if (Application.isEditor) AplicarPantalla();
    }

    public static void SetGeneral(float v) { General = v; PlayerPrefs.SetFloat("cfg_general", v); AplicarAudio(); }
    public static void SetMusica(float v) { Musica = v; PlayerPrefs.SetFloat("cfg_musica", v); }
    public static void SetEfectos(float v) { Efectos = v; PlayerPrefs.SetFloat("cfg_efectos", v); }
    public static void SetSensibilidad(float v) { Sensibilidad = v; PlayerPrefs.SetFloat("cfg_sensibilidad", v); }
    public static void SetPantallaCompleta(bool v) { PantallaCompleta = v; PlayerPrefs.SetInt("cfg_completa", v ? 1 : 0); AplicarPantalla(); }
    // Micrófono elegido (vacío = el de Windows por defecto). Si ya no está conectado se usa el primero.
    public static string Microfono
    {
        get
        {
            var d = Microphone.devices;
            if (d.Length == 0) return null;
            var n = PlayerPrefs.GetString("cfg_micro", "");
            return System.Array.IndexOf(d, n) >= 0 ? n : d[0];
        }
    }
    public static event System.Action MicroCambiado;
    public static void SiguienteMicro()
    {
        var d = Microphone.devices;
        if (d.Length == 0) return;
        int i = (System.Array.IndexOf(d, Microfono) + 1) % d.Length;
        PlayerPrefs.SetString("cfg_micro", d[i]);
        MicroCambiado?.Invoke();
    }

    public static void SetCalidad(int v) { Calidad = (v + 3) % 3; PlayerPrefs.SetInt("cfg_calidad", Calidad); AplicarCalidad(); }

    static void AplicarAudio() => AudioListener.volume = General;

    static void AplicarCalidad()
    {
        int i = System.Array.IndexOf(QualitySettings.names, NivelesUnity[Mathf.Clamp(Calidad, 0, 2)]);
        if (i >= 0) QualitySettings.SetQualityLevel(i, true);
    }

    static void AplicarPantalla()
    {
        if (PantallaCompleta)
        {
            var r = Screen.currentResolution;
            Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
        }
        else if (Screen.fullScreenMode != FullScreenMode.Windowed)
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
    }
}

// Panel de configuración. Lo dibuja quien lo necesite (menú o juego) llamando a Dibujar().
public class PanelConfig : MonoBehaviour
{
    public static PanelConfig I;
    public static bool Abierto => I && I.abierto;

    bool abierto;
    bool cursorBloqueadoAntes;
    int arrastrando = -1;
    Texture2D blanco;
    GUIStyle estilo;

    void Awake() { I = this; }

    public void Abrir()
    {
        if (abierto) return;
        abierto = true;
        cursorBloqueadoAntes = Cursor.lockState == CursorLockMode.Locked;
        JugadorFPS.BloquearCursor(false);
        Sonidos.I?.Pop();
    }

    public void Cerrar()
    {
        if (!abierto) return;
        abierto = false;
        arrastrando = -1;
        PlayerPrefs.Save();
        if (cursorBloqueadoAntes) JugadorFPS.BloquearCursor(true);
        Sonidos.I?.Pop();
    }

    void Update()
    {
        // F1 durante la partida; en el menú principal se abre con su botón.
        bool enPartida = Red.I && Red.I.Modo != ModoJuego.Ninguno;
        if (Input.GetKeyDown(KeyCode.F1) && enPartida) { if (abierto) Cerrar(); else Abrir(); }
        if (abierto && Input.GetKeyDown(KeyCode.Escape)) Cerrar();
    }

    void OnGUI()
    {
        if (!abierto) return;
        GUI.depth = -20;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true, font = Fuentes.Texto };

        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720;

        Rect(new Rect(0, 0, W, H), new Color(0.05f, 0.02f, 0.06f, 0.7f), 0);
        var p = new Rect(W / 2 - 320, H / 2 - 340, 640, 680);
        Rect(new Rect(p.x + 6, p.y + 8, p.width, p.height), new Color(0, 0, 0, 0.45f), 22);
        Rect(p, new Color(0.16f, 0.07f, 0.15f, 0.98f), 22);
        Rect(new Rect(p.x, p.y, p.width, 70), new Color(0.85f, 0.15f, 0.4f), 22);
        Rect(new Rect(p.x, p.y + 48, p.width, 22), new Color(0.85f, 0.15f, 0.4f), 0);
        Texto(new Rect(p.x + 30, p.y, p.width - 60, 70), "<b>Configuración</b>", 28, Color.white, TextAnchor.MiddleLeft, Fuentes.Titulo);

        float y = p.y + 92, x = p.x + 40, ancho = p.width - 80;
        float v;
        if (Deslizador(0, new Rect(x, y, ancho, 44), "Volumen general", Config.General, 0, 1, out v, true)) Config.SetGeneral(v);
        y += 54;
        if (Deslizador(1, new Rect(x, y, ancho, 44), "Música", Config.Musica, 0, 1, out v, true)) Config.SetMusica(v);
        y += 54;
        if (Deslizador(2, new Rect(x, y, ancho, 44), "Efectos y voces", Config.Efectos, 0, 1, out v, true)) Config.SetEfectos(v);
        y += 54;
        if (Deslizador(3, new Rect(x, y, ancho, 44), "Sensibilidad del mouse", Config.Sensibilidad, 0.5f, 5f, out v, false)) Config.SetSensibilidad(v);
        y += 66;

        Texto(new Rect(x, y, 260, 40), "Pantalla completa", 18, Color.white, TextAnchor.MiddleLeft);
        if (Boton(new Rect(x + ancho - 200, y, 200, 40), Config.PantallaCompleta ? "Sí" : "No",
                  Config.PantallaCompleta ? new Color(0.2f, 0.6f, 0.35f) : new Color(1, 1, 1, 0.12f)))
            Config.SetPantallaCompleta(!Config.PantallaCompleta);
        y += 52;
        Texto(new Rect(x, y, 260, 40), "Calidad gráfica", 18, Color.white, TextAnchor.MiddleLeft);
        if (Boton(new Rect(x + ancho - 200, y, 40, 40), "‹", new Color(1, 1, 1, 0.12f))) Config.SetCalidad(Config.Calidad - 1);
        Texto(new Rect(x + ancho - 160, y, 120, 40), Config.NombresCalidad[Config.Calidad], 18, Color.white, TextAnchor.MiddleCenter);
        if (Boton(new Rect(x + ancho - 40, y, 40, 40), "›", new Color(1, 1, 1, 0.12f))) Config.SetCalidad(Config.Calidad + 1);
        y += 52;

        // Micrófono
        Texto(new Rect(x, y, 200, 40), "Micrófono", 18, Color.white, TextAnchor.MiddleLeft);
        var mic = Config.Microfono ?? "No hay micrófono";
        if (mic.Length > 30) mic = mic.Substring(0, 29) + "…";
        if (Boton(new Rect(x + 170, y, ancho - 170, 40), mic + "   ›", new Color(1, 1, 1, 0.12f), 15)) Config.SiguienteMicro();
        y += 52;

        // Reconocimiento de voz
        Texto(new Rect(x, y, 260, 40), "Reconocimiento de voz", 18, Color.white, TextAnchor.MiddleLeft);
        bool small = OidoGalan.ModeloElegido == "small";
        if (Boton(new Rect(x + ancho - 300, y, 148, 40), "Rápido", !small ? new Color(0.2f, 0.6f, 0.35f) : new Color(1, 1, 1, 0.12f), 16) && small)
            OidoGalan.CambiarModelo("base");
        if (Boton(new Rect(x + ancho - 148, y, 148, 40), "Más preciso", small ? new Color(0.2f, 0.6f, 0.35f) : new Color(1, 1, 1, 0.12f), 16) && !small)
            OidoGalan.CambiarModelo("small");
        y += 52;

        // IA para que ella platique de verdad
        Texto(new Rect(x, y, 200, 40), "Ella con IA", 18, Color.white, TextAnchor.MiddleLeft);
        string est = IaCita.ClaveGuardada ? "Clave guardada  ····" + Ult(PlayerPrefs.GetString(IaCita.ClaveIa))
                   : IaCita.ClaveDeEntorno ? "Usando ANTHROPIC_API_KEY" : "Sin clave: preguntas clásicas";
        Texto(new Rect(x + 150, y, ancho - 150 - 210, 40), est, 14, new Color(1f, 0.8f, 0.9f), TextAnchor.MiddleLeft);
        if (IaCita.ClaveGuardada)
        {
            if (Boton(new Rect(x + ancho - 200, y, 200, 40), "Quitar clave", new Color(1, 1, 1, 0.12f), 16))
            { PlayerPrefs.DeleteKey(IaCita.ClaveIa); PlayerPrefs.Save(); }
        }
        else if (Boton(new Rect(x + ancho - 200, y, 200, 40), "Pegar clave", new Color(0.35f, 0.3f, 0.75f), 16))
        {
            var k = (GUIUtility.systemCopyBuffer ?? "").Trim();
            if (k.StartsWith("sk-ant-") && k.Length > 30) { PlayerPrefs.SetString(IaCita.ClaveIa, k); PlayerPrefs.Save(); avisoIa = ""; }
            else avisoIa = "Copia primero tu clave de la consola de Anthropic (empieza con sk-ant-).";
        }
        y += 42;
        Texto(new Rect(x, y, ancho, 34), string.IsNullOrEmpty(avisoIa)
              ? "Con clave, Claude contesta lo que le digas libremente. La clave se queda en esta PC."
              : avisoIa, 13, new Color(1, 1, 1, 0.55f), TextAnchor.UpperLeft);

        float by = p.yMax - 66;
        if (Boton(new Rect(x, by, 170, 46), "Restablecer", new Color(1, 1, 1, 0.12f), 16)) Config.Restablecer();
        if (Boton(new Rect(x + 180, by, 190, 46), "Repetir tutorial", new Color(1, 1, 1, 0.12f), 16)) { CitaManager.ReiniciarTutorial(); avisoIa = "Listo: el tutorial vuelve a salir."; }
        if (Boton(new Rect(x + ancho - 150, by, 150, 46), "<b>Listo</b>", new Color(0.85f, 0.15f, 0.4f))) Cerrar();
        bool enPartida = Red.I && Red.I.Modo != ModoJuego.Ninguno;
        Texto(new Rect(p.x, p.yMax + 8, p.width, 24), enPartida ? "F1 o ESC para cerrar" : "ESC para cerrar", 13,
              new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter);
    }

    // Barra deslizante dibujada a mano para que combine con el resto del menú.
    bool Deslizador(int id, Rect r, string nombre, float valor, float min, float max, out float nuevo, bool porcentaje)
    {
        nuevo = valor;
        float t = Mathf.InverseLerp(min, max, valor);
        Texto(new Rect(r.x, r.y - 4, r.width, 28), nombre, 17, Color.white, TextAnchor.MiddleLeft);
        Texto(new Rect(r.x, r.y - 4, r.width, 28), porcentaje ? Mathf.RoundToInt(valor * 100) + "%" : valor.ToString("0.0"),
              15, new Color(1f, 0.8f, 0.9f), TextAnchor.MiddleRight);
        var pista = new Rect(r.x, r.y + 28, r.width, 10);
        Rect(pista, new Color(1, 1, 1, 0.12f), 5);
        Rect(new Rect(pista.x, pista.y, pista.width * t, pista.height), new Color(1f, 0.45f, 0.7f), 5);
        var bolita = new Rect(pista.x + pista.width * t - 11, pista.y - 6, 22, 22);
        Rect(bolita, Color.white, 11);

        var e = Event.current;
        var zona = new Rect(pista.x - 10, pista.y - 12, pista.width + 20, pista.height + 24);
        if (e.type == EventType.MouseDown && e.button == 0 && zona.Contains(e.mousePosition)) { arrastrando = id; e.Use(); }
        if (e.type == EventType.MouseUp && arrastrando == id) { arrastrando = -1; e.Use(); Sonidos.I?.Blip(1.4f); }
        if (arrastrando == id && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown || e.type == EventType.Used))
        {
            float nt = Mathf.Clamp01((e.mousePosition.x - pista.x) / pista.width);
            nuevo = Mathf.Lerp(min, max, nt);
            if (e.type == EventType.MouseDrag) e.Use();
            return !Mathf.Approximately(nuevo, valor);
        }
        return false;
    }

    string avisoIa = "";
    static string Ult(string k) => k.Length > 4 ? k.Substring(k.Length - 4) : "";

    bool Boton(Rect r, string texto, Color c, int tam = 18)
    {
        bool encima = r.Contains(Event.current.mousePosition);
        Rect(r, encima ? Color.Lerp(c, Color.white, 0.2f) : c, 10);
        Texto(r, texto, tam, Color.white, TextAnchor.MiddleCenter);
        bool clic = GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (clic) Sonidos.I?.Pop();
        return clic;
    }

    void Rect(Rect r, Color c, float radio) =>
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

// Fuentes de Windows para el menú. Unity 6 no carga "Arial Black" del sistema, así que los títulos
// usan Segoe UI en negritas (Texto() pone la negrita cuando la fuente es Titulo).
public static class Fuentes
{
    static Font titulo, texto;
    public static Font Titulo => titulo ? titulo : titulo = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 32);
    public static Font Texto => texto ? texto : texto = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 18);
}
