// Progreso entre citas: lo que se guarda en la compu del Galán (PlayerPrefs).
// - Ahorros: lo que te sobró de la cartera + premio por ganar. Con eso compras mejoras.
// - Reputación: sube al ganar y baja si te cachan. Desbloquea ropa para el Galán.
// Las mejoras tienen efectos pequeños y concretos (no rompen el juego).
using System.Collections.Generic;
using UnityEngine;

public static class Progreso
{
    public class Cosa
    {
        public string id, nombre, efecto;
        public int precio, reputacion;    // precio en ahorros (mejoras) o reputación necesaria (ropa)
        public bool ropa;
        public Color color, color2;       // solo ropa
    }

    public static readonly Cosa[] Cosas =
    {
        new Cosa { id = "audifono", nombre = "Audífono profesional", precio = 900, efecto = "Más alcance de señal entre la Van y la mesa" },
        new Cosa { id = "polarizado", nombre = "Vidrios polarizados para la Van", precio = 1200, efecto = "-20 % de sospecha en toda la cita" },
        new Cosa { id = "mantel", nombre = "Manteles de lino en el restaurante", precio = 700, efecto = "Ella llega con +5 de paciencia" },
        new Cosa { id = "cartera", nombre = "Tarjeta de crédito (con límite bajito)", precio = 1500, efecto = "Empiezas cada cita con $1,000 en vez de $800" },
        new Cosa { id = "saco_vino", nombre = "Saco de terciopelo vino", ropa = true, reputacion = 20, efecto = "+3 de química al empezar",
                   color = new Color(0.5f, 0.08f, 0.18f), color2 = new Color(0.12f, 0.06f, 0.08f) },
        new Cosa { id = "chamarra", nombre = "Chamarra de piel", ropa = true, reputacion = 50, efecto = "+3 de química al empezar",
                   color = new Color(0.12f, 0.1f, 0.1f), color2 = new Color(0.2f, 0.25f, 0.45f) },
        new Cosa { id = "traje_blanco", nombre = "Traje blanco de galán de telenovela", ropa = true, reputacion = 100, efecto = "+5 de química al empezar",
                   color = new Color(0.95f, 0.94f, 0.9f), color2 = new Color(0.85f, 0.84f, 0.8f) },
    };

    const string K = "wingmen_prog_";
    public static int Ahorros { get => PlayerPrefs.GetInt(K + "ahorros", 0); set { PlayerPrefs.SetInt(K + "ahorros", Mathf.Max(0, value)); PlayerPrefs.Save(); } }
    public static int Reputacion { get => PlayerPrefs.GetInt(K + "rep", 0); set { PlayerPrefs.SetInt(K + "rep", Mathf.Max(0, value)); PlayerPrefs.Save(); } }
    public static int Jugadas => PlayerPrefs.GetInt(K + "jugadas", 0);
    public static int Ganadas => PlayerPrefs.GetInt(K + "ganadas", 0);
    public static string Puesta { get => PlayerPrefs.GetString(K + "ropa", ""); set { PlayerPrefs.SetString(K + "ropa", value); PlayerPrefs.Save(); } }

    // En los clientes: qué ropa trae el Galán (llega con el estado del mundo)
    public static string PuestaRemota = "";

    public static bool Tiene(string id) => PlayerPrefs.GetInt(K + "tiene_" + id, 0) == 1;
    public static bool Disponible(Cosa c) => c.ropa ? Reputacion >= c.reputacion : Tiene(c.id);

    public static bool Comprar(Cosa c)
    {
        if (c.ropa || Tiene(c.id) || Ahorros < c.precio) return false;
        Ahorros -= c.precio;
        PlayerPrefs.SetInt(K + "tiene_" + c.id, 1); PlayerPrefs.Save();
        return true;
    }

