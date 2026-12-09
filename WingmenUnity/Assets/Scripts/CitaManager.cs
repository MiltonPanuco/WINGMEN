// Controla la partida: elegir personaje, sentarse, la conversación, el menú, el celular y el final.
// La interfaz es provisional (IMGUI) para probar la diversión rápido.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CitaManager : MonoBehaviour
{
    public JugadorFPS jugador;
    public Ella ella;
    public Transform asientoGalan;   // dónde se sienta el Galán (a nivel del piso)
    public Transform cabezaElla;

    enum Estado { Lobby, Eligiendo, Explorando, Cita, Fin }
    Estado estado = Estado.Lobby;

    // Red
    [HideInInspector] public bool enLinea;      // hay un Wingman de verdad: no se dan pistas simuladas
    [HideInInspector] public bool autoPrueba;   // responde solo (para pruebas automáticas)
    public System.Action AlEmpezar;
    public Dictionary<string, string> Expediente => exp;
    public Personaje Pj => pj;

    readonly System.Random rng = new System.Random();
    Personaje pj;
    Dictionary<string, string> exp;
    List<Paso> pasos;
    int q, p, rf, s, dinero = 800, cuenta;
    readonly Dictionary<string, bool> asintio = new Dictionary<string, bool>();

    // Lo que se ve en pantalla
    string subQuien = "", subTexto = "";
    string wingman = ""; float wingmanHasta;
    readonly List<(string texto, Color color, float hasta)> avisos = new List<(string, Color, float)>();
    Paso pasoActual; bool mostrarOpciones; float tiempo; int elegida = -1;
    bool ventanaAsentir, asintioAhora; float ventanaRestante;
    bool ellaMirando;
    string finTitulo = "", finFrase = ""; bool gano;

    // Menú
    bool menuAbierto; int menuSel;

    // Celular
    bool alertaActiva; float alertaHasta; string alertaTexto = ""; int alertaPago; bool alertaMama;
    readonly List<KeyCode> secuencia = new List<KeyCode>(); int secIdx;
    bool celularAbierto, cachadoEstaVez; float acumCelular;

    static readonly KeyCode[] Flechas = { KeyCode.LeftArrow, KeyCode.UpArrow, KeyCode.RightArrow, KeyCode.DownArrow };
    static readonly string[] FlechasTxt = { "←", "↑", "→", "↓" };
    static readonly (string texto, int pago)[] Chambas =
    {
        ("Tu jefe: ¿me mandas el reporte? Te pago la hora extra", 150),
        ("Alguien quiere comprar tu bici usada", 200),
        ("Cliente: ¿me haces la cotización ya?", 100),
        ("Tu primo por fin te va a pagar lo que te debe", 120),
        ("Te ofrecen un trabajito de diseño de logo", 180),
    };

    void Awake()
    {
        QualitySettings.pixelLightCount = 8;
    }

    // ================= ENTRADA =================
    void Update()
    {
        switch (estado)
        {
            case Estado.Eligiendo:
                if (Input.GetKeyDown(KeyCode.Alpha1)) Empezar('V');
                if (Input.GetKeyDown(KeyCode.Alpha2)) Empezar('R');
                if (Input.GetKeyDown(KeyCode.Alpha3)) Empezar('M');
                break;

            case Estado.Explorando:
                if (CercaDelAsiento() && Input.GetKeyDown(KeyCode.E)) Sentarse();
                break;

            case Estado.Cita:
                EntradaCita();
                break;

            case Estado.Fin:
                if (Input.GetKeyDown(KeyCode.R)) Reiniciar();
                break;
        }
    }

    public void Iniciar(bool linea)
    {
        enLinea = linea;
        estado = Estado.Eligiendo;
    }

    // Vuelve a la pantalla de elegir cita sin recargar la escena (así no se cae la conexión).
    void Reiniciar()
    {
        StopAllCoroutines();
        q = p = rf = s = cuenta = 0; dinero = 800;
        asintio.Clear(); avisos.Clear();
        subQuien = subTexto = wingman = ""; wingmanHasta = 0;
        pasoActual = null; mostrarOpciones = ventanaAsentir = asintioAhora = ellaMirando = false;
        menuAbierto = celularAbierto = alertaActiva = false;
        ella.hablando = false;
        ella.Expresar(Expresion.Neutral, 0);
        jugador.Reiniciar();
        estado = Estado.Eligiendo;
    }

    public void Empezar(char id)
    {
        pj = Datos.Personajes[id];
        exp = Datos.GenerarExpediente(id, rng);
        pasos = Datos.GenerarPasos(id, exp, rng);
        q = 30; p = pj.paciencia; rf = 0; s = 0;
        ella.tonoVoz = id == 'R' ? 0.85f : id == 'M' ? 1.25f : 1f;
        ella.SetPersonaje(id);
        estado = Estado.Explorando;
        Wingman($"Ya llegó {pj.nombre}. Entra al restaurante y siéntate en la mesa de la vela.", 8f);
        AlEmpezar?.Invoke();
    }

    bool CercaDelAsiento()
    {
        Vector3 a = jugador.transform.position, b = asientoGalan.position;
        a.y = b.y = 0;
        return Vector3.Distance(a, b) < 1.4f;
    }

    public void Sentarse()
    {
        if (estado != Estado.Explorando) return;
        estado = Estado.Cita;
        jugador.Sentar(asientoGalan.position + Vector3.up * 1.2f, cabezaElla.position);
        StartCoroutine(Cita());
        StartCoroutine(Celular());
    }

    void EntradaCita()
    {
        // Respuestas
        if (mostrarOpciones)
        {
            for (int i = 0; i < 4; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) && i < pasoActual.opciones.Count) elegida = i;
            if (Input.GetKeyDown(KeyCode.C))
            {
                tiempo += 5f;
                Aplicar(new Efecto { p = -5 * pj.comodinMult }, "Comodín: \"jaja, buena pregunta...\"");
            }
        }

        // Asentir
        if (ventanaAsentir && Input.GetKeyDown(KeyCode.Space)) asintioAhora = true;

        // Menú
        if (Input.GetKeyDown(KeyCode.M)) menuAbierto = !menuAbierto;
        if (menuAbierto && !celularAbierto)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow)) menuSel = (menuSel + Datos.Menu.Count - 1) % Datos.Menu.Count;
            if (Input.GetKeyDown(KeyCode.DownArrow)) menuSel = (menuSel + 1) % Datos.Menu.Count;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Pedir(Datos.Menu[menuSel]);
        }

        // Celular: se ve mientras mantienes TAB
        bool abierto = Input.GetKey(KeyCode.Tab);
        if (abierto && !celularAbierto) cachadoEstaVez = false;
        celularAbierto = abierto;

        if (celularAbierto)
        {
            if (ellaMirando)
            {
                if (!cachadoEstaVez)
                {
                    cachadoEstaVez = true;
                    acumCelular = 0;
                    Aplicar(new Efecto { p = -10 }, "¡Te cachó viendo el celular!");
                    ella.Expresar(Expresion.Molesta, 3f);
                    Efectos.Estallido(ella.cabeza.position + Vector3.up * 0.35f, TipoEfecto.Nube, 5);
                    Temblor.Temblar(0.03f, 0.3f);
                }
                acumCelular += Time.deltaTime;
                if (acumCelular >= 1f) { acumCelular -= 1f; Aplicar(new Efecto { p = -3 }, "Sigues en el celular..."); }
            }

            if (alertaActiva && alertaMama)
            {
                if (Input.GetKeyDown(KeyCode.Return))
                {
                    alertaActiva = false;
                    if (pj.id == 'V') Aviso("Contestaste a tu mamá. A Valeria le da igual.", Color.white);
                    else Aplicar(new Efecto { q = 6 }, $"Contestaste a tu mamá. A {pj.nombre} le pareció tierno");
                }
            }
            else if (alertaActiva)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!Input.GetKeyDown(Flechas[i])) continue;
                    if (Flechas[i] == secuencia[secIdx])
                    {
                        secIdx++;
                        if (secIdx >= secuencia.Count)
                        {
                            alertaActiva = false;
                            Aplicar(new Efecto { dinero = alertaPago }, $"¡Chamba hecha! +${alertaPago}");
                            Sonidos.I?.Ding();
                        }
                    }
                    else secIdx = 0;
                }
            }
        }
    }

    // ================= LA CITA =================
    IEnumerator Cita()
    {
        yield return Decir(pj.nombre, pj.saludo, 4f);
        foreach (var paso in pasos)
        {
            if (estado != Estado.Cita) yield break;
            if (paso.tipo == TipoPaso.Pregunta) yield return Pregunta(paso);
            else if (paso.tipo == TipoPaso.Platica) yield return Platica(paso);
            else { Despedida(); yield break; }
            if (estado != Estado.Cita) yield break;

            // Momento tranquilo: ella ve su plato. Es seguro usar el celular.
            ellaMirando = false;
            subQuien = ""; subTexto = $"({pj.nombre} está viendo su plato)";
            yield return new WaitForSeconds(4f);
        }
    }

    IEnumerator Decir(string quien, string texto, float duracion)
    {
        ellaMirando = true;
        subQuien = quien; subTexto = texto;
        if (quien == pj.nombre) ella.hablando = true;
        yield return new WaitForSeconds(duracion);
        ella.hablando = false;
    }

    IEnumerator Pregunta(Paso paso)
    {
        pasoActual = paso;
        elegida = -1;
        yield return Decir(pj.nombre, paso.texto, 1.5f);

        mostrarOpciones = true;
        tiempo = pj.tiempo;
        float t = 0, pistaEn = Random.Range(1f, 3f);
        bool darPista = !enLinea && Random.value < 0.75f;
        while (elegida < 0 && tiempo > 0 && estado == Estado.Cita)
        {
            tiempo -= Time.deltaTime;
            t += Time.deltaTime;
            if (darPista && t >= pistaEn) { darPista = false; Wingman(paso.pista, 6f); }
            if (autoPrueba && t > 3f) elegida = Random.Range(0, paso.opciones.Count);
            yield return null;
        }
        mostrarOpciones = false;
        if (estado != Estado.Cita) yield break;

        if (elegida < 0)
        {
            Aplicar(new Efecto { p = -10 }, "Se acabó el tiempo");
            ella.Expresar(Expresion.Molesta, 2.5f);
            if (estado != Estado.Cita) yield break;
            yield return Decir(pj.nombre, "...¿Hola? ¿Sigues aquí?", 2.5f);
            yield break;
        }

        var o = paso.opciones[elegida];
        var tipo = o.tipo;
        if (!string.IsNullOrEmpty(o.requiere) && !(asintio.TryGetValue(o.requiere, out bool si) && si)) tipo = TipoResp.Trampa;

        yield return Decir("Tú", o.texto, 2f);
        var ef = Datos.EfectoBase(tipo, pj.id);
        ef.s += o.sospecha;
        Aplicar(ef, NombreTipo(tipo));
        ella.Reaccionar(tipo, pj.id);
        if (estado != Estado.Cita) yield break;
        yield return Decir(pj.nombre, Datos.Reaccion(tipo, pj.id, rng), 2.5f);
    }

    IEnumerator Platica(Paso paso)
    {
        yield return Decir(pj.nombre, paso.texto, Mathf.Clamp(paso.texto.Length * 0.045f, 3f, 5.5f));
        if (!enLinea && Random.value < 0.6f) Wingman(paso.pista, 5f);

        asintioAhora = false;
        ventanaAsentir = true;
        ventanaRestante = 4f;
        while (ventanaRestante > 0 && !asintioAhora && estado == Estado.Cita)
        {
            ventanaRestante -= Time.deltaTime;
            if (autoPrueba && ventanaRestante < 2.5f) asintioAhora = true;
            yield return null;
        }
        ventanaAsentir = false;
        if (estado != Estado.Cita) yield break;

        asintio[paso.clave] = asintioAhora;
        if (asintioAhora) { Aplicar(new Efecto { q = 4 }, "La escuchaste"); ella.Expresar(Expresion.Feliz, 1.5f); }
        else { Aplicar(new Efecto { p = -5 }, "No la escuchaste"); ella.Expresar(Expresion.Confundida, 2f); }
    }

    void Despedida()
    {
        if (cuenta > dinero)
        {
            Aplicar(new Efecto { rf = 1, q = -20 }, $"No te alcanzó para la cuenta de ${cuenta}. Pagó ella.");
            if (estado != Estado.Cita) return;
        }
        else
        {
            dinero -= cuenta;
            Aviso($"Pagaste la cuenta: ${cuenta}", Color.white);
        }

        if (q >= 90) Terminar("¡Victoria perfecta! La noche sigue", pj.perfecta, true);
        else if (q >= 60) Terminar("¡Victoria! Te dio su número y acepta una segunda cita", pj.victoria, true);
        else Terminar("Derrota: no hubo química", pj.derrota, false);
    }

    void Terminar(string titulo, string frase, bool gane)
    {
        estado = Estado.Fin;
        StopAllCoroutines();
        finTitulo = titulo; finFrase = frase; gano = gane;
        mostrarOpciones = ventanaAsentir = menuAbierto = alertaActiva = false;
        ellaMirando = false;
        ella.hablando = false;
        subQuien = pj.nombre; subTexto = frase;
        Vector3 sobre = ella.cabeza.position + Vector3.up * 0.35f;
        if (gane) { ella.Expresar(q >= 90 ? Expresion.Enamorada : Expresion.Feliz, 0); Efectos.Estallido(sobre, TipoEfecto.Corazones, 20); Sonidos.I?.Ding(); }
        else { ella.Expresar(Expresion.Molesta, 0); Efectos.Estallido(sobre, TipoEfecto.Nube, 8); Sonidos.I?.Buzzer(); }
    }

    // ================= CELULAR =================
    IEnumerator Celular()
    {
        while (estado == Estado.Cita)
        {
            yield return new WaitForSeconds(Random.Range(18f, 32f));
            if (estado != Estado.Cita) yield break;

            alertaMama = Random.value < 0.2f;
            if (alertaMama)
            {
                alertaTexto = "Mamá te está llamando...";
                alertaPago = 0;
            }
            else
            {
                var c = Chambas[Random.Range(0, Chambas.Length)];
                alertaTexto = c.texto;
                alertaPago = c.pago;
                secuencia.Clear();
                for (int i = 0; i < 4; i++) secuencia.Add(Flechas[Random.Range(0, 4)]);
                secIdx = 0;
            }
            alertaActiva = true;
            alertaHasta = Time.time + 15f;
            Aviso("*Bzzz* Te vibró el celular (mantén TAB para verlo)", new Color(1f, 0.85f, 0.4f));
            Sonidos.I?.Vibra();
            Temblor.Temblar(0.008f, 0.5f);

            while (alertaActiva && Time.time < alertaHasta && estado == Estado.Cita) yield return null;
            if (alertaActiva) { alertaActiva = false; Aviso("La alerta del celular expiró", Color.gray); }
        }
    }

    // ================= MENÚ =================
    void Pedir(ItemMenu it)
    {
        cuenta += it.precio;
        var ef = Datos.EfectoMenu(it, pj, exp);
        string motivo = $"Pediste {it.nombre} (${it.precio})";
        if (ef.q > 0) motivo += $". ¡A {pj.nombre} le encantó!";
        else if (ef.rf > 0) motivo += ". Ella odia eso...";
        else if (ef.p < 0 || ef.q < 0) motivo += ". No le gustó.";
        Aplicar(ef, motivo);
        Sonidos.I?.Pop();
        if (estado != Estado.Cita) return;
        Vector3 sobre = ella.cabeza.position + Vector3.up * 0.35f;
        if (ef.q > 0) { ella.Expresar(Expresion.Feliz); Efectos.Estallido(sobre, TipoEfecto.Corazones, 6); }
        else if (ef.rf > 0) { ella.Expresar(Expresion.Molesta); Efectos.Estallido(sobre, TipoEfecto.Nube, 5); }
    }

    // ================= MEDIDORES =================
    void Aplicar(Efecto ef, string motivo)
    {
        if (estado != Estado.Cita && estado != Estado.Explorando) return;
        int sos = Mathf.RoundToInt(ef.s * pj.sospechaMult);
        q = Mathf.Clamp(q + ef.q, 0, 100);
        p = Mathf.Clamp(p + ef.p, 0, 100);
        rf = Mathf.Clamp(rf + ef.rf, 0, 5);
        s = Mathf.Clamp(s + sos, 0, 100);
        dinero += ef.dinero;

        var partes = new List<string>();
        if (ef.q != 0) partes.Add($"{(ef.q > 0 ? "+" : "")}{ef.q} química");
        if (ef.p != 0) partes.Add($"{(ef.p > 0 ? "+" : "")}{ef.p} paciencia");
        if (ef.rf != 0) partes.Add($"+{ef.rf} red flag");
        if (sos != 0) partes.Add($"+{sos} sospecha");
        bool malo = ef.rf > 0 || ef.p < 0 || ef.q < 0 || sos > 0;
        if (ef.rf > 0) { Destello(new Color(1f, 0.1f, 0.1f, 0.35f)); Temblor.Temblar(0.05f, 0.4f); }
        else if (ef.q >= 8) Destello(new Color(1f, 0.4f, 0.7f, 0.18f));
        Aviso(motivo + (partes.Count > 0 ? "  (" + string.Join(", ", partes) + ")" : ""),
              malo ? new Color(1f, 0.5f, 0.5f) : new Color(0.6f, 1f, 0.6f));

        if (s >= 100) Terminar("Derrota: descubrió al equipo", pj.descubre, false);
        else if (rf >= 5) Terminar("Derrota: demasiadas red flags", pj.vete, false);
        else if (p <= 0) Terminar("Derrota: se le acabó la paciencia", pj.vete, false);
    }

    static string NombreTipo(TipoResp t)
    {
        switch (t)
        {
            case TipoResp.Acertada: return "¡Respuesta acertada!";
            case TipoResp.Fallida: return "No era eso";
            case TipoResp.Neutral: return "Respuesta neutral";
            case TipoResp.Graciosa: return "Respuesta graciosa";
            case TipoResp.Trampa: return "¡Red flag!";
            default: return "Respuesta cursi";
        }
    }

    // ================= RED =================
    // Lo que el Wingman ve desde la Van.
    public Instantanea Foto()
    {
        var f = new Instantanea
        {
            fase = estado == Estado.Explorando ? 1 : estado == Estado.Cita ? 2 : estado == Estado.Fin ? 3 : 0,
            pj = pj != null ? pj.id.ToString() : "",
            q = q, p = p, rf = rf, s = s, dinero = dinero, cuenta = cuenta,
            subQuien = subQuien, subTexto = subTexto,
            tiempo = Mathf.Round(tiempo * 10f) / 10f, tiempoMax = pj != null ? pj.tiempo : 0,
            asentir = ventanaAsentir, celular = celularAbierto, mirando = ellaMirando, alerta = alertaActiva,
            sentado = estado == Estado.Cita || (estado == Estado.Fin && jugador.Sentado),
            hablando = ella.hablando, expresion = (int)ella.Actual,
            finTitulo = finTitulo, finFrase = finFrase, gano = gano,
        };
        if (mostrarOpciones && pasoActual != null)
        {
            f.opciones = new string[pasoActual.opciones.Count];
            for (int i = 0; i < f.opciones.Length; i++) f.opciones[i] = pasoActual.opciones[i].texto;
        }
        f.avisos = new string[avisos.Count];
        for (int i = 0; i < avisos.Count; i++) f.avisos[i] = avisos[i].texto;
        return f;
    }

    public void RecibirSenal(string texto)
    {
        Wingman(texto, 5f);
        Sonidos.I?.Blip(1.8f);
    }

    public void AvisoRed(string texto) => Aviso(texto, new Color(0.5f, 0.85f, 1f));

    void Wingman(string texto, float duracion)
    {
        if (string.IsNullOrEmpty(texto)) return;
        wingman = texto;
        wingmanHasta = Time.time + duracion;
    }

    Color destelloColor; float destelloHasta;
    void Destello(Color c) { destelloColor = c; destelloHasta = Time.time + 0.4f; }

    void Aviso(string texto, Color color)
    {
        avisos.Add((texto, color, Time.time + 4f));
        if (avisos.Count > 5) avisos.RemoveAt(0);
    }

    // ================= INTERFAZ (IMGUI provisional) =================
    Texture2D blanco;
    GUIStyle estilo;
    const float AltoVirtual = 720f;

    void OnGUI()
    {
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };

        float escala = Screen.height / AltoVirtual;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = AltoVirtual;

        if (estado == Estado.Lobby) return;
        if (estado == Estado.Eligiendo) { PintarEleccion(W, H); return; }

        if (Time.time < destelloHasta)
        {
            var c = destelloColor;
            c.a *= (destelloHasta - Time.time) / 0.4f;
            GUI.color = c; GUI.DrawTexture(new Rect(0, 0, W, H), blanco); GUI.color = Color.white;
        }

        PintarMedidores();
        PintarAvisos(W);

        if (estado == Estado.Explorando)
        {
            Texto(new Rect(W / 2 - 4, H / 2 - 10, 20, 20), "+", 18, Color.white);
            if (CercaDelAsiento()) Caja(new Rect(W / 2 - 160, H / 2 + 40, 320, 40), "Presiona  E  para sentarte con ella", 18, new Color(0, 0, 0, .75f), Color.white, TextAnchor.MiddleCenter);
        }

        if (Time.time < wingmanHasta)
            Caja(new Rect(W - 380, 140, 360, 80), "<b>[Audífono] Wingman:</b>\n" + wingman, 15, new Color(0.05f, 0.2f, 0.35f, .9f), Color.white, TextAnchor.UpperLeft);

        if (!string.IsNullOrEmpty(subTexto) && estado != Estado.Explorando)
        {
            string quien = string.IsNullOrEmpty(subQuien) ? "" : $"<b>{subQuien}:</b> ";
            Caja(new Rect(W / 2 - 420, H - (mostrarOpciones ? 300 : 120), 840, 70), quien + subTexto, 19,
                 new Color(0, 0, 0, .75f), subQuien == "Tú" ? new Color(.7f, .85f, 1f) : new Color(1f, .8f, .9f), TextAnchor.MiddleCenter);
        }

        if (mostrarOpciones && pasoActual != null)
        {
            for (int i = 0; i < pasoActual.opciones.Count; i++)
                Caja(new Rect(W / 2 - 420, H - 220 + i * 46, 840, 40), $"<b>{i + 1})</b>  {pasoActual.opciones[i].texto}", 16,
                     new Color(1, 1, 1, .92f), Color.black, TextAnchor.MiddleLeft);
            float frac = Mathf.Clamp01(tiempo / pj.tiempo);
            GUI.color = new Color(.2f, .2f, .2f, .8f); GUI.DrawTexture(new Rect(W / 2 - 420, H - 232, 840, 8), blanco);
            GUI.color = frac < .3f ? new Color(.9f, .2f, .2f) : new Color(1f, .6f, .2f); GUI.DrawTexture(new Rect(W / 2 - 420, H - 232, 840 * frac, 8), blanco);
            GUI.color = Color.white;
            Texto(new Rect(W / 2 - 420, H - 256, 840, 22), $"{Mathf.CeilToInt(tiempo)} s   ·   1-4 responder   ·   C comodín (+5 s)", 14, Color.white);
        }

        if (ventanaAsentir)
            Caja(new Rect(W / 2 - 200, H / 2 + 40, 400, 44), $"¡Presiona ESPACIO para asentir! ({ventanaRestante:0.0} s)", 18, new Color(.6f, .1f, .35f, .9f), Color.white, TextAnchor.MiddleCenter);

        if (estado == Estado.Cita)
        {
            Texto(new Rect(10, H - 26, 900, 22), "M menú  ·  TAB (mantener) celular  ·  1-4 responder  ·  C comodín  ·  ESPACIO asentir  ·  V micrófono  ·  F1 configuración", 13, new Color(1, 1, 1, .7f));
            if (menuAbierto) PintarMenu(W);
            if (celularAbierto) PintarCelular(W, H);
            else if (alertaActiva) Caja(new Rect(W - 220, H - 110, 200, 36), "*Bzzz*  (TAB)", 16, new Color(1f, .85f, .3f, .95f), Color.black, TextAnchor.MiddleCenter);
        }

        if (estado == Estado.Fin) PintarFin(W, H);
    }

    void PintarEleccion(float W, float H)
    {
        GUI.color = new Color(0, 0, 0, .8f); GUI.DrawTexture(new Rect(0, 0, W, H), blanco); GUI.color = Color.white;
        Texto(new Rect(0, 90, W, 60), "<b>Flores y Plomería</b>", 40, Color.white, TextAnchor.MiddleCenter);
        Texto(new Rect(0, 160, W, 30), "¿Con quién es tu cita a ciegas?", 22, new Color(1f, .8f, .9f), TextAnchor.MiddleCenter);
        int i = 0;
        foreach (char id in new[] { 'V', 'R', 'M' })
        {
            var x = Datos.Personajes[id];
            Caja(new Rect(W / 2 - 330, 220 + i * 90, 660, 76), $"<b>{i + 1})  {x.nombre}</b>\n{x.descripcion}", 18,
                 new Color(1, 1, 1, .1f), Color.white, TextAnchor.MiddleLeft);
            i++;
        }
        Texto(new Rect(0, 510, W, 120),
            "WASD caminar · Mouse mirar · Shift correr\nEn la mesa: 1-4 responder · C comodín · ESPACIO asentir · M menú · TAB celular\n" +
            (enLinea ? "Llegas con $800. Tu Wingman está en la Van con el expediente de ella: escúchalo." :
                       "Llegas con $800. Te ayuda un Wingman por el audífono, pero no siempre alcanza a oír."),
            15, new Color(1, 1, 1, .75f), TextAnchor.MiddleCenter);
    }

    void PintarMedidores()
    {
        Caja(new Rect(10, 10, 250, 168), "", 1, new Color(0, 0, 0, .6f), Color.white, TextAnchor.UpperLeft);
        Barra(new Rect(20, 18, 230, 30), "Química", q, new Color(.91f, .12f, .39f));
        Barra(new Rect(20, 52, 230, 30), "Paciencia", p, new Color(.26f, .63f, .28f));
        Barra(new Rect(20, 86, 230, 30), "Sospecha", s, new Color(.48f, .12f, .64f));
        Texto(new Rect(20, 120, 80, 22), "Red flags", 13, Color.white);
        for (int i = 0; i < 5; i++)
        {
            GUI.color = i < rf ? new Color(.85f, .15f, .15f) : new Color(1, 1, 1, .2f);
            GUI.DrawTexture(new Rect(100 + i * 26, 121, 20, 18), blanco);
        }
        GUI.color = Color.white;
        Texto(new Rect(20, 146, 230, 24), $"Cartera <b>${dinero}</b>   ·   Cuenta <b>${cuenta}</b>", 14, Color.white);
    }

    void Barra(Rect r, string nombre, int valor, Color c)
    {
        Texto(new Rect(r.x, r.y, r.width, 16), $"{nombre}  <b>{valor}</b>", 13, Color.white);
        GUI.color = new Color(1, 1, 1, .15f); GUI.DrawTexture(new Rect(r.x, r.y + 17, r.width, 9), blanco);
        GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y + 17, r.width * valor / 100f, 9), blanco);
        GUI.color = Color.white;
    }

    void PintarAvisos(float W)
    {
        avisos.RemoveAll(a => Time.time > a.hasta);
        for (int i = 0; i < avisos.Count; i++)
            Caja(new Rect(W / 2 - 300, 14 + i * 34, 600, 30), avisos[i].texto, 14, new Color(0, 0, 0, .7f), avisos[i].color, TextAnchor.MiddleCenter);
    }

    void PintarMenu(float W)
    {
        float alto = 40 + Datos.Menu.Count * 24;
        Caja(new Rect(10, 190, 300, alto), "<b>MENÚ</b>  (↑ ↓ elegir · ENTER pedir · M cerrar)", 13, new Color(.15f, .1f, .05f, .9f), Color.white, TextAnchor.UpperLeft);
        for (int i = 0; i < Datos.Menu.Count; i++)
        {
            var it = Datos.Menu[i];
            Texto(new Rect(24, 222 + i * 24, 280, 22), (i == menuSel ? "<b>> " : "   ") + $"{it.nombre}  ${it.precio}" + (i == menuSel ? "</b>" : ""), 14,
                  i == menuSel ? new Color(1f, .85f, .4f) : Color.white);
        }
    }

    void PintarCelular(float W, float H)
    {
        var r = new Rect(W - 300, H - 440, 260, 400);
        Caja(r, "", 1, new Color(.08f, .08f, .1f, .97f), Color.white, TextAnchor.UpperLeft);
        GUI.color = new Color(.2f, .3f, .45f); GUI.DrawTexture(new Rect(r.x + 10, r.y + 30, r.width - 20, r.height - 60), blanco); GUI.color = Color.white;
        if (ellaMirando) Texto(new Rect(r.x + 14, r.y + 6, r.width - 28, 22), "<b>¡ELLA TE ESTÁ VIENDO!</b>", 14, new Color(1f, .4f, .4f), TextAnchor.MiddleCenter);

        if (!alertaActiva) { Texto(new Rect(r.x + 20, r.y + 50, r.width - 40, 80), "Sin notificaciones.", 16, Color.white); return; }

        if (alertaMama)
        {
            Texto(new Rect(r.x + 20, r.y + 50, r.width - 40, 160), $"<b>{alertaTexto}</b>\n\nENTER para contestar\no ignórala.", 17, Color.white);
            return;
        }

        string seq = "";
        for (int i = 0; i < secuencia.Count; i++)
        {
            string f = FlechasTxt[System.Array.IndexOf(Flechas, secuencia[i])];
            seq += i < secIdx ? $"<color=#7CFC00>{f}</color> " : f + " ";
        }
        Texto(new Rect(r.x + 20, r.y + 50, r.width - 40, 340),
            $"<b>{alertaTexto}</b>\n\nPaga <b>${alertaPago}</b>\n\nPara aceptar, presiona:\n\n<size=34>{seq}</size>\n\nExpira en {Mathf.CeilToInt(alertaHasta - Time.time)} s", 16, Color.white);
    }

    void PintarFin(float W, float H)
    {
        GUI.color = new Color(0, 0, 0, .8f); GUI.DrawTexture(new Rect(0, 0, W, H), blanco); GUI.color = Color.white;
        Texto(new Rect(0, 170, W, 60), $"<b>{finTitulo}</b>", 32, gano ? new Color(.6f, 1f, .6f) : new Color(1f, .5f, .5f), TextAnchor.MiddleCenter);
        Texto(new Rect(W / 2 - 400, 250, 800, 80), $"{pj.nombre}: \"{finFrase}\"", 22, new Color(1f, .8f, .9f), TextAnchor.MiddleCenter);
        Texto(new Rect(0, 350, W, 30), $"Química {q}  ·  Paciencia {p}  ·  Red flags {rf}/5  ·  Sospecha {s}  ·  Te quedaron ${dinero}", 17, Color.white, TextAnchor.MiddleCenter);
        Texto(new Rect(0, 420, W, 30), "Presiona  R  para jugar otra vez", 18, new Color(1, 1, 1, .8f), TextAnchor.MiddleCenter);
    }

    void Caja(Rect r, string texto, int tam, Color fondo, Color colorTexto, TextAnchor ancla)
    {
        GUI.color = fondo; GUI.DrawTexture(r, blanco); GUI.color = Color.white;
        if (!string.IsNullOrEmpty(texto)) Texto(new Rect(r.x + 10, r.y + 4, r.width - 20, r.height - 8), texto, tam, colorTexto, ancla);
    }

    void Texto(Rect r, string texto, int tam, Color color, TextAnchor ancla = TextAnchor.UpperLeft)
    {
        estilo.fontSize = tam;
        estilo.alignment = ancla;
        estilo.normal.textColor = color;
        GUI.Label(r, texto, estilo);
    }
}
