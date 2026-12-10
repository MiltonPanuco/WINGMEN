// La Van del Wingman. Es un lugar de verdad: el equipo camina por adentro, se puede bajar e ir al
// restaurante, y hasta manejarla (ver Manejo). En la consola (la silla frente a los monitores) el Wingman
// se sienta con E y ahí ve la cita por las cámaras ocultas, escucha el micrófono de la mesa, lee el
// expediente y le habla al audífono. ESPACIO o ESC para pararse: la radio queda sola hasta que regrese.
// Los datos difíciles del expediente vienen cerrados: los abre el Ayudante en su laptop (o un bot).
using System.Collections.Generic;
using UnityEngine;

public class Van : MonoBehaviour
{
    public Camera camaraMesa;      // cámara escondida en la planta junto a la mesa
    public Camera camaraComedor;   // cámara de seguridad del comedor
    public Renderer monitorMesa;   // pantallas dentro de la Van
    public Renderer monitorComedor;
    public Transform consola;      // la silla: posición y hacia dónde mira
    public Transform puntoInicio;  // donde aparece el Wingman al conectarse
    public Transform puntoAyudante;
    public Transform carroceria;   // toda la Van (se mueve cuando la manejan)

    static Dictionary<string, string> Etiquetas => Mundo.Etiquetas;
    static readonly KeyCode[] TeclasSenal =
    {
        KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Q, KeyCode.W, KeyCode.E, KeyCode.R,
    };
    static readonly string[] NombreTecla = { "1", "2", "3", "4", "Q", "W", "E", "R" };
    const float DistanciaConsola = 1.6f;

    bool preparada;    // el Wingman ya está en la partida
    bool activa;       // sentado en la consola (se ve la interfaz)
    public bool EnConsola => activa;
    RenderTexture rtMesa, rtComedor;
    AudioListener microfono, oidos;
    bool escribiendo;
    public bool Escribiendo => escribiendo;
    string mensaje = "";
    readonly List<(string texto, float cuando)> bitacora = new List<(string, float)>();
    readonly HashSet<string> avisosVistos = new HashSet<string>();
    string ultimaSenal = ""; float ultimaSenalHasta;
    string ultimoAviso = ""; float ultimoAvisoHasta;

    JugadorFPS Jugador => Red.I.jugador;

    // Se llama cuando el Wingman entra a la partida: prende cámaras y pantallas y lo pone en la Van.
    public bool Lista => preparada;

    public void Preparar(Transform inicio)
    {
        // Se puede llamar otra vez (al cambiar de rol en la pausa): se reusa lo que ya había
        preparada = true;
        // En el celular, la mitad de pixeles: se ven en una pantallita igual
        bool cel = Application.isMobilePlatform || Tactil.Activo;
        if (!rtMesa) rtMesa = new RenderTexture(cel ? 854 : 1280, cel ? 480 : 720, 24) { name = "Camara mesa" };
        if (!rtComedor) rtComedor = new RenderTexture(cel ? 426 : 640, cel ? 240 : 360, 24) { name = "Camara comedor" };
        camaraMesa.targetTexture = rtMesa;
        camaraComedor.targetTexture = rtComedor;
        camaraMesa.enabled = camaraComedor.enabled = true;
        if (monitorMesa) monitorMesa.material.SetTexture("_BaseMap", rtMesa);
        if (monitorComedor) monitorComedor.material.SetTexture("_BaseMap", rtComedor);
        microfono = camaraMesa.GetComponent<AudioListener>();
        if (!microfono) microfono = camaraMesa.gameObject.AddComponent<AudioListener>(); // el micrófono escondido en la mesa
        microfono.enabled = false;
        oidos = Jugador.camara.GetComponent<AudioListener>();
        Globo.camaraExtra = camaraMesa.transform;
        if (inicio) Jugador.Teletransportar(inicio.position, inicio.rotation);
        Aviso("Conectando con el Galán...");
    }

