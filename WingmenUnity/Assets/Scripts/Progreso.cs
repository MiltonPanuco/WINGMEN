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
    public static int DineroInicial => Tiene("cartera") ? 1000 : 800;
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

// Ventana de ahorros, mejoras y ropa (se abre con U en la pantalla de elegir cita).
public class PanelProgreso : MonoBehaviour
{
    public static bool Abierto;
    string mensaje = ""; float mensajeHasta;

    void Update()
    {
        bool eligiendo = Red.I && Red.I.cita && Red.I.cita.Eligiendo && Red.I.Modo != ModoJuego.Wingman;
        if (!eligiendo) { Abierto = false; return; }
        if (!Abierto) { if (Input.GetKeyDown(KeyCode.U) || Mando.Boton(Mando.B.Y)) { Abierto = true; Sonidos.I?.Pop(); } return; }
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.U) || Mando.Boton(Mando.B.B)) Abierto = false;
    }

    void OnGUI()
    {
        if (!Abierto) return;
        GUI.depth = -12;
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720;
        Estilo.Rect(new Rect(0, 0, W, H), new Color(0.05f, 0.02f, 0.06f, 0.7f));
        var p = new Rect(W / 2 - 380, 60, 760, 600);
        Estilo.Tarjeta(p, Estilo.Crema, 16, 6, 3);
        Estilo.Texto(new Rect(p.x, p.y + 12, p.width, 40), "TU CARRERA DE GALÁN", 28, Estilo.Vino, TextAnchor.MiddleCenter, true);
        Estilo.Texto(new Rect(p.x, p.y + 50, p.width, 24),
            $"Ahorros <b>${Progreso.Ahorros:N0}</b>   ·   Reputación <b>{Progreso.Reputacion}</b>   ·   Citas {Progreso.Ganadas}/{Progreso.Jugadas} ganadas",
            16, Estilo.Tinta, TextAnchor.MiddleCenter);

        float y = p.y + 92;
        Estilo.Texto(new Rect(p.x + 30, y, 400, 24), "MEJORAS (con tus ahorros)", 15, Estilo.Vino, TextAnchor.MiddleLeft, true);
        y += 28;
        foreach (var c in Progreso.Cosas)
        {
            if (c.ropa) continue;
            Fila(new Rect(p.x + 30, y, p.width - 60, 52), c); y += 58;
        }
        y += 8;
        Estilo.Texto(new Rect(p.x + 30, y, 400, 24), "ROPA DEL GALÁN (con reputación)", 15, Estilo.Vino, TextAnchor.MiddleLeft, true);
        y += 28;
        foreach (var c in Progreso.Cosas)
        {
            if (!c.ropa) continue;
            Fila(new Rect(p.x + 30, y, p.width - 60, 52), c); y += 58;
        }
        // Que los clics no pasen a las fichas de abajo
        if (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseUp) Event.current.Use();
        if (Time.time < mensajeHasta) Estilo.Texto(new Rect(p.x, p.yMax - 34, p.width, 22), mensaje, 14, Estilo.Vino, TextAnchor.MiddleCenter, true);
        else Estilo.Texto(new Rect(p.x, p.yMax - 34, p.width, 22), "U o ESC para cerrar", 13, Estilo.Tinta, TextAnchor.MiddleCenter);
    }

    void Fila(Rect r, Progreso.Cosa c)
    {
        Estilo.Rect(r, new Color(0, 0, 0, 0.06f), 10);
        Estilo.Texto(new Rect(r.x + 14, r.y + 4, r.width - 200, 24), c.nombre, 16, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 14, r.y + 26, r.width - 200, 22), c.efecto, 13, Estilo.Tinta, TextAnchor.MiddleLeft);
        var b = new Rect(r.xMax - 176, r.y + 8, 164, 36);
        string txt; bool activo; Color col;
        if (c.ropa)
        {
            bool puesta = Progreso.Puesta == c.id;
            if (!Progreso.Disponible(c)) { txt = $"Reputación {c.reputacion}"; activo = false; col = new Color(0, 0, 0, 0.15f); }
            else if (puesta) { txt = "Puesta (quitar)"; activo = true; col = Estilo.Turquesa; }
            else { txt = "Ponérmela"; activo = true; col = Estilo.Rosa; }
        }
        else if (Progreso.Tiene(c.id)) { txt = "Ya la tienes"; activo = false; col = Estilo.Turquesa; }
        else { txt = $"Comprar ${c.precio:N0}"; activo = Progreso.Ahorros >= c.precio; col = activo ? Estilo.Mostaza : new Color(0, 0, 0, 0.15f); }
        Estilo.Rect(b, col, 10);
        Estilo.Texto(b, txt, 15, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        if (activo && GUI.Button(b, GUIContent.none, GUIStyle.none))
        {
            Sonidos.I?.Pop();
            if (c.ropa) Progreso.Puesta = Progreso.Puesta == c.id ? "" : c.id;
            else if (Progreso.Comprar(c)) { mensaje = $"¡Compraste {c.nombre}!"; mensajeHasta = Time.time + 3f; Sonidos.I?.Ding(); }
        }
    }
}
