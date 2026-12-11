// Kit de interfaz para las pantallas de menú (principal, sala, pausa, configuración, elegir cita...).
// Todas comparten lo mismo: panel crema con franja de título color vino, botón redondo de "regresar"
// arriba a la izquierda (también con ESC) y botones con el mismo tamaño, color y reacción al pasar el mouse.
// Coordenadas virtuales de 720 de alto, como Estilo.
using UnityEngine;

public static class Ui
{
    public enum Tipo { Principal, Secundario, Suave, Peligro, Exito, Azul, Oscuro }   // Oscuro: sobre fondos oscuros

    static readonly Color Sombra = new Color(0.07f, 0.02f, 0.06f, 0.55f);
    public static readonly Color Fondo = new Color(0.98f, 0.94f, 0.86f);
    public static readonly Color Linea = new Color(0.12f, 0.07f, 0.1f, 0.12f);
    public static readonly Color TextoSuave = new Color(0.12f, 0.07f, 0.1f, 0.62f);
    public static readonly Color Azul = new Color(0.18f, 0.42f, 0.78f);

    // Velo para que el menú se lea encima del juego
    public static void Velo(float W, float H, float alfa = 0.62f) => Estilo.Rect(new Rect(0, 0, W, H), new Color(0.1f, 0.02f, 0.08f, alfa));

    // Sombra suave en capas (en lugar de la sombra dura de tinta)
    public static void SombraSuave(Rect r, float radio, float alfa = 1f)
    {
        for (int i = 3; i >= 1; i--)
            Estilo.Rect(new Rect(r.x - i * 1.5f, r.y + i * 3f, r.width + i * 3f, r.height + i * 2f), new Color(Sombra.r, Sombra.g, Sombra.b, Sombra.a * 0.33f * alfa), radio + i * 2);
    }

    // Panel con franja de título. Regresa true si se apretó "regresar" (botón o ESC).
    public static bool Panel(Rect r, string titulo, string sub = null, bool regresar = true, string textoRegresar = null)
    {
        SombraSuave(r, 20);
        Estilo.Rect(r, Fondo, 20);
        var banda = new Rect(r.x, r.y, r.width, 64);
        Estilo.Rect(banda, Estilo.Vino, 20);
        Estilo.Rect(new Rect(r.x, r.y + 40, r.width, 24), Estilo.Vino);   // la franja termina recta abajo
        Estilo.Rect(new Rect(r.x, r.y + 64, r.width, 4), Estilo.Mostaza);
        float tx = r.x + 24;
        bool atras = false;
        if (regresar)
        {
            atras = BotonRegresar(new Vector2(r.x + 16, r.y + 12), textoRegresar);
            tx = r.x + 16 + 40 + 14 + (textoRegresar != null ? Estilo.Ancho(textoRegresar, 14, true) + 8 : 0);
        }
        Estilo.Texto(new Rect(tx, r.y, r.xMax - tx - 20, 64), titulo, 26, Estilo.Crema, TextAnchor.MiddleLeft, true);
        if (!string.IsNullOrEmpty(sub))
            Estilo.Texto(new Rect(r.x + 26, r.y + 74, r.width - 52, 22), sub, 14, TextoSuave, TextAnchor.MiddleLeft);
        return atras;
    }

    // El botón redondo de regresar (40 px), con texto opcional a un lado
    public static bool BotonRegresar(Vector2 p, string texto = null, bool oscuro = true)
    {
        float w = 40 + (texto != null ? Estilo.Ancho(texto, 14, true) + 22 : 0);
        var r = new Rect(p.x, p.y, w, 40);
        bool encima = r.Contains(Event.current.mousePosition);
        var relleno = oscuro ? (encima ? Estilo.Mostaza : new Color(1, 1, 1, 0.14f)) : (encima ? Estilo.Mostaza : new Color(0, 0, 0, 0.07f));
        Estilo.Rect(r, relleno, 20);
        var color = encima ? Estilo.Tinta : oscuro ? Estilo.Crema : Estilo.Tinta;
        Estilo.Texto(new Rect(r.x, r.y - 3, 40, 40), "‹", 30, color, TextAnchor.MiddleCenter, true);
        if (texto != null) Estilo.Texto(new Rect(r.x + 36, r.y, w - 44, 40), texto, 14, color, TextAnchor.MiddleLeft, true);
        bool clic = Estilo.Clic(r);
        if (clic) Sonidos.I?.Pop();
        return clic;
    }

    static Color Relleno(Tipo t) => t switch
    {
        Tipo.Principal => Estilo.Rosa,
        Tipo.Secundario => Estilo.Mostaza,
        Tipo.Peligro => Estilo.Rojo,
        Tipo.Exito => Estilo.Verde,
        Tipo.Azul => Azul,
        Tipo.Oscuro => new Color(1, 1, 1, 0.13f),
        _ => new Color(0.12f, 0.07f, 0.1f, 0.08f),
    };