    public void Sentarse()
    {
        if (activa) return;
        activa = true;
        if (consola) Jugador.Teletransportar(consola.position, consola.rotation);
        Jugador.enabled = false;
        if (oidos) oidos.enabled = false;
        microfono.enabled = true;
        JugadorFPS.BloquearCursor(false);
        Sonidos.I?.Pop();
    }

    public void Levantarse()
    {
        if (!activa) return;
        activa = false;
        escribiendo = false;
        Jugador.enabled = true;
        microfono.enabled = false;
        if (oidos) oidos.enabled = true;
        JugadorFPS.BloquearCursor(true);
        Sonidos.I?.Pop();
    }

    bool CercaDeLaConsola =>
        consola && Vector3.Distance(Flat(Jugador.transform.position), Flat(consola.position)) < DistanciaConsola;

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

    public void Aviso(string texto)
    {
        bitacora.Add((texto, Time.time));
        if (bitacora.Count > 7) bitacora.RemoveAt(0);
        ultimoAviso = texto;
        ultimoAvisoHasta = Time.time + 4f;
    }

    void Update()
    {
        if (!preparada) return;

        var f = Red.I.UltimaFoto;
        if (f != null)
            foreach (var a in f.avisos)
                if (avisosVistos.Add(a)) Aviso(a);

        // Cada cámara dibuja el restaurante entero otra vez: solo vale la pena si alguien puede ver
        // los monitores (sentado en la van o parado cerca de ellos). Antes corrían siempre, para todos.
        bool senal = Mundo.I == null || Mundo.I.VanConSenal;
        var vista = Camera.main;
        // Los monitores solo se ven desde adentro de la Van (o asomándose por la puerta)
        bool alguienVe = activa || (vista && monitorMesa && !(Manejo.I && Manejo.I.Manejando) && ((Manejo.I && Manejo.I.Adentro(vista.transform.position))
                         || (vista.transform.position - monitorMesa.transform.position).sqrMagnitude < 4.5f * 4.5f));
        bool prender = senal && alguienVe;
        if (camaraMesa.enabled != prender) camaraMesa.enabled = camaraComedor.enabled = prender;

        if (PanelConfig.Abierto || !activa) return;
        if (escribiendo) return; // el teclado es del cuadro de texto
        if (Teclas.Abajo(KeyCode.Escape) || Teclas.Abajo(KeyCode.Space)) { Levantarse(); return; }
        for (int i = 0; i < TeclasSenal.Length; i++)
            if (Teclas.Abajo(TeclasSenal[i])) Senal(Red.Senales[i]);
        if (Teclas.Abajo(KeyCode.T) || Teclas.Abajo(KeyCode.Return)) { escribiendo = true; mensaje = ""; }
    }

    void Senal(string texto)
    {
        Red.I.MandarSenal(texto);
        ultimaSenal = texto;
        ultimaSenalHasta = Time.time + 2f;
        Sonidos.I?.Blip(1.8f);
    }

    // ================= INTERFAZ =================
    Texture2D blanco;
    GUIStyle estilo, campo;

    void OnGUI()
    {
        if (!preparada) return;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            campo = new GUIStyle(GUI.skin.textField) { fontSize = 18 };
        }

        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720f;
        if (!activa) { DePie(W, H); return; }
        var f = Red.I.UltimaFoto;
        var exp = Red.I.Expediente;

