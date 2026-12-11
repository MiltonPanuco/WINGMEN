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
            if (eligiendo && !PanelConfig.Abierto && (Teclas.Abajo(KeyCode.U) || Mando.Boton(Mando.B.Y))) Abrir();
            return;
        }
        if (Teclas.Abajo(KeyCode.Escape) || (eligiendo && Teclas.Abajo(KeyCode.U)) || Mando.Boton(Mando.B.B)) { Abierto = false; return; }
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
            c.position = Lugar + new Vector3(0, 1.15f, 4.6f);
            c.LookAt(Lugar + new Vector3(0, 0.82f, 0));
            camPrevia = c.gameObject.AddComponent<Camera>();
            camPrevia.clearFlags = CameraClearFlags.SolidColor;
            camPrevia.backgroundColor = FondoTienda;
            // Pedestal con una orilla rosa que brilla
            var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ped.GetComponent<Collider>()); ped.transform.SetParent(previa.transform);
            ped.transform.position = Lugar + new Vector3(0, -0.06f, 0); ped.transform.localScale = new Vector3(1.5f, 0.06f, 1.5f);
            ped.GetComponent<Renderer>().sharedMaterial = Munecos.Toon(new Color(0.3f, 0.1f, 0.24f), 0f, 0f);
            var aro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(aro.GetComponent<Collider>()); aro.transform.SetParent(previa.transform);
            aro.transform.position = Lugar + new Vector3(0, -0.075f, 0); aro.transform.localScale = new Vector3(1.6f, 0.05f, 1.6f);
            aro.GetComponent<Renderer>().sharedMaterial = Munecos.Toon(Estilo.Rosa, 0f, 1.6f);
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

    static readonly Color FondoTienda = new Color(0.16f, 0.05f, 0.13f);

    void OnGUI()
    {
        if (!Abierto) return;
        GUI.depth = -12;
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720;
        var ev = Event.current;

        // Fondo: ciruela liso (el mismo de la vista previa) con burbujitas que suben
        Estilo.Rect(new Rect(0, 0, W, H), FondoTienda);
        for (int i = 0; i < 14; i++)
        {
            float bx = Mathf.Repeat(i * 173.3f, W), by = Mathf.Repeat(H - Time.unscaledTime * (8 + i % 5 * 3) - i * 97f, H + 80) - 40;
            float d = 18 + i % 4 * 14;
            Estilo.Rect(new Rect(bx, by, d, d), new Color(1f, 0.42f, 0.6f, 0.05f), d / 2);
        }

        // Arriba: regresar, título y la cartera
        if (Ui.BotonRegresar(new Vector2(20, 18), "Volver")) { Sonidos.I?.Pop(); Abierto = false; }
        Estilo.Texto(new Rect(150, 14, 400, 48), "Tienda y personaje", 26, Color.white, TextAnchor.MiddleLeft, true);
        float cx = W - 24;
        cx = Chip(cx, 22, $"{Progreso.Ganadas}/{Progreso.Jugadas} citas ganadas", new Color(1, 1, 1, 0.1f), Color.white, null);
        cx = Chip(cx, 22, $"Rep. {Progreso.Reputacion}", new Color(1, 1, 1, 0.1f), Color.white, Estilo.Rosa);
        cx = Chip(cx, 22, $"${Progreso.Ahorros:N0}", Estilo.Verde, Color.white, null);

        // Izquierda: el personaje sobre su pedestal (sin marco: el fondo es el mismo)
        float altoFoto = H - 190, anchoFoto = altoFoto * 560f / 720f;
        float xf = Mathf.Max(30, (W * 0.4f - anchoFoto) / 2);
        var foto = new Rect(xf, 72, anchoFoto, altoFoto);
        if (rt) GUI.DrawTexture(foto, rt, ScaleMode.ScaleAndCrop);
        if (ev.type == EventType.MouseDown && foto.Contains(ev.mousePosition)) { arrastrando = true; ev.Use(); }
        if (ev.type == EventType.MouseDrag && arrastrando) { giro -= ev.delta.x * 0.8f; ev.Use(); }
        if (ev.rawType == EventType.MouseUp) arrastrando = false;
        Estilo.Texto(new Rect(foto.x, foto.yMax - 4, foto.width, 20), "‹  arrastra para girarlo  ›", 12, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter);
        // Con qué traje se ve: control segmentado
        var roles = new[] { RolJugador.Galan, RolJugador.Wingman, RolJugador.Ayudante, RolJugador.Chef, RolJugador.Mesero, RolJugador.DJ, RolJugador.Cliente };
        string NombreCorto(RolJugador rl) => rl == RolJugador.Cliente ? "Cliente" : Cuerpos.NombreRol(rl);
        float anchoRoles = 0; foreach (var rl in roles) anchoRoles += Estilo.Ancho(NombreCorto(rl), 13, true) + 22;
        var barra = new Rect(Mathf.Max(20, foto.center.x - anchoRoles / 2 - 4), H - 86, anchoRoles + 8, 38);
        Estilo.Rect(barra, new Color(0, 0, 0, 0.3f), 19);
        float rx = barra.x + 4;
        foreach (var rl in roles)
        {
            string n = NombreCorto(rl);
            var b = new Rect(rx, barra.y + 4, Estilo.Ancho(n, 13, true) + 22, 30);
            bool sel = rolPrevia == rl, sobre = b.Contains(ev.mousePosition);
            if (sel) Estilo.Rect(b, Estilo.Rosa, 15); else if (sobre) Estilo.Rect(b, new Color(1, 1, 1, 0.1f), 15);
            Estilo.Texto(b, n, 13, sel ? Color.white : new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter, true);
            if (Estilo.Clic(b)) { rolPrevia = rl; Sonidos.I?.Pop(); }
            rx += b.width;
        }
        Estilo.Texto(new Rect(barra.x, barra.yMax + 6, barra.width, 20), "Ver con el traje de cada rol", 12, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleCenter);

        // Derecha: tarjeta clara con pestañas tipo píldora
        float xd = Mathf.Max(foto.xMax + 30, W * 0.42f);
        var der = new Rect(xd, 76, W - xd - 28, H - 104);
        Ui.SombraSuave(der, 24, 0.8f);
        Estilo.Rect(der, Ui.Fondo, 24);
        string[] nombres = { "Mi estilo", "Ropa del Galán", "Mejoras" };
        var seg = new Rect(der.x + 20, der.y + 18, der.width - 40, 44);
        Estilo.Rect(seg, new Color(0.12f, 0.07f, 0.1f, 0.07f), 22);
        float tw = (seg.width - 8) / 3f;
        for (int i = 0; i < 3; i++)
        {
            var t = new Rect(seg.x + 4 + i * tw, seg.y + 4, tw, 36);
            bool sel = pestana == i;
            if (sel) { Estilo.Rect(new Rect(t.x, t.y + 2, t.width, t.height), new Color(0, 0, 0, 0.12f), 18); Estilo.Rect(t, Color.white, 18); }
            Estilo.Texto(t, nombres[i], 15, sel ? Estilo.Vino : Ui.TextoSuave, TextAnchor.MiddleCenter, true);
            if (Estilo.Clic(t)) { pestana = i; Sonidos.I?.Pop(); }
        }
        var cont = new Rect(der.x, seg.yMax + 6, der.width, der.yMax - seg.yMax - 6);
        if (pestana == 0) Personaje(cont);
        else Lista(cont, pestana == 1);

        if (Time.time < mensajeHasta) Estilo.Etiqueta(W / 2 - Estilo.Ancho(mensaje, 16, true) / 2 - 14, H - 26, mensaje, Estilo.Vino, Estilo.Mostaza, 16);
        // Que los clics no pasen a lo de abajo
        if (ev.type == EventType.MouseDown || ev.type == EventType.MouseUp) ev.Use();
    }

    // Pastilla de arriba a la derecha (se acomoda de derecha a izquierda). Devuelve dónde sigue la siguiente.
    static float Chip(float derecha, float y, string t, Color fondo, Color texto, Color? punto)
    {
        float w = Estilo.Ancho(t, 14, true) + (punto.HasValue ? 40 : 28);
        var r = new Rect(derecha - w, y, w, 32);
        Estilo.Rect(r, fondo, 16);
        if (punto.HasValue) Estilo.Rect(new Rect(r.x + 13, r.y + 12, 8, 8), punto.Value, 4);
        Estilo.Texto(new Rect(r.x + (punto.HasValue ? 26 : 14), r.y, w, 32), t, 14, texto, TextAnchor.MiddleLeft, true);
        return r.x - 8;
    }

    void Personaje(Rect c)
    {
        float y = c.y + 12, x = c.x + 28, w = c.width - 56;
        Estilo.Texto(new Rect(x, y, w, 24), "Así te ven tus amigos, con el rol que te toque.", 13, Ui.TextoSuave, TextAnchor.MiddleLeft);
        y += 36;
        y = Opcion(x, y, w, "Tono de piel", MiEstilo.Piel, Munecos.TonosPiel.Length, i => "", v => MiEstilo.Piel = v, i => Munecos.TonosPiel[i]);
        y = Opcion(x, y, w, "Peinado", MiEstilo.Pelo, MiEstilo.Peinados.Length, i => MiEstilo.NombresPeinado[i], v => MiEstilo.Pelo = v, null);
        y = Opcion(x, y, w, "Color de pelo", MiEstilo.ColorPelo, Mathf.Min(7, Munecos.ColoresPelo.Length), i => "", v => MiEstilo.ColorPelo = v, i => Munecos.ColoresPelo[i]);
        y = Opcion(x, y, w, "Color de ropa", MiEstilo.Ropa, MiEstilo.ColoresRopa.Length, i => "", v => MiEstilo.Ropa = v, i => MiEstilo.ColoresRopa[i]);
        y = Opcion(x, y, w, "Accesorio", MiEstilo.Acc, MiEstilo.Accesorios.Length, i => MiEstilo.Accesorios[i].nombre, v => MiEstilo.Acc = v, null);
        var reset = new Rect(x, c.yMax - 66, 260, 44);
        Estilo.Tarjeta(reset, new Color(0, 0, 0, 0.08f), 22, 0, 0);
        Estilo.Texto(reset, "Todo como viene el rol", 15, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        if (Estilo.Clic(reset)) { MiEstilo.Piel = 0; MiEstilo.Pelo = 0; MiEstilo.ColorPelo = 0; MiEstilo.Ropa = 0; MiEstilo.Acc = 0; Sonidos.I?.Pop(); }
    }

    // Una fila con ‹ › y, si son colores, las muestras para elegir con un clic
    float Opcion(float x, float y, float w, string nombre, int valor, int n, System.Func<int, string> texto, System.Action<int> poner, System.Func<int, Color> color)
    {
        Estilo.Texto(new Rect(x, y, 190, 44), nombre, 18, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        float bx = x + 170;
        if (color != null)
        {
            // Muestra "del rol" + cada color
            var d = new Rect(bx, y + 6, 60, 32);
            Estilo.Rect(d, valor == 0 ? Estilo.Vino : new Color(0, 0, 0, 0.08f), 18);
            Estilo.Texto(d, "Rol", 13, valor == 0 ? Estilo.Crema : Estilo.Tinta, TextAnchor.MiddleCenter, true);
            if (Estilo.Clic(d)) { poner(0); Sonidos.I?.Pop(); }
            for (int i = 0; i < n; i++)
            {
                var m = new Rect(bx + 68 + i * 37, y + 6, 32, 32);
                if (valor == i + 1) Estilo.Rect(new Rect(m.x - 3, m.y - 3, m.width + 6, m.height + 6), Estilo.Vino, 19);
                Estilo.Rect(m, color(i), 16);
                if (Estilo.Clic(m)) { poner(i + 1); Sonidos.I?.Pop(); }
            }
        }
        else
        {
            var menos = new Rect(bx, y + 4, 44, 36); var mas = new Rect(bx + 274, y + 4, 44, 36);
            Estilo.Rect(menos, Estilo.Vino, 18); Estilo.Rect(mas, Estilo.Vino, 18);
            Estilo.Texto(menos, "‹", 22, Estilo.Crema, TextAnchor.MiddleCenter, true);
            Estilo.Texto(mas, "›", 22, Estilo.Crema, TextAnchor.MiddleCenter, true);
            Estilo.Texto(new Rect(bx + 50, y, 218, 44), valor == 0 ? "El del rol" : texto(valor - 1), 17, Estilo.Tinta, TextAnchor.MiddleCenter, true);
            if (Estilo.Clic(menos)) { poner(valor - 1); Sonidos.I?.Pop(); }
            if (Estilo.Clic(mas)) { poner(valor + 1); Sonidos.I?.Pop(); }
        }
        return y + 62;
    }

    void Lista(Rect c, bool ropa)
    {
        float y = c.y + 12;
        Estilo.Texto(new Rect(c.x + 24, y, c.width - 48, 24),
            ropa ? "Se desbloquea ganando citas (reputación). Solo la ve el Galán... y su cita."
                 : "Se compran con tus ahorros: lo que te sobra de la cartera y los premios.", 13, Ui.TextoSuave, TextAnchor.MiddleLeft);
        y += 34;
        int n = 0;
        float cw = (c.width - 48 - 14) / 2f;
        foreach (var cosa in Progreso.Cosas)
        {
            if (cosa.ropa != ropa) continue;
            Tarjeta(new Rect(c.x + 24 + (n % 2) * (cw + 14), y + (n / 2) * 184, cw, 170), cosa);
            n++;
        }
    }

    // Una cosa de la tienda como tarjeta: icono grande, nombre, efecto y el botón abajo
    void Tarjeta(Rect r, Progreso.Cosa c)
    {
        bool sobre = r.Contains(Event.current.mousePosition);
        bool bloqueada = c.ropa && !Progreso.Disponible(c);
        Estilo.Rect(new Rect(r.x, r.y + 3, r.width, r.height), new Color(0, 0, 0, sobre ? 0.12f : 0.07f), 18);
        Estilo.Rect(r, Color.white, 18);
        // Icono: los colores de la prenda, o la inicial de la mejora
        var ico = new Rect(r.x + 16, r.y + 16, 56, 56);
        if (c.ropa)
        {
            Estilo.Rect(ico, c.color2, 28);
            Estilo.Rect(new Rect(ico.x + 8, ico.y + 8, 40, 40), c.color, 20);
        }
        else
        {
            Estilo.Rect(ico, new Color(Estilo.Mostaza.r, Estilo.Mostaza.g, Estilo.Mostaza.b, 0.25f), 28);
            Estilo.Texto(ico, c.nombre.Substring(0, 1), 26, new Color(0.55f, 0.35f, 0.02f), TextAnchor.MiddleCenter, true);
        }
        if (bloqueada) Estilo.Rect(ico, new Color(1, 1, 1, 0.55f), 28);
        float tx = ico.xMax + 14, tw = r.xMax - 16 - tx;
        Estilo.Texto(new Rect(tx, r.y + 14, tw, Estilo.Alto(c.nombre, 16, tw, true) + 4), c.nombre, 16, Estilo.Tinta, TextAnchor.UpperLeft, true);
        Estilo.Texto(new Rect(r.x + 16, r.y + 80, r.width - 32, 36), c.efecto, 13, Ui.TextoSuave, TextAnchor.UpperLeft);

        var b = new Rect(r.x + 16, r.yMax - 50, r.width - 32, 38);
        if (c.ropa)
        {
            bool puesta = Progreso.Puesta == c.id;
            if (bloqueada)
            {
                // Barra de cuánto le falta de reputación
                float k = Mathf.Clamp01(Progreso.Reputacion / (float)c.reputacion);
                Estilo.Texto(new Rect(b.x, b.y - 2, b.width, 18), $"Te falta reputación: {Progreso.Reputacion}/{c.reputacion}", 12, Ui.TextoSuave, TextAnchor.MiddleLeft, true);
                Estilo.Rect(new Rect(b.x, b.y + 22, b.width, 8), new Color(0, 0, 0, 0.08f), 4);
                if (k > 0.02f) Estilo.Rect(new Rect(b.x, b.y + 22, b.width * k, 8), Estilo.Rosa, 4);
                return;
            }
            if (Ui.Boton(b, puesta ? "Puesta  ·  quitar" : "Ponérmela", puesta ? Ui.Tipo.Exito : Ui.Tipo.Principal))
            { Sonidos.I?.Pop(); Progreso.Puesta = puesta ? "" : c.id; rolPrevia = RolJugador.Galan; }
            return;
        }
        if (Progreso.Tiene(c.id))
        {
            Estilo.Rect(b, new Color(Estilo.Turquesa.r, Estilo.Turquesa.g, Estilo.Turquesa.b, 0.15f), 19);
            Estilo.Texto(b, "✓  Ya la tienes", 15, Estilo.Turquesa, TextAnchor.MiddleCenter, true);
            return;
        }
        bool alcanza = Progreso.Ahorros >= c.precio;
        if (Ui.Boton(b, alcanza ? $"Comprar  ${c.precio:N0}" : $"${c.precio:N0}  ·  te falta ${c.precio - Progreso.Ahorros:N0}", Ui.Tipo.Secundario, null, false, alcanza))
        {
            Sonidos.I?.Pop();
            if (Progreso.Comprar(c)) { mensaje = $"¡Compraste {c.nombre}!"; mensajeHasta = Time.time + 3f; Sonidos.I?.Ding(); }
        }
    }
}