    public static Cosa RopaPuesta(bool local = true)
    {
        string id = local ? Puesta : PuestaRemota;
        foreach (var c in Cosas) if (c.ropa && c.id == id && (!local || Disponible(c))) return c;
        return null;
    }

    // Efectos de las mejoras
    public static float MultSospecha => Tiene("polarizado") ? 0.8f : 1f;
    public static float MultAlcance => Tiene("audifono") ? 1.35f : 1f;
    public static int PacienciaExtra => Tiene("mantel") ? 5 : 0;
    public static int DineroInicial => (Tiene("cartera") ? 1000 : 800) + AjustesSala.Actual.DineroExtra;
    public static int QuimicaExtra { get { var r = RopaPuesta(); return r == null ? 0 : r.id == "traje_blanco" ? 5 : 3; } }

    // Al terminar una cita: devuelve el resumen para el periódico
    public static string Registrar(bool gano, bool descubierto, int quimica, int sobro, int puntos)
    {
        int ah = (descubierto ? 0 : sobro / 2) + (gano ? 300 : descubierto ? 0 : 50) + puntos / 4;
        int rep = gano ? 10 + quimica / 10 : descubierto ? -15 : -3;
        int antes = Reputacion;
        Ahorros += ah;
        Reputacion = antes + rep;
        PlayerPrefs.SetInt(K + "jugadas", Jugadas + 1);
        if (gano) PlayerPrefs.SetInt(K + "ganadas", Ganadas + 1);
        PlayerPrefs.Save();
        var nuevas = new List<string>();
        foreach (var c in Cosas) if (c.ropa && antes < c.reputacion && Reputacion >= c.reputacion) nuevas.Add(c.nombre);
        string t = $"+${ah} a tus ahorros · reputación {(rep >= 0 ? "+" : "")}{rep}";
        if (nuevas.Count > 0) t += " · ¡Desbloqueaste: " + string.Join(", ", nuevas) + "!";
        return t;
    }

    public static Look AplicarRopa(Look l, bool local)
    {
        var r = RopaPuesta(local);
        if (r == null) return l;
        l.ropa = r.color; l.ropa2 = r.color2;
        if (r.id == "chamarra") l.prenda = Prenda.Chamarra;
        return l;
    }
}

// La tienda: una pantalla completa (no una ventanita) con tu personaje en 3D, girando.
// Pestañas: tu personaje (piel, peinado, colores, accesorio), la ropa del Galán (con reputación) y las mejoras (con ahorros).
// Se abre desde el menú principal ("Tienda y personaje") o con U en la pantalla de elegir cita.
public class PanelProgreso : MonoBehaviour
{
    public static bool Abierto { get; private set; }
    public static void Abrir() { Abierto = true; Sonidos.I?.Pop(); }
    public static void Cerrar() { Abierto = false; }

    int pestana;
    string mensaje = ""; float mensajeHasta;

    // Vista previa: un muñeco lejos del mapa con su propia cámara y luces
    static readonly Vector3 Lugar = new Vector3(400, 0, 400);
    GameObject previa; Camera camPrevia; RenderTexture rt; PartesMuneco muneco;
    int versionHecha = -1; RolJugador rolPrevia = RolJugador.Galan, rolHecho; string ropaHecha;
    float giro = 200f; bool arrastrando;