        // Interior de la Van
        Rect(new Rect(0, 0, W, H), new Color(0.09f, 0.07f, 0.1f));
        Rect(new Rect(0, 0, W, 34), new Color(0.55f, 0.07f, 0.16f));
        Txt(new Rect(14, 4, 600, 26), "<b>LA VAN</b>  ·  centro de operaciones", 17, Color.white);
        var levantarse = new Rect(W / 2 - 110, 5, 220, 24);
        Rect(levantarse, levantarse.Contains(Event.current.mousePosition) ? new Color(1, 1, 1, 0.3f) : new Color(1, 1, 1, 0.15f));
        Txt(levantarse, "Levantarse  (ESPACIO)", 13, Color.white, TextAnchor.MiddleCenter);
        if (!escribiendo && Estilo.Clic(levantarse)) Levantarse();
        string conexion = f != null ? "<color=#7CFC00>● En línea con el Galán</color>" : "<color=#FFD24C>● Conectando...</color>";
        Txt(new Rect(W - 330, 6, 320, 24), conexion, 14, Color.white, TextAnchor.MiddleRight);

        // ---- Monitor principal ----
        float mw = Mathf.Min(W - 420, 820), mh = mw * 9f / 16f;
        var monitor = new Rect(16, 46, mw, mh);
        Rect(new Rect(monitor.x - 6, monitor.y - 6, monitor.width + 12, monitor.height + 12), new Color(0.02f, 0.02f, 0.03f));
        if (rtMesa) GUI.DrawTexture(monitor, rtMesa, ScaleMode.ScaleAndCrop);
        bool rec = Mathf.Repeat(Time.time, 1f) < 0.6f;
        Txt(new Rect(monitor.x + 10, monitor.y + 6, 400, 22), (rec ? "<color=#FF3B3B>●</color>" : "  ") + " REC   CÁM 1 · MESA DE LA VELA", 14, Color.white);

        // Mini monitor del comedor
        var mini = new Rect(monitor.xMax - 210, monitor.y + 10, 200, 112);
        Rect(new Rect(mini.x - 3, mini.y - 3, mini.width + 6, mini.height + 6), new Color(0, 0, 0, 0.8f));
        if (rtComedor) GUI.DrawTexture(mini, rtComedor, ScaleMode.ScaleAndCrop);
        Txt(new Rect(mini.x + 4, mini.y + 2, 190, 18), "CÁM 2 · COMEDOR", 11, Color.white);

        bool conSenal = Mundo.I == null || Mundo.I.VanConSenal;
        if (!conSenal)
        {
            Rect(monitor, new Color(0.12f, 0.12f, 0.14f));
            for (int i = 0; i < 40; i++)
                Rect(new Rect(monitor.x, monitor.y + Random.value * monitor.height, monitor.width, 2), new Color(1, 1, 1, Random.value * 0.25f));
            Centro(monitor, "<b>SIN SEÑAL</b>\n<size=16>La Van está muy lejos del restaurante. Acérquenla.</size>");
        }
        else if (Mundo.I && Mundo.I.Senal < 1f)
        {
            // Señal débil: la imagen tiene estática y el micrófono se oye más bajito
            float mala = 1f - Mundo.I.Senal;
            for (int i = 0; i < (int)(mala * 50); i++)
                Rect(new Rect(monitor.x, monitor.y + Random.value * monitor.height, monitor.width, 2), new Color(1, 1, 1, Random.value * 0.3f * mala));
            Txt(new Rect(monitor.x + 14, monitor.yMax - 30, 400, 24), $"<color=#FFD24C>▲ Señal débil {Mundo.I.Senal * 100:0}%</color>", 14, Color.white);
        }
        var mundo = Mundo.I ? Mundo.I.Estado : null;
        if (mundo != null && mundo.ventanaQueda > 0)
            Txt(new Rect(monitor.x, monitor.y + 94, monitor.width, 30), $"<b>¡Ella va a voltear a la calle en {mundo.ventanaQueda:0} s! ¡Muevan la Van!</b>", 19, new Color(1f, 0.55f, 0.3f), TextAnchor.MiddleCenter);

