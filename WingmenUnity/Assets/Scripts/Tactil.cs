// Controles táctiles para Android y iPhone.
// - Mitad izquierda: joystick que aparece donde pones el dedo (caminar; en la Van, volante y acelerador).
// - Mitad derecha: arrastra para mirar.
// - Cualquier tecla dibujada en pantalla (las fichas "E Usar", "ESPACIO Pararte", "1", "TAB"...) se puede tocar:
//   Estilo.Tecla/Ficha avisan aquí dónde quedó cada una y el toque cuenta como esa tecla.
// Todo el juego lee el teclado con Teclas.Abajo/Mantiene, que juntan el teclado real con estos toques.
// Para probarlo en la PC: -wingmen-tactil (el mouse hace de dedo).
using System.Collections.Generic;
using UnityEngine;

public static class Teclas
{
    public static bool Abajo(KeyCode k) => Input.GetKeyDown(k) || Tactil.Abajo(k);
    public static bool Mantiene(KeyCode k) => Input.GetKey(k) || Tactil.Mantiene(k);
}

[DefaultExecutionOrder(-1000)]
public class Tactil : MonoBehaviour
{
    public static bool Activo { get; private set; }
    public static Vector2 Mover { get; private set; }      // -1..1
    public static Vector2 Mirar { get; private set; }      // grados de este cuadro
    static bool forzado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        var args = System.Environment.GetCommandLineArgs();
        forzado = System.Array.IndexOf(args, "-wingmen-tactil") >= 0;
        // Pruebas: -wingmen-trazo "t0,t1,x0,y0,x1,y1" (segundos y coordenadas virtuales de 720 de alto); se puede repetir
        for (int i = 0; i + 1 < args.Length; i++)
            if (args[i] == "-wingmen-trazo")
            {
                var p = args[i + 1].Split(',');
                if (p.Length == 6) trazos.Add(new float[] { F(p[0]), F(p[1]), F(p[2]), F(p[3]), F(p[4]), F(p[5]) });
            }
        Activo = Application.isMobilePlatform || forzado;
        if (!Activo) return;
        Input.multiTouchEnabled = true;
        var go = new GameObject("Tactil");
        DontDestroyOnLoad(go);
        go.AddComponent<Tactil>();
        Debug.Log($"WINGMEN-TACTIL: controles táctiles activos ({(forzado ? "prueba con mouse" : Application.platform.ToString())})");
    }

    // ---- Zonas tocables que dibujan las pantallas ----
    struct ZonaT { public Rect r; public KeyCode k; }
    static readonly List<ZonaT> dibujando = new List<ZonaT>(), vigentes = new List<ZonaT>();
    static int cuadroDibujo = -1;

    // r en coordenadas de GUI (con la GUI.matrix puesta); se guarda en pixeles de pantalla
    public static void Zona(Rect r, string tecla)
    {
        if (!Activo || Event.current == null || Event.current.type != EventType.Repaint) return;
        var k = Codigo(tecla);
        if (!k.HasValue) return;
        if (cuadroDibujo != Time.frameCount) { cuadroDibujo = Time.frameCount; dibujando.Clear(); }
        var a = GUIUtility.GUIToScreenPoint(new Vector2(r.xMin, r.yMin));
        var b = GUIUtility.GUIToScreenPoint(new Vector2(r.xMax, r.yMax));
        dibujando.Add(new ZonaT { r = Rect.MinMaxRect(a.x, a.y, b.x, b.y), k = k.Value });
    }

    // ---- Toques libres: un dedo que cae sobre un botón dibujado (Estilo.Clic) ----
    static readonly List<Vector2> toquesNuevos = new List<Vector2>();

    // r en coordenadas de GUI. Cada toque cuenta una sola vez, aunque OnGUI corra varias veces por cuadro.
    public static bool Tocado(Rect r)
    {
        // Solo al dibujar (como las zonas de las fichas): en los otros eventos la conversión no es confiable
        if (!Activo || toquesNuevos.Count == 0 || Event.current == null || Event.current.type != EventType.Repaint) return false;
        var a = GUIUtility.GUIToScreenPoint(new Vector2(r.xMin, r.yMin));
        var b = GUIUtility.GUIToScreenPoint(new Vector2(r.xMax, r.yMax));
        var s = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        for (int i = 0; i < toquesNuevos.Count; i++)
            if (s.Contains(toquesNuevos[i])) { Debug.Log($"WINGMEN-TACTIL: tocaste el botón {s}"); toquesNuevos.RemoveAt(i); return true; }
        return false;
    }

    static KeyCode? Codigo(string t)
    {
        t = t.Trim().ToUpperInvariant();
        switch (t)
        {
            case "ESPACIO": case "SPACE": return KeyCode.Space;
            case "ENTER": return KeyCode.Return;
            case "ESC": return KeyCode.Escape;
            case "TAB": return KeyCode.Tab;
            case "SHIFT": return KeyCode.LeftShift;
            case "F1": return KeyCode.F1;
            case "←": return KeyCode.LeftArrow;
            case "→": return KeyCode.RightArrow;
            case "↑": return KeyCode.UpArrow;
            case "↓": return KeyCode.DownArrow;
        }
        if (t.Length == 1)
        {
            char c = t[0];
            if (c >= '0' && c <= '9') return KeyCode.Alpha0 + (c - '0');
            if (c >= 'A' && c <= 'Z') return KeyCode.A + (c - 'A');
        }
        return null;
    }

    // ---- Estado de los dedos ----
    enum Uso { Nada, Tecla, Joystick, Mirar }
    class Dedo { public Uso uso; public KeyCode k; public Vector2 inicio, antes; }
    static readonly Dictionary<int, Dedo> dedos = new Dictionary<int, Dedo>();
    static readonly HashSet<KeyCode> abajo = new HashSet<KeyCode>(), mantenidas = new HashSet<KeyCode>();
    static int cuadroAbajo = -1;

    public static bool Abajo(KeyCode k) => Activo && cuadroAbajo == Time.frameCount && abajo.Contains(k);
    public static bool Mantiene(KeyCode k) => Activo && mantenidas.Contains(k);

    static Vector2 joyCentro; static bool joyVisible; static Vector2 joyDedo;

    // ¿Se puede caminar o manejar ahorita? (si no, no hay joystick ni arrastrar para mirar)
    public static bool PuedeMoverse
    {
        get
        {
            var r = Red.I;
            if (!Activo || r == null || r.jugador == null || MenuPrincipal.Visible || r.EnSala) return false;
            if (MenuPausa.Abierta || PanelConfig.Abierto || JugadorFPS.PantallaConMouse()) return false;
            if (Manejo.I && Manejo.I.Manejando) return true;
            return r.jugador.enabled;
        }
    }
    public static bool PuedeCaminar => PuedeMoverse && !(Red.I.jugador.Sentado) && !(Manejo.I && Manejo.I.Manejando);

    struct Toque { public int id; public Vector2 pos; public TouchPhase fase; }
    static readonly List<Toque> toques = new List<Toque>();
    static bool ratonAntes;

    static readonly List<float[]> trazos = new List<float[]>();
    static readonly HashSet<int> trazoHecho = new HashSet<int>();
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    static void LeerToques()
    {
        toques.Clear();
        float esc = Screen.height / 720f;
        for (int i = 0; i < trazos.Count; i++)
        {
            var z = trazos[i]; float t = Time.time;
            if (t < z[0] || trazoHecho.Contains(i)) continue;
            float k = z[1] > z[0] ? Mathf.Clamp01((t - z[0]) / (z[1] - z[0])) : 1;
            var pos = new Vector2(Mathf.Lerp(z[2], z[4], k), Mathf.Lerp(z[3], z[5], k)) * esc;
            var fase = !dedos.ContainsKey(1000 + i) ? TouchPhase.Began : t > z[1] ? TouchPhase.Ended : TouchPhase.Moved;
            if (fase == TouchPhase.Ended) trazoHecho.Add(i);
            toques.Add(new Toque { id = 1000 + i, pos = pos, fase = fase });
        }
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            toques.Add(new Toque { id = t.fingerId, pos = new Vector2(t.position.x, Screen.height - t.position.y), fase = t.phase });
        }
        if (Input.touchCount == 0 && forzado)
        {
            // Prueba en la PC: el mouse es un dedo
            bool ahora = Input.GetMouseButton(0);
            var p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            if (ahora || ratonAntes)
                toques.Add(new Toque { id = -1, pos = p, fase = ahora && !ratonAntes ? TouchPhase.Began : ahora ? TouchPhase.Moved : TouchPhase.Ended });
            ratonAntes = ahora;
        }
    }

    void Update()
    {
        // Las zonas que se dibujaron el cuadro pasado son las que valen ahora
        if (cuadroDibujo != Time.frameCount) { vigentes.Clear(); vigentes.AddRange(dibujando); }
        if (cuadroDibujo < Time.frameCount - 2) dibujando.Clear();   // nadie dibujó: sin zonas
        abajo.Clear(); cuadroAbajo = Time.frameCount;
        toquesNuevos.Clear();
        LeerToques();

        float porPixel = 720f / Mathf.Max(1, Screen.height);        // pixel de pantalla → pixel virtual
        Vector2 mirar = Vector2.zero, mover = Vector2.zero;
        bool hayJoy = false;
        bool puede = PuedeMoverse;

        foreach (var t in toques)
        {
            if (t.fase == TouchPhase.Began)
            {
                var d = new Dedo { inicio = t.pos, antes = t.pos };
                var z = ZonaEn(t.pos);
                // Un toque que ya apretó una ficha no cuenta para los botones: si la ficha abre un panel,
                // el mismo dedo "atravesaba" y apretaba lo que quedara debajo (ej. una canción del DJ)
                if (!z.HasValue) toquesNuevos.Add(t.pos);
                if (z.HasValue) { d.uso = Uso.Tecla; d.k = z.Value; abajo.Add(z.Value); Debug.Log($"WINGMEN-TACTIL: tocaste {z.Value}"); }
                else if (puede && t.pos.x < Screen.width * 0.42f && t.pos.y > Screen.height * 0.25f) d.uso = Uso.Joystick;
                else if (puede) d.uso = Uso.Mirar;
                dedos[t.id] = d;
                if (d.uso != Uso.Tecla) Debug.Log($"WINGMEN-TACTIL: dedo {t.id} en {t.pos} → {d.uso} (puede={puede}, jugador={(Red.I && Red.I.jugador ? Red.I.jugador.enabled.ToString() : "-")})");
            }
            if (!dedos.TryGetValue(t.id, out var dedo)) continue;
            if (t.fase == TouchPhase.Ended || t.fase == TouchPhase.Canceled)
            {
                dedos.Remove(t.id);
                if (dedo.uso != Uso.Tecla && Red.I && Red.I.jugador)
                    Debug.Log($"WINGMEN-TACTIL: soltaste el dedo {t.id} ({dedo.uso}) en t={Time.time:0.0}; jugador en {Red.I.jugador.transform.position} mirando {Red.I.jugador.transform.eulerAngles.y:0}°");
                continue;
            }

            if (dedo.uso == Uso.Mirar && puede)
            {
                var delta = (t.pos - dedo.antes) * porPixel;
                mirar += new Vector2(delta.x, -delta.y) * 0.22f * (Config.Sensibilidad / 2f);
            }
            else if (dedo.uso == Uso.Joystick && puede)
            {
                float radio = 70f / porPixel;
                var v = (t.pos - dedo.inicio) / radio;
                if (v.magnitude > 1f)
                {
                    // El centro sigue al dedo si se pasa del borde (así no hay que regresar)
                    dedo.inicio = t.pos - v.normalized * radio;
                    v = v.normalized;
                }
                joyDedo = dedo.inicio + v * radio;   // la bolita va donde está el dedo
                // Zona muerta: el dedo nunca está quieto, y sin esto el personaje se iba de lado solo
                float m = v.magnitude;
                v = m < 0.15f ? Vector2.zero : v.normalized * Mathf.InverseLerp(0.15f, 1f, m);
                mover = new Vector2(v.x, -v.y);
                hayJoy = true; joyCentro = dedo.inicio;
            }
            dedo.antes = t.pos;
        }

        mantenidas.Clear();
        foreach (var d in dedos.Values) if (d.uso == Uso.Tecla) mantenidas.Add(d.k);
        // Correr: empujar el joystick hasta el borde
        if (hayJoy && mover.magnitude > 0.95f && PuedeCaminar) mantenidas.Add(KeyCode.LeftShift);
        Mover = mover; Mirar = mirar; joyVisible = hayJoy;
    }

    static KeyCode? ZonaEn(Vector2 p)
    {
        // Las fichas son chiquitas para un dedo: se agranda la zona y gana la más cercana
        float margen = 16f * Screen.height / 720f;
        KeyCode? mejor = null; float dMejor = float.MaxValue;
        foreach (var z in vigentes)
        {
            var r = new Rect(z.r.x - margen, z.r.y - margen, z.r.width + margen * 2, z.r.height + margen * 2);
            if (!r.Contains(p)) continue;
            float d = Vector2.SqrMagnitude(z.r.center - p);
            if (z.r.Contains(p)) d = -1;
            if (d < dMejor) { dMejor = d; mejor = z.k; }
        }
        return mejor;
    }

    // ---- Dibujo: joystick y botones que solo existen en la pantalla táctil ----
    void OnGUI()
    {
        GUI.depth = -20;
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720f;
        if (!PuedeMoverse) return;

        if (PuedeCaminar || (Manejo.I && Manejo.I.Manejando))
        {
            // Joystick: donde está el dedo, o un fantasma abajo a la izquierda para que se sepa que ahí va
            Vector2 c = joyVisible ? joyCentro / escala : new Vector2(170, H - 200);
            Vector2 p = joyVisible ? joyDedo / escala : c;
            Estilo.Rect(new Rect(c.x - 70, c.y - 70, 140, 140), new Color(1, 1, 1, joyVisible ? 0.16f : 0.08f), 70);
            Estilo.Rect(new Rect(c.x - 70, c.y - 70, 140, 140), new Color(1, 1, 1, joyVisible ? 0.5f : 0.25f), 70, 2.5f);
            Estilo.Rect(new Rect(p.x - 30, p.y - 30, 60, 60), new Color(Estilo.Crema.r, Estilo.Crema.g, Estilo.Crema.b, joyVisible ? 0.85f : 0.35f), 30);
            if (!joyVisible)
                Estilo.Texto(new Rect(c.x - 80, c.y + 74, 160, 20), Manejo.I && Manejo.I.Manejando ? "volante y acelerador" : "caminar · al borde corres", 12, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, true);
        }

        if (Manejo.I && Manejo.I.Manejando)
        {
            // En la Van no hay fichas de teclas: botones grandes
            BotonGrande(new Rect(W - 150, H - 170, 120, 120), "ESPACIO", "FRENO", Estilo.Rojo);
            BotonGrande(new Rect(W - 280, H - 130, 110, 80), "E", "BAJARTE", Estilo.Vino);
            BotonGrande(new Rect(W - 280, H - 220, 110, 80), "R", "REGRESAR", Estilo.Morado);
        }
        // Pausa (en la PC es ESC)
        BotonGrande(new Rect(W - 66, H / 2 - 120, 50, 50), "ESC", "II", new Color(0, 0, 0, 0.55f));
    }

    static void BotonGrande(Rect r, string tecla, string texto, Color c)
    {
        var k = Codigo(tecla);
        bool apretado = k.HasValue && mantenidas.Contains(k.Value);
        Estilo.Rect(r, apretado ? Estilo.Mostaza : c, Mathf.Min(r.width, r.height) / 2f);
        Estilo.Rect(r, new Color(1, 1, 1, 0.7f), Mathf.Min(r.width, r.height) / 2f, 2.5f);
        Estilo.Texto(r, texto, r.height > 60 ? 18 : 16, apretado ? Estilo.Tinta : Estilo.Crema, TextAnchor.MiddleCenter, true);
        Zona(r, tecla);
    }
}