    void Update()
    {
        bool menu = Red.I && Red.I.Modo == ModoJuego.Ninguno;
        bool eligiendo = Red.I && Red.I.cita && Red.I.cita.Eligiendo && Red.I.Modo != ModoJuego.Wingman;
        if (!menu && !eligiendo) Abierto = false;
        if (!Abierto)
        {
            if (previa) { Destroy(previa); previa = null; muneco = null; }
            if (eligiendo && !PanelConfig.Abierto && (Input.GetKeyDown(KeyCode.U) || Mando.Boton(Mando.B.Y))) Abrir();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) || (eligiendo && Input.GetKeyDown(KeyCode.U)) || Mando.Boton(Mando.B.B)) { Abierto = false; return; }
        if (Mando.Boton(Mando.B.LB)) pestana = (pestana + 2) % 3;
        if (Mando.Boton(Mando.B.RB)) pestana = (pestana + 1) % 3;
        Previa();
    }

    void Previa()
    {
        if (!previa)
        {
            previa = new GameObject("Tienda: vista previa");
            previa.transform.position = Lugar;
            rt = new RenderTexture(560, 720, 24) { antiAliasing = 4 };
            var c = new GameObject("Camara").transform; c.SetParent(previa.transform);
            c.position = Lugar + new Vector3(0, 1.05f, 3.6f);
            c.LookAt(Lugar + new Vector3(0, 0.88f, 0));
            camPrevia = c.gameObject.AddComponent<Camera>();
            camPrevia.clearFlags = CameraClearFlags.SolidColor;
            camPrevia.backgroundColor = new Color(0.98f, 0.86f, 0.78f);
            camPrevia.fieldOfView = 30; camPrevia.nearClipPlane = 0.1f; camPrevia.farClipPlane = 20;
            camPrevia.targetTexture = rt;
            foreach (var (pos, intens) in new[] { (new Vector3(1.6f, 2.4f, 2.6f), 3.2f), (new Vector3(-2f, 1.4f, 1.5f), 1.4f), (new Vector3(0, 2f, -2f), 1.6f) })
            {
                var l = new GameObject("Luz").AddComponent<Light>();
                l.transform.SetParent(previa.transform); l.transform.position = Lugar + pos;
                l.type = LightType.Point; l.range = 8; l.intensity = intens; l.color = new Color(1f, 0.95f, 0.9f);
            }
            versionHecha = -1;
        }
        if (versionHecha != MiEstilo.Version || rolHecho != rolPrevia || ropaHecha != Progreso.Puesta || !muneco?.raiz)
        {
            if (muneco?.raiz) Destroy(muneco.raiz.gameObject);
            var look = MiEstilo.Mio(AvatarJugador.LookDe(rolPrevia));
            muneco = Munecos.Construir(previa.transform, "Tu personaje", look);
            muneco.raiz.position = Lugar;
            versionHecha = MiEstilo.Version; rolHecho = rolPrevia; ropaHecha = Progreso.Puesta;
        }
        if (!arrastrando) giro += Time.unscaledDeltaTime * 22f;
        giro += Mando.StickDer.x * Time.unscaledDeltaTime * 160f;
        muneco.raiz.rotation = Quaternion.Euler(0, giro, 0);
    }

    void OnDestroy() { if (previa) Destroy(previa); if (rt) rt.Release(); }

    void OnGUI()
    {
        if (!Abierto) return;
        GUI.depth = -12;
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720;
        var ev = Event.current;

        // Fondo: papel tapiz del restaurante (vino con rayitas)
        Estilo.Rect(new Rect(0, 0, W, H), new Color(0.32f, 0.07f, 0.16f));
        for (float x = -H; x < W; x += 46) { var m = GUI.matrix; GUIUtility.RotateAroundPivot(20, new Vector2(x, 0)); Estilo.Rect(new Rect(x, -40, 14, H * 2), new Color(1, 1, 1, 0.035f)); GUI.matrix = m; }

        // Barra de arriba
        Estilo.Texto(new Rect(40, 18, 600, 50), "TIENDA Y PERSONAJE", 34, Estilo.Mostaza, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(40, 60, 700, 24), $"Ahorros <b>${Progreso.Ahorros:N0}</b>   ·   Reputación <b>{Progreso.Reputacion}</b>   ·   Citas ganadas {Progreso.Ganadas}/{Progreso.Jugadas}", 16, Estilo.Crema, TextAnchor.MiddleLeft);
        var volver = new Rect(W - 210, 24, 170, 48);
        bool enV = volver.Contains(ev.mousePosition);
        Estilo.Tarjeta(volver, enV ? Estilo.Mostaza : Estilo.Crema, 24, 4, 2);
        Estilo.Texto(volver, "←  Volver  <size=12>(ESC)</size>", 18, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        if (GUI.Button(volver, GUIContent.none, GUIStyle.none)) { Sonidos.I?.Pop(); Abierto = false; }

        // Izquierda: tu personaje
        var izq = new Rect(40, 100, 400, H - 130);
        Estilo.Tarjeta(izq, Estilo.Crema, 18, 6, 3);
        var foto = new Rect(izq.x + 14, izq.y + 14, izq.width - 28, izq.height - 108);
        if (rt) GUI.DrawTexture(foto, rt, ScaleMode.ScaleAndCrop);
        // Girarlo con el mouse
        if (ev.type == EventType.MouseDown && foto.Contains(ev.mousePosition)) { arrastrando = true; ev.Use(); }
        if (ev.type == EventType.MouseDrag && arrastrando) { giro -= ev.delta.x * 0.8f; ev.Use(); }
        if (ev.rawType == EventType.MouseUp) arrastrando = false;
        Estilo.Texto(new Rect(foto.x, foto.yMax - 26, foto.width, 22), "Arrastra para girarlo", 12, new Color(0.3f, 0.2f, 0.2f, 0.7f), TextAnchor.MiddleCenter);
        // Ver como...
        Estilo.Texto(new Rect(izq.x + 16, izq.yMax - 88, 200, 22), "VER CON EL TRAJE DE:", 12, Estilo.Vino, TextAnchor.MiddleLeft, true);
        var roles = new[] { RolJugador.Galan, RolJugador.Wingman, RolJugador.Ayudante, RolJugador.Chef, RolJugador.Mesero, RolJugador.DJ, RolJugador.Cliente };
        float bw = (izq.width - 32 - 6 * 4) / 4f;
        for (int i = 0; i < roles.Length; i++)
        {
            var b = new Rect(izq.x + 16 + (i % 4) * (bw + 4), izq.yMax - 62 + (i / 4) * 28, bw, 24);
            bool sel = rolPrevia == roles[i];
            Estilo.Rect(b, sel ? Estilo.Vino : new Color(0, 0, 0, 0.08f), 12);
            Estilo.Texto(b, Cuerpos.NombreRol(roles[i]), 12, sel ? Estilo.Crema : Estilo.Tinta, TextAnchor.MiddleCenter, true);
            if (GUI.Button(b, GUIContent.none, GUIStyle.none)) { rolPrevia = roles[i]; Sonidos.I?.Pop(); }
        }

        // Derecha: pestañas
        var der = new Rect(470, 100, W - 510, H - 130);
        string[] nombres = { "MI PERSONAJE", "ROPA DEL GALÁN", "MEJORAS" };
        float tw = (der.width - 16) / 3f;
        for (int i = 0; i < 3; i++)
        {
            var t = new Rect(der.x + i * (tw + 8), der.y, tw, 46);
            bool sel = pestana == i;
            Estilo.Tarjeta(t, sel ? Estilo.Mostaza : new Color(1, 1, 1, 0.12f), 12, sel ? 4 : 0, sel ? 2 : 0);
            Estilo.Texto(t, nombres[i], 17, sel ? Estilo.Tinta : Estilo.Crema, TextAnchor.MiddleCenter, true);
            if (GUI.Button(t, GUIContent.none, GUIStyle.none)) { pestana = i; Sonidos.I?.Pop(); }
        }
        var cont = new Rect(der.x, der.y + 58, der.width, der.height - 58);
        Estilo.Tarjeta(cont, Estilo.Crema, 16, 6, 3);
        if (pestana == 0) Personaje(cont);
        else Lista(cont, pestana == 1);

        if (Time.time < mensajeHasta) Estilo.Etiqueta(W / 2 - Estilo.Ancho(mensaje, 16, true) / 2 - 14, H - 26, mensaje, Estilo.Vino, Estilo.Mostaza, 16);
        // Que los clics no pasen a lo de abajo
        if (ev.type == EventType.MouseDown || ev.type == EventType.MouseUp) ev.Use();
    }

    void Personaje(Rect c)
    {
        float y = c.y + 22, x = c.x + 28, w = c.width - 56;
        Estilo.Texto(new Rect(x, y, w, 26), "Así te ven tus amigos, con el rol que te toque.", 15, Estilo.Tinta, TextAnchor.MiddleLeft);
        y += 40;
        y = Opcion(x, y, w, "Tono de piel", MiEstilo.Piel, Munecos.TonosPiel.Length, i => "", v => MiEstilo.Piel = v, i => Munecos.TonosPiel[i]);
        y = Opcion(x, y, w, "Peinado", MiEstilo.Pelo, MiEstilo.Peinados.Length, i => MiEstilo.NombresPeinado[i], v => MiEstilo.Pelo = v, null);
        y = Opcion(x, y, w, "Color de pelo", MiEstilo.ColorPelo, Mathf.Min(7, Munecos.ColoresPelo.Length), i => "", v => MiEstilo.ColorPelo = v, i => Munecos.ColoresPelo[i]);
        y = Opcion(x, y, w, "Color de ropa", MiEstilo.Ropa, MiEstilo.ColoresRopa.Length, i => "", v => MiEstilo.Ropa = v, i => MiEstilo.ColoresRopa[i]);
        y = Opcion(x, y, w, "Accesorio", MiEstilo.Acc, MiEstilo.Accesorios.Length, i => MiEstilo.Accesorios[i].nombre, v => MiEstilo.Acc = v, null);
        var reset = new Rect(x, c.yMax - 66, 260, 44);
        Estilo.Tarjeta(reset, new Color(0, 0, 0, 0.08f), 22, 0, 0);
        Estilo.Texto(reset, "Todo como viene el rol", 15, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        if (GUI.Button(reset, GUIContent.none, GUIStyle.none)) { MiEstilo.Piel = 0; MiEstilo.Pelo = 0; MiEstilo.ColorPelo = 0; MiEstilo.Ropa = 0; MiEstilo.Acc = 0; Sonidos.I?.Pop(); }
    }

    // Una fila con ‹ › y, si son colores, las muestras para elegir con un clic
    float Opcion(float x, float y, float w, string nombre, int valor, int n, System.Func<int, string> texto, System.Action<int> poner, System.Func<int, Color> color)
    {
        Estilo.Texto(new Rect(x, y, 190, 44), nombre, 18, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        float bx = x + 200;
        if (color != null)
        {
            // Muestra "del rol" + cada color
            var d = new Rect(bx, y + 4, 70, 36);
            Estilo.Rect(d, valor == 0 ? Estilo.Vino : new Color(0, 0, 0, 0.08f), 18);
            Estilo.Texto(d, "Rol", 13, valor == 0 ? Estilo.Crema : Estilo.Tinta, TextAnchor.MiddleCenter, true);
            if (GUI.Button(d, GUIContent.none, GUIStyle.none)) { poner(0); Sonidos.I?.Pop(); }
            for (int i = 0; i < n; i++)
            {
                var m = new Rect(bx + 80 + i * 42, y + 4, 36, 36);
                if (valor == i + 1) Estilo.Rect(new Rect(m.x - 4, m.y - 4, m.width + 8, m.height + 8), Estilo.Vino, 22);
                Estilo.Rect(m, color(i), 18);
                if (GUI.Button(m, GUIContent.none, GUIStyle.none)) { poner(i + 1); Sonidos.I?.Pop(); }
            }
        }
        else
        {
            var menos = new Rect(bx, y + 4, 44, 36); var mas = new Rect(bx + 274, y + 4, 44, 36);
            Estilo.Rect(menos, Estilo.Vino, 18); Estilo.Rect(mas, Estilo.Vino, 18);
            Estilo.Texto(menos, "‹", 22, Estilo.Crema, TextAnchor.MiddleCenter, true);
            Estilo.Texto(mas, "›", 22, Estilo.Crema, TextAnchor.MiddleCenter, true);
            Estilo.Texto(new Rect(bx + 50, y, 218, 44), valor == 0 ? "El del rol" : texto(valor - 1), 17, Estilo.Tinta, TextAnchor.MiddleCenter, true);
            if (GUI.Button(menos, GUIContent.none, GUIStyle.none)) { poner(valor - 1); Sonidos.I?.Pop(); }
            if (GUI.Button(mas, GUIContent.none, GUIStyle.none)) { poner(valor + 1); Sonidos.I?.Pop(); }
        }
        return y + 62;
    }

    void Lista(Rect c, bool ropa)
    {
        float y = c.y + 20;
        Estilo.Texto(new Rect(c.x + 28, y, c.width - 56, 26),
            ropa ? "Se desbloquea con reputación (ganando citas). Solo la ve el Galán... y su cita."
                 : "Se compran con tus ahorros (lo que te sobra de la cartera y los premios).", 15, Estilo.Tinta, TextAnchor.MiddleLeft);
        y += 40;
        foreach (var cosa in Progreso.Cosas)
        {
            if (cosa.ropa != ropa) continue;
            Fila(new Rect(c.x + 24, y, c.width - 48, 74), cosa);
            y += 84;
        }
    }

    void Fila(Rect r, Progreso.Cosa c)
    {
        Estilo.Rect(r, new Color(0, 0, 0, 0.06f), 12);
        float tx = r.x + 16;
        if (c.ropa)
        {
            Estilo.Rect(new Rect(r.x + 14, r.y + 13, 48, 48), c.color2, 24);
            Estilo.Rect(new Rect(r.x + 20, r.y + 19, 36, 36), c.color, 18);
            tx = r.x + 76;
        }
        Estilo.Texto(new Rect(tx, r.y + 10, r.width - 230 - (tx - r.x), 28), c.nombre, 18, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(tx, r.y + 38, r.width - 230 - (tx - r.x), 26), c.efecto, 14, Estilo.Tinta, TextAnchor.MiddleLeft);
        var b = new Rect(r.xMax - 196, r.y + 15, 180, 44);
        string txt; bool activo; Color col;
        if (c.ropa)
        {
            bool puesta = Progreso.Puesta == c.id;
            if (!Progreso.Disponible(c)) { txt = $"🔒 Reputación {c.reputacion}"; activo = false; col = new Color(0, 0, 0, 0.12f); }
            else if (puesta) { txt = "Puesta (quitar)"; activo = true; col = Estilo.Turquesa; }
            else { txt = "Ponérmela"; activo = true; col = Estilo.Rosa; }
        }
        else if (Progreso.Tiene(c.id)) { txt = "Ya la tienes"; activo = false; col = Estilo.Turquesa; }
        else { txt = $"Comprar ${c.precio:N0}"; activo = Progreso.Ahorros >= c.precio; col = activo ? Estilo.Mostaza : new Color(0, 0, 0, 0.12f); }
        Estilo.Tarjeta(b, col, 22, activo ? 3 : 0, activo ? 2 : 0);
        Estilo.Texto(b, txt.Replace("🔒 ", ""), 16, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        if (activo && GUI.Button(b, GUIContent.none, GUIStyle.none))
        {
            Sonidos.I?.Pop();
            if (c.ropa) { Progreso.Puesta = Progreso.Puesta == c.id ? "" : c.id; rolPrevia = RolJugador.Galan; }
            else if (Progreso.Comprar(c)) { mensaje = $"¡Compraste {c.nombre}!"; mensajeHasta = Time.time + 3f; Sonidos.I?.Ding(); }
        }
    }
}