        if (f != null && conSenal)
        {
            // Lo que se oye por el micrófono
            if (!string.IsNullOrEmpty(f.subTexto) && f.fase >= 2)
            {
                string quien = string.IsNullOrEmpty(f.subQuien) ? "" : $"<b>{(f.subQuien == "Tú" ? "Galán" : f.subQuien)}:</b> ";
                var r = new Rect(monitor.x + 30, monitor.yMax - 70, monitor.width - 60, 58);
                Rect(r, new Color(0, 0, 0, 0.72f));
                Txt(new Rect(r.x + 10, r.y, r.width - 20, r.height), quien + f.subTexto, 17,
                    f.subQuien == "Tú" ? new Color(0.7f, 0.85f, 1f) : new Color(1f, 0.8f, 0.9f), TextAnchor.MiddleCenter);
            }

            if (f.fase == 0) Centro(monitor, "El Galán está eligiendo con quién es la cita...");
            else if (f.fase == 1) Centro(monitor, "El Galán va entrando al restaurante.\nLee el expediente mientras.");
            else if (f.fase == 3) Centro(monitor, $"<b>{f.finTitulo}</b>\n<size=16>\"{f.finFrase}\"</size>");

            if (f.celular && f.mirando && Mathf.Repeat(Time.time, 0.5f) < 0.3f)
                Txt(new Rect(monitor.x, monitor.y + 34, monitor.width, 30), "<b>¡ESTÁ EN EL CELULAR Y ELLA LO ESTÁ VIENDO!</b>", 20, new Color(1f, 0.35f, 0.35f), TextAnchor.MiddleCenter);
            if (f.asentir)
                Txt(new Rect(monitor.x, monitor.y + 64, monitor.width, 26), "Ella está contando algo importante: que asienta (Q)", 16, new Color(1f, 0.75f, 0.9f), TextAnchor.MiddleCenter);
        }
        else Centro(monitor, "Buscando la señal de las cámaras...");

        // ---- Opciones que tiene el Galán ----
        float y = monitor.yMax + 14;
        if (f != null && f.opciones.Length > 0)
        {
            float frac = f.tiempoMax > 0 ? Mathf.Clamp01(f.tiempo / f.tiempoMax) : 0;
            Rect(new Rect(16, y, mw, 6), new Color(1, 1, 1, 0.15f));
            Rect(new Rect(16, y, mw * frac, 6), frac < 0.3f ? new Color(0.9f, 0.2f, 0.2f) : new Color(1f, 0.6f, 0.2f));
            y += 10;
            Txt(new Rect(16, y, mw, 20), $"Lo que el Galán puede contestar  ·  {Mathf.CeilToInt(f.tiempo)} s", 13, new Color(1, 1, 1, 0.7f));
            y += 22;
            for (int i = 0; i < f.opciones.Length; i++)
            {
                var r = new Rect(16, y, mw, 30);
                Rect(r, new Color(1, 1, 1, 0.9f));
                Txt(new Rect(r.x + 10, r.y, r.width - 20, r.height), $"<b>{i + 1})</b>  {f.opciones[i]}", 14, Color.black, TextAnchor.MiddleLeft);
                y += 34;
            }
        }

        // ---- Señales ----
        float sy = H - 92;
        Txt(new Rect(16, sy - 22, 600, 20), "Señales al audífono del Galán (o hablen por Discord)", 13, new Color(1, 1, 1, 0.7f));
        float bw = (mw - 7 * 6) / 8f;
        for (int i = 0; i < Red.Senales.Length; i++)
        {
            var r = new Rect(16 + i * (bw + 6), sy, bw, 52);
            Color c = i < 4 ? new Color(0.15f, 0.45f, 0.75f) : new Color(0.55f, 0.15f, 0.45f);
            if (BotonSenal(r, $"<b>{NombreTecla[i]}</b>\n<size=11>{Corto(i)}</size>", c)) Senal(Red.Senales[i]);
        }
        if (Time.time < ultimaSenalHasta)
            Txt(new Rect(16, sy + 56, mw, 20), $"Enviado: \"{ultimaSenal}\"", 13, new Color(0.6f, 1f, 0.6f));
        else if (Tactil.Activo)
        {
            float fx = 16 + Estilo.Ficha(16, sy + 58, "T", "Escribirle un mensaje") + 12;
            fx += Estilo.Ficha(fx, sy + 58, "ESPACIO", "Levantarte") + 12;
            Estilo.Ficha(fx, sy + 58, "F1", "Configuración");
        }
        else
            Txt(new Rect(16, sy + 56, mw, 20), "T o ENTER para escribirle un mensaje  ·  F1 configuración", 13, new Color(1, 1, 1, 0.5f));

