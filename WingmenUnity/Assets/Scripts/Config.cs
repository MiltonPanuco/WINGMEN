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
        Calidad = PlayerPrefs.GetInt("cfg_calidad", Application.isMobilePlatform ? 0 : 1);
        GananciaMicro = PlayerPrefs.GetFloat("cfg_ganancia", 1.5f);
        Subtitulos = PlayerPrefs.GetInt("cfg_subs", 1) == 1;
        VozReal = PlayerPrefs.GetInt("cfg_vozreal", 1) == 1;
        Nombre = PlayerPrefs.GetString("cfg_nombre", "");
        if (Nombre == "") { Nombre = "Jugador " + Random.Range(10, 100); PlayerPrefs.SetString("cfg_nombre", Nombre); }
        var args = System.Environment.GetCommandLineArgs();   // pruebas: -wingmen-nombre Beto (no se guarda)
        int iN = System.Array.IndexOf(args, "-wingmen-nombre");
        if (iN >= 0 && iN + 1 < args.Length) Nombre = args[iN + 1];
        AplicarAudio();
        AplicarCalidad();
        if (!Application.isEditor) AplicarPantalla();
    }

    public static void Restablecer()
    {
        foreach (var k in new[] { "cfg_general", "cfg_musica", "cfg_efectos", "cfg_sensibilidad", "cfg_completa", "cfg_calidad", "cfg_ganancia", "cfg_subs", "cfg_vozreal" })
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
    // Micrófono elegido. null = el predeterminado de Windows (antes se usaba el primero de la lista,
    // que muchas veces es "Mezcla estéreo" o un micrófono virtual y no capta nada).
    public static string Microfono
    {
        get
        {
            var d = Microphone.devices;
            if (d.Length == 0) return null;
            var n = PlayerPrefs.GetString("cfg_micro", "");
            return System.Array.IndexOf(d, n) >= 0 ? n : null;
        }
    }
    public static bool HayMicro => Microphone.devices.Length > 0;
    public static string NombreMicro => !HayMicro ? "No hay micrófono" : Microfono ?? "El de Windows (predeterminado)";
    public static event System.Action MicroCambiado;
    // Recorre: predeterminado → cada micrófono → predeterminado
    public static void SiguienteMicro()
    {
        var d = Microphone.devices;
        if (d.Length == 0) return;
        int i = Microfono == null ? 0 : System.Array.IndexOf(d, Microfono) + 1;
        PlayerPrefs.SetString("cfg_micro", i < d.Length ? d[i] : "");
        MicroCambiado?.Invoke();
    }
    // Ganancia del micrófono (para micros bajitos) y subtítulos
    public static float GananciaMicro { get; private set; } = 1.5f;
    public static void SetGanancia(float v) { GananciaMicro = v; PlayerPrefs.SetFloat("cfg_ganancia", v); }
    public static bool Subtitulos { get; private set; } = true;
    public static void SetSubtitulos(bool v) { Subtitulos = v; PlayerPrefs.SetInt("cfg_subs", v ? 1 : 0); }
    // Voz de la cita: la de Windows (true) o el balbuceo de siempre (false)
    public static bool VozReal { get; private set; } = true;
    // Cómo te ven los demás en la sala
    public static string Nombre { get; private set; } = "Jugador";
    public static void SetNombre(string v) { v = (v ?? "").Replace("|", "").Trim(); if (v.Length > 16) v = v.Substring(0, 16); if (v == "") return; Nombre = v; PlayerPrefs.SetString("cfg_nombre", v); }
    public static void SetVozReal(bool v) { VozReal = v; PlayerPrefs.SetInt("cfg_vozreal", v ? 1 : 0); }

    public static void SetCalidad(int v) { Calidad = (v + 3) % 3; PlayerPrefs.SetInt("cfg_calidad", Calidad); AplicarCalidad(); }

    static void AplicarAudio() => AudioListener.volume = General;

    static void AplicarCalidad()
    {
        int i = System.Array.IndexOf(QualitySettings.names, NivelesUnity[Mathf.Clamp(Calidad, 0, 2)]);
        if (i >= 0) QualitySettings.SetQualityLevel(i, true);

        // Sin sincronía vertical: con ella, cuando el juego baja de 60 se va a 30 de golpe y se siente "pegado".
        // En su lugar, un tope a la frecuencia de la pantalla.
        QualitySettings.vSyncCount = 0;
        int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        Application.targetFrameRate = Application.isMobilePlatform ? 60 : Mathf.Clamp(hz, 60, 144);

        // Los tres niveles comparten el mismo asset de URP: lo caro (antialias, resolución, sombras, luces) se ajusta aquí
        if (Application.isEditor) return;
        if (!(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp)) return;
        bool movil = Application.isMobilePlatform;
        switch (Mathf.Clamp(Calidad, 0, 2))
        {
            case 0: urp.msaaSampleCount = 1; urp.renderScale = movil ? 0.7f : 0.85f; urp.shadowDistance = movil ? 12f : 18f; urp.maxAdditionalLightsCount = 4; break;
            case 1: urp.msaaSampleCount = movil ? 1 : 2; urp.renderScale = movil ? 0.8f : 1f; urp.shadowDistance = movil ? 18f : 26f; urp.maxAdditionalLightsCount = 6; break;
            default: urp.msaaSampleCount = movil ? 2 : 4; urp.renderScale = movil ? 0.9f : 1f; urp.shadowDistance = movil ? 22f : 35f; urp.maxAdditionalLightsCount = 8; break;
        }
        Debug.Log($"WINGMEN-CALIDAD: {NombresCalidad[Mathf.Clamp(Calidad, 0, 2)]} · msaa {urp.msaaSampleCount} · escala {urp.renderScale} · sombras {urp.shadowDistance} m · tope {Application.targetFrameRate} fps");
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

    public static int PestanaInicial;
    public void Abrir()
    {
        if (abierto) return;
        abierto = true;
        pestana = PestanaInicial;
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
        if (Teclas.Abajo(KeyCode.F1) && enPartida) { if (abierto) Cerrar(); else Abrir(); }
        if (abierto && Teclas.Abajo(KeyCode.Escape)) Cerrar();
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

        Ui.Velo(W, H, 0.7f);
        var p = new Rect(W / 2 - 330, H / 2 - 344, 660, 688);
        if (Ui.Panel(p, "Configuración", null, true)) { Cerrar(); return; }

        float y = p.y + 84, x = p.x + 40, ancho = p.width - 80;
        float v;
        // Pestañas
        string[] pest = { "General", "Micrófono y voz", "Controles", "Privacidad" };
        pestana = Ui.Pestanas(new Rect(x, y, ancho, 40), pest, pestana);
        y += 58;

        if (pestana == 0)
        {
            if (Deslizador(0, new Rect(x, y, ancho, 44), "Volumen general", Config.General, 0, 1, out v, true)) Config.SetGeneral(v);
            y += 54;
            if (Deslizador(1, new Rect(x, y, ancho, 44), "Música", Config.Musica, 0, 1, out v, true)) Config.SetMusica(v);
            y += 54;
            if (Deslizador(2, new Rect(x, y, ancho, 44), "Efectos y voces", Config.Efectos, 0, 1, out v, true)) Config.SetEfectos(v);
            y += 54;
            if (Deslizador(3, new Rect(x, y, ancho, 44), "Sensibilidad del mouse", Config.Sensibilidad, 0.5f, 5f, out v, false)) Config.SetSensibilidad(v);
            y += 66;
            Fila(ref y, x, ancho, "Pantalla completa", Config.PantallaCompleta, Config.SetPantallaCompleta);
            Texto(new Rect(x, y, 260, 40), "Calidad gráfica", 18, Color.white, TextAnchor.MiddleLeft);
            if (Boton(new Rect(x + ancho - 200, y, 40, 40), "‹", new Color(1, 1, 1, 0.12f))) Config.SetCalidad(Config.Calidad - 1);
            Texto(new Rect(x + ancho - 160, y, 120, 40), Config.NombresCalidad[Config.Calidad], 18, Color.white, TextAnchor.MiddleCenter);
            if (Boton(new Rect(x + ancho - 40, y, 40, 40), "›", new Color(1, 1, 1, 0.12f))) Config.SetCalidad(Config.Calidad + 1);
            y += 52;
            Fila(ref y, x, ancho, "Subtítulos", Config.Subtitulos, Config.SetSubtitulos);
            Texto(new Rect(x, y, 260, 40), "Tu nombre", 18, Color.white, TextAnchor.MiddleLeft);
            var estiloCampo = new GUIStyle(GUI.skin.textField) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
            estiloCampo.normal.textColor = estiloCampo.focused.textColor = Estilo.Tinta;
            estiloCampo.normal.background = estiloCampo.focused.background = estiloCampo.hover.background = Estilo.Blanco;
            string n = GUI.TextField(new Rect(x + ancho - 260, y, 260, 40), Config.Nombre, 16, estiloCampo);
            if (n != Config.Nombre) Config.SetNombre(n);
            y += 50;
        }
        else if (pestana == 1)
        {
            // Micrófono: cuál, cuánto se oye (barra en vivo) y qué falla
            Texto(new Rect(x, y, 200, 40), "Micrófono", 18, Color.white, TextAnchor.MiddleLeft);
            var mic = Config.NombreMicro;
            if (mic.Length > 34) mic = mic.Substring(0, 33) + "…";
            if (Boton(new Rect(x + 150, y, ancho - 150, 40), mic + "   ›", new Color(1, 1, 1, 0.12f), 15)) Config.SiguienteMicro();
            y += 50;
            float nivel = Voz.I ? Mathf.Clamp01(Voz.I.Nivel * 12f) : 0;
            Texto(new Rect(x, y, 200, 26), "Habla para probar:", 15, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft);
            var barra = new Rect(x + 150, y + 6, ancho - 260, 16);
            Rect(barra, new Color(0.12f, 0.07f, 0.1f, 0.12f), 8);
            Rect(new Rect(barra.x, barra.y, barra.width * nivel, barra.height), nivel > 0.15f ? new Color(0.3f, 0.85f, 0.45f) : new Color(0.6f, 0.6f, 0.6f), 8);
            Rect(new Rect(barra.x + barra.width * 0.144f, barra.y - 3, 2, barra.height + 6), new Color(1, 0.8f, 0.3f), 0);  // umbral para "hablando"
            if (Boton(new Rect(x + ancho - 100, y - 4, 100, 34), "Reintentar", new Color(1, 1, 1, 0.12f), 14)) Voz.I?.Reintentar();
            y += 34;
            string prob = Voz.I == null ? "" : Voz.I.Problema;
            Texto(new Rect(x, y, ancho, 50), string.IsNullOrEmpty(prob)
                  ? (nivel > 0.15f ? "<color=#8CF0A0>¡Te escucho!</color>" : "Si la barra no se mueve al hablar, sube la ganancia o cambia de micrófono.")
                  : "<color=#FF9CA8>" + prob + "</color>", 13, new Color(1, 1, 1, 0.6f), TextAnchor.UpperLeft);
            y += 52;
            if (Deslizador(4, new Rect(x, y, ancho, 44), "Ganancia del micrófono", Config.GananciaMicro, 0.5f, 6f, out v, false)) Config.SetGanancia(v);
            y += 62;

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
                       : IaCita.ClaveDeEntorno ? "Usando ANTHROPIC_API_KEY"
                       : IaCita.HayServidor ? "Usando el servidor del juego" : "Sin clave: preguntas clásicas";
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
            y += 44;
            // Voz de ella: real (Windows) o balbuceo
            Texto(new Rect(x, y, 200, 40), "Voz de ella", 18, Color.white, TextAnchor.MiddleLeft);
            bool hayVoz = VozElla.NombreVoz != "";
            if (Boton(new Rect(x + ancho - 300, y, 146, 40), "Voz real", Config.VozReal && hayVoz ? new Color(0.2f, 0.6f, 0.35f) : new Color(1, 1, 1, 0.1f), 16) && hayVoz) Config.SetVozReal(true);
            if (Boton(new Rect(x + ancho - 148, y, 148, 40), "Balbuceo", !Config.VozReal || !hayVoz ? new Color(0.2f, 0.6f, 0.35f) : new Color(1, 1, 1, 0.1f), 16)) Config.SetVozReal(false);
            y += 44;
            Texto(new Rect(x, y, ancho, 34), hayVoz ? "Voz de Windows: " + VozElla.Estado + ". Cada cita suena distinta (tono y rapidez)."
                  : "Sin voz real: " + VozElla.Estado + ". Instala \"Español (México)\" en Windows › Hora e idioma › Voz.", 13, new Color(1, 1, 1, 0.55f), TextAnchor.UpperLeft);
        }
        else if (pestana == 3)
        {
            // Qué sale de tu computadora y qué no
            Texto(new Rect(x, y, ancho, 30), "<b>Qué sale de tu computadora</b>", 17, new Color(1f, 0.8f, 0.9f), TextAnchor.MiddleLeft);
            y += 32;
            string priv =
                "• <b>Tu voz</b> se convierte en texto aquí mismo (Whisper, en tu PC). No se graba ni se sube a ningún lado.\n" +
                "• <b>Con tus amigos</b>, el audio del micrófono y la partida viajan directo entre sus PCs (o por Unity Relay si usan código de sala).\n" +
                "• <b>Ella con IA</b> (solo si pegas una clave): lo que le dices o escribes en la cita y los datos de la cita se mandan a Anthropic (Claude) para que conteste. Sin clave no se manda nada.\n" +
                "• <b>La voz de ella</b> la hace Windows en tu PC. Sin internet.\n" +
                "• El juego no tiene anuncios ni rastreo propio. Tu progreso y opciones se guardan solo en esta PC.";
            float hp = Estilo.Alto(priv, 14, ancho) + 6;
            Texto(new Rect(x, y, ancho, hp), priv, 14, Color.white, TextAnchor.UpperLeft);
            y += hp + 10;

            // Registro para reportar errores: se copia al escritorio, tú decides a quién mandarlo
            Texto(new Rect(x, y, ancho, 30), "<b>¿Algo falló?</b>", 17, new Color(1f, 0.8f, 0.9f), TextAnchor.MiddleLeft);
            y += 32;
            if (Boton(new Rect(x, y, 300, 42), "Copiar registro al escritorio", new Color(0.35f, 0.3f, 0.75f), 15)) avisoIa = Registro.CopiarAlEscritorio();
            if (Boton(new Rect(x + 310, y, ancho - 310, 42), "Licencias y créditos", new Color(1, 1, 1, 0.12f), 15)) Registro.AbrirLicencias();
            y += 48;
            Texto(new Rect(x, y, ancho, 40), string.IsNullOrEmpty(avisoIa) ? "Copia el registro y mándaselo a quien hizo el juego junto con lo que pasó. Tu clave de IA nunca aparece en él."
                  : avisoIa, 13, new Color(1, 1, 1, 0.6f), TextAnchor.UpperLeft);
        }
        else
        {
            Texto(new Rect(x, y, ancho, 30), "<b>Teclado y mouse</b>", 17, new Color(1f, 0.8f, 0.9f), TextAnchor.MiddleLeft);
            y += 30;
            Texto(new Rect(x, y, ancho, 120), "WASD caminar · SHIFT correr · E usar · V micrófono · TAB celular\nENTER decir algo · M carta · I iniciativa · B baño · ESC pausa · F1 opciones", 14, Color.white, TextAnchor.UpperLeft);
            y += 70;
            Texto(new Rect(x, y, ancho, 30), "<b>Control de Xbox</b>  " + (Mando.Conectado ? "<color=#8CF0A0>conectado</color>" : "<color=#FFFFFF88>no detectado</color>"), 17, new Color(1f, 0.8f, 0.9f), TextAnchor.MiddleLeft);
            y += 30;
            Texto(new Rect(x, y, ancho, 100), "Caminando: stick izq. caminar · stick der. mirar · L3 correr · A usar · cruceta ↑ micrófono\nEn la mesa: A B X Y responder 1-4 · LB carta · RB iniciativa · mantener LT celular · cruceta ← comodín · L3 baño\nEn la van: RT acelerar · LT frenar/reversa · stick girar · B bajarse\nEn menús: el stick mueve el puntero y A hace clic · START pausa · BACK opciones", 13, Color.white, TextAnchor.UpperLeft);
            y += 92;
            PruebaMando(new Rect(x, y, ancho, 150));
        }

        float by = p.yMax - 66;
        if (Boton(new Rect(x, by, 170, 46), "Restablecer", new Color(1, 1, 1, 0.12f), 16)) Config.Restablecer();
        if (Boton(new Rect(x + 180, by, 190, 46), "Repetir tutorial", new Color(1, 1, 1, 0.12f), 16)) { CitaManager.ReiniciarTutorial(); avisoIa = "Listo: el tutorial vuelve a salir."; }
        if (Boton(new Rect(x + ancho - 150, by, 150, 46), "<b>Listo</b>", new Color(0.85f, 0.15f, 0.4f))) Cerrar();
        bool enPartida = Red.I && Red.I.Modo != ModoJuego.Ninguno;
        Estilo.Texto(new Rect(p.x, p.yMax + 6, p.width, 22), enPartida ? "F1 o ESC para cerrar" : "ESC para cerrar", 13,
              new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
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
        Rect(pista, new Color(0.12f, 0.07f, 0.1f, 0.12f), 5);
        Rect(new Rect(pista.x, pista.y, pista.width * t, pista.height), Estilo.Rosa, 5);
        var bolita = new Rect(pista.x + pista.width * t - 11, pista.y - 6, 22, 22);
        Rect(bolita, Color.white, 11);
        GUI.DrawTexture(bolita, blanco, ScaleMode.StretchToFill, true, 0, Estilo.Vino, 2.5f, 11);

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
    int pestana;

    void Fila(ref float y, float x, float ancho, string nombre, bool valor, System.Action<bool> poner)
    {
        Texto(new Rect(x, y, 260, 40), nombre, 18, Color.white, TextAnchor.MiddleLeft);
        if (Boton(new Rect(x + ancho - 200, y, 200, 40), valor ? "Sí" : "No", valor ? new Color(0.2f, 0.6f, 0.35f) : new Color(1, 1, 1, 0.12f)))
            poner(!valor);
        y += 52;
    }
    static string Ult(string k) => k.Length > 4 ? k.Substring(k.Length - 4) : "";

    // Prueba del control: se iluminan los botones y ejes que presionas, y se anota en el log del juego
    // ("WINGMEN-MANDO: ...") para poder corregir el mapeo si el control es de otra marca.
    readonly bool[] botonAntes = new bool[20];
    readonly float[] ejeAntes = new float[10];
    void PruebaMando(Rect r)
    {
        Texto(new Rect(r.x, r.y, r.width, 24), "<b>Prueba del control</b>: presiona cada botón, gatillo y stick una vez", 14, new Color(1f, 0.8f, 0.9f), TextAnchor.MiddleLeft);
        string[] nombres = { "A", "B", "X", "Y", "LB", "RB", "BACK", "START", "L3", "R3" };
        float bx = r.x, by = r.y + 28;
        for (int i = 0; i < 20; i++)
        {
            bool p = Teclas.Mantiene(KeyCode.JoystickButton0 + i);
            if (p && !botonAntes[i]) Debug.Log($"WINGMEN-MANDO: botón {i} ({(i < nombres.Length ? nombres[i] : "?")}) · {string.Join(",", Input.GetJoystickNames())}");
            botonAntes[i] = p;
            if (i >= 12 && !p) continue;   // los botones raros solo se ven si se presionan
            var b = new Rect(bx, by, 52, 26);
            GUI.color = p ? new Color(0.3f, 0.75f, 0.4f) : new Color(0, 0, 0, 0.08f);
            GUI.DrawTexture(b, Texture2D.whiteTexture);
            GUI.color = Color.white;
            Texto(b, i < nombres.Length ? nombres[i] : "b" + i, 12, p ? Color.black : Color.white, TextAnchor.MiddleCenter);
            bx += 56;
            if (bx > r.xMax - 56) { bx = r.x; by += 30; }
        }
        by += 34;
        float w = (r.width - 9 * 6) / 10f;
        for (int i = 0; i < Mando.Ejes.Length; i++)
        {
            float v = Mando.LeerEje(Mando.Ejes[i]);
            if (Mathf.Abs(v) > 0.5f && Mathf.Abs(ejeAntes[i]) <= 0.5f) Debug.Log($"WINGMEN-MANDO: eje {Mando.Ejes[i]} = {v:0.00}");
            ejeAntes[i] = v;
            var b = new Rect(r.x + i * (w + 6), by, w, 40);
            GUI.color = new Color(0, 0, 0, 0.07f); GUI.DrawTexture(b, Texture2D.whiteTexture);
            GUI.color = new Color(0.55f, 0.95f, 0.6f);
            float c = b.center.x, largo = v * b.width / 2;
            GUI.DrawTexture(new Rect(Mathf.Min(c, c + largo), b.y + 22, Mathf.Abs(largo), 16), Texture2D.whiteTexture);
            GUI.color = Color.white;
            Texto(new Rect(b.x, b.y, b.width, 20), Mando.Ejes[i].Replace("Mando", ""), 11, Color.white, TextAnchor.MiddleCenter);
        }
    }

    // Botones con el kit (Ui): el color viejo dice qué tipo de botón es
    bool Boton(Rect r, string texto, Color c, int tam = 18)
    {
        texto = texto.Replace("<b>", "").Replace("</b>", "");
        Ui.Tipo t = c.a < 0.5f ? Ui.Tipo.Suave
                  : c.g > 0.5f && c.r < 0.4f ? Ui.Tipo.Exito
                  : c.b > 0.6f && c.r < 0.5f ? Ui.Tipo.Azul
                  : Ui.Tipo.Principal;
        return Ui.Boton(r, texto, t);
    }

    void Rect(Rect r, Color c, float radio) =>
        GUI.DrawTexture(r, blanco, ScaleMode.StretchToFill, true, 0, c, 0, radio);

    void Texto(Rect r, string t, int tam, Color c, TextAnchor a, Font fuente = null)
    {
        if (c.r > 0.9f && c.g > 0.9f && c.b > 0.9f) c = new Color(Estilo.Tinta.r, Estilo.Tinta.g, Estilo.Tinta.b, Mathf.Min(1f, c.a + 0.1f));
        else if (c.r > 0.9f && c.g > 0.7f) c = Estilo.Vino;
        t = t.Replace("#8CF0A0", "#2E8B47").Replace("#FF9CA8", "#C0283F").Replace("#7CFC9A", "#2E8B47").Replace("#FFFFFF88", "#00000088");
        estilo.font = fuente ? fuente : Fuentes.Texto;
        // En el celular Fuentes.Titulo ya es Inter SemiBold (sin negrita falsa) y el tamaño se ajusta a Inter
        estilo.fontStyle = fuente == Fuentes.Titulo && !Estilo.FuentesPropias ? FontStyle.Bold : FontStyle.Normal;
        estilo.fontSize = Estilo.Tam(tam, false);
        estilo.alignment = a;
        estilo.normal.textColor = c;
        GUI.Label(r, Estilo.Glifos(t), estilo);
    }
}

// Fuentes de Windows para el menú. Unity 6 no carga "Arial Black" del sistema, así que los títulos
// usan Segoe UI en negritas (Texto() pone la negrita cuando la fuente es Titulo).
public static class Fuentes
{
    static Font titulo, texto;
    public static Font Titulo => titulo ? titulo : titulo = Estilo.FuentesPropias ? Resources.Load<Font>("Fuentes/Inter-SemiBold") : Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 32);
    public static Font Texto => texto ? texto : texto = Estilo.FuentesPropias ? Resources.Load<Font>("Fuentes/Inter-Regular") : Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 18);
}
