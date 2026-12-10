// La laptop del Ayudante, en la Van. Sentado ahí ve qué datos del expediente siguen cerrados y los
// descifra con minijuegos rápidos:
//   · Contraseña: se ve un patrón de flechas un momento y hay que repetirlo.
//   · Descifrar: las letras vienen revueltas; hay que elegir la palabra correcta.
//   · Llamar a su amiga: atinarle al momento justo (ENTER o clic) tres veces.
// Cada dato que abre le llega al Wingman (y al Galán como aviso). ESPACIO o ESC para levantarse.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Laptop : MonoBehaviour
{
    public static Laptop I;
    public Transform asiento;          // la silla frente a la laptop (en la Van)

    public bool Sentado { get; private set; }

    enum Juego { Ninguno, Flechas, Letras, Llamada }
    Juego juego;
    string clave = "";
    float bloqueadoHasta;
    string mensaje = ""; float mensajeHasta;

    // Flechas
    static readonly KeyCode[] Teclas = { KeyCode.LeftArrow, KeyCode.UpArrow, KeyCode.RightArrow, KeyCode.DownArrow };
    static readonly string[] TxtFlechas = { "←", "↑", "→", "↓" };
    readonly List<int> patron = new List<int>();
    int avance; float mostrarHasta;
    // Letras
    string revuelto = ""; string[] opciones = new string[0]; int correcta;
    // Llamada
    float aguja, vel = 1.1f, zona; int aciertos;


    void Awake() { I = this; }

    public void Sentarse()
    {
        if (Sentado) return;
        Sentado = true;
        var j = Red.I.jugador;
        if (asiento) j.Teletransportar(asiento.position, asiento.rotation);
        j.enabled = false;
        JugadorFPS.BloquearCursor(false);
        Sonidos.I?.Pop();
    }

    public void Levantarse()
    {
        if (!Sentado) return;
        Sentado = false; juego = Juego.Ninguno;
        Red.I.jugador.enabled = true;
        JugadorFPS.BloquearCursor(true);
        Sonidos.I?.Pop();
    }

    void Update()
    {
        if (!Sentado || PanelConfig.Abierto) return;
        if (global::Teclas.Abajo(KeyCode.Space) || (global::Teclas.Abajo(KeyCode.Escape) && juego == Juego.Ninguno)) { Levantarse(); return; }
        if (global::Teclas.Abajo(KeyCode.Escape)) { juego = Juego.Ninguno; return; }

        switch (juego)
        {
            case Juego.Flechas:
                if (Time.time < mostrarHasta) break;
                for (int i = 0; i < 4; i++)
                {
                    if (!global::Teclas.Abajo(Teclas[i])) continue;
                    if (i == patron[avance]) { avance++; Sonidos.I?.Blip(1.6f); if (avance >= patron.Count) Gano(); }
                    else Fallo("Contraseña incorrecta");
                }
                break;
            case Juego.Letras:
                for (int i = 0; i < opciones.Length; i++)
                    if (global::Teclas.Abajo(KeyCode.Alpha1 + i)) ElegirLetras(i);
                break;
            case Juego.Llamada:
                aguja += vel * Time.deltaTime;
                if (aguja > 1f || aguja < 0f) { vel = -vel; aguja = Mathf.Clamp01(aguja); }
                if (global::Teclas.Abajo(KeyCode.Return) || global::Teclas.Abajo(KeyCode.KeypadEnter)) Atinar();
                break;
        }
    }

    // ================= MINIJUEGOS =================
    void Empezar(string k)
    {
        if (Time.time < bloqueadoHasta) return;
        clave = k;
        var exp = Red.I.Expediente;
        int i = System.Array.IndexOf(exp.claves, k);
        string valor = i >= 0 ? exp.valores[i] : "";
        var otros = Datos.OpcionesDe(k).Where(x => x != valor).OrderBy(_ => Random.value).Take(2).ToList();
        juego = (Juego)Random.Range(1, otros.Count >= 2 ? 4 : 3);
        if (juego == Juego.Letras && otros.Count < 2) juego = Juego.Flechas;
        switch (juego)
        {
            case Juego.Flechas:
                patron.Clear();
                for (int n = 0; n < 5; n++) patron.Add(Random.Range(0, 4));
                avance = 0; mostrarHasta = Time.time + 2.4f;
                break;
            case Juego.Letras:
                revuelto = Revolver(valor);
                var lista = new List<string>(otros) { valor };
                lista = lista.OrderBy(_ => Random.value).ToList();
                opciones = lista.ToArray(); correcta = lista.IndexOf(valor);
                break;
            case Juego.Llamada:
                aguja = 0; vel = Random.Range(0.9f, 1.3f); aciertos = 0; zona = Random.Range(0.25f, 0.75f);
                break;
        }
        Sonidos.I?.Pop();
    }

    static string Revolver(string s)
    {
        var letras = s.Replace(" ", "").ToUpperInvariant().ToCharArray();
        for (int i = letras.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (letras[i], letras[j]) = (letras[j], letras[i]); }
        return string.Join(" ", letras);
    }

    void ElegirLetras(int i)
    {
        if (i == correcta) Gano(); else Fallo("Esa no era");
    }

    void Atinar()
    {
        if (Mathf.Abs(aguja - zona) < 0.09f)
        {
            aciertos++; Sonidos.I?.Blip(1.4f + aciertos * 0.2f);
            zona = Random.Range(0.2f, 0.8f); vel *= 1.15f;
            if (aciertos >= 3) Gano();
        }
        else { aciertos = Mathf.Max(0, aciertos - 1); Sonidos.I?.Buzzer(); Aviso("¡Te colgó! Vuelve a intentar"); }
    }

    void Gano()
    {
        Mundo.I.Accion("abrir " + clave);
        Sonidos.I?.Ding();
        Aviso($"¡Descifrado! {Mundo.Etiquetas[clave]}");
        juego = Juego.Ninguno;
    }

    void Fallo(string texto)
    {
        Sonidos.I?.Buzzer();
        Aviso(texto + ". Espera 4 segundos...");
        juego = Juego.Ninguno;
        bloqueadoHasta = Time.time + 4f;
    }

    void Aviso(string t) { mensaje = t; mensajeHasta = Time.time + 3f; }

    // ================= INTERFAZ =================
    Texture2D blanco; GUIStyle estilo;

    void OnGUI()
    {
        if (!Sentado) return;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720f;

        Caja(new Rect(0, 0, W, H), new Color(0.06f, 0.05f, 0.08f, 0.94f), 0);
        var pantalla = new Rect(W / 2 - 520, 30, 1040, 640);
        Caja(new Rect(pantalla.x - 14, pantalla.y - 14, pantalla.width + 28, pantalla.height + 28), new Color(0.18f, 0.18f, 0.22f), 22);
        Caja(pantalla, new Color(0.1f, 0.16f, 0.28f), 10);
        Txt(new Rect(pantalla.x + 18, pantalla.y + 10, 600, 30), "<b>LAPTOP DEL AYUDANTE</b>  ·  investigación en curso", 18, Color.white);
        var levantarse = new Rect(pantalla.xMax - 230, pantalla.y + 10, 212, 28);
        Caja(levantarse, levantarse.Contains(Event.current.mousePosition) ? new Color(1, 1, 1, 0.3f) : new Color(1, 1, 1, 0.14f), 8);
        Txt(levantarse, "Levantarse (ESPACIO)", 14, Color.white, TextAnchor.MiddleCenter);
        if (GUI.Button(levantarse, GUIContent.none, GUIStyle.none)) { Levantarse(); return; }

        // ---- Lista del expediente ----
        var exp = Red.I.Expediente;
        float x = pantalla.x + 18, y = pantalla.y + 56, ancho = 430;
        if (exp == null || exp.claves.Length == 0)
            Txt(new Rect(x, y, ancho, 60), "Todavía no hay cita. Cuando el Galán la elija, aquí aparece el expediente.", 15, new Color(1, 1, 1, 0.7f));
        else
        {
            string nombre = Datos.Personajes.TryGetValue(exp.pj[0], out var pj) ? pj.nombre : "?";
            Txt(new Rect(x, y, ancho, 24), $"Expediente de <b>{nombre}</b>", 16, new Color(1f, 0.85f, 0.9f));
            y += 30;
            for (int i = 0; i < exp.claves.Length; i++)
            {
                var k = exp.claves[i];
                bool abierto = Mundo.I.Abierto(k);
                var r = new Rect(x, y, ancho, 38);
                Caja(r, abierto ? new Color(0.2f, 0.45f, 0.3f, 0.6f) : new Color(1, 1, 1, 0.08f), 8);
                Mundo.Etiquetas.TryGetValue(k, out var etiqueta);
                if (abierto) Txt(new Rect(r.x + 12, r.y, r.width - 24, r.height), $"<b>{etiqueta}:</b> {exp.valores[i]}", 14, Color.white, TextAnchor.MiddleLeft);
                else
                {
                    Txt(new Rect(r.x + 12, r.y, r.width - 140, r.height), $"<b>{etiqueta}:</b> ▒▒▒▒▒▒", 14, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft);
                    var b = new Rect(r.xMax - 124, r.y + 5, 116, 28);
                    bool puede = juego == Juego.Ninguno && Time.time >= bloqueadoHasta;
                    Caja(b, puede ? (b.Contains(Event.current.mousePosition) ? new Color(1f, 0.85f, 0.3f) : new Color(0.95f, 0.6f, 0.15f)) : new Color(0.4f, 0.4f, 0.4f), 6);
                    Txt(b, "Descifrar", 13, puede ? Color.black : Color.white, TextAnchor.MiddleCenter);
                    if (puede && GUI.Button(b, GUIContent.none, GUIStyle.none)) Empezar(k);
                }
                y += 42;
            }
        }

        // ---- Minijuego ----
        var panel = new Rect(pantalla.x + 470, pantalla.y + 56, pantalla.width - 490, pantalla.height - 76);
        Caja(panel, new Color(0, 0, 0, 0.35f), 12);
        float cx = panel.x + 20, cw = panel.width - 40;
        switch (juego)
        {
            case Juego.Ninguno:
                Txt(new Rect(cx, panel.y + 30, cw, 200),
                    "<b>Elige un dato cerrado y dale \"Descifrar\".</b>\n\nCada dato que abras le llega al Wingman en la Van para que se lo pase al Galán.\n\n" +
                    "Si te aburres de la pantalla, en la cocina hay uniformes de mesero: con uno puedes llevar platillos a la mesa de la cita sin que sospeche.",
                    15, new Color(1, 1, 1, 0.85f));
                if (Time.time < bloqueadoHasta) Txt(new Rect(cx, panel.yMax - 60, cw, 30), $"Sistema bloqueado: {bloqueadoHasta - Time.time:0.0} s", 16, new Color(1f, 0.5f, 0.5f), TextAnchor.MiddleCenter);
                break;
            case Juego.Flechas:
                Txt(new Rect(cx, panel.y + 20, cw, 30), "<b>Hackeando su cuenta...</b>  Memoriza la contraseña", 18, Color.white, TextAnchor.MiddleCenter);
                string fila = "";
                for (int i = 0; i < patron.Count; i++)
                    fila += Time.time < mostrarHasta ? TxtFlechas[patron[i]] + "  " : i < avance ? $"<color=#7CFC00>{TxtFlechas[patron[i]]}</color>  " : "•  ";
                Txt(new Rect(cx, panel.y + 120, cw, 80), fila, 54, Color.white, TextAnchor.MiddleCenter);
                if (Tactil.Activo && Time.time >= mostrarHasta)
                    for (int i = 0; i < 4; i++) Estilo.Tecla(cx + cw / 2 - 150 + i * 80, panel.y + 280, TxtFlechas[i], false, 60);
                Txt(new Rect(cx, panel.y + 240, cw, 30), Time.time < mostrarHasta ? "¡Míralas bien!" : Tactil.Activo ? "Ahora escríbela tocando las flechas" : "Ahora escríbela con las flechas del teclado", 16, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter);
                break;
            case Juego.Letras:
                Txt(new Rect(cx, panel.y + 20, cw, 30), "<b>Descifrando su chat...</b>  ¿Qué palabra es?", 18, Color.white, TextAnchor.MiddleCenter);
                Txt(new Rect(cx, panel.y + 70, cw, 70), revuelto, 30, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
                for (int i = 0; i < opciones.Length; i++)
                {
                    var b = new Rect(cx + 40, panel.y + 170 + i * 60, cw - 80, 48);
                    Caja(b, b.Contains(Event.current.mousePosition) ? new Color(1f, 0.85f, 0.3f) : new Color(1, 1, 1, 0.15f), 10);
                    Txt(b, $"<b>{i + 1})</b>  {opciones[i]}", 17, b.Contains(Event.current.mousePosition) ? Color.black : Color.white, TextAnchor.MiddleCenter);
                    if (GUI.Button(b, GUIContent.none, GUIStyle.none)) ElegirLetras(i);
                }
                break;
            case Juego.Llamada:
                Txt(new Rect(cx, panel.y + 20, cw, 30), "<b>Llamando a su mejor amiga...</b>", 18, Color.white, TextAnchor.MiddleCenter);
                Txt(new Rect(cx, panel.y + 56, cw, 24), "Presiona ENTER (o clic) cuando la aguja esté en lo verde. Necesitas 3 seguidas.", 14, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter);
                var barra = new Rect(cx + 20, panel.y + 160, cw - 40, 40);
                Caja(barra, new Color(1, 1, 1, 0.12f), 8);
                Caja(new Rect(barra.x + barra.width * (zona - 0.09f), barra.y, barra.width * 0.18f, barra.height), new Color(0.3f, 0.85f, 0.4f), 6);
                Caja(new Rect(barra.x + barra.width * aguja - 3, barra.y - 10, 6, barra.height + 20), Color.white, 3);
                Txt(new Rect(cx, panel.y + 230, cw, 40), new string('●', aciertos) + new string('○', 3 - aciertos), 30, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
                if (Event.current.type == EventType.MouseDown && panel.Contains(Event.current.mousePosition)) { Atinar(); Event.current.Use(); }
                break;
        }
        if (Time.time < mensajeHasta) Txt(new Rect(panel.x, panel.yMax - 50, panel.width, 30), mensaje, 17, new Color(1f, 0.9f, 0.5f), TextAnchor.MiddleCenter);

        // Aviso de la cita
        var f = Red.I.UltimaFoto;
        if (f != null && f.fase == 2)
            Txt(new Rect(pantalla.x + 18, pantalla.yMax - 30, pantalla.width - 36, 24),
                $"Cita en curso · Química {f.q} · Paciencia {f.p} · Sospecha {f.s}", 13, new Color(1, 1, 1, 0.6f));
    }

    void Caja(Rect r, Color c, float radio) => GUI.DrawTexture(r, blanco, ScaleMode.StretchToFill, true, 0, c, 0, radio);

    void Txt(Rect r, string t, int tam, Color c, TextAnchor a = TextAnchor.UpperLeft)
    {
        estilo.fontSize = tam; estilo.alignment = a; estilo.normal.textColor = c;
        GUI.Label(r, Estilo.Glifos(t), estilo);
    }
}