        if (escribiendo) CuadroMensaje(W, H);

        // ---- Panel derecho: expediente, medidores y bitácora ----
        float px = 16 + mw + 18, pw = W - px - 16;
        var panel = new Rect(px, 46, pw, H - 62);
        Rect(panel, new Color(0.93f, 0.88f, 0.75f));       // folder de papel
        Rect(new Rect(px, 46, pw, 30), new Color(0.82f, 0.72f, 0.5f));
        string nombre = exp != null && Datos.Personajes.TryGetValue(exp.pj[0], out var pj) ? pj.nombre.ToUpper() : "???";
        Txt(new Rect(px + 12, 48, pw - 24, 26), $"<b>EXPEDIENTE CONFIDENCIAL · {nombre}</b>", 14, new Color(0.3f, 0.1f, 0.05f));

        float ey = 84;
        if (exp != null)
        {
            for (int i = 0; i < exp.claves.Length; i++)
            {
                Etiquetas.TryGetValue(exp.claves[i], out var etiqueta);
                bool abierto = Mundo.I == null || Mundo.I.Abierto(exp.claves[i]);
                string valor = abierto ? exp.valores[i] : "<color=#8A6A5A>▒▒▒▒▒ (lo está descifrando el ayudante)</color>";
                Txt(new Rect(px + 12, ey, pw - 24, 20), $"<b>{etiqueta ?? exp.claves[i]}:</b> {valor}", 14, new Color(0.15f, 0.1f, 0.1f));
                ey += 21;
            }
        }
        else { Txt(new Rect(px + 12, ey, pw - 24, 40), "Esperando a que el Galán elija la cita...", 14, new Color(0.3f, 0.2f, 0.2f)); ey += 40; }

        ey += 8;
        if (f != null && f.fase >= 1)
        {
            Medidor(new Rect(px + 12, ey, pw - 24, 28), "Química", f.q, new Color(0.91f, 0.12f, 0.39f)); ey += 31;
            Medidor(new Rect(px + 12, ey, pw - 24, 28), "Paciencia", f.p, new Color(0.26f, 0.63f, 0.28f)); ey += 31;
            Medidor(new Rect(px + 12, ey, pw - 24, 28), "Sospecha", f.s, new Color(0.48f, 0.12f, 0.64f)); ey += 31;
            Txt(new Rect(px + 12, ey, pw - 24, 20), $"Red flags <b>{f.rf}/5</b>   ·   Cartera <b>${f.dinero}</b>   ·   Cuenta <b>${f.cuenta}</b>", 13, new Color(0.15f, 0.1f, 0.1f));
            ey += 26;
        }

