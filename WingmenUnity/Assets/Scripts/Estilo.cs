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
