// El estilo de la interfaz de Flores y Plomería: como cartel de cantina / telenovela.
// Tarjetas color crema con contorno de tinta y sombra dura (nada de cajas negras transparentes),
// tipografía condensada (Bahnschrift, la de los letreros de Windows) y teclas dibujadas como teclas.
// Todos los dibujos usan coordenadas virtuales de 720 de alto (el que llama pone GUI.matrix).
using UnityEngine;

public static class Estilo
{
    // ---- Paleta ----
    public static readonly Color Crema = new Color(0.97f, 0.92f, 0.82f);
    public static readonly Color CremaOscura = new Color(0.9f, 0.82f, 0.68f);
    public static readonly Color Tinta = new Color(0.12f, 0.07f, 0.1f);
    public static readonly Color Rojo = new Color(0.86f, 0.14f, 0.24f);
    public static readonly Color Rosa = new Color(1f, 0.42f, 0.6f);
    public static readonly Color Turquesa = new Color(0.1f, 0.6f, 0.55f);
    public static readonly Color Mostaza = new Color(0.98f, 0.72f, 0.1f);
    public static readonly Color Morado = new Color(0.45f, 0.22f, 0.6f);
    public static readonly Color Vino = new Color(0.36f, 0.06f, 0.16f);
    public static readonly Color Verde = new Color(0.3f, 0.65f, 0.3f);

    static Texture2D blanco;
    public static Texture2D Blanco
    {
        get
        {
            if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
            return blanco;
        }
    }

    static Font titulo, cuerpo;
    static GUIStyle estilo;

    public static Font Titulo => titulo ? titulo : (titulo = FuentesPropias ? Propia("Inter-SemiBold") : Fuente("Bahnschrift", "Arial Narrow", "Arial"));
    public static Font Cuerpo => cuerpo ? cuerpo : (cuerpo = FuentesPropias ? Propia("Inter-Regular") : Fuente("Segoe UI", "Arial"));

    // Bahnschrift y Segoe UI vienen con Windows; Android y iPhone no las tienen y ponían otra fuente
    // (con otro ancho y sin algunos símbolos). Ahí se usa Inter, que va dentro del juego
    // (Assets/Resources/Fuentes, licencia OFL). Para verlo en la PC: -wingmen-fuentes
    static int propias = -1;
    public static bool FuentesPropias
    {
        get
        {
            if (propias < 0)
            {
                bool windows = Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;
                propias = !windows || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-fuentes") >= 0 ? 1 : 0;
            }
            return propias == 1;
        }
    }
    static Font Propia(string n)
    {
        var f = Resources.Load<Font>("Fuentes/" + n);
        if (!f) Debug.LogWarning("WINGMEN: no encontré la fuente " + n);
        return f ? f : GUI.skin.font;
    }

    // Inter es más ancha que las de Windows: se escala para que todo quepa en el mismo lugar
    public const float EscalaTitulo = 1f, EscalaCuerpo = 0.93f;   // medido con -wingmen-medir-fuentes: títulos 1.055, cuerpo 0.929
    public static int Tam(int tam, bool esTitulo) => FuentesPropias ? Mathf.Max(8, Mathf.RoundToInt(tam * (esTitulo ? EscalaTitulo : EscalaCuerpo))) : tam;
    // Inter SemiBold ya es gruesa: sin negrita falsa encima
    static FontStyle Negrita(bool esTitulo) => esTitulo && !FuentesPropias ? FontStyle.Bold : FontStyle.Normal;

    // Símbolos que Inter no tiene → uno parecido que sí tiene
    static readonly (string de, string a)[] Cambios = { ("▶", "►"), ("✕", "×"), ("⚑", "◆"), ("☺", "!"), ("✎", "…"), ("♫", "★"), ("☎", "✓"), ("▒", "•"), ("🔒 ", "") };
    public static string Glifos(string t)
    {
        if (!FuentesPropias || string.IsNullOrEmpty(t)) return t;
        foreach (var (de, a) in Cambios) if (t.Contains(de)) t = t.Replace(de, a);
        return t;
    }