        Rect(new Rect(px + 8, ey, pw - 16, panel.yMax - ey - 8), new Color(0.1f, 0.08f, 0.1f, 0.9f));
        Txt(new Rect(px + 16, ey + 4, pw - 32, 18), "<b>BITÁCORA</b>", 12, new Color(1, 1, 1, 0.6f));
        float by = ey + 24;
        for (int i = bitacora.Count - 1; i >= 0 && by < panel.yMax - 30; i--)
        {
            Txt(new Rect(px + 16, by, pw - 32, 36), bitacora[i].texto, 12, new Color(1, 1, 1, i == bitacora.Count - 1 ? 0.95f : 0.6f));
            by += 34;
        }
    }

    // De pie: la mira, los letreros y los avisos los dibuja Interaccion. Aquí solo el recordatorio de la radio.
    void DePie(float W, float H)
    {
        if (Red.I.MiRol != RolJugador.Wingman || CercaDeLaConsola) return;
        Txt(new Rect(16, H - 58, 520, 26), "<color=#FFD24C>●</color> Estás lejos de la radio: el Galán no te oye", 14, new Color(1, 1, 1, 0.85f));
    }

    static string Corto(int i) => i < 4 ? $"Di la {i + 1}" : i == 4 ? "¡Asiente!" : i == 5 ? "¡Guarda el cel!" : i == 6 ? "Pide algo" : "Improvisa";

    void CuadroMensaje(float W, float H)
    {
        var r = new Rect(W / 2 - 300, H / 2 - 40, 600, 120);
        Rect(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.5f));
        Rect(r, new Color(0.15f, 0.12f, 0.18f));
        Txt(new Rect(r.x + 12, r.y + 4, r.width - 24, 20), "Mensaje al audífono (ENTER manda, ESC cancela):", 13, Color.white);
        GUI.SetNextControlName("mensaje");
        mensaje = GUI.TextField(new Rect(r.x + 12, r.y + 30, r.width - 24, 36), mensaje, 90, campo);
        GUI.FocusControl("mensaje");

        // Botones (en el celular no hay ENTER ni ESC)
        var cancelar = new Rect(r.xMax - 252, r.y + 76, 116, 34); var mandar = new Rect(r.xMax - 128, r.y + 76, 116, 34);
        Rect(cancelar, new Color(1, 1, 1, 0.15f)); Txt(cancelar, "Cancelar", 14, Color.white, TextAnchor.MiddleCenter);
        Rect(mandar, new Color(0.15f, 0.45f, 0.75f)); Txt(mandar, "<b>Mandar</b>", 14, Color.white, TextAnchor.MiddleCenter);
        if (Estilo.Clic(cancelar)) { escribiendo = false; return; }
        if (Estilo.Clic(mandar)) { if (!string.IsNullOrWhiteSpace(mensaje)) Senal(mensaje); escribiendo = false; return; }

        var e = Event.current;
        if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
        {
            if (!string.IsNullOrWhiteSpace(mensaje)) Senal(mensaje);
            escribiendo = false; e.Use();
        }
        else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { escribiendo = false; e.Use(); }
    }

    void Centro(Rect r, string texto)
    {
        Rect(new Rect(r.x, r.y + r.height / 2 - 40, r.width, 80), new Color(0, 0, 0, 0.6f));
        Txt(new Rect(r.x, r.y + r.height / 2 - 40, r.width, 80), texto, 20, Color.white, TextAnchor.MiddleCenter);
    }

    void Medidor(Rect r, string nombre, int valor, Color c)
    {
        Txt(new Rect(r.x, r.y - 2, r.width, 20), $"{nombre}  <b>{valor}</b>", 12, new Color(0.15f, 0.1f, 0.1f));
        Rect(new Rect(r.x, r.y + 18, r.width, 8), new Color(0, 0, 0, 0.15f));
        Rect(new Rect(r.x, r.y + 18, r.width * valor / 100f, 8), c);
    }

    bool BotonSenal(Rect r, string texto, Color c)
    {
        bool encima = r.Contains(Event.current.mousePosition);
        Rect(r, encima ? Color.Lerp(c, Color.white, 0.25f) : c);
        Txt(r, texto, 16, Color.white, TextAnchor.MiddleCenter);
        return !escribiendo && Estilo.Clic(r);
    }

    void Rect(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, blanco); GUI.color = Color.white; }

    void Txt(Rect r, string t, int tam, Color c, TextAnchor ancla = TextAnchor.UpperLeft)
    {
        estilo.fontSize = tam;
        estilo.alignment = ancla;
        estilo.normal.textColor = c;
        GUI.Label(r, Estilo.Glifos(t), estilo);
    }
}