    // Botón del kit. Con 'sub', el título va a la izquierda con una línea de descripción debajo.
    public static bool Boton(Rect r, string texto, Tipo tipo = Tipo.Suave, string sub = null, bool seleccionado = false, bool activo = true)
    {
        var ev = Event.current;
        bool encima = activo && r.Contains(ev.mousePosition);
        var c = Relleno(tipo);
        if (!activo) c = new Color(0.12f, 0.07f, 0.1f, 0.06f);
        float sube = encima || seleccionado ? 2 : 0;
        var rr = new Rect(r.x, r.y - sube, r.width, r.height);
        if (tipo != Tipo.Suave && tipo != Tipo.Oscuro && activo) Estilo.Rect(new Rect(r.x, r.y + 4, r.width, r.height), new Color(0.12f, 0.07f, 0.1f, 0.85f), 14);
        Estilo.Rect(rr, encima ? (tipo == Tipo.Oscuro ? new Color(1, 1, 1, 0.24f) : Color.Lerp(c, Color.white, tipo == Tipo.Suave ? 0f : 0.18f)) : c, 14);
        if (tipo == Tipo.Suave && encima) Estilo.Rect(rr, new Color(0.12f, 0.07f, 0.1f, 0.08f), 14);
        if (seleccionado) Estilo.Rect(rr, tipo == Tipo.Oscuro ? Estilo.Mostaza : Estilo.Tinta, 14, 2.5f);
        bool claro = tipo == Tipo.Principal || tipo == Tipo.Secundario || tipo == Tipo.Suave;
        var tc = !activo ? new Color(0.12f, 0.07f, 0.1f, 0.35f) : claro ? Estilo.Tinta : Estilo.Crema;
        if (string.IsNullOrEmpty(sub))
            Estilo.Texto(rr, texto, r.height >= 56 ? 22 : 19, tc, TextAnchor.MiddleCenter, true);
        else
        {
            Estilo.Texto(new Rect(rr.x + 20, rr.y + 7, rr.width - 40, 30), texto, 22, tc, TextAnchor.MiddleLeft, true);
            Estilo.Texto(new Rect(rr.x + 20, rr.y + 35, rr.width - 40, 22), sub, 13, new Color(tc.r, tc.g, tc.b, 0.72f), TextAnchor.MiddleLeft);
        }
        if (!activo) return false;
        bool clic = Estilo.Clic(r);
        if (clic) Sonidos.I?.Pop();
        return clic;
    }

    // Fila con nombre, descripción y un interruptor Sí/No a la derecha
    public static bool Interruptor(Rect r, string nombre, string sub, bool valor, bool activo = true)
    {
        Estilo.Texto(new Rect(r.x, r.y, r.width - 130, 28), nombre, 17, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        if (!string.IsNullOrEmpty(sub)) Estilo.Texto(new Rect(r.x, r.y + 26, r.width - 130, 20), sub, 12, TextoSuave, TextAnchor.MiddleLeft);
        var b = new Rect(r.xMax - 74, r.y + 8, 74, 34);
        Estilo.Rect(b, valor ? Estilo.Verde : new Color(0.12f, 0.07f, 0.1f, 0.18f), 17);
        var bola = new Rect(valor ? b.xMax - 31 : b.x + 3, b.y + 3, 28, 28);
        Estilo.Rect(bola, Color.white, 14);
        Estilo.Rect(new Rect(r.x, r.yMax - 1, r.width, 1), Linea);
        if (activo && Estilo.Clic(new Rect(r.x, r.y, r.width, r.height))) { Sonidos.I?.Pop(); return !valor; }
        return valor;
    }

    // Fila con nombre, descripción y ‹ valor › a la derecha
    public static int Selector(Rect r, string nombre, string sub, string[] opciones, int valor, bool activo = true)
    {
        Estilo.Texto(new Rect(r.x, r.y, r.width - 210, 28), nombre, 17, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        if (!string.IsNullOrEmpty(sub)) Estilo.Texto(new Rect(r.x, r.y + 26, r.width - 210, 20), sub, 12, TextoSuave, TextAnchor.MiddleLeft);
        var b = new Rect(r.xMax - 196, r.y + 8, 196, 34);
        Estilo.Rect(b, new Color(0.12f, 0.07f, 0.1f, 0.07f), 17);
        var izq = new Rect(b.x, b.y, 38, 34); var der = new Rect(b.xMax - 38, b.y, 38, 34);
        Estilo.Texto(izq, "‹", 24, Estilo.Vino, TextAnchor.MiddleCenter, true);
        Estilo.Texto(der, "›", 24, Estilo.Vino, TextAnchor.MiddleCenter, true);
        Estilo.Texto(new Rect(b.x + 36, b.y, b.width - 72, b.height), opciones[Mathf.Clamp(valor, 0, opciones.Length - 1)], 15, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        Estilo.Rect(new Rect(r.x, r.yMax - 1, r.width, 1), Linea);
        if (!activo) return valor;
        if (Estilo.Clic(izq)) { Sonidos.I?.Pop(); return (valor + opciones.Length - 1) % opciones.Length; }
        if (Estilo.Clic(new Rect(b.x + 38, b.y, b.width - 38, b.height))) { Sonidos.I?.Pop(); return (valor + 1) % opciones.Length; }
        return valor;
    }

    // Pestañas tipo píldora. Regresa la elegida.
    public static int Pestanas(Rect r, string[] nombres, int sel)
    {
        Estilo.Rect(r, new Color(0.12f, 0.07f, 0.1f, 0.07f), r.height / 2);
        float w = r.width / nombres.Length;
        for (int i = 0; i < nombres.Length; i++)
        {
            var b = new Rect(r.x + i * w + 3, r.y + 3, w - 6, r.height - 6);
            bool encima = b.Contains(Event.current.mousePosition);
            if (i == sel) Estilo.Rect(b, Estilo.Vino, b.height / 2);
            else if (encima) Estilo.Rect(b, new Color(0.12f, 0.07f, 0.1f, 0.07f), b.height / 2);
            Estilo.Texto(b, nombres[i], 14, i == sel ? Estilo.Crema : Estilo.Tinta, TextAnchor.MiddleCenter, true);
            if (i != sel && Estilo.Clic(b)) { Sonidos.I?.Pop(); sel = i; }
        }
        return sel;
    }
}