    static bool medido;
    static void MedirFuentes()
    {
        medido = true;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-medir-fuentes") < 0) return;
        var muestras = new[] { "Flores y Plomería", "MANEJANDO LA VAN", "Química · Paciencia · Sospecha", "¿Qué música escuchas? Puro reguetón viejito, sin pena.", "Tienda y personaje", "Unirme con código", "Lo que esté de moda, no me complico." };
        var os = new[] { Fuente("Bahnschrift", "Arial Narrow", "Arial"), Fuente("Segoe UI", "Arial") };
        var inter = new[] { Propia("Inter-SemiBold"), Propia("Inter-Regular") };
        for (int k = 0; k < 2; k++)
        {
            float a = 0, b = 0, ha = 0, hb = 0;
            foreach (var m in muestras)
            {
                var s = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = false };
                s.font = os[k]; s.fontStyle = k == 0 ? FontStyle.Bold : FontStyle.Normal; var va = s.CalcSize(new GUIContent(m));
                s.font = inter[k]; s.fontStyle = FontStyle.Normal; var vb = s.CalcSize(new GUIContent(m));
                a += va.x; b += vb.x; ha += va.y; hb += vb.y;
            }
            Debug.Log($"WINGMEN-FUENTES: {(k == 0 ? "títulos" : "cuerpo")} Windows/Inter ancho = {a / b:0.000} · alto = {ha / hb:0.000}");
        }
    }

    static Font Fuente(params string[] nombres)
    {
        try
        {
            var l = new System.Collections.Generic.List<string>(nombres) { "Segoe UI Symbol", "Segoe UI Emoji" };
            var f = Font.CreateDynamicFontFromOSFont(l.ToArray(), 32);
            if (f) return f;
        }
        catch { }
        return GUI.skin.font;
    }

    static GUIStyle E
    {
        get
        {
            if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true, clipping = TextClipping.Overflow };
            if (!medido) MedirFuentes();
            // Las pantallas que no usan Estilo dibujan con la fuente de la piel: en el celular también Inter
            if (FuentesPropias && GUI.skin.font != Cuerpo) GUI.skin.font = Cuerpo;
            return estilo;
        }
    }

    // ================= DIBUJO =================
    public static void Rect(Rect r, Color c, float radio = 0, float borde = 0)
    {
        GUI.DrawTexture(r, Blanco, ScaleMode.StretchToFill, true, 0, c, borde, radio);
    }

    // Tarjeta: sombra dura, relleno y contorno de tinta
    public static void Tarjeta(Rect r, Color relleno, float radio = 8, float sombra = 5, float borde = 2.5f)
    {
        if (sombra > 0) Rect(new Rect(r.x + sombra, r.y + sombra, r.width, r.height), new Color(Tinta.r, Tinta.g, Tinta.b, 0.85f * relleno.a), radio);
        Rect(r, new Color(relleno.r, relleno.g, relleno.b, Mathf.Max(relleno.a, 0.0f)), radio);
        if (borde > 0) Rect(r, new Color(Tinta.r, Tinta.g, Tinta.b, relleno.a), radio, borde);
    }

    public static void Texto(Rect r, string t, int tam, Color c, TextAnchor ancla = TextAnchor.UpperLeft, bool esTitulo = false)
    {
        var e = E;
        e.font = esTitulo ? Titulo : Cuerpo;
        e.fontSize = Tam(tam, esTitulo);
        e.fontStyle = Negrita(esTitulo);
        e.alignment = ancla;
        e.normal.textColor = c;
        GUI.Label(r, Glifos(t), e);
    }

    public static float Ancho(string t, int tam, bool esTitulo = false)
    {
        var e = E;
        e.font = esTitulo ? Titulo : Cuerpo; e.fontSize = Tam(tam, esTitulo); e.fontStyle = Negrita(esTitulo);
        bool wrap = e.wordWrap; e.wordWrap = false;
        float w = e.CalcSize(new GUIContent(Glifos(t))).x;
        e.wordWrap = wrap;
        return w;
    }

    public static float Alto(string t, int tam, float ancho, bool esTitulo = false)
    {
        var e = E;
        e.font = esTitulo ? Titulo : Cuerpo; e.fontSize = Tam(tam, esTitulo); e.fontStyle = Negrita(esTitulo);
        return e.CalcHeight(new GUIContent(Glifos(t)), ancho);
    }

    // Una tecla dibujada (se hunde cuando 'activa')
    // Clic con el mouse o toque con el dedo sobre r (al apretar, no al soltar). En el celular solo
    // cuenta el dedo: el teléfono además lo convierte en mouse, y así no se apretaría dos veces.
    // Las fichas de controles (WASD, SHIFT, V, F1...) sólo se muestran los primeros segundos de juego
    // o mientras mantienes H. En el celular siempre, porque ahí son los botones.
    static float inicioAyuda = -1f;
    public static bool Ayuda(float segundos = 45f)
    {
        if (Tactil.Activo) return true;
        if (inicioAyuda < 0) inicioAyuda = Time.unscaledTime;
        return Time.unscaledTime - inicioAyuda < segundos || Input.GetKey(KeyCode.H);
    }

    public static bool Clic(Rect r)
    {
        var e = Event.current;
        if (Tactil.Activo)
        {
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) e.Use();
            return Tactil.Tocado(r);
        }
        if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition)) return false;
        e.Use(); return true;
    }

    public static float Tecla(float x, float y, string tecla, bool resaltada = false, float alto = 26)
    {
        float w = Mathf.Max(alto, Ancho(tecla, 14, true) + 14);
        var r = new Rect(x, y, w, alto);
        Rect(new Rect(r.x, r.y + 3, r.width, r.height), Tinta, 5);
        Rect(r, resaltada ? Mostaza : Crema, 5);
        Rect(r, Tinta, 5, 2f);
        Texto(r, tecla, 14, Tinta, TextAnchor.MiddleCenter, true);
        Tactil.Zona(r, tecla);
        return w;
    }

    // Tecla + lo que hace (una "ficha" de controles). Regresa el ancho total.
    public static float Ficha(float x, float y, string tecla, string accion, bool resaltada = false, bool aLaDerecha = false)
    {
        if (Tactil.Activo && !EsNumero(tecla))
        {
            // En el celular no se dibuja la tecla (ahí se toca): sólo la pastilla con lo que hace
            float w = Ancho(accion, 15, true) + 32, h = 30;
            if (aLaDerecha) x -= w;
            var r = new Rect(x, y - 3, w, h);
            Rect(new Rect(r.x, r.y + 2, r.width, r.height), new Color(0, 0, 0, 0.22f), h / 2);
            Rect(r, resaltada ? new Color(Vino.r, Vino.g, Vino.b, 0.95f) : new Color(1f, 0.98f, 0.95f, 0.93f), h / 2);
            Texto(r, accion, 15, resaltada ? Mostaza : Tinta, TextAnchor.MiddleCenter, true);
            Tactil.Zona(r, tecla);
            return w;
        }
        float wTexto = Ancho(accion, 14, true) + 18;
        float wTecla = Mathf.Max(26, Ancho(tecla, 14, true) + 14);
        float total = wTecla + 6 + wTexto;
        if (aLaDerecha) x -= total;
        var fondo = new Rect(x + wTecla - 6, y + 1, wTexto + 12, 24);
        Rect(fondo, resaltada ? new Color(Vino.r, Vino.g, Vino.b, 0.92f) : new Color(Tinta.r, Tinta.g, Tinta.b, 0.72f), 12);
        Texto(new Rect(fondo.x + 12, fondo.y, wTexto, 24), accion, 14, resaltada ? Mostaza : Crema, TextAnchor.MiddleLeft, true);
        Tecla(x, y, tecla, resaltada);
        Tactil.Zona(fondo, tecla);   // en el celular también se puede tocar el texto, no solo la tecla
        return total;
    }

    static bool EsNumero(string t) => t.Length > 0 && char.IsDigit(t[0]);

    // Texto con instrucciones de teclado; en el celular, la versión sin teclas (ahí todo se toca)
    public static string T(string teclado, string tactil) => Tactil.Activo ? tactil : teclado;

    // Consejos y avisos escritos para teclado: en el celular se quitan las teclas (ahí todo es tocar un botón)
    public static string SinTeclas(string t)
    {
        if (!Tactil.Activo || string.IsNullOrEmpty(t)) return t;
        t = t.Replace("con WASD", "con el joystick").Replace("Mantén TAB para verlo", "Tócalo para verlo")
             .Replace("con las flechas", "deslizando el dedo").Replace("presiona E", "toca el botón").Replace("con 1-4", "tocando una respuesta");
        return System.Text.RegularExpressions.Regex.Replace(t, @" con (E|F|I|M|B|L|ESPACIO|ENTER|TAB|SHIFT)\b", " con su botón");
    }

    // Acción que se puede hacer (lo que antes era "E  texto" en negro): pastilla clara, chiquita y sin la tecla.
    // cx = centro. En el celular la pastilla misma se toca (manda la E).
    public static Rect Accion(float cx, float y, string texto, bool flotante = false)
    {
        int tam = flotante ? 13 : 14;
        float w = Ancho(texto, tam, true) + (flotante ? 30 : 36), h = flotante ? 24 : 28;
        var r = new Rect(cx - w / 2, y, w, h);
        Rect(new Rect(r.x, r.y + 2, r.width, r.height), new Color(0, 0, 0, 0.18f), h / 2);
        Rect(r, new Color(1f, 0.98f, 0.95f, 0.93f), h / 2);
        float d = flotante ? 6 : 7;
        Rect(new Rect(r.x + 10, r.y + h / 2 - d / 2, d, d), Rosa, d / 2);
        Texto(new Rect(r.x + 10 + d + 5, r.y, w - 20 - d, h), texto, tam, Tinta, TextAnchor.MiddleLeft, true);
        if (flotante)   // piquito hacia abajo, como globo
            Rect(new Rect(cx - 3, r.yMax - 1, 6, 5), new Color(1f, 0.98f, 0.95f, 0.93f), 1);
        Tactil.Zona(r, "E");
        return r;
    }

    // Icono de micrófono (Material Icons, Apache 2.0) en un círculo: se llena de verde de abajo hacia arriba con la voz;
    // apagado, el icono tachado en rojo. (cx, cy) = centro. Devuelve el rectángulo del círculo.
    static Texture2D icoMic, icoMicOff;
    public static Rect Microfono(float cx, float cy, float nivel, bool apagado, bool problema = false)
    {
        if (!icoMic) { icoMic = Resources.Load<Texture2D>("Iconos/mic"); icoMicOff = Resources.Load<Texture2D>("Iconos/mic_off"); }
        const float R = 26;
        var c = new Rect(cx - R, cy - R, R * 2, R * 2);
        Rect(new Rect(c.x, c.y + 2, c.width, c.height), new Color(0, 0, 0, 0.22f), R);
        Rect(c, new Color(1f, 0.98f, 0.95f, 0.95f), R);
        var ico = new Rect(cx - 17, cy - 17, 34, 34);
        if (apagado || problema)
        {
            if (icoMicOff) GUI.DrawTexture(ico, icoMicOff, ScaleMode.ScaleToFit, true, 0, Rojo, 0, 0);
            return c;
        }
        if (!icoMic) return c;
        GUI.DrawTexture(ico, icoMic, ScaleMode.ScaleToFit, true, 0, new Color(0.55f, 0.48f, 0.52f), 0, 0);
        // Relleno verde: la misma figura, recortada desde abajo según el volumen
        float k = Mathf.Clamp01(nivel);
        if (k > 0.02f)
        {
            // la cápsula ocupa de 0.08 a 0.62 del alto del icono: el relleno va de 0.62 hacia arriba
            float frac = Mathf.Lerp(0.38f, 0.92f, k);
            var antes = GUI.color;
            GUI.color = new Color(0.18f, 0.72f, 0.36f);
            GUI.DrawTextureWithTexCoords(new Rect(ico.x, ico.yMax - ico.height * frac, ico.width, ico.height * frac), icoMic, new Rect(0, 0, 1, frac));
            GUI.color = antes;
        }
        return c;
    }

    // HUD compacto: la tarjeta de la cita y las metas se pliegan a una tira de iconos (se guarda entre partidas)
    static int compacto = -1;
    public static bool Compacto
    {
        get { if (compacto < 0) compacto = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-compacto") >= 0 ? 1 : PlayerPrefs.GetInt("hud_compacto", 0); return compacto == 1; }
        set { compacto = value ? 1 : 0; PlayerPrefs.SetInt("hud_compacto", compacto); }
    }
    // Botoncito redondo para plegar / desplegar
    public static bool BotonPlegar(Rect r, bool oscuro = false)
    {
        bool sobre = r.Contains(Event.current.mousePosition);
        Rect(r, oscuro ? new Color(1, 1, 1, sobre ? 0.3f : 0.16f) : new Color(0, 0, 0, sobre ? 0.14f : 0.07f), r.width / 2);
        var c = oscuro ? Crema : Tinta;
        Rect(new Rect(r.center.x - 5, r.center.y - 1, 10, 2), c, 1);
        if (Compacto) Rect(new Rect(r.center.x - 1, r.center.y - 5, 2, 10), c, 1);
        if (Clic(r)) { Compacto = !Compacto; return true; }
        return false;
    }
    // Un dato en la tira compacta: puntito de color, valor
    public static float DatoCompacto(float x, float y, Color c, string valor, string icono = null)
    {
        // icono: "♥" se dibuja grande; letras (P, S, RF) chiquitas y en color
        bool corazon = icono == "♥";
        float wi = icono == null ? 16 : corazon ? 18 : Ancho(icono, 11, true) + 4;
        float w = AnchoDato(valor, icono);
        if (icono == null) Rect(new Rect(x + 8, y + 10, 10, 10), c, 5);
        else Texto(new Rect(x + 6, y, wi, 30), icono, corazon ? 15 : 11, c, TextAnchor.MiddleCenter, true);
        Texto(new Rect(x + 8 + wi, y, w, 30), valor, 14, Tinta, TextAnchor.MiddleLeft, true);
        return w;
    }
    public static float AnchoDato(string valor, string icono) =>
        (icono == null ? 16 : icono == "♥" ? 18 : Ancho(icono, 11, true) + 4) + Ancho(valor, 14, true) + 14;
    // Dónde terminan las metas (arriba a la derecha) para acomodar lo que va debajo
    public static float MetasAbajo { get; private set; }
    static int metasCuadro;
    public static float MetasAbajoAhora => Time.frameCount - metasCuadro <= 2 ? MetasAbajo : 0;

    // Metas del equipo, arriba a la derecha: tarjeta clara con avance (3 rayitas) y cada meta con su palomita redonda
    public static void Metas(float W, string[] textos, bool[] hechas)
    {
        if (textos == null || textos.Length == 0) return;
        const float ancho = 258;
        int ok = 0; for (int i = 0; i < textos.Length; i++) if (hechas != null && i < hechas.Length && hechas[i]) ok++;
        if (Compacto)
        {
            // Pastilla: "METAS 1/3" con sus puntitos y el botón para abrir
            float wc = 150 + textos.Length * 14;
            var p = new Rect(W - wc - 16, 16, wc, 32);
            Rect(new Rect(p.x, p.y + 2, p.width, p.height), new Color(0, 0, 0, 0.18f), 16);
            Rect(p, new Color(1f, 0.98f, 0.95f, 0.93f), 16);
            Texto(new Rect(p.x + 14, p.y, 60, p.height), "METAS", 12, Morado, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < textos.Length; i++)
            {
                bool h = hechas != null && i < hechas.Length && hechas[i];
                var d = new Rect(p.x + 66 + i * 14, p.y + 11, 10, 10);
                Rect(d, h ? Verde : new Color(0.55f, 0.45f, 0.5f), 5, h ? 0 : 1.5f);
            }
            Texto(new Rect(p.x + 70 + textos.Length * 14, p.y, 40, p.height), $"{ok}/{textos.Length}", 12, Tinta, TextAnchor.MiddleLeft, true);
            BotonPlegar(new Rect(p.xMax - 28, p.y + 5, 22, 22));
            MetasAbajo = p.yMax; metasCuadro = Time.frameCount;
            return;
        }
        var altos = new float[textos.Length]; float total = 46;
        for (int i = 0; i < textos.Length; i++) { altos[i] = Mathf.Max(24, Alto(textos[i], 13, ancho - 52) + 6); total += altos[i]; }
        var r = new Rect(W - ancho - 16, 16, ancho, total + 6);
        MetasAbajo = r.yMax; metasCuadro = Time.frameCount;
        Rect(new Rect(r.x, r.y + 3, r.width, r.height), new Color(0, 0, 0, 0.2f), 14);
        Rect(r, new Color(1f, 0.98f, 0.95f, 0.94f), 14);
        Texto(new Rect(r.x + 16, r.y + 10, 150, 18), "METAS", 12, Morado, TextAnchor.MiddleLeft, true);
        BotonPlegar(new Rect(r.xMax - 32, r.y + 8, 22, 22));
        Texto(new Rect(r.xMax - 96, r.y + 10, 54, 18), $"{ok}/{textos.Length}", 12, ok == textos.Length ? Verde : new Color(0.5f, 0.42f, 0.46f), TextAnchor.MiddleRight, true);
        // Avance en rayitas
        float seg = (r.width - 32 - (textos.Length - 1) * 4) / textos.Length;
        for (int i = 0; i < textos.Length; i++)
            Rect(new Rect(r.x + 16 + i * (seg + 4), r.y + 32, seg, 4), i < ok ? Verde : new Color(0, 0, 0, 0.1f), 2);
        float y = r.y + 44;
        for (int i = 0; i < textos.Length; i++)
        {
            bool h = hechas != null && i < hechas.Length && hechas[i];
            var c = new Rect(r.x + 16, y + altos[i] / 2 - 8, 16, 16);
            if (h) { Rect(c, Verde, 8); Texto(c, "✓", 11, Color.white, TextAnchor.MiddleCenter, true); }
            else Rect(c, new Color(0.55f, 0.45f, 0.5f), 8, 1.5f);
            Texto(new Rect(r.x + 40, y, r.width - 52, altos[i]), textos[i], 13, h ? new Color(0.45f, 0.5f, 0.45f) : Tinta, TextAnchor.MiddleLeft, !h);
            y += altos[i];
        }
    }

    // Pastilla de color con texto (etiquetas, nombres)
    public static float Etiqueta(float x, float y, string t, Color fondo, Color texto, int tam = 14)
    {
        float w = Ancho(t, tam, true) + 20;
        var r = new Rect(x, y, w, tam + 12);
        Rect(new Rect(r.x + 3, r.y + 3, r.width, r.height), Tinta, r.height / 2);
        Rect(r, fondo, r.height / 2);
        Rect(r, Tinta, r.height / 2, 2f);
        Texto(r, t, tam, texto, TextAnchor.MiddleCenter, true);
        return w;
    }

    // Barra por segmentos (como foquitos de marquesina)
    public static void Segmentos(Rect r, float frac, Color lleno, int n = 12)
    {
        Rect(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Tinta, 4);
        float g = 2f, w = (r.width - g * (n - 1)) / n;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Clamp01(frac * n - i);
            var s = new Rect(r.x + i * (w + g), r.y, w, r.height);
            Rect(s, new Color(1, 1, 1, 0.12f), 2);
            if (a > 0) Rect(new Rect(s.x, s.y, s.width * a, s.height), lleno, 2);
        }
    }

    public static Color Mezclar(Color a, Color b, float t) => Color.Lerp(a, b, t);
}
