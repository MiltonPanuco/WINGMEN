// Pausa con ESC (o START): continuar, opciones, cambiar de rol, volver al menú o salir.
// En red el juego no se detiene (los demás siguen jugando); jugando solo, sí se congela el tiempo.
// ESC solo abre la pausa si no hay otra ventana abierta (esa se cierra primero con su propio ESC).
using UnityEngine;

public class MenuPausa : MonoBehaviour
{
    public static bool Abierta { get; private set; }
    bool otraVentanaAntes;
    bool cursorAntes; bool eligiendoRol; int sel;
    float tiempoAntes = 1f;

    static bool OtraVentana()
    {
        var r = Red.I;
        if (r == null) return true;
        return PanelConfig.Abierto || MiniCocina.Abierta || (Rocola.I && Rocola.I.Abierta) || (r.van && (r.van.EnConsola || r.van.Escribiendo)) ||
               (Laptop.I && Laptop.I.Sentado) || (Manejo.I && Manejo.I.Manejando) || (r.cita && r.cita.PanelAbierto) ||
               (r.cita && r.cita.Votando) || PanelProgreso.Abierto;
    }

    void Update()
    {
        if (Red.I == null || Red.I.Modo == ModoJuego.Ninguno) { if (Abierta) Cerrar(); return; }
        bool tecla = Teclas.Abajo(KeyCode.Escape) || Mando.Boton(Mando.B.Start);
        if (Abierta)
        {
            if (PanelConfig.Abierto) return;
            if (tecla || Mando.Boton(Mando.B.B)) { if (eligiendoRol) eligiendoRol = false; else Cerrar(); }
            int n = eligiendoRol ? 6 : Opciones().Length;
            if (Teclas.Abajo(KeyCode.DownArrow) || Mando.Boton(Mando.B.Abajo)) sel = (sel + 1) % n;
            if (Teclas.Abajo(KeyCode.UpArrow) || Mando.Boton(Mando.B.Arriba)) sel = (sel + n - 1) % n;
            if (Teclas.Abajo(KeyCode.Return) || Mando.Boton(Mando.B.A) && !CursorMando.Activo) Elegir(sel);
        }
        else if (tecla && !otraVentanaAntes && Application.isFocused && Time.unscaledTime - enfocadoDesde > 1f) Abrir();
        if (Mando.Boton(Mando.B.Back) && !PanelConfig.Abierto) PanelConfig.I?.Abrir();
    }

    void LateUpdate() => otraVentanaAntes = OtraVentana();
    // Al cambiar de ventana Windows a veces manda un ESC "fantasma": no abrir la pausa por eso
    float enfocadoDesde;
    void OnApplicationFocus(bool f) { enfocadoDesde = Time.unscaledTime; }

    public void Abrir()
    {
        Abierta = true; eligiendoRol = false; sel = 0;
        Debug.Log($"WINGMEN-PAUSA: t={Time.unscaledTime:0.00} foco={Application.isFocused} abierta (" + (Teclas.Mantiene(KeyCode.Escape) ? "ESC" : Mando.Boton(Mando.B.Start, true) ? "Start del mando: " + string.Join(", ", Input.GetJoystickNames()) : "prueba") + ")");
        cursorAntes = Cursor.lockState == CursorLockMode.Locked;
        JugadorFPS.BloquearCursor(false);
        if (Red.I.Modo == ModoJuego.Solo) { tiempoAntes = Time.timeScale; Time.timeScale = 0f; }
        Sonidos.I?.Pop();
    }

    void Cerrar()
    {
        Abierta = false;
        if (Red.I != null && Red.I.Modo == ModoJuego.Solo) Time.timeScale = tiempoAntes;
        if (cursorAntes) JugadorFPS.BloquearCursor(true);
    }

    string[] Opciones()
    {
        bool companero = Red.I.Modo == ModoJuego.Wingman;
        return companero ? new[] { "Continuar", "Opciones", "Cambiar de rol", "Volver al menú", "Salir del juego" }
                         : new[] { "Continuar", "Opciones", "Volver al menú", "Salir del juego" };
    }

    static readonly RolJugador[] RolesElegibles = { RolJugador.Wingman, RolJugador.Ayudante, RolJugador.Chef, RolJugador.Mesero, RolJugador.DJ, RolJugador.Cliente };

    void Elegir(int i)
    {
        Sonidos.I?.Pop();
        if (eligiendoRol)
        {
            Red.I.CambiarRol(RolesElegibles[i]);
            Cerrar();
            return;
        }
        switch (Opciones()[i])
        {
            case "Continuar": Cerrar(); break;
            case "Opciones": PanelConfig.I?.Abrir(); break;
            case "Cambiar de rol": eligiendoRol = true; sel = 0; break;
            case "Volver al menú": Time.timeScale = 1f; Abierta = false; Red.I.VolverAlMenu(); break;
            default: Application.Quit(); break;
        }
    }

    void OnGUI()
    {
        if (!Abierta || PanelConfig.Abierto) return;
        GUI.depth = -18;
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720;
        Ui.Velo(W, H);
        string[] ops = eligiendoRol ? System.Array.ConvertAll(RolesElegibles, Cuerpos.NombreRol) : Opciones();
        bool aviso = !eligiendoRol && Red.I.Modo != ModoJuego.Solo;
        var p = new Rect(W / 2 - 220, H / 2 - (130 + ops.Length * 58) / 2f, 440, 130 + ops.Length * 58 + (aviso ? 16 : 0));
        bool atras = Ui.Panel(p, eligiendoRol ? "¿Qué rol quieres?" : "Pausa", aviso ? "La partida sigue corriendo para los demás" : null, true);
        if (atras) { if (eligiendoRol) eligiendoRol = false; else Cerrar(); return; }
        float y0 = p.y + (aviso ? 104 : 88);
        for (int i = 0; i < ops.Length; i++)
        {
            var b = new Rect(p.x + 28, y0 + i * 58, p.width - 56, 48);
            if (b.Contains(Event.current.mousePosition) && Event.current.type == EventType.MouseMove) sel = i;
            var tipo = eligiendoRol ? Ui.Tipo.Suave : i == 0 ? Ui.Tipo.Principal : ops[i] == "Salir del juego" ? Ui.Tipo.Peligro : Ui.Tipo.Suave;
            if (Ui.Boton(b, ops[i], tipo, null, sel == i)) { Elegir(i); return; }
        }
        if (Mando.Conectado) Estilo.Texto(new Rect(p.x, p.yMax - 24, p.width, 20), "A elegir · B regresar", 12, Ui.TextoSuave, TextAnchor.MiddleCenter);
    }
}
