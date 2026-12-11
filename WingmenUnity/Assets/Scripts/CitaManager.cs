// Controla la partida: elegir personaje, sentarse, la conversación, el menú, el celular y el final.
// La interfaz es provisional (IMGUI) para probar la diversión rápido.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class CitaManager : MonoBehaviour
{
    public JugadorFPS jugador;
    public Ella ella;
    public Transform asientoGalan;   // dónde se sienta el Galán (a nivel del piso)
    public Transform cabezaElla;

    enum Estado { Lobby, Eligiendo, Explorando, Cita, Fin }
    public static bool PintaMicro;   // durante la cita el marcador ya muestra el micro
    public static bool EnPeriodico;
    // ¿Hay algún menú de la cita abierto? (ESC lo cierra en vez de abrir la pausa)
    public bool PanelAbierto => menuAbierto || celularAbierto || iniMenu != 0 || GalanEscribiendo;  // la nota del final ocupa la pantalla: nada encima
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
    float gastoHasta; int gastoUltimo;
    readonly Dictionary<string, bool> asintio = new Dictionary<string, bool>();

    // Lo que se ve en pantalla
    string subQuien = "", subTexto = "";
    string wingman = ""; float wingmanHasta;
    readonly List<(string texto, Color color, float hasta)> avisos = new List<(string, Color, float)>();
    Paso pasoActual; bool mostrarOpciones; float tiempo; int elegida = -1;
    bool ventanaAsentir, asintioAhora; float ventanaRestante;
    bool ellaMirando;
    string finTitulo = "", finFrase = ""; bool gano;

    // Menú: la carta te la trae el mesero (una hojita) y se queda en la mesa
    bool menuAbierto; int menuSel;
    bool cartaEnMesa, esperandoCarta; float cartaPedida, cartaAbierta;
    GameObject cartaObj;

    // Prueba: suena el celular y lo saca (para capturas)
    // Pruebas: -wingmen-escribir abre la caja con texto, y a los 4 s lo "dice" como si dieras ENTER
    IEnumerator PruebaEscribir()
    {
        while (estado != Estado.Cita) yield return null;
        yield return new WaitForSeconds(4f);
        GalanEscribiendo = true; mensajeGalan = "Oye, ¿te gustan los tacos al pastor?"; escribiendoDesde = Time.frameCount;
        yield return new WaitForSeconds(4f);
        escribirPendiente = 1;
    }

    IEnumerator PruebaCel()
    {
        while (estado != Estado.Cita) yield return null;
        yield return new WaitForSeconds(3f);
        alertaMama = false; alertaTexto = "Doña Lupe: ¿me arreglas la fuga del baño?"; alertaPago = 250;
        secuencia.Clear(); for (int i = 0; i < 4; i++) secuencia.Add(Flechas[Random.Range(0, 4)]); secIdx = 1;
        alertaActiva = true; alertaInicio = Time.time; alertaHasta = Time.time + 15f;
        yield return new WaitForSeconds(2.5f);
        celularAbierto = true;
        while (estado == Estado.Cita) { celularAbierto = true; yield return null; }
    }

    IEnumerator PruebaCarta()
    {
        yield return new WaitForSeconds(1f);
        esperandoCarta = true; cartaPedida = Time.time;
        if (Personal.I) Personal.I.TraerCarta(() => { if (esperandoCarta) CartaLlego(); });
    }

    void CartaLlego()
    {
        esperandoCarta = false; cartaEnMesa = true;
        if (!cartaObj)
        {
            cartaObj = Carta.Crear(null);
            cartaObj.transform.SetPositionAndRotation(Lugares.MesaCita + new Vector3(0.35f, 0.785f, 0.2f), Quaternion.Euler(0, -75f, 0));
        }
        if (estado == Estado.Cita && !Fuera) AbrirCarta();
    }

    void AbrirCarta()
    {
        menuAbierto = true; cartaAbierta = Time.time;
        Sonidos.I?.Papel();
    }

    // Iniciativa del Galán (chistes, adivinanzas, anécdotas...) y momentos libres
    bool libre;                       // ella no está preguntando: puedes tomar la iniciativa o ir al baño
    int iniMenu;                      // 0 cerrado, 1 qué hacer, 2 cuál
    TipoIni iniTipo; List<Ocurrencia> iniOpciones = new List<Ocurrencia>();
    bool iniOcupado; float iniListo;
    readonly Dictionary<TipoIni, int> iniUsos = new Dictionary<TipoIni, int>();
    readonly HashSet<Ocurrencia> iniUsadas = new HashSet<Ocurrencia>();
    bool bebidaServida; float platicaListo;
    string porDecir;          // lo que escribiste mientras ella hablaba: se dice en cuanto se calla
    TouchScreenKeyboard teclado;   // en el celular: el teclado del sistema

    // Baño
    public bool Fuera { get; private set; }
    float fueraDesde, fueraSiguiente, vistoAfuera, vistoCooldown; bool fueraAvisado, vistoEnVan;
    public static bool PruebaBano;
    // Lo que el Galán dice (con su voz) o escribe (ENTER) se le dice a la cita tal cual
    public static bool GalanEscribiendo;
    bool celularFijo;
    int iniClic = -1;        // carta/opción de iniciativa tocada o con clic (se procesa en Update)
    bool mamaClic;           // tocaste "contestar" en la llamada de mamá
    int escribirPendiente;   // lo que pidió la caja de texto: 1 decirlo, -1 cancelar (se hace en Update)
    string mensajeGalan = "", fraseDicha; TipoResp tipoLibre; int sospechaLibre;
    GUIStyle campoTexto;
    const int RespuestaLibre = 99;
    float inicioCita;

    // Celular
    bool alertaActiva; float alertaHasta, alertaInicio; string alertaTexto = ""; int alertaPago; bool alertaMama;
    readonly List<KeyCode> secuencia = new List<KeyCode>(); int secIdx;
    bool celularAbierto, cachadoEstaVez; float acumCelular;

    static readonly KeyCode[] Flechas = { KeyCode.LeftArrow, KeyCode.UpArrow, KeyCode.RightArrow, KeyCode.DownArrow };
    static readonly string[] FlechasTxt = { "←", "↑", "→", "↓" };
    int chambasEstaCita;
    static readonly (string texto, int pago)[] Chambas =
    {
        ("Tu jefe: ¿me mandas el reporte? Te pago la hora extra", 60),
        ("Alguien quiere comprar tu bici usada", 80),
        ("Cliente: ¿me haces la cotización ya?", 40),
        ("Tu primo por fin te va a pagar lo que te debe", 50),
        ("Te ofrecen un trabajito de diseño de logo", 70),
        ("Doña Lupe: ¿me arreglas la fuga del baño?", 45),
        ("Te piden una reseña de 5 estrellas para una taquería", 25),
    };

    void Awake()
    {
        QualitySettings.pixelLightCount = 8;
        PruebaBano = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-bano") >= 0;
    }

    // ================= ENTRADA =================
    void Update()
    {
        switch (estado)
        {
            case Estado.Eligiendo:
                if (Cursor.lockState == CursorLockMode.Locked) JugadorFPS.BloquearCursor(false);
                break;

            case Estado.Explorando:
                RevisarTutorial();
                if (Manejo.I && Manejo.I.Manejando) break;
                if (CercaDelAsiento() && Teclas.Abajo(KeyCode.E)) Sentarse();
                else if (CercaDelVolante() && Teclas.Abajo(KeyCode.E)) Manejo.I.Subir();
                break;

            case Estado.Cita:
                EntradaCita();
                if (porDecir != null && libre && !iniOcupado && !GalanEscribiendo && !Fuera && Time.time > platicaListo)
                {
                    var t = porDecir; porDecir = null;
                    Dicho(t);
                }
                RevisarMetas();
                RevisarAntojo();
                RevisarImpostor();
                MientrasApagon();
                RevisarTutorial();
                break;

            case Estado.Fin:
                if (votando) { VotoGalan(); break; }
                if (Teclas.Abajo(KeyCode.R)) Reiniciar();
                else if (Teclas.Abajo(KeyCode.S)) SegundaCita();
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
        q = p = rf = s = cuenta = 0; dinero = Progreso.DineroInicial;
        asintio.Clear(); avisos.Clear();
        subQuien = subTexto = wingman = ""; wingmanHasta = 0;
        pasoActual = null; mostrarOpciones = ventanaAsentir = asintioAhora = ellaMirando = false;
        menuAbierto = celularAbierto = alertaActiva = false;
        libre = iniOcupado = Fuera = bebidaServida = false; iniMenu = 0; porDecir = null;
        cartaEnMesa = esperandoCarta = false;
        if (cartaObj) { Destroy(cartaObj); cartaObj = null; }
        iniUsos.Clear(); iniUsadas.Clear();
        OidoGalan.I?.Apagar();
        ella.hablando = false;
        ella.Expresar(Expresion.Neutral, 0);
        jugador.Reiniciar();
        Personal.I?.Limpiar();
        LimpiarExtras();
        estado = Estado.Eligiendo;
    }

    public void Empezar(char id)
    {
        pj = Datos.Personajes[id];
        exp = Datos.GenerarExpediente(id, rng);
        Red.I?.LimpiarListos();
        IaCita.NuevaCita();
        pasos = Datos.GenerarPasos(id, exp, rng);
        q = 30 + Progreso.QuimicaExtra; p = pj.paciencia + Progreso.PacienciaExtra; rf = 0; s = 0;
        ella.SetPersonaje(id);
        estado = Estado.Explorando;
        JugadorFPS.BloquearCursor(true);
        // Un paso afuera y a un lado de la puerta (en la puerta misma pasaba la gente a través de ti)
        if (jugador && !jugador.Sentado) jugador.Teletransportar(new Vector3(12.4f, 0.1f, -1.2f), Quaternion.Euler(0, 22f, 0));
        Mundo.I?.NuevaCita(exp);
        Wingman($"Ya llegó {pj.nombre}. Entra al restaurante y siéntate en la mesa de la vela.", 8f);
        AlEmpezar?.Invoke();
    }

    // El Galán también puede manejar la Van antes de entrar a la cita
    bool CercaDelVolante()
    {
        if (!Manejo.I || !Manejo.I.volante || Manejo.I.Manejando) return false;
        Vector3 a = jugador.transform.position, b = Manejo.I.volante.position;
        return Mathf.Abs(a.y - b.y) < 1.5f && Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) < 1.2f;
    }

    // El Galán caminando: la E es de la cita sólo junto a su silla o al volante; lo demás lo atiende Interaccion
    public bool Paseando => estado == Estado.Explorando || (estado == Estado.Cita && Fuera);
    public bool EGuardada => estado == Estado.Explorando ? (CercaDelAsiento() || CercaDelVolante()) : CercaDelAsiento();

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
        if (OidoGalan.I) { OidoGalan.I.AlDecir = Dicho; OidoGalan.I.Encender(); }
        inicioCita = Time.time;
        ElegirMetas();
        ElegirImpostor();
        siguienteEvento = Time.time + Random.Range(55f, 80f); eventosHechos = 0;
        ReiniciarAntojos();
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-carta") >= 0) StartCoroutine(PruebaCarta());
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-violin") >= 0 && Personal.I) Personal.I.LlamarViolinista(null);
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-cel") >= 0) StartCoroutine(PruebaCel());
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-escribir") >= 0) StartCoroutine(PruebaEscribir());
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-fin") >= 0) StartCoroutine(PruebaFin());
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-escandalo") >= 0) StartCoroutine(PruebaEscandalo());
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-ex") >= 0) { siguienteEvento = float.MaxValue; StartCoroutine(PruebaEx()); }
        int ie = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-evento");   // pruebas: -wingmen-evento 4
        if (ie >= 0 && ie + 1 < System.Environment.GetCommandLineArgs().Length) { siguienteEvento = float.MaxValue; StartCoroutine(PruebaEvento(int.Parse(System.Environment.GetCommandLineArgs()[ie + 1]))); }
        StartCoroutine(Cita());
        StartCoroutine(Celular());
    }

    void EntradaCita()
    {
        if (GalanEscribiendo)
        {
            // Se revisa aquí (no en OnGUI) porque la caja de texto se come el ENTER y el ESC
            if (Time.frameCount == escribiendoDesde) { escribirPendiente = 0; return; }
            if (escribirPendiente != 0) { bool decir = escribirPendiente > 0; escribirPendiente = 0; TerminarEscribir(decir); return; }
            if (Teclas.Abajo(KeyCode.Return) || Teclas.Abajo(KeyCode.KeypadEnter)) TerminarEscribir(true);
            else if (Teclas.Abajo(KeyCode.Escape) || Mando.Boton(Mando.B.B)) TerminarEscribir(false);
            return;
        }
        if (!Fuera && !menuAbierto && !Teclas.Mantiene(KeyCode.Tab) && !alertaActiva && (Teclas.Abajo(KeyCode.Return) || Teclas.Abajo(KeyCode.KeypadEnter)))
        {
            GalanEscribiendo = true; mensajeGalan = ""; menuAbierto = false; escribiendoDesde = Time.frameCount;
            return;
        }
        if (Fuera) MientrasFuera();
        else
        {
            if (Mando.Tecla(KeyCode.B)) IrAlBano();
            EntradaIniciativa();
        }

        // Respuestas
        if (mostrarOpciones)
        {
            for (int i = 0; i < 4; i++)
                if (Mando.Tecla(KeyCode.Alpha1 + i) && i < pasoActual.opciones.Count) elegida = i;
            if (Mando.Tecla(KeyCode.C))
            {
                tiempo += 5f;
                Aplicar(new Efecto { p = -5 * pj.comodinMult }, "Comodín: \"jaja, buena pregunta...\"");
            }
        }

        // Asentir
        if (ventanaAsentir && Mando.Tecla(KeyCode.Space)) asintioAhora = true;

        // Menú
        if (Mando.Tecla(KeyCode.M) && !Fuera)
        {
            if (menuAbierto) menuAbierto = false;
            else if (cartaEnMesa) AbrirCarta();
            else if (!esperandoCarta)
            {
                // Le pides la carta al mesero: te la trae a la mesa
                esperandoCarta = true; cartaPedida = Time.time;
                Aviso("Le hiciste señas al mesero: ya te trae la carta", new Color(1f, .9f, .6f));
                if (Personal.I) Personal.I.TraerCarta(() => { if (esperandoCarta) CartaLlego(); });
            }
        }
        if (esperandoCarta && Time.time - cartaPedida > 18f) CartaLlego();
        if (menuAbierto && !celularAbierto)
        {
            if (Mando.Tecla(KeyCode.UpArrow)) menuSel = (menuSel + Datos.Menu.Count - 1) % Datos.Menu.Count;
            if (Mando.Tecla(KeyCode.DownArrow)) menuSel = (menuSel + 1) % Datos.Menu.Count;
            if (Mando.Tecla(KeyCode.Return) || Teclas.Abajo(KeyCode.KeypadEnter)) Pedir(Datos.Menu[menuSel]);
        }

        // Celular: se ve mientras mantienes TAB
        // En el celular no se puede mantener un dedo y a la vez tocar el cel: ahí TAB abre y cierra
        if (Tactil.Activo && Tactil.Abajo(KeyCode.Tab)) celularFijo = !celularFijo;
        if (Fuera) celularFijo = false;
        bool abierto = Input.GetKey(KeyCode.Tab) || celularFijo || Mando.Gatillo(false) > 0.5f;   // control: mantener LT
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
                    if (!cachadoCel) { cachadoCel = true; Memorable($"{pj.nombre} lo cachó viendo el celular"); }
                    ella.Expresar(Expresion.Molesta, 3f);
                    Efectos.Estallido(ella.cabeza.position + Vector3.up * 0.35f, TipoEfecto.Nube, 5);
                    Temblor.Temblar(0.03f, 0.3f);
                }
                acumCelular += Time.deltaTime;
                if (acumCelular >= 1f) { acumCelular -= 1f; Aplicar(new Efecto { p = -3 }, "Sigues en el celular..."); }
            }

            if (alertaActiva && alertaMama)
            {
                if (Mando.Tecla(KeyCode.Return) || mamaClic)
                {
                    mamaClic = false;
                    alertaActiva = false;
                    if (pj.mamaIgual) Aviso($"Contestaste a tu mamá. A {pj.nombre} le da igual.", Color.white);
                    else Aplicar(new Efecto { q = 6 }, $"Contestaste a tu mamá. A {pj.nombre} le pareció tierno");
                }
            }
            else if (alertaActiva)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!Mando.Tecla(Flechas[i])) continue;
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
        // Prueba: el mesero ya dejó la carta y se abre sola (para probar pedir con el dedo)
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-carta") >= 0) CartaLlego();
        foreach (var paso in pasos)
        {
            if (estado != Estado.Cita) yield break;
            if (paso.tipo == TipoPaso.Pregunta) yield return Pregunta(paso);
            else if (paso.tipo == TipoPaso.Platica) yield return Platica(paso);
            else { Despedida(); yield break; }
            if (estado != Estado.Cita) yield break;

            // Momento tranquilo: ella ve su plato. Es seguro usar el celular, tomar la iniciativa o ir al baño.
            yield return MomentoLibre(5f);
            if (estado != Estado.Cita) yield break;

            // A veces se le antoja algo
            if (TocaAntojo)
            {
                yield return PedirAntojo();
                if (estado != Estado.Cita) yield break;
                yield return MomentoLibre(3f);
            }

            // A veces pasa algo: llega su ex, se va la luz...
            if (TocaEvento)
            {
                yield return Evento();
                if (estado != Estado.Cita) yield break;
                yield return MomentoLibre(3f);
                if (estado != Estado.Cita) yield break;
            }
        }
    }

    IEnumerator Decir(string quien, string texto, float duracion)
    {
        ellaMirando = true;
        subQuien = quien; subTexto = texto;
        IaCita.Anotar(quien == pj.nombre ? "assistant" : "user", texto);
        if (quien == pj.nombre) { ella.hablando = true; ella.dicho = texto; }
        yield return new WaitForSeconds(duracion);
        // Con voz real: no se le corta a media frase (máximo 12 s más)
        float hasta = Time.time + 12f;
        while (quien == pj.nombre && ella.VozOcupada && Time.time < hasta) yield return null;
        ella.hablando = false;
    }

    IEnumerator Pregunta(Paso paso)
    {
        pasoActual = paso;
        elegida = -1; fraseDicha = null; ultimoTipo = TipoResp.Neutral; respondio = false;
        yield return Decir(pj.nombre, paso.texto, 1.5f);

        mostrarOpciones = true;
        OidoGalan.I?.Opciones(paso.opciones.ConvertAll(o => o.texto));
        tiempo = TiempoPregunta;
        float t = 0, pistaEn = Random.Range(1f, 3f);
        bool darPista = !HayWingmanReal && Random.value < 0.75f;
        while (elegida < 0 && tiempo > 0 && estado == Estado.Cita)
        {
            tiempo -= Time.deltaTime;
            t += Time.deltaTime;
            if (darPista && t >= pistaEn) { darPista = false; Wingman(paso.pista, 6f); }
            if (autoPrueba && t > 3f) elegida = Random.Range(0, paso.opciones.Count);
            yield return null;
        }
        mostrarOpciones = false;
        OidoGalan.I?.Opciones(null);
        if (estado != Estado.Cita) yield break;

        if (elegida < 0)
        {
            Aplicar(new Efecto { p = -10 }, "Se acabó el tiempo");
            ella.Expresar(Expresion.Molesta, 2.5f);
            if (estado != Estado.Cita) yield break;
            yield return Decir(pj.nombre, "...¿Hola? ¿Sigues aquí?", 2.5f);
            yield break;
        }

        TipoResp tipo; int sosp; string dicho;
        if (elegida == RespuestaLibre) { tipo = tipoLibre; sosp = sospechaLibre; dicho = fraseDicha; }
        else
        {
            var o = paso.opciones[elegida];
            tipo = o.tipo; sosp = o.sospecha; dicho = fraseDicha ?? o.texto;
            if (!string.IsNullOrEmpty(o.requiere) && !(asintio.TryGetValue(o.requiere, out bool si) && si)) tipo = TipoResp.Trampa;
        }
        fraseDicha = null;

        yield return Decir("Tú", dicho, Mathf.Clamp(dicho.Length * 0.045f, 1.6f, 4f));
        string reaccion = null;
        if (elegida == RespuestaLibre && IaCita.Activa)
        {
            IaCita.Resultado ia = null;
            yield return Pensando(IaCita.Responder(pj, exp, "Le acabas de preguntar: " + paso.texto, dicho, r => ia = r));
            if (estado != Estado.Cita) yield break;
            if (ia != null) { tipo = ia.tipo; sosp = Mathf.Max(sosp, ia.sospecha); reaccion = ia.respuesta; }
        }
        ultimoTipo = tipo; respondio = true;
        var ef = Datos.EfectoBase(tipo, pj.id);
        ef.s += sosp;
        Aplicar(ef, NombreTipo(tipo));
        Contar(tipo);
        ella.Reaccionar(tipo, pj.id);
        if (estado != Estado.Cita) yield break;
        reaccion ??= Datos.Reaccion(tipo, pj.id, rng);
        yield return Decir(pj.nombre, reaccion, Mathf.Clamp(reaccion.Length * 0.05f, 2.5f, 5.5f));
    }

    IEnumerator Platica(Paso paso)
    {
        yield return Decir(pj.nombre, paso.texto, Mathf.Clamp(paso.texto.Length * 0.045f, 3f, 5.5f));
        if (!HayWingmanReal && Random.value < 0.6f) Wingman(paso.pista, 5f);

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
        if (asintioAhora) { escuchas++; Puntos(RolJugador.Galan, 5, ""); Aplicar(new Efecto { q = 4 }, "La escuchaste"); ella.Expresar(Expresion.Feliz, 1.5f); }
        else { Aplicar(new Efecto { p = -5 }, "No la escuchaste"); ella.Expresar(Expresion.Confundida, 2f); }
    }

    void Despedida()
    {
        if (cuenta > 0) Aviso($"En total gastaste ${cuenta} esta noche", Color.white);

        if (q >= 90) Terminar("¡Victoria perfecta! La noche sigue", pj.perfecta, true);
        else if (q >= 60) Terminar("¡Victoria! Te dio su número y acepta una segunda cita", pj.victoria, true);
        else Terminar("Derrota: no hubo química", pj.derrota, false);
    }

    // Si hubo impostor y hay equipo, primero se vota y luego sale el periódico
    void Terminar(string titulo, string frase, bool gane)
    {
        if (escandalo && !escandaloListo) return;   // primero se arma el chisme
        if (HayQueVotar && !votando)
        {
            pendiente = (titulo, frase, gane);
            estado = Estado.Fin;
            StopAllCoroutines();
            OidoGalan.I?.Apagar();
            GalanEscribiendo = false; menuAbierto = alertaActiva = false;
            StartCoroutine(Votacion());
            return;
        }
        TerminarDeVerdad(titulo, frase, gane);
    }

    void TerminarDeVerdad(string titulo, string frase, bool gane)
    {
        estado = Estado.Fin;
        StopAllCoroutines();
        OidoGalan.I?.Apagar();
        GalanEscribiendo = false;
        iniMenu = 0; libre = iniOcupado = false;
        if (Fuera) { Fuera = false; }
        finTitulo = titulo; finFrase = frase; gano = gane;
        // Se guarda el progreso (solo en la compu del Galán; los compañeros lo ven en el periódico)
        int totalPuntos = puntosEquipo; foreach (var v in puntosRol.Values) totalPuntos += v;
        resumenProgreso = Progreso.Registrar(gane, s >= 100, q, dinero, totalPuntos);
        mostrarOpciones = ventanaAsentir = menuAbierto = alertaActiva = false;
        ellaMirando = false;
        ella.hablando = false;
        subQuien = pj.nombre; subTexto = frase;
        ella.Pronunciar(frase);
        Vector3 sobre = ella.cabeza.position + Vector3.up * 0.35f;
        if (gane) { ella.Expresar(q >= 90 ? Expresion.Enamorada : Expresion.Feliz, 0); Efectos.Estallido(sobre, TipoEfecto.Corazones, 20); Sonidos.I?.Ding(); }
        else { ella.Expresar(Expresion.Molesta, 0); Efectos.Estallido(sobre, TipoEfecto.Nube, 8); Sonidos.I?.Buzzer(); }
    }

    // ================= MOMENTOS LIBRES E INICIATIVA =================
    // Entre pregunta y pregunta: ella ve su plato. Mientras el Galán esté haciendo algo (un chiste, el baño)
    // la plática espera.
    IEnumerator MomentoLibre(float duracion)
    {
        libre = true;
        ellaMirando = false;
        subQuien = ""; subTexto = $"({pj.nombre} está viendo su plato)";
        float t = 0;
        bool probo = false;
        while (estado == Estado.Cita && (t < duracion || iniOcupado || Fuera || iniMenu > 0))
        {
            if (!iniOcupado && !Fuera && iniMenu == 0) t += Time.deltaTime;
            if (autoPrueba && !probo && t > 1f && Time.time > iniListo)
            {
                probo = true;
                if (PruebaBano && !Fuera) IrAlBano();
                else if (Random.value < 0.6f)
                {
                    var tipo = (TipoIni)Random.Range(0, 5);
                    var ops = Iniciativas.Opciones(tipo, rng, exp, iniUsadas);
                    StartCoroutine(HacerIniciativa(ops[Random.Range(0, ops.Count)]));
                }
            }
            if (PruebaBano && Fuera && autoPrueba) t = 0;   // en la prueba se queda parado
            yield return null;
        }
        libre = false;
        iniMenu = 0;
    }

    void EntradaIniciativa()
    {
        if (iniMenu == 0)
        {
            if (!Mando.Tecla(KeyCode.I)) return;
            if (!libre || iniOcupado) { Aviso("Espera a que ella termine de hablar", Color.gray); return; }
            if (Time.time < iniListo) { Aviso($"Dale un respiro ({iniListo - Time.time:0} s)", Color.gray); return; }
            iniMenu = 1; menuAbierto = false;
            return;
        }
        if (Mando.Tecla(KeyCode.I) || Teclas.Abajo(KeyCode.Escape) || !libre) { iniMenu = 0; return; }
        if (iniMenu == 1)
        {
            for (int i = 0; i < Iniciativas.Nombres.Length; i++)
                if (Mando.Tecla(KeyCode.Alpha1 + i) || iniClic == i) { iniClic = -1; AbrirIniciativa((TipoIni)i); return; }
        }
        else
        {
            for (int i = 0; i < iniOpciones.Count; i++)
                if (Mando.Tecla(KeyCode.Alpha1 + i) || iniClic == i) { iniClic = -1; StartCoroutine(HacerIniciativa(iniOpciones[i])); return; }
        }
        iniClic = -1;
    }

    void AbrirIniciativa(TipoIni tipo)
    {
        iniTipo = tipo;
        iniOpciones = Iniciativas.Opciones(tipo, rng, exp, iniUsadas);
        iniMenu = 2;
        OidoGalan.I?.Opciones(iniOpciones.ConvertAll(o => o.titulo));
    }

    IEnumerator HacerIniciativa(Ocurrencia o)
    {
        iniMenu = 0;
        iniOcupado = true;
        iniUsadas.Add(o);
        OidoGalan.I?.Opciones(null);
        iniUsos.TryGetValue(o.tipo, out int usos);
        iniUsos[o.tipo] = usos + 1;
        bool adivino = false;
        switch (o.tipo)
        {
            case TipoIni.Chiste:
                yield return Decir("Tú", o.texto, 2.6f);
                if (estado != Estado.Cita) yield break;
                ella.Expresar(Expresion.Confundida, 1.5f);
                yield return Decir("Tú", o.remate, 2.8f);
                break;
            case TipoIni.Adivinanza:
                yield return Decir("Tú", "A ver, adivina: " + o.texto, 3.8f);
                if (estado != Estado.Cita) yield break;
                ella.Expresar(Expresion.Confundida, 2.5f);
                yield return Decir(pj.nombre, "Mmm... déjame pensar...", 2.5f);
                adivino = rng.NextDouble() < 0.5;
                if (!adivino && estado == Estado.Cita) yield return Decir("Tú", $"¡Es {o.remate}!", 1.8f);
                break;
            case TipoIni.Anecdota:
                yield return Decir("Tú", o.texto, Mathf.Clamp(o.texto.Length * 0.05f, 3f, 6.5f));
                break;
            default:
                yield return Decir("Tú", o.texto, 2.6f);
                break;
        }
        if (estado != Estado.Cita) yield break;
        var (ef, reac, cara, motivo) = Iniciativas.Resolver(o, pj, exp, usos, bebidaServida, adivino, rng);
        Aplicar(ef, motivo);
        if (estado != Estado.Cita) yield break;
        ella.Expresar(cara, 3f);
        var sobre = ella.cabeza.position + Vector3.up * 0.35f;
        if (ef.q >= 6) Efectos.Estallido(sobre, TipoEfecto.Corazones, 6);
        else if (ef.rf > 0 || ef.p < 0) Efectos.Estallido(sobre, TipoEfecto.Nube, 4);
        yield return Decir(pj.nombre, reac, 3f);
        iniListo = Time.time + 8f;
        iniOcupado = false;
    }

    // ================= IR AL BAÑO =================
    void IrAlBano()
    {
        if (estado != Estado.Cita || Fuera) return;
        if (!libre || iniOcupado) { Aviso("Espera a que termine de hablar para levantarte", Color.gray); return; }
        StartCoroutine(Levantarse());
    }

    IEnumerator Levantarse()
    {
        iniOcupado = true; iniMenu = 0; menuAbierto = false;
        yield return Decir("Tú", "Ahorita vengo, voy al baño.", 1.8f);
        if (estado != Estado.Cita) yield break;
        string[] resp = { "Ok, aquí te espero.", "Va. No te tardes, eh.", "Ajá... ¿todo bien?", "Sí, ve. Yo cuido tu pan." };
        yield return Decir(pj.nombre, resp[rng.Next(resp.Length)], 1.8f);
        if (estado != Estado.Cita) yield break;
        iniOcupado = false;
        Fuera = true; enExcusado = -1; fueraDesde = Time.time; fueraSiguiente = Time.time + 45f; fueraAvisado = vistoEnVan = false; vistoAfuera = 0;
        jugador.Levantar(asientoGalan.position + new Vector3(0.2f, 0.1f, 0.9f), Quaternion.LookRotation(Vector3.forward));
        ella.Expresar(Expresion.Neutral, 0);
        ellaMirando = false;
        subQuien = ""; subTexto = $"({pj.nombre} está viendo su celular)";
        Aviso("Te levantaste. Los baños están al fondo, pasando la barra. Regresa a tu silla y presiona E.", new Color(0.6f, 0.9f, 1f));
        if (enLinea) Wingman("En el baño nadie te oye: ahí podemos platicar.", 5f);
    }

    void MientrasFuera()
    {
        float t = Time.time - fueraDesde;
        if (t > 45f && !fueraAvisado)
        {
            fueraAvisado = true;
            Sonidos.I?.Vibra();
            Aplicar(new Efecto { p = -4 }, $"*Bzzz* Mensaje de {pj.nombre}: \"¿Todo bien? Ya tardaste...\"");
        }
        if (Time.time > fueraSiguiente && t > 45f)
        {
            fueraSiguiente = Time.time + 6f;
            Aplicar(new Efecto { p = -3 }, $"{pj.nombre} sigue esperándote...");
            if (estado != Estado.Cita) return;
        }

        // ¿Te vio por la ventana allá afuera, o subiéndote a la camioneta?
        var pos = jugador.transform.position;
        bool enCalle = pos.z < -0.3f && pos.x > Lugares.VentanaXMin && pos.x < Lugares.VentanaXMax && pos.z > -9f;
        if (enCalle && Time.time > vistoCooldown)
        {
            vistoAfuera += Time.deltaTime;
            if (vistoAfuera > 2f)
            {
                vistoAfuera = 0; vistoCooldown = Time.time + 25f;
                Sospecha(6, $"{pj.nombre} te vio por la ventana: ¿no ibas al baño?");
                if (estado != Estado.Cita) return;
            }
        }
        if (!vistoEnVan && Manejo.I && Manejo.I.Adentro(pos) && Mundo.VanEnLaVentana(Manejo.I.carroceria.position))
        {
            vistoEnVan = true;
            Sospecha(12, $"¡{pj.nombre} te vio subirte a la camioneta rara de enfrente!");
            if (estado != Estado.Cita) return;
        }

        // En el baño: sentarse en el excusado (ESPACIO para pararse)
        if (Bano.Ocupado) return;
        if (enExcusado >= 0)
        {
            if (Teclas.Abajo(KeyCode.E)) Bano.Jalarle();
            if (Teclas.Abajo(KeyCode.Space))
            {
                jugador.Levantar(Lugares.Inodoros[enExcusado] + new Vector3(0, 0.1f, -0.9f), Quaternion.LookRotation(Vector3.back));
                enExcusado = -1; Sonidos.I?.Pop();
            }
            return;
        }
        if (Bano.Cerca(pos, out _, out var hacerBano) && Teclas.Abajo(KeyCode.E)) { hacerBano(); return; }
        int wc = Lugares.InodoroCerca(pos);
        if (wc >= 0 && Teclas.Abajo(KeyCode.E))
        {
            var w = Lugares.Inodoros[wc];
            jugador.Levantar(w + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.back));
            jugador.Sentar(w + Vector3.up * 1.05f, w + new Vector3(0, 1.05f, -3f));
            enExcusado = wc; Sonidos.I?.Pop();
            return;
        }

        if (CercaDelAsiento() && Teclas.Abajo(KeyCode.E)) StartCoroutine(Regresar());
    }
    int enExcusado = -1;

    IEnumerator Regresar()
    {
        if (!Fuera) yield break;
        float t = Time.time - fueraDesde;
        Fuera = false;
        iniOcupado = true;
        jugador.Sentar(asientoGalan.position + Vector3.up * 1.2f, cabezaElla.position);
        yield return Decir("Tú", "Ya regresé.", 1.2f);
        if (estado != Estado.Cita) yield break;
        if (t < 25f) { ella.Expresar(Expresion.Feliz, 2f); yield return Decir(pj.nombre, "¡Qué rápido! Bueno, ¿en qué íbamos?", 2.2f); }
        else if (t < 60f) yield return Decir(pj.nombre, "Ya. ¿Todo bien?", 2f);
        else
        {
            Aplicar(new Efecto { p = -8 }, "Tardaste muchísimo en el baño");
            ella.Expresar(Expresion.Molesta, 2.5f);
            if (estado == Estado.Cita) yield return Decir(pj.nombre, "Pensé que te habías ido por la ventana.", 2.5f);
        }
        iniOcupado = false;
    }

    // ================= LO QUE DICE EL GALÁN EN VOZ ALTA =================
    void Dicho(string texto)
    {
        if (estado != Estado.Cita) return;
        var n = OidoGalan.Normalizar(texto);

        if (Fuera)
        {
            if (CercaDelAsiento() && OidoGalan.Tiene(n, "ya regrese", "ya volvi", "ya llegue", "ya estoy aqui")) StartCoroutine(Regresar());
            return;
        }
        if (mostrarOpciones && pasoActual != null)
        {
            var ops = pasoActual.opciones.ConvertAll(o => o.texto);
            int num = OidoGalan.Numero(texto, ops.Count);
            int i = num >= 0 ? num : OidoGalan.Elegir(texto, ops);
            fraseDicha = num >= 0 ? null : Mayuscula(texto.Trim());
            if (i >= 0) elegida = i;
            else
            {
                // No se parece a ninguna opción: se lo dices tal cual y ella reacciona a lo que dijiste
                (tipoLibre, sospechaLibre) = EvaluarLibre(texto);
                elegida = RespuestaLibre;
            }
            return;
        }
        if (ventanaAsentir)
        {
            subQuien = "Tú"; subTexto = Mayuscula(texto.Trim());
            if (n.Trim().Split(' ').Length >= 3 || OidoGalan.Tiene(n, "si", "claro", "aja", "orale", "que padre", "en serio", "no manches", "wow", "ok", "que bien", "mmm", "neta", "va", "ah", "obvio", "te entiendo", "que bonito", "que mal"))
                asintioAhora = true;
            return;
        }
        if (iniMenu == 2)
        {
            int i = OidoGalan.Elegir(texto, iniOpciones.ConvertAll(o => o.titulo + " " + o.texto));
            if (i >= 0) StartCoroutine(HacerIniciativa(iniOpciones[i]));
            return;
        }
        if (OidoGalan.Tiene(n, "bano", "ahorita vengo", "ahorita regreso", "con permiso")) { IrAlBano(); return; }
        if (!libre || iniOcupado || Time.time <= platicaListo)
        {
            porDecir = texto;
            Aviso("Se lo dices en cuanto termine de hablar", Color.gray);
            return;
        }

        for (int c = 0; c < Iniciativas.PalabrasVoz.Length; c++)
        {
            if (!OidoGalan.Tiene(n, Iniciativas.PalabrasVoz[c])) continue;
            if (Time.time < iniListo) { Aviso($"Dale un respiro ({iniListo - Time.time:0} s)", Color.gray); return; }
            var tipo = (TipoIni)c;
            if (tipo == TipoIni.Cumplido || tipo == TipoIni.Brindis)
            {
                // Lo que dijiste es el cumplido (o el brindis) mismo
                int estilo = OidoGalan.Tiene(n, "taco", "carro", "coche", "atardecer", "mas bonita que") ? 2
                           : OidoGalan.Tiene(n, "sonrisa", "ojos", "bonita", "guapa", "linda", "hermosa", "preciosa", "pelo", "vestido", "color") ? 0 : 1;
                StartCoroutine(HacerIniciativa(new Ocurrencia { tipo = tipo, estilo = estilo, texto = Mayuscula(texto), titulo = texto }));
            }
            else { AbrirIniciativa(tipo); iniMenu = 2; }
            return;
        }

        // Platicar de lo que sea en un momento libre también cuenta (poquito)
        if (texto.Trim().Length > 1)
        {
            platicaListo = Time.time + 6f;
            StartCoroutine(Platicar(texto));
        }
    }

    IEnumerator Platicar(string texto)
    {
        iniOcupado = true;
        yield return Decir("Tú", Mayuscula(texto), Mathf.Clamp(texto.Length * 0.05f, 1.5f, 4f));
        if (estado != Estado.Cita) yield break;
        var (tipo, sosp) = EvaluarLibre(texto);
        if (IaCita.Activa)
        {
            IaCita.Resultado ia = null;
            yield return Pensando(IaCita.Responder(pj, exp, "Están platicando libremente mientras comen.", Mayuscula(texto), x => ia = x));
            if (estado != Estado.Cita) { iniOcupado = false; yield break; }
            if (ia != null)
            {
                var efIa = Datos.EfectoBase(ia.tipo, pj.id);
                efIa.q /= 2; efIa.p /= 2; efIa.s += Mathf.Max(sosp, ia.sospecha);
                if (ia.tipo == TipoResp.Neutral) efIa = new Efecto { q = 1 };
                Aplicar(efIa, ia.tipo == TipoResp.Neutral ? "Le sacaste plática" : NombreTipo(ia.tipo));
                Contar(ia.tipo);
                ella.Reaccionar(ia.tipo, pj.id);
                if (estado == Estado.Cita) yield return Decir(pj.nombre, ia.respuesta, Mathf.Clamp(ia.respuesta.Length * 0.05f, 2.2f, 5.5f));
                iniOcupado = false;
                yield break;
            }
        }
        string[] r = { "Jaja, ¿en serio?", "Ah, qué interesante.", "Mmm, cuéntame más.", "Ja, ok, ok." };
        if (tipo == TipoResp.Neutral || tipo == TipoResp.Fallida)
        {
            Aplicar(new Efecto { q = 1 }, "Le sacaste plática");
            Contar(TipoResp.Neutral);
            if (estado == Estado.Cita) yield return Decir(pj.nombre, r[rng.Next(r.Length)], 2f);
        }
        else
        {
            var ef = Datos.EfectoBase(tipo, pj.id);
            ef.q /= 2; ef.p /= 2; ef.s += sosp;
            Aplicar(ef, NombreTipo(tipo));
            Contar(tipo);
            ella.Reaccionar(tipo, pj.id);
            if (estado == Estado.Cita) yield return Decir(pj.nombre, Datos.Reaccion(tipo, pj.id, rng), 2.4f);
        }
        iniOcupado = false;
    }


    // Mientras la IA piensa, ella hace "mmm" en el subtítulo
    IEnumerator Pensando(IEnumerator pedir)
    {
        subQuien = pj.nombre; subTexto = "…";
        ella.Expresar(Expresion.Confundida, 1.5f);
        yield return pedir;
    }

    // Una respuesta que no es ninguna de las opciones: ¿qué tal le cae?
    (TipoResp, int) EvaluarLibre(string texto)
    {
        var n = OidoGalan.Normalizar(texto);
        int palabras = n.Trim().Split(' ').Length;
        if (OidoGalan.Tiene(n, "camioneta", "audifono", "mi equipo", "me estan ayudando", "la van", "camaras", "me dictan"))
            return (TipoResp.Trampa, 15);
        if (OidoGalan.Tiene(n, "mi ex", "exnovia", "mi exnovia")) return (TipoResp.Trampa, 0);
        foreach (var clave in new[] { "odia", "molestia" })
            if (exp.TryGetValue(clave, out var v) && Menciona(n, v)) return (TipoResp.Trampa, 0);
        foreach (var clave in new[] { "comida", "bebida", "musica", "mascota", "hobby", "series", "sueno", "familia" })
            if (exp.TryGetValue(clave, out var v) && Menciona(n, v)) return (TipoResp.Acertada, 0);
        if (pasoActual != null && Menciona(n, pasoActual.pista)) return (TipoResp.Acertada, 0);
        if (OidoGalan.Tiene(n, "jaja", "jajaja", "broma", "chiste", "neta", "no manches", "tacos", "taco")) return (TipoResp.Graciosa, 0);
        if (OidoGalan.Tiene(n, "hermosa", "preciosa", "bonita", "guapa", "corazon", "amor", "tus ojos", "tu sonrisa", "destino", "linda"))
            return (TipoResp.Cursi, 0);
        if (palabras <= 2) return (TipoResp.Fallida, 0);
        return (TipoResp.Neutral, 0);
    }

    // ¿El texto menciona alguna palabra importante de 'de'? (p. ej. "pasta" en "la pasta")
    static bool Menciona(string normal, string de)
    {
        if (string.IsNullOrEmpty(de)) return false;
        foreach (var w in OidoGalan.Normalizar(de).Trim().Split(' '))
            if (w.Length > 3 && !"porque|tiene|quiere|cosas|todo|nada|esta|ella|para|odia|encanta|gusta|mucho".Contains(w) && normal.Contains(" " + w))
                return true;
        return false;
    }

    void PintarEscribir(float W, float H)
    {
        if (campoTexto == null)
        {
            campoTexto = new GUIStyle(GUI.skin.textField) { fontSize = 20 };
            campoTexto.normal.textColor = campoTexto.focused.textColor = Color.white;
        }
        // ENTER y ESC también se atrapan aquí: la caja de texto se los come antes que nadie
        var ev = Event.current;
        if (ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter || ev.character == (char)10)) { escribirPendiente = 1; ev.Use(); }
        else if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) { escribirPendiente = -1; ev.Use(); }

        // Abajo, donde iban las opciones (que se esconden mientras escribes)
        bool conPregunta = !string.IsNullOrEmpty(subTexto);
        var r = new Rect(W / 2 - 380, H - (conPregunta ? 200 : 168), 760, conPregunta ? 164 : 132);
        Estilo.Tarjeta(r, Estilo.Crema, 14, 5, 2.5f);
        Estilo.Etiqueta(r.x + 16, r.y - 13, $"DILE ALGO A {pj.nombre.ToUpper()}", Estilo.Turquesa, Estilo.Crema, 13);
        campoTexto.normal.textColor = campoTexto.focused.textColor = Estilo.Tinta;
        campoTexto.normal.background = campoTexto.focused.background = campoTexto.hover.background = Estilo.Blanco;
        campoTexto.font = Estilo.Cuerpo;
        float dy = 0;
        if (conPregunta)
        {
            string q = System.Text.RegularExpressions.Regex.Replace(subTexto, "<.*?>", "");
            if (q.Length > 95) q = q.Substring(0, 92) + "...";
            Estilo.Texto(new Rect(r.x + 18, r.y + 18, r.width - 36, 26), $"<b>{pj.nombre}:</b> «{q}»", 14, new Color(0.25f, 0.15f, 0.15f, 0.85f), TextAnchor.MiddleLeft);
            dy = 30;
        }
        var campo = new Rect(r.x + 16, r.y + 24 + dy, r.width - 32, 44);
        if (Tactil.Activo)
        {
            if (teclado == null)
                teclado = TouchScreenKeyboard.Open(mensajeGalan ?? "", TouchScreenKeyboardType.Default, false, false, false, false, $"Dile algo a {pj.nombre}", 120);
            if (teclado != null)
            {
                mensajeGalan = teclado.text ?? "";
                if (mensajeGalan.Length > 120) mensajeGalan = mensajeGalan.Substring(0, 120);
                if (ev.type == EventType.Repaint)
                {
                    if (teclado.status == TouchScreenKeyboard.Status.Done) escribirPendiente = 1;
                    else if (teclado.status == TouchScreenKeyboard.Status.Canceled) escribirPendiente = -1;
                }
            }
            GUI.Box(campo, GUIContent.none, campoTexto);
            Estilo.Texto(new Rect(campo.x + 10, campo.y, campo.width - 20, campo.height), mensajeGalan.Length > 0 ? mensajeGalan : "<i>Toca aquí para escribir…</i>", 18, Estilo.Tinta, TextAnchor.MiddleLeft);
            if (Estilo.Clic(campo) && teclado != null && !teclado.active) teclado.active = true;
        }
        else
        {
            GUI.SetNextControlName("galan");
            mensajeGalan = GUI.TextField(campo, mensajeGalan, 120, campoTexto);
            GUI.FocusControl("galan");
        }
        Estilo.Rect(campo, Estilo.Tinta, 4, 1.5f);

        Estilo.Texto(new Rect(r.x + 18, r.y + 78 + dy, 330, 40), $"{mensajeGalan.Length}/120  ·  lo que digas cuenta como tu respuesta", 13, new Color(0.3f, 0.2f, 0.2f, 0.75f), TextAnchor.MiddleLeft);
        var cancelar = new Rect(r.xMax - 336, r.y + 76 + dy, 150, 42);
        var decir = new Rect(r.xMax - 176, r.y + 76 + dy, 160, 42);
        bool hay = mensajeGalan.Trim().Length > 0;
        Estilo.Tarjeta(cancelar, cancelar.Contains(ev.mousePosition) ? new Color(0.9f, 0.85f, 0.8f) : new Color(0, 0, 0, 0.08f), 21, 0, 0);
        Estilo.Texto(cancelar, "Cancelar  <size=11>ESC</size>", 16, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        Estilo.Tarjeta(decir, hay ? (decir.Contains(ev.mousePosition) ? Estilo.Mostaza : Estilo.Rosa) : new Color(0, 0, 0, 0.1f), 21, hay ? 3 : 0, hay ? 2 : 0);
        Estilo.Texto(decir, "Decirlo  <size=11>ENTER</size>", 16, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        if (Estilo.Clic(cancelar)) escribirPendiente = -1;
        if (hay && Estilo.Clic(decir)) escribirPendiente = 1;
    }

    int escribiendoDesde;
    void TerminarEscribir(bool decir)
    {
        GalanEscribiendo = false;
        GUIUtility.keyboardControl = 0;
        if (teclado != null) { teclado.active = false; teclado = null; }
        var m = (mensajeGalan ?? "").Replace('\n', ' ').Trim();
        mensajeGalan = "";
        Debug.Log($"WINGMEN-ESCRIBIR: {(decir ? "dijo" : "canceló")} «{m}»");
        if (decir && m.Length > 0) Dicho(m);
    }

    static string Mayuscula(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

    // ================= CELULAR =================
    IEnumerator Celular()
    {
        chambasEstaCita = 0;
        while (estado == Estado.Cita)
        {
            // Una chambita de vez en cuando (no a cada rato) y nunca más de 4 por cita
            yield return new WaitForSeconds(Random.Range(55f, 95f));
            if (++chambasEstaCita > 4) yield break;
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
            alertaActiva = true; alertaInicio = Time.time;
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
        if (dinero < it.precio)
        {
            Aviso($"No te alcanza: te quedan ${dinero} y eso cuesta ${it.precio}", new Color(1f, .5f, .5f));
            Sonidos.I?.Buzzer();
            return;
        }
        if (it.tipo == "violinista" && Personal.I && Personal.I.ViolinistaOcupado) { Aviso("El violinista ya está ocupado", Color.gray); return; }
        dinero -= it.precio;
        cuenta += it.precio;
        Debug.Log($"WINGMEN-CARTA: pediste {it.nombre} (${it.precio}); te quedan ${dinero}");
        gastoHasta = Time.time + 2.5f; gastoUltimo = it.precio;
        Sonidos.I?.Pop();
        if (it.tipo == "violinista" && Personal.I)
        {
            Aviso($"Contrataste al violinista (-${it.precio}). Ya viene a tu mesa.", Color.white);
            Personal.I.LlamarViolinista(() =>
            {
                if (estado != Estado.Cita) return;
                Reaccion(it, Datos.EfectoMenu(it, pj, exp), "El violinista les está tocando una canción");
            });
            return;
        }
        if (Personal.I && Personal.VaACocina(it))
        {
            // La comida y las bebidas se preparan en la cocina y las trae un mesero: el efecto es al llegar.
            Personal.I.Pedir(Datos.Menu.IndexOf(it));
            Aviso($"Pediste {it.nombre} (${it.precio}). Ya lo están preparando en la cocina.", Color.white);
            return;
        }
        Reaccion(it, Datos.EfectoMenu(it, pj, exp), $"Pediste {it.nombre} (${it.precio})");
    }

    void Reaccion(ItemMenu it, Efecto ef, string motivo)
    {
        if (ef.q > 0) motivo += $". ¡A {pj.nombre} le encantó!";
        else if (ef.rf > 0) motivo += ". Ella odia eso...";
        else if (ef.p < 0 || ef.q < 0) motivo += ". No le gustó.";
        Aplicar(ef, motivo);
        if (estado != Estado.Cita) return;
        Vector3 sobre = ella.cabeza.position + Vector3.up * 0.35f;
        if (ef.q > 0) { ella.Expresar(Expresion.Feliz); Efectos.Estallido(sobre, TipoEfecto.Corazones, 6); }
        else if (ef.rf > 0) { ella.Expresar(Expresion.Molesta); Efectos.Estallido(sobre, TipoEfecto.Nube, 5); }
    }

    // Llegó a la mesa lo que pidió el Galán (lo trajo un mesero NPC o un jugador con uniforme).
    public void Servido(ItemMenu it, bool porJugador, float espera, int calidad = 0)
    {
        if (estado != Estado.Cita && estado != Estado.Explorando) return;
        if (it.tipo != "bebida" && it.tipo != "violinista" && ChileEnElPlato())
        {
            calidad = -2;
            Aviso("¡¿Qué le echaron?! Pica horrible...", new Color(1f, .5f, .3f));
            Sonidos.I?.Suspiro(1.3f);
            ella.Expresar(Expresion.Sorprendida, 2.5f);
        }
        var ef = Datos.EfectoMenu(it, pj, exp);
        if (it.tipo == "bebida") bebidaServida = true;
        if (it.tipo != "violinista") { Sonidos.I?.Plato(); if (calidad >= 0) ella.Aplaudir(calidad > 0 ? 1.6f : 0.9f); }
        if (espera > 50f) { ef.p -= 5; Aviso("La comida tardó muchísimo...", new Color(1f, .6f, .6f)); }
        if (porJugador) { ef.q += 3; Puntos(RolJugador.Mesero, 15, "Servicio volando"); }
        string extra = "";
        if (exp != null && it.tipo != "bebida" && Menciona(" " + OidoGalan.Normalizar(it.nombre), exp["comida"])) { comidaFav = true; Memorable($"Le sirvieron {it.nombre}, su comida favorita"); }
        if (calidad == 1) platoPerfecto = true;
        if (calidad == -2) Memorable($"El {it.nombre} llegó quemado a la mesa");
        switch (calidad)
        {
            case 1: ef.q += 6; extra = " ¡y el chef se lució!"; Puntos(RolJugador.Chef, 25, "Platillo en su punto"); break;
            case -1: ef.p -= 8; extra = "... pero está medio crudo"; Puntos(RolJugador.Chef, -5, "Platillo crudo"); break;
            case -2: ef.p -= 12; ef.q -= 4; extra = "... ¡y sabe a quemado!"; Puntos(RolJugador.Chef, -10, "Platillo quemado"); break;
        }
        Reaccion(it, ef, (porJugador ? $"¡Qué servicio! Llegó {it.nombre} volando" : $"Llegó {it.nombre} a la mesa") + extra);
    }

    // El DJ cambió las luces del comedor
    float lucesListo;
    public void Luces(int modo)
    {
        if (estado != Estado.Cita || modo == 0 || Time.time < lucesListo) return;
        lucesListo = Time.time + 40f;
        if (modo == 1)
        {
            var ef = new Efecto { q = pj.cursi.q > 0 ? 6 : 2 };
            Aplicar(ef, pj.cursi.q > 0 ? "Luces bajitas... qué romántico" : "Luces bajitas");
            Puntos(RolJugador.DJ, pj.cursi.q > 0 ? 15 : 5, "Ambiente romántico");
        }
        else if (pj.humor >= 7) { Aplicar(new Efecto { q = 4 }, "¡Luces de fiesta! A ella le encanta"); Puntos(RolJugador.DJ, 10, "Ambientazo"); }
        else { Aplicar(new Efecto { p = -5 }, "Luces de antro en plena cena..."); Puntos(RolJugador.DJ, -5, "Luces fuera de lugar"); }
    }

    // El DJ rayó el disco en la tornamesa. A las risueñas les encanta (una vez); repetirlo cansa.
    float rayonListo, ultimoRayon;
    public void Rayar()
    {
        if (estado != Estado.Cita) return;
        bool seguido = Time.time - ultimoRayon < 25f;
        ultimoRayon = Time.time;
        if (Time.time < rayonListo && !seguido) return;
        rayonListo = Time.time + 20f;
        if (seguido) { Aplicar(new Efecto { p = -4 }, "Otra vez el disco rayado... ya cansa"); ella.Expresar(Expresion.Molesta, 2f); Puntos(RolJugador.DJ, -5, "Rayones de más"); }
        else if (pj.humor >= 7) { Aplicar(new Efecto { q = 5 }, $"¡Wika-wika! A {pj.nombre} le dio risa el DJ"); ella.Expresar(Expresion.Risa, 2.5f); risas++; Puntos(RolJugador.DJ, 10, "Rayón con estilo"); }
        else if (pj.cursi.q > 0) { Aplicar(new Efecto { p = -3 }, "El DJ rayó el disco en plena plática romántica"); ella.Expresar(Expresion.Confundida, 2f); }
        else Aviso($"{pj.nombre} voltea a ver al DJ...", Color.white);
    }

    // Un jugador con uniforme de mesero rellenó las copas.
    public void Rellenar()
    {
        if (estado != Estado.Cita) return;
        Aplicar(new Efecto { p = 5 }, "El mesero les rellenó las copas");
        rellenos++; Puntos(RolJugador.Mesero, 10, "Copas");
        Sonidos.I?.Pop();
    }

    // Alguien del equipo puso una canción en la rocola.
    public void Rocola(string genero)
    {
        AvisoRed($"Suena en la rocola: {genero}");
        if (estado != Estado.Cita || exp == null) return;
        if (genero == exp["musica"])
        {
            Aplicar(new Efecto { q = 8 }, $"¡Suena {genero}! A {pj.nombre} le encanta esa música");
            musicaFav = true; Puntos(RolJugador.DJ, 15, "Su música");
            Memorable($"Sonó {genero} y a {pj.nombre} se le iluminó la cara");
            ella.Expresar(Expresion.Feliz, 3f);
            Efectos.Estallido(ella.cabeza.position + Vector3.up * 0.35f, TipoEfecto.Corazones, 8);
        }
        else if (pj.sarcastica) Aplicar(new Efecto { p = -3 }, $"\"¿{genero}? ¿En serio?\"");
        else Aviso($"A {pj.nombre} le da igual la canción", Color.white);
    }

    // ================= MEDIDORES =================
    float suspiroListo;
    void Aplicar(Efecto ef, string motivo)
    {
        if (estado != Estado.Cita && estado != Estado.Explorando) return;
        // Dificultad de la sala: lo bueno pesa más en fácil, lo malo pesa más en difícil
        ef.q = ef.q > 0 ? AjustesSala.Bueno(ef.q) : AjustesSala.Malo(ef.q);
        ef.p = ef.p > 0 ? AjustesSala.Bueno(ef.p) : AjustesSala.Malo(ef.p);
        int sos = Mathf.RoundToInt(ef.s * pj.sospechaMult * (ef.s > 0 ? Progreso.MultSospecha : 1f));
        if (sos > 0) sos = AjustesSala.Malo(sos);
        q = Mathf.Clamp(q + ef.q, 0, 100);
        p = Mathf.Clamp(p + ef.p, 0, 100);
        if (ef.p <= -5 && Time.time > suspiroListo && ella) { suspiroListo = Time.time + 8f; Sonidos.I?.Suspiro(ella.tonoVoz); }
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

        if (s >= 100) Descubrir();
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
            tiempo = Mathf.Round(tiempo * 10f) / 10f, tiempoMax = pj != null ? TiempoPregunta : 0,
            asentir = ventanaAsentir, celular = celularAbierto, mirando = ellaMirando, alerta = alertaActiva,
            sentado = (estado == Estado.Cita && !Fuera) || (estado == Estado.Fin && jugador.Sentado),
            hablando = ella.hablando, expresion = (int)ella.Actual,
            finTitulo = finTitulo, finFrase = finFrase, gano = gano,
            audifono = Time.time < wingmanHasta ? wingman : "",
            metas = MetasTexto(), metasOk = MetasHechas(),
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
        Puntos(RolJugador.Wingman, 3, "Pista");
        Wingman(texto, 5f);
        Sonidos.I?.Blip(1.8f);
    }

    public void AvisoRed(string texto) => Aviso(texto, new Color(0.5f, 0.85f, 1f));

    // Para la red: ¿ya está sentado en la cita? y subir la sospecha cuando Ella ve a alguien del equipo.
    public bool EnCita => estado == Estado.Cita;
    public bool Eligiendo => estado == Estado.Eligiendo;
    // Segundos para contestar: los de ella más lo que diga la sala (relajado / apurado)
    float TiempoPregunta => Mathf.Max(4f, pj.tiempo + AjustesSala.Actual.SegundosExtra);
    string resumenProgreso = "";
    public bool Explorando => estado == Estado.Explorando;
    bool HayWingmanReal => enLinea && Red.I && Red.I.HayJugador(RolJugador.Wingman);
    public void Sospecha(int cantidad, string motivo) => Aplicar(new Efecto { s = cantidad }, motivo);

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
            bool manejando = Manejo.I && Manejo.I.Manejando;
            if (!manejando) Texto(new Rect(W / 2 - 4, H / 2 - 10, 20, 20), "+", 18, Color.white);
            string que = manejando ? null : CercaDelAsiento() ? "Sentarte con ella" : CercaDelVolante() ? "Manejar la Van" : null;
            if (que != null) Estilo.Accion(W / 2, H / 2 + 40, que);
            var fichas = Tactil.Activo ? (manejando ? new (string, string)[0] : new[] { ("E", "Usar") })
                       : manejando ? new[] { ("W/S", "Acelerar / frenar"), ("A/D", "Dar vuelta"), ("E", "Bajarte") }
                                   : Estilo.Ayuda() ? new[] { ("WASD", "Caminar"), ("SHIFT", "Correr"), ("E", "Usar") } : new (string, string)[0];
            float yF = H - 40;
            for (int i = fichas.Length - 1; i >= 0; i--) { Estilo.Ficha(W - 18, yF, fichas[i].Item1, fichas[i].Item2, false, true); yF -= 30; }
        }

        if (Time.time < wingmanHasta) PintarAudifono(W);

        if (!string.IsNullOrEmpty(subTexto) && estado != Estado.Explorando && !GalanEscribiendo) PintarSubtitulo(W, H);
        if (mostrarOpciones && pasoActual != null && !GalanEscribiendo) PintarOpciones(W, H);

        if (ventanaAsentir)
        {
            var r = new Rect(W / 2 - 190, H / 2 + 30, 380, 50);
            float pulso = 1f + Mathf.Sin(Time.time * 10f) * 0.03f;
            var m = GUI.matrix; GUIUtility.ScaleAroundPivot(Vector2.one * pulso, r.center);
            Estilo.Tarjeta(r, Estilo.Rosa, 25);
            Estilo.Tecla(r.x + 14, r.y + 11, "ESPACIO", true);
            Estilo.Texto(new Rect(r.x + 110, r.y, r.width - 120, r.height), $"¡ASIENTE!  <size=14>{ventanaRestante:0.0} s · o di \"ajá\"</size>", 22, Estilo.Tinta, TextAnchor.MiddleLeft, true);
            GUI.matrix = m;
        }

        if (estado == Estado.Cita && !menuAbierto && !celularAbierto) PintarMetas(W, H);
        if (estado == Estado.Cita || estado == Estado.Explorando) PintarTutorial(W, H);
        if (estado == Estado.Cita)
        {
            if (Fuera) PintarFuera(W, H);
            else if (iniMenu > 0) PintarIniciativa(W, H);
            if (!GalanEscribiendo) PintarControles(W, H);
            PintarOido(W, H);
            if (GalanEscribiendo) PintarEscribir(W, H);
            if (menuAbierto) { if (Tactil.Activo) PintarMenuTactil(W); else PintarMenu(W); }
            if (celularAbierto) PintarCelular(W, H);
            else { celAnim = 0; if (alertaActiva) PintarNotificacion(W, H); }
        }

        PintaMicro = estado == Estado.Cita || estado == Estado.Eligiendo;
        EnPeriodico = estado == Estado.Fin;
        if (estado == Estado.Fin && !votando) PintarPeriodico(W, H);
    }

    // ================= ELEGIR CITA =================
    // Un clic directo (al apretar): GUI.Button a veces perdía la pareja apretar/soltar y la tarjeta no respondía
    static bool Clic(Rect r) => Estilo.Clic(r);

    // Un tablero de corcho con "expedientes": foto instantánea de cada cita (su muñeco de verdad),
    // nombre en cinta, su manía y qué tan paciente es. Al pasar el ratón, la ficha se endereza y se levanta.
    int elegidaEncima = -1; float elegidaDesde;
    int eleccion, eleccionDir = 1; float eleccionDesde = -10f;

    // La tarjeta de perfil: foto grande arriba con el nombre encima, y abajo cómo es (paciencia, rapidez y sus gustos)
    void TarjetaCita(Rect r, Personaje x, bool grande, float alfa)
    {
        var colAntes = GUI.color; GUI.color = new Color(1, 1, 1, alfa);
        Estilo.Rect(new Rect(r.x, r.y + 6, r.width, r.height), new Color(0, 0, 0, 0.3f), 20);
        Estilo.Rect(r, Color.white, 20);
        var foto = new Rect(r.x, r.y, r.width, r.height * 0.6f);
        Estilo.Rect(foto, Color.Lerp(x.look.ropa, Estilo.Crema, 0.45f), 20);
        if (Retratos.Fotos.TryGetValue(x.id, out var tex) && tex) GUI.DrawTexture(foto, tex, ScaleMode.ScaleAndCrop, true, 0, GUI.color, 0, 20);
        // Sombra abajo de la foto para que se lea el nombre
        for (int k = 0; k < 10; k++)
            Estilo.Rect(new Rect(foto.x, foto.yMax - 70 + k * 7, foto.width, 7), new Color(0, 0, 0, 0.05f * k), 0);
        int tamNombre = grande ? 30 : 20;
        Estilo.Texto(new Rect(foto.x + 18, foto.yMax - (grande ? 48 : 36), foto.width - 30, grande ? 38 : 28), x.nombre, tamNombre, Color.white, TextAnchor.MiddleLeft, true);
        if (!grande) { GUI.color = colAntes; return; }
        float y = foto.yMax + 14;
        // Paciencia y tiempo
        Estilo.Texto(new Rect(r.x + 18, y, 90, 18), "PACIENCIA", 11, new Color(0.5f, 0.4f, 0.45f), TextAnchor.MiddleLeft, true);
        int pac = Mathf.Clamp(Mathf.RoundToInt(x.paciencia / 20f), 1, 5);
        for (int k = 0; k < 5; k++) Estilo.Rect(new Rect(r.x + 100 + k * 16, y + 4, 11, 11), k < pac ? Estilo.Rosa : new Color(0, 0, 0, 0.1f), 6);
        Estilo.Texto(new Rect(r.xMax - 150, y, 132, 18), $"contesta en {x.tiempo:0} s", 12, new Color(0.5f, 0.4f, 0.45f), TextAnchor.MiddleRight, true);
        y += 26;
        // Gustos como etiquetas
        var gustos = new System.Collections.Generic.List<string>();
        if (x.humor >= 7) gustos.Add("Ama los chistes"); else if (x.humor <= 4) gustos.Add("Seria");
        if (x.amaAnimales) gustos.Add("Ama los animales");
        if (x.sarcastica) gustos.Add("Sarcástica");
        if (x.mamaIgual) gustos.Add("Independiente");
        if (x.cursi.q >= 3) gustos.Add("Romántica"); else if (x.cursi.q < 0) gustos.Add("Odia lo cursi");
        float gx = r.x + 18;
        foreach (var g in gustos)
        {
            float w = Estilo.Ancho(g, 12, true) + 18;
            if (gx + w > r.xMax - 18) break;
            Estilo.Rect(new Rect(gx, y, w, 22), new Color(1f, 0.42f, 0.6f, 0.14f), 11);
            Estilo.Texto(new Rect(gx, y, w, 22), g, 12, Estilo.Vino, TextAnchor.MiddleCenter, true);
            gx += w + 6;
        }
        if (gustos.Count > 0) y += 30;
        Estilo.Texto(new Rect(r.x + 18, y, r.width - 36, r.yMax - y - 10), x.descripcion, 13, Estilo.Tinta, TextAnchor.UpperLeft, false);
        GUI.color = colAntes;
    }

    void PintarEleccion(float W, float H)
    {
        PintaMicro = enLinea;   // en línea, el micrófono se ve en la tarjeta "Tu equipo"
        if (!Retratos.Listos && ella) StartCoroutine(Retratos.Tomar(ella));
        // ===== Estilo "app de citas": fondo de noche, una tarjeta grande con foto, las vecinas a los lados y caritas abajo =====
        for (int k = 0; k < 24; k++)
            Estilo.Rect(new Rect(0, H * k / 24f, W, H / 24f + 1), Color.Lerp(new Color(0.16f, 0.05f, 0.2f), new Color(0.42f, 0.07f, 0.2f), k / 23f));
        // Lucecitas (bokeh) que suben despacio
        var rnd = new System.Random(11);
        for (int k = 0; k < 26; k++)
        {
            float bx = (float)rnd.NextDouble() * W, vel = 6 + (float)rnd.NextDouble() * 14, tam = 6 + (float)rnd.NextDouble() * 26;
            float by = Mathf.Repeat((float)rnd.NextDouble() * H - Time.unscaledTime * vel, H + 40) - 20;
            Estilo.Rect(new Rect(bx, by, tam, tam), new Color(1f, 0.55f, 0.7f, 0.05f + (float)rnd.NextDouble() * 0.08f), tam / 2);
        }
        int n = Datos.Orden.Length;
        if (eleccion < 0 || eleccion >= n) eleccion = 0;
        var raton = Event.current.mousePosition;
        bool libre = !PanelProgreso.Abierto && !PanelConfig.Abierto;

        Estilo.Texto(new Rect(0, 22, W, 20), "ESTA NOCHE", 13, Estilo.Rosa, TextAnchor.MiddleCenter, true);
        Estilo.Texto(new Rect(0, 40, W, 38), "Elige tu cita a ciegas", 30, Color.white, TextAnchor.MiddleCenter, true);

        // Navegar: flechas del teclado, los botones redondos o tocando a las vecinas
        void Mover(int d) { eleccionDir = d; eleccion = (eleccion + d + n) % n; eleccionDesde = Time.unscaledTime; Sonidos.I?.Papel(); }
        if (libre && (Teclas.Abajo(KeyCode.RightArrow) || Teclas.Abajo(KeyCode.D))) Mover(1);
        if (libre && (Teclas.Abajo(KeyCode.LeftArrow) || Teclas.Abajo(KeyCode.A))) Mover(-1);

        float anim = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.unscaledTime - eleccionDesde) / 0.22f));
        float cx = W / 2;
        var card = new Rect(cx - 180 + (1 - anim) * eleccionDir * 60, 92, 360, 424);
        // Vecinas: más chicas, de lado y medio transparentes
        for (int lado = -1; lado <= 1; lado += 2)
        {
            int vi = (eleccion + lado + n) % n;
            var vr = new Rect(cx + lado * 330 - 120, 150, 240, 300);
            var mv = GUI.matrix;
            GUIUtility.RotateAroundPivot(lado * 5f, vr.center);
            TarjetaCita(vr, Datos.Personajes[Datos.Orden[vi]], false, 0.55f);
            GUI.matrix = mv;
            if (libre && Clic(vr)) { Mover(lado); return; }
        }
        TarjetaCita(card, Datos.Personajes[Datos.Orden[eleccion]], true, Mathf.Lerp(0.4f, 1f, anim));
        foreach (var (lado, txt) in new[] { (-1, "‹"), (1, "›") })
        {
            var b = new Rect(cx + lado * 232 - 24, 280, 48, 48);
            bool sobre = b.Contains(raton);
            Estilo.Rect(new Rect(b.x, b.y + 3, b.width, b.height), new Color(0, 0, 0, 0.25f), 24);
            Estilo.Rect(b, sobre ? Estilo.Mostaza : Color.white, 24);
            Estilo.Texto(new Rect(b.x, b.y - 3, b.width, b.height), txt, 30, Estilo.Vino, TextAnchor.MiddleCenter, true);
            if (libre && Clic(b)) { Mover(lado); return; }
        }

        // Elegir (corazón) y sorpresa
        var x = Datos.Personajes[Datos.Orden[eleccion]];
        var bElegir = new Rect(cx - 180, 530, 250, 52);
        var bAzar = new Rect(cx + 80, 530, 100, 52);
        if (Ui.Boton(bElegir, "♥  Salir con " + x.nombre, Ui.Tipo.Principal, null, false, libre) || (libre && (Teclas.Abajo(KeyCode.Return) || Teclas.Abajo(KeyCode.KeypadEnter))))
        { Sonidos.I?.Papel(); Debug.Log($"WINGMEN-CITA: t={Time.unscaledTime:0.00} elegiste a {x.nombre}"); Empezar(x.id); return; }
        if (Ui.Boton(bAzar, "Sorpresa", Ui.Tipo.Secundario, null, false, libre)) { Empezar(Datos.Orden[Random.Range(0, n)]); return; }

        // Caritas de todas abajo
        float paso = Mathf.Min(54, (W - 80) / n);
        float tx = cx - paso * n / 2;
        for (int i = 0; i < n; i++)
        {
            var p = Datos.Personajes[Datos.Orden[i]];
            var c = new Rect(tx + i * paso + (paso - 44) / 2, 606, 44, 44);
            bool sel = i == eleccion, sobre = c.Contains(raton);
            if (sel) Estilo.Rect(new Rect(c.x - 4, c.y - 4, c.width + 8, c.height + 8), Estilo.Mostaza, 26);
            Estilo.Rect(c, Color.Lerp(p.look.ropa, Color.white, 0.5f), 22);
            if (Retratos.Fotos.TryGetValue(p.id, out var ft) && ft) GUI.DrawTexture(c, ft, ScaleMode.ScaleAndCrop, true, 0, Color.white, 0, 22);
            if (!sel) Estilo.Rect(c, new Color(0.16f, 0.05f, 0.2f, sobre ? 0.05f : 0.35f), 22);
            if (libre && i != eleccion && Clic(c)) { eleccionDir = i > eleccion ? 1 : -1; eleccion = i; eleccionDesde = Time.unscaledTime; Sonidos.I?.Papel(); return; }
        }

        // Arriba a la izquierda: regresar, y tu carrera (ahorros, reputación) con el botón de mejoras
        if (libre && Ui.BotonRegresar(new Vector2(14, 28), null, true))
        {
            Debug.Log("WINGMEN-CITA: regresar al menú desde elegir cita");
            Red.I.VolverAlMenu();
            return;
        }
        var carrera = new Rect(64, 22, 200, 52);
        bool enCarrera = carrera.Contains(raton);
        Estilo.Rect(carrera, enCarrera ? new Color(1, 1, 1, 0.22f) : new Color(1, 1, 1, 0.12f), 14);
        Estilo.Texto(new Rect(carrera.x + 14, carrera.y + 4, carrera.width - 24, 22), $"${Progreso.Ahorros:N0}  ·  Rep. {Progreso.Reputacion}", 14, Color.white, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(carrera.x + 14, carrera.y + 25, carrera.width - 24, 20), "Mejoras y ropa  (U)", 12, Estilo.Mostaza, TextAnchor.MiddleLeft, true);
        if (Clic(carrera)) { PanelProgreso.Abrir(); }

        // Arriba a la derecha: quién está en la sala y quién ya dijo "listo"
        if (enLinea && Red.I != null)
        {
            var eq = Red.I.Equipo();
            int listosN = 0; var nombres = new System.Text.StringBuilder();
            foreach (var (nom, rol, listo) in eq)
            {
                if (rol == RolJugador.Galan) continue;
                if (listo) listosN++;
                if (nombres.Length > 0) nombres.Append("   ");
                nombres.Append(listo ? $"<color=#2E7D32>✓ {nom}</color>" : $"<color=#8A6D3B>… {nom}</color>");
                if (eq.Count <= 3) nombres.Append($" <size=11>({Cuerpos.NombreRol(rol)})</size>");
            }
            int compas = eq.Count - 1;
            float altoNombres = compas == 0 ? 0 : Mathf.Min(Estilo.Alto(nombres.ToString(), 13, 230), 36);
            float altoEq = compas == 0 ? 34 : 34 + altoNombres + 2;   // cabe arriba de las fotos
            var sala = new Rect(W - 270, 12, 254, altoEq);
            Estilo.Tarjeta(sala, Estilo.Crema, 10, 4, 2);
            Estilo.Texto(new Rect(sala.x + 12, sala.y + 6, sala.width - 24, 22), compas == 0 ? "Esperando a tu equipo..." : $"TU EQUIPO · {listosN}/{compas} listos", 14, Estilo.Vino, TextAnchor.MiddleLeft, true);
            // Tu micrófono: puntito y la tecla para silenciarlo
            bool mudo = Voz.I && Voz.I.Silenciado, habla = Voz.I && Voz.I.Hablando;
            Estilo.Rect(new Rect(sala.xMax - 64, sala.y + 11, 12, 12), mudo ? Estilo.Rojo : habla ? Estilo.Verde : new Color(.6f, .6f, .6f), 6);
            Estilo.Texto(new Rect(sala.xMax - 48, sala.y + 6, 40, 22), mudo ? "<size=11>V</size> mic" : "<size=11>V</size> mic", 12, Estilo.Tinta, TextAnchor.MiddleLeft, true);
            if (compas > 0) Estilo.Texto(new Rect(sala.x + 12, sala.y + 30, 230, altoNombres), nombres.ToString(), 13, Estilo.Tinta, TextAnchor.UpperLeft, false);
        }

        var nota = new Rect(20, H - 50, W - 40, 44);
        Estilo.Texto(new Rect(nota.x, nota.y, nota.width, nota.height),
            (enLinea ? $"Llegas con <b>${Progreso.DineroInicial}</b>. Tu equipo está en la Van y en el restaurante: escúchalos.   " +
                       (Red.I.CodigoSala != "" ? "Código de sala: <b>" + Red.I.CodigoSala + "</b>" : "Tu IP: <b>" + string.Join("  ", Red.IPsLocales()) + "</b>") :
                       $"Llegas con <b>${Progreso.DineroInicial}</b>. Te ayuda un Wingman por el audífono, pero no siempre alcanza a oír.") +
            "\nEn la mesa: 1-4 o en voz alta para responder · ENTER escribirle · I iniciativa · M carta · TAB celular",
            11, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter, false);
    }

    void Ficha(Rect r, Personaje x, bool sobre)
    {
        Estilo.Tarjeta(r, sobre ? Color.white : Estilo.Crema, 4, sobre ? 9 : 5, 2);
        // Foto instantánea
        var foto = new Rect(r.x + 10, r.y + 10, 76, 94);
        Estilo.Rect(new Rect(foto.x - 4, foto.y - 4, foto.width + 8, foto.height + 18), Color.white, 2);
        Estilo.Rect(new Rect(foto.x - 4, foto.y - 4, foto.width + 8, foto.height + 18), new Color(0, 0, 0, 0.25f), 2, 1);
        if (Retratos.Fotos.TryGetValue(x.id, out var tex) && tex) GUI.DrawTexture(foto, tex, ScaleMode.ScaleAndCrop);
        else
        {
            Estilo.Rect(foto, Color.Lerp(x.look.ropa, Estilo.Crema, 0.6f));
            Estilo.Rect(new Rect(foto.x + 20, foto.y + 22, 36, 36), x.look.piel, 18);
            Estilo.Rect(new Rect(foto.x + 16, foto.y + 16, 44, 16), x.look.pelo, 8);
        }
        // Chinche
        Estilo.Rect(new Rect(r.x + r.width / 2 - 7, r.y - 6, 14, 14), Color.Lerp(x.look.ropa, Estilo.Rojo, 0.4f), 7);
        Estilo.Rect(new Rect(r.x + r.width / 2 - 7, r.y - 6, 14, 14), Estilo.Tinta, 7, 1.5f);
        // Nombre en cinta de color
        var cinta = new Rect(r.x + 92, r.y + 14, r.width - 98, 28);
        Estilo.Rect(cinta, x.look.ropa, 3);
        Estilo.Rect(cinta, Estilo.Tinta, 3, 1.5f);
        bool claro = x.look.ropa.r * 0.3f + x.look.ropa.g * 0.59f + x.look.ropa.b * 0.11f > 0.55f;
        Estilo.Texto(cinta, x.nombre.ToUpper(), x.nombre.Length > 7 ? 13 : 16, claro ? Estilo.Tinta : Color.white, TextAnchor.MiddleCenter, true);
        // Paciencia (relojitos) y tiempo para contestar
        Estilo.Texto(new Rect(r.x + 94, r.y + 46, 70, 16), "PACIENCIA", 10, new Color(0, 0, 0, 0.55f), TextAnchor.MiddleLeft, true);
        int pac = Mathf.Clamp(Mathf.RoundToInt(x.paciencia / 20f), 1, 5);
        for (int k = 0; k < 5; k++)
            Estilo.Rect(new Rect(r.x + 94 + k * 13, r.y + 64, 10, 10), k < pac ? Estilo.Turquesa : new Color(0, 0, 0, 0.12f), 5);
        Estilo.Texto(new Rect(r.x + 94, r.y + 78, r.width - 100, 16), $"contesta en {x.tiempo:0} s", 11, new Color(0, 0, 0, 0.6f), TextAnchor.MiddleLeft, true);
        // Descripción a máquina
        Estilo.Rect(new Rect(r.x + 8, r.y + 118, r.width - 16, 1.5f), new Color(0, 0, 0, 0.2f));
        Estilo.Texto(new Rect(r.x + 10, r.y + 120, r.width - 20, r.height - 124), x.descripcion, 12, Estilo.Tinta, TextAnchor.UpperLeft, false);
        if (sobre)
        {
            var sello = new Rect(r.xMax - 92, r.y + 92, 86, 24);
            var m = GUI.matrix; GUIUtility.RotateAroundPivot(-8, sello.center);
            Estilo.Rect(sello, Estilo.Rojo, 4, 2.5f);
            Estilo.Texto(sello, "ELEGIR", 15, Estilo.Rojo, TextAnchor.MiddleCenter, true);
            GUI.matrix = m;
        }
    }

    // ================= EL MARCADOR =================
    // Tarjeta de cartel arriba a la izquierda: química (el corazón), paciencia, sospecha, red flags y la cartera.
    readonly Dictionary<string, (int valor, int delta, float hasta)> cambios = new Dictionary<string, (int, int, float)>();

    int Delta(string clave, int valor)
    {
        if (!cambios.TryGetValue(clave, out var c)) { cambios[clave] = (valor, 0, 0); return 0; }
        if (c.valor != valor) { c = (valor, valor - c.valor + (Time.time < c.hasta ? c.delta : 0), Time.time + 1.8f); cambios[clave] = c; }
        return Time.time < c.hasta ? c.delta : 0;
    }

    // Marcador de la cita: tarjeta limpia arriba a la izquierda. Lo importante (química) grande;
    // paciencia y sospecha lado a lado; abajo las red flags y la cartera.
    void PintarMedidores()
    {
        if (pj == null) return;
        if (Estilo.Compacto)
        {
            // Tira de iconos: química, paciencia, sospecha, red flags y dinero
            var datos = new (Color c, string v, string ico)[]
            {
                (Estilo.Rojo, $"{q}", "♥"),
                (Estilo.Turquesa, $"{p}", "PAC"),
                (s >= 70 ? Color.Lerp(Estilo.Morado, Estilo.Rojo, 0.5f + Mathf.Sin(Time.time * 8f) * 0.5f) : Estilo.Morado, $"{s}", "SOS"),
                (rf > 0 ? Estilo.Rojo : new Color(0.6f, 0.55f, 0.58f), $"{rf}/5", "RF"),
                (Estilo.Verde, $"${dinero}", null),
            };
            float ancho = 6 + 34;
            foreach (var d in datos) ancho += Estilo.AnchoDato(d.v, d.ico);
            var t = new Rect(16, 14, ancho, 34);
            Estilo.Rect(new Rect(t.x, t.y + 2, t.width, t.height), new Color(0, 0, 0, 0.18f), 17);
            Estilo.Rect(t, new Color(1f, 0.98f, 0.95f, 0.94f), 17);
            float x = t.x + 6;
            foreach (var d in datos) x += Estilo.DatoCompacto(x, t.y + 2, d.c, d.v, d.ico);
            Estilo.BotonPlegar(new Rect(t.xMax - 30, t.y + 6, 22, 22));
            return;
        }
        var r = new Rect(16, 14, 286, 212);
        Ui.SombraSuave(r, 16, 0.8f);
        Estilo.Rect(r, Ui.Fondo, 16);
        // Encabezado
        var cab = new Rect(r.x, r.y, r.width, 38);
        Estilo.Rect(cab, Estilo.Vino, 16);
        Estilo.Rect(new Rect(r.x, r.y + 22, r.width, 16), Estilo.Vino);
        Estilo.Texto(new Rect(r.x + 16, r.y, r.width - 80, 38), $"Cita con {pj.nombre}", 18, Estilo.Crema, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 16, r.y, r.width - 56, 38), $"Nº {System.Array.IndexOf(Datos.Orden, pj.id) + 1}", 13, Estilo.Mostaza, TextAnchor.MiddleRight, true);
        Estilo.BotonPlegar(new Rect(r.xMax - 32, r.y + 8, 22, 22), true);

        // Química: corazón que late, número grande y barra continua
        float latido = 1f + Mathf.Max(0, Mathf.Sin(Time.time * (2f + q / 30f))) * 0.1f;
        var corazon = new Rect(r.x + 12, r.y + 46, 34, 34);
        var m2 = GUI.matrix; GUIUtility.ScaleAroundPivot(Vector2.one * latido, corazon.center);
        Estilo.Texto(corazon, "♥", 32, Color.Lerp(Estilo.CremaOscura, Estilo.Rojo, 0.35f + q / 150f), TextAnchor.MiddleCenter);
        GUI.matrix = m2;
        Estilo.Texto(new Rect(r.x + 50, r.y + 46, 120, 20), "QUÍMICA", 13, Ui.TextoSuave, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 50, r.y + 62, 160, 22), q >= 75 ? "¡Le encantas!" : q >= 50 ? "Va bien" : q >= 25 ? "Tibia" : "Se está enfriando", 14, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 150, r.y + 44, r.width - 166, 40), $"{q}", 34, Estilo.Rojo, TextAnchor.MiddleRight, true);
        float finDelta = r.xMax - 16 - Estilo.Ancho($"{q}", 34, true) - 6;
        PintarDelta(new Rect(finDelta - 44, r.y + 52, 44, 22), Delta("q", q));
        Barra(new Rect(r.x + 14, r.y + 90, r.width - 28, 12), q / 100f, Estilo.Rojo);

        // Paciencia y sospecha, lado a lado
        float mitad = (r.width - 28 - 14) / 2f;
        Medidor(new Rect(r.x + 14, r.y + 114, mitad, 32), "Paciencia", p, Estilo.Turquesa, Delta("p", p), false);
        Medidor(new Rect(r.x + 14 + mitad + 14, r.y + 114, mitad, 32), "Sospecha", s, Estilo.Morado, Delta("s", s), true);
        Estilo.Rect(new Rect(r.x + 14, r.y + 156, r.width - 28, 1), Ui.Linea);

        // Red flags: cinco puntitos
        Estilo.Texto(new Rect(r.x + 14, r.y + 162, 90, 22), "Red flags", 13, Ui.TextoSuave, TextAnchor.MiddleLeft, true);
        for (int i = 0; i < 5; i++)
        {
            var d = new Rect(r.x + 92 + i * 18, r.y + 167, 12, 12);
            Estilo.Rect(d, i < rf ? Estilo.Rojo : new Color(0.12f, 0.07f, 0.1f, 0.14f), 6);
        }
        if (rf >= 3) Estilo.Texto(new Rect(r.x + 186, r.y + 162, 80, 22), "¡OJO!", 13, Estilo.Rojo, TextAnchor.MiddleLeft, true);

        // La cartera
        var b = new Rect(r.x + 14, r.y + 186, 84, 20);
        Estilo.Rect(b, Estilo.Verde, 10);
        Estilo.Texto(b, $"${dinero}", 14, Estilo.Crema, TextAnchor.MiddleCenter, true);
        Estilo.Texto(new Rect(b.xMax + 10, b.y, 160, 20), $"gastado ${cuenta}", 12, Ui.TextoSuave, TextAnchor.MiddleLeft, true);
        if (Time.time < gastoHasta)
        {
            float t = 1f - (gastoHasta - Time.time) / 2.5f;
            Estilo.Texto(new Rect(b.x + 40, b.y + 16 + t * 26, 120, 24), $"−${gastoUltimo}", 18, new Color(Estilo.Rojo.r, Estilo.Rojo.g, Estilo.Rojo.b, 1f - t), TextAnchor.MiddleLeft, true);
        }
    }

    static void Barra(Rect r, float frac, Color c)
    {
        Estilo.Rect(r, new Color(0.12f, 0.07f, 0.1f, 0.12f), r.height / 2);
        if (frac > 0.01f) Estilo.Rect(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(frac)), r.height), c, r.height / 2);
    }

    void Medidor(Rect r, string nombre, int valor, Color c, int delta, bool alarma)
    {
        var col = alarma && valor >= 70 ? Color.Lerp(c, Estilo.Rojo, 0.5f + Mathf.Sin(Time.time * 8f) * 0.5f) : c;
        Estilo.Texto(new Rect(r.x, r.y, r.width, 18), nombre.ToUpper(), 12, Ui.TextoSuave, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x, r.y - 2, r.width, 20), $"{valor}", 17, col, TextAnchor.MiddleRight, true);
        PintarDelta(new Rect(r.x + r.width - 70, r.y - 1, 40, 18), delta);
        Barra(new Rect(r.x, r.y + 21, r.width, 8), valor / 100f, col);
    }

    void PintarDelta(Rect r, int d)
    {
        if (d == 0) return;
        var c = d > 0 ? new Color(0.15f, 0.55f, 0.2f) : Estilo.Rojo;
        Estilo.Texto(r, d > 0 ? $"+{d}" : $"{d}", 16, c, TextAnchor.MiddleRight, true);
    }

    // Avisos: tiras de papel que caen arriba al centro
    void PintarAvisos(float W)
    {
        avisos.RemoveAll(a => Time.time > a.hasta);
        for (int i = 0; i < avisos.Count; i++)
        {
            var a = avisos[i];
            float vida = a.hasta - Time.time, entra = Mathf.Clamp01((4f - vida) / 0.18f);
            float w = Mathf.Min(620, Estilo.Ancho(a.texto, 15, true) + 50);
            var r = new Rect(W / 2 - w / 2, 14 + i * 40 - (1 - entra) * 30, w, 32);
            var c = a.color;
            bool claro = c.r + c.g + c.b > 2.4f;
            Estilo.Tarjeta(r, new Color(Estilo.Crema.r, Estilo.Crema.g, Estilo.Crema.b, Mathf.Clamp01(vida * 2)), 6, 4, 2);
            Estilo.Rect(new Rect(r.x + 3, r.y + 3, 10, r.height - 6), claro ? Estilo.Mostaza : c, 3);
            Estilo.Texto(new Rect(r.x + 20, r.y, r.width - 28, r.height), a.texto, 15, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        }
    }

    // El Wingman en tu oído
    void PintarAudifono(float W)
    {
        var r = new Rect(W - 396, 120, 376, 86);
        Estilo.Tarjeta(r, Estilo.Turquesa, 10, 5, 2.5f);
        Estilo.Etiqueta(r.x + 12, r.y - 12, "AUDÍFONO · WINGMAN", Estilo.Tinta, Estilo.Mostaza, 12);
        for (int i = 0; i < 4; i++)
        {
            float h = 6 + Mathf.Abs(Mathf.Sin(Time.time * 9f + i * 1.7f)) * 14;
            Estilo.Rect(new Rect(r.xMax - 60 + i * 9, r.y + 20 - h / 2, 5, h), Estilo.Crema, 2);
        }
        Estilo.Texto(new Rect(r.x + 14, r.y + 16, r.width - 80, r.height - 20), wingman, 16, Estilo.Crema, TextAnchor.MiddleLeft, true);
    }

    // Lo que se dice en la mesa, como subtítulo de telenovela
    void PintarSubtitulo(float W, float H)
    {
        bool yo = subQuien == "Tú";
        float y = H - (mostrarOpciones ? 318 : 132);
        float w = AnchoCentro(W);
        float alto = Mathf.Max(56, Estilo.Alto(subTexto, 20, w - 40, true) + 24);
        var r = new Rect(W / 2 - w / 2, y + 56 - alto, w, alto);
        Estilo.Tarjeta(r, yo ? new Color(0.88f, 0.94f, 1f) : Estilo.Crema, 12, 5, 2.5f);
        if (!string.IsNullOrEmpty(subQuien))
            Estilo.Etiqueta(r.x + 18, r.y - 14, subQuien.ToUpper(), yo ? Estilo.Turquesa : Color.Lerp(pj.look.ropa, Estilo.Rosa, 0.3f), Estilo.Crema, 14);
        Estilo.Texto(new Rect(r.x + 20, r.y + 6, r.width - 40, r.height - 10), subTexto, 20, Estilo.Tinta,
                     string.IsNullOrEmpty(subQuien) ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, !string.IsNullOrEmpty(subQuien));
    }

    // La columna del centro no se mete debajo de las tarjetas de la izquierda ni de las teclas de la derecha
    static float AnchoCentro(float W) => Mathf.Clamp(W - 2 * 325, 560, 820);

    // Las respuestas: fichas con su número
    void PintarOpciones(float W, float H)
    {
        float frac = Mathf.Clamp01(tiempo / TiempoPregunta);
        float ac = AnchoCentro(W);
        var barra = new Rect(W / 2 - ac / 2, H - 238, ac, 10);
        Estilo.Segmentos(barra, frac, frac < .3f ? Estilo.Rojo : Estilo.Mostaza, 30);
        Estilo.Texto(new Rect(barra.x, barra.y - 24, 200, 20), $"{Mathf.CeilToInt(tiempo)} s", 15, frac < .3f ? Estilo.Rojo : Estilo.Crema, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(barra.x, barra.y - 24, barra.width, 20), "contesta con 1-4, en voz alta o con ENTER", 13, Estilo.Crema, TextAnchor.MiddleRight, true);
        var raton = Event.current.mousePosition;
        for (int i = 0; i < pasoActual.opciones.Count; i++)
        {
            var r = new Rect(W / 2 - ac / 2 + (i % 2) * 6, H - 218 + i * 48, ac - 6, 40);
            bool sobre = r.Contains(raton) && Cursor.lockState != CursorLockMode.Locked;
            Estilo.Tarjeta(r, sobre ? Estilo.Mostaza : Estilo.Crema, 8, 4, 2);
            Estilo.Rect(new Rect(r.x + 6, r.y + 6, 28, 28), Estilo.Vino, 14);
            Estilo.Texto(new Rect(r.x + 6, r.y + 6, 28, 28), $"{i + 1}", 17, Estilo.Mostaza, TextAnchor.MiddleCenter, true);
            Estilo.Texto(new Rect(r.x + 46, r.y, r.width - 56, r.height), pasoActual.opciones[i].texto, 17, Estilo.Tinta, TextAnchor.MiddleLeft);
            if (sobre && Estilo.Clic(r)) elegida = i;
        }
    }

    // Los controles: fichas de teclas en la orilla derecha, solo las que sirven ahorita
    // En el celular no hay TAB: un botón redondo de "Cel" a media pantalla, con un puntito cuando vibra
    void BotonCelularTactil(float W, float H)
    {
        if (!Tactil.Activo || Fuera || GalanEscribiendo) return;
        var r = new Rect(W - 104, H / 2 - 120, 84, 84);
        float pulso = alertaActiva ? 1f + Mathf.Sin(Time.time * 14f) * 0.05f : 1f;
        var m = GUI.matrix; GUIUtility.ScaleAroundPivot(Vector2.one * pulso, r.center);
        Estilo.Tarjeta(r, celularFijo ? Estilo.Mostaza : Estilo.Crema, 42, 4, 2.5f);
        var tel = new Rect(r.center.x - 13, r.y + 14, 26, 40);
        Estilo.Tarjeta(tel, Estilo.Tinta, 6, 0, 0);
        Estilo.Tarjeta(new Rect(tel.x + 3, tel.y + 5, tel.width - 6, tel.height - 12), alertaActiva ? Estilo.Rosa : Estilo.Turquesa, 3, 0, 0);
        Estilo.Texto(new Rect(r.x, r.yMax - 30, r.width, 22), celularFijo ? "Guardar" : "Cel", 13, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        if (alertaActiva) Estilo.Tarjeta(new Rect(r.xMax - 22, r.y + 2, 20, 20), Estilo.Rojo, 10, 0, 0);
        GUI.matrix = m;
        Tactil.Zona(r, "TAB");
    }

    void PintarControles(float W, float H)
    {
        BotonCelularTactil(W, H);
        var l = new List<(string tecla, string que, bool ojo)>();
        if (Fuera) { }
        else if (mostrarOpciones) { l.Add(("1-4", Tactil.Activo ? "Toca una respuesta" : "Responder", true)); l.Add(("ENTER", "Escribirle", false)); l.Add(("C", "Comodín +5 s", false)); }
        else if (ventanaAsentir) l.Add(("ESPACIO", "Asentir", true));
        else if (iniMenu != 0) l.Add(("I", "Cerrar", true));
        else if (libre && !iniOcupado && iniMenu == 0)
        {
            l.Add(("I", "Tomar la iniciativa", true));
            l.Add(("B", "Ir al baño", false));
            l.Add(("ENTER", "Decirle algo", false));
        }
        bool ayuda = Estilo.Ayuda(60f);
        if (!Fuera)
        {
            if (ayuda || menuAbierto) l.Add(("M", menuAbierto ? "Guardar la carta" : "Pedir la carta", false));
            if (!Tactil.Activo && (ayuda || alertaActiva)) l.Add(("TAB", alertaActiva ? "¡Te vibró el cel!" : Tactil.Activo ? (celularFijo ? "Guardar el cel" : "Ver el cel") : "Celular", alertaActiva));
        }
        bool mudo = Voz.I && Voz.I.Silenciado;
        if (ayuda || mudo) l.Add(("V", mudo ? "Prender micrófono" : "Silenciar micrófono", mudo));
        float y = H - 40;
        for (int i = l.Count - 1; i >= 0; i--)
        {
            Estilo.Ficha(W - 18, y, l[i].tecla, l[i].que, l[i].ojo, true);
            y -= 32;
        }
    }

    // Notificación del celular: se asoma por la derecha y vibra
    void PintarNotificacion(float W, float H)
    {
        float desde = alertaInicio;
        float t = Time.time - desde;
        float entra = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.3f));
        float vibra = t < 1.4f || Mathf.Repeat(t, 3f) < 0.4f ? Mathf.Sin(Time.time * 70f) * 3f : 0;
        var r = new Rect(W - 330 * entra + vibra, 238, 300, 96);
        Estilo.Tarjeta(r, Estilo.Tinta, 18, 5, 0);
        Estilo.Rect(new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16), new Color(0.95f, 0.95f, 0.97f), 12);
        var icono = new Rect(r.x + 18, r.y + 20, 40, 40);
        Estilo.Rect(icono, alertaMama ? Estilo.Verde : Estilo.Rojo, 10);
        Estilo.Texto(icono, alertaMama ? (Estilo.FuentesPropias ? "M" : "☎") : "!", 22, Color.white, TextAnchor.MiddleCenter, true);
        Estilo.Texto(new Rect(r.x + 68, r.y + 14, 160, 18), alertaMama ? "LLAMADA" : "ALERTA", 12, new Color(.4f, .4f, .45f), TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 68, r.y + 14, r.width - 86, 18), "ahora", 11, new Color(.5f, .5f, .55f), TextAnchor.MiddleRight);
        Estilo.Texto(new Rect(r.x + 68, r.y + 30, r.width - 86, 40), alertaTexto, 14, Estilo.Tinta, TextAnchor.UpperLeft, true);
        Estilo.Ficha(r.x + 68, r.yMax - 4, "TAB", "mantén para verlo", true);
    }

    // Tomar la iniciativa: cartas de lotería en abanico (chiste, adivinanza, anécdota, cumplido, brindis)
    static readonly string[] IniIconos = { "☺", "?", "✎", "♥", "♫" };
    static readonly Color[] IniColores =
    {
        new Color(0.98f, 0.72f, 0.1f), new Color(0.1f, 0.6f, 0.55f), new Color(0.45f, 0.22f, 0.6f), new Color(0.86f, 0.14f, 0.24f), new Color(0.3f, 0.5f, 0.85f),
    };

    void PintarIniciativa(float W, float H)
    {
        var raton = Event.current.mousePosition;
        if (iniMenu == 1)
        {
            int n = Iniciativas.Nombres.Length;
            float w = 128, h = 172, gap = 14, x0 = W / 2 - (n * (w + gap) - gap) / 2, y0 = H - 380;
            Estilo.Etiqueta(W / 2 - 150, y0 - 44, Tactil.Activo ? "TOMA LA INICIATIVA  ·  toca una carta" : "TOMA LA INICIATIVA  ·  1-5, clic o dilo  ·  I cierra", Estilo.Vino, Estilo.Mostaza, 14);
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (w + gap), y0, w, h);
                bool sobre = r.Contains(raton) && Cursor.lockState != CursorLockMode.Locked;
                float giro = (i - (n - 1) / 2f) * 3f;
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(sobre ? 0 : giro, new Vector2(r.center.x, r.yMax + 200));
                if (sobre) r.y -= 14;
                iniUsos.TryGetValue((TipoIni)i, out int u);
                var c = IniColores[i % IniColores.Length];
                Estilo.Tarjeta(r, Estilo.Crema, 8, 6, 2.5f);
                Estilo.Rect(new Rect(r.x + 7, r.y + 7, r.width - 14, r.height - 46), c, 5);
                Estilo.Rect(new Rect(r.x + 7, r.y + 7, r.width - 14, r.height - 46), Estilo.Tinta, 5, 2);
                Estilo.Texto(new Rect(r.x + 12, r.y + 9, 30, 24), $"{i + 1}", 20, Estilo.Crema, TextAnchor.MiddleLeft, true);
                Estilo.Texto(new Rect(r.x + 2, r.y + 26, r.width, r.height - 76), IniIconos[i % IniIconos.Length], 58, Estilo.Crema, TextAnchor.MiddleCenter);
                Estilo.Texto(new Rect(r.x + 4, r.yMax - 38, r.width - 8, 32), Iniciativas.Nombres[i].ToUpper(), 14, Estilo.Tinta, TextAnchor.MiddleCenter, true);
                if (u > 0) Estilo.Etiqueta(r.xMax - 46, r.y - 8, $"×{u}", Estilo.Tinta, Estilo.Crema, 12);
                if (Clic(r)) iniClic = i;
                GUI.matrix = m;
            }
        }
        else
        {
            var c = IniColores[(int)iniTipo % IniColores.Length];
            float w = 620, y0 = H - 140 - iniOpciones.Count * 54;
            var cab = new Rect(W / 2 - w / 2, y0 - 50, w, 40);
            Estilo.Tarjeta(cab, c, 8, 5, 2.5f);
            Estilo.Texto(new Rect(cab.x + 14, cab.y, cab.width - 28, cab.height), $"{IniIconos[(int)iniTipo % IniIconos.Length]}  {Iniciativas.Nombres[(int)iniTipo].ToUpper()}", 20, Estilo.Crema, TextAnchor.MiddleLeft, true);
            Estilo.Texto(new Rect(cab.x + 14, cab.y, cab.width - 28, cab.height), Tactil.Activo ? "toca una opción" : $"1-{iniOpciones.Count}, clic o dilo · I cierra", 13, Estilo.Crema, TextAnchor.MiddleRight, true);
            for (int i = 0; i < iniOpciones.Count; i++)
            {
                var r = new Rect(W / 2 - w / 2 + (i % 2) * 8, y0 + i * 54, w, 46);
                bool sobre = r.Contains(raton) && Cursor.lockState != CursorLockMode.Locked;
                Estilo.Tarjeta(r, sobre ? Estilo.Mostaza : Estilo.Crema, 8, 4, 2);
                Estilo.Rect(new Rect(r.x + 8, r.y + 8, 30, 30), c, 15);
                Estilo.Texto(new Rect(r.x + 8, r.y + 8, 30, 30), $"{i + 1}", 17, Estilo.Crema, TextAnchor.MiddleCenter, true);
                Estilo.Texto(new Rect(r.x + 50, r.y, r.width - 60, r.height), iniOpciones[i].titulo, 16, Estilo.Tinta, TextAnchor.MiddleLeft);
                if (Clic(r)) iniClic = i;
            }
        }
    }

    // Fuera de la mesa: un cronómetro chiquito a la derecha (no tapa nada) que se pone rojo si tardas
    void PintarFuera(float W, float H)
    {
        float t = Time.time - fueraDesde;
        bool tarde = t > 45f;
        var r = new Rect(W - 252, 222, 232, 74);
        float vibra = tarde ? Mathf.Sin(Time.time * 40f) * 1.5f : 0;
        r.x += vibra;
        Estilo.Tarjeta(r, tarde ? new Color(1f, .82f, .8f) : Estilo.Crema, 10, 5, 2.5f);
        Estilo.Etiqueta(r.x + 12, r.y - 12, "EN EL BAÑO", tarde ? Estilo.Rojo : Estilo.Turquesa, Estilo.Crema, 12);
        // Carátula del reloj: 45 s en una vuelta
        var c = new Rect(r.x + 12, r.y + 16, 44, 44);
        Estilo.Rect(c, Estilo.Tinta, 22);
        Estilo.Rect(new Rect(c.x + 3, c.y + 3, 38, 38), Color.white, 19);
        int marcas = 12;
        for (int i = 0; i < marcas; i++)
        {
            float a = i / (float)marcas * Mathf.PI * 2;
            bool paso = i < Mathf.FloorToInt(Mathf.Clamp01(t / 45f) * marcas);
            var p = c.center + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 13;
            Estilo.Rect(new Rect(p.x - 3, p.y - 3, 6, 6), paso ? (tarde ? Estilo.Rojo : Estilo.Turquesa) : new Color(0, 0, 0, .12f), 3);
        }
        Estilo.Texto(new Rect(r.x + 66, r.y + 12, r.width - 74, 26), $"{t:0} s", 22, tarde ? Estilo.Rojo : Estilo.Tinta, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 66, r.y + 36, r.width - 74, 34), tarde ? "¡Ya tardaste! Te espera" : "Regresa antes de 45 s", 13, Estilo.Tinta, TextAnchor.UpperLeft, true);

        Texto(new Rect(W / 2 - 4, H / 2 - 10, 20, 20), "+", 18, Color.white);
        string queBano = null;
        (string tecla, string que)? accion = Bano.Ocupado ? null
                      : enExcusado >= 0 ? ("ESPACIO", "Pararte  ·  E jalarle")
                      : Bano.Cerca(jugador.transform.position, out queBano, out _) ? ("E", queBano)
                      : CercaDelAsiento() ? ("E", "Sentarte otra vez con ella")
                      : Lugares.InodoroCerca(jugador.transform.position) >= 0 ? ("E", "Sentarte en el excusado") : ((string, string)?)null;
        if (accion.HasValue)
        {
            float w = Estilo.Ancho(accion.Value.que, 14, true) + Estilo.Ancho(accion.Value.tecla, 14, true) + 50;
            Estilo.Ficha(W / 2 - w / 2, H / 2 + 44, accion.Value.tecla, accion.Value.que, true);
        }
    }

    void PintarOido(float W, float H)
    {
        var o = OidoGalan.I;
        bool mudo = Voz.I && Voz.I.Silenciado;
        bool hablando = Voz.I && Voz.I.Hablando;
        bool sinMicro = Voz.I && Voz.I.EstadoActual == Voz.Estado.SinMicro;
        var ic = Estilo.Microfono(46, H - 46, Voz.I ? Voz.I.Nivel * 12f : 0, mudo, sinMicro);
        if (Tactil.Activo) Tactil.Zona(ic, "V");
        // Solo cuando hay algo que decir: lo que te está entendiendo, o lo que dijiste
        string txt = null;
        // (mientras escucha solo se llena el icono de verde: nada de "…")
        if (!mudo && o && !string.IsNullOrEmpty(o.Escuchando) && o.Escuchando.Trim('…', '.', ' ').Length > 0) txt = $"«{o.Escuchando}»";
        else if (!mudo && o && Time.time < o.UltimoHasta) txt = $"«{o.UltimoDicho}»";
        if (txt != null)
        {
            float w = Mathf.Min(Estilo.Ancho(txt, 13) + 28, 420);
            var g = new Rect(ic.xMax + 10, H - 62, w, 32);
            Estilo.Rect(new Rect(g.x, g.y + 2, g.width, g.height), new Color(0, 0, 0, 0.18f), 16);
            Estilo.Rect(g, new Color(1f, 0.98f, 0.95f, 0.93f), 16);
            Estilo.Texto(new Rect(g.x + 14, g.y, g.width - 24, g.height), txt, 13, Estilo.Tinta, TextAnchor.MiddleLeft);
        }
        if (o && !string.IsNullOrEmpty(o.Problema) && Time.time - inicioCita < 25f)
        {
            float h = Estilo.Alto(o.Problema, 12, 262) + 12;
            var p2 = new Rect(20, H - 90 - h, 282, h);
            Estilo.Tarjeta(p2, new Color(1f, .9f, .7f), 6, 3, 1.5f);
            Estilo.Texto(new Rect(p2.x + 10, p2.y + 6, p2.width - 20, h), o.Problema, 12, Estilo.Tinta);
        }
    }

    // Celular: la carta con botones grandes (en la de papel cada renglón mide 2 mm en un teléfono).
    // Tocar un platillo lo elige; el botón verde lo pide.
    void PintarMenuTactil(float W)
    {
        float H = 720f;
        float sube = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.time - cartaAbierta) / 0.35f));
        var r = new Rect(W / 2 - 410, Mathf.Lerp(H, 52, sube), 820, 610);
        var tinta = new Color(.25f, .12f, .1f);
        var vino = new Color(.7f, .15f, .25f);
        Estilo.Tarjeta(r, new Color(.98f, .94f, .84f), 12, 8, 2.5f);
        Estilo.Texto(new Rect(r.x, r.y + 10, r.width, 32), "LA CARTA", 22, vino, TextAnchor.MiddleCenter, true);
        Estilo.Texto(new Rect(r.x, r.y + 40, r.width, 20), $"Traes ${dinero}  ·  toca un platillo y luego «Pedir»", 14, tinta, TextAnchor.MiddleCenter);
        float colW = (r.width - 48 - 20) / 2;
        float[] yc = { r.y + 70, r.y + 70 };
        string[] seccion = { "", "" };
        for (int i = 0; i < Datos.Menu.Count; i++)
        {
            var it = Datos.Menu[i];
            int col = it.tipo == "plato" ? 0 : 1;
            string sec = it.tipo == "plato" ? "PLATILLOS" : it.tipo == "bebida" ? "BEBIDAS" : it.tipo == "postre" ? "POSTRES" : "DETALLES";
            float x = r.x + 24 + col * (colW + 20);
            if (sec != seccion[col]) { seccion[col] = sec; Estilo.Texto(new Rect(x + 4, yc[col], colW, 20), sec, 12, vino, TextAnchor.MiddleLeft, true); yc[col] += 22; }
            var b = new Rect(x, yc[col], colW, 44);
            bool sel = i == menuSel, alcanza = dinero >= it.precio;
            Estilo.Tarjeta(b, sel ? Estilo.Mostaza : Color.white, 8, sel ? 3 : 2, 2);
            Estilo.Texto(new Rect(b.x + 14, b.y, b.width - 100, b.height), Mayuscula(it.nombre), 16, tinta, TextAnchor.MiddleLeft, sel);
            Estilo.Texto(new Rect(b.xMax - 90, b.y, 76, b.height), $"${it.precio}", 16, alcanza ? tinta : Estilo.Rojo, TextAnchor.MiddleRight, true);
            if (Clic(b)) { menuSel = i; Sonidos.I?.Pop(); }
            yc[col] += 50;
        }
        var elegido = Datos.Menu[Mathf.Clamp(menuSel, 0, Datos.Menu.Count - 1)];
        bool puede = dinero >= elegido.precio;
        var pedir = new Rect(r.x + 24, r.yMax - 74, r.width - 48 - 220, 54);
        var guardar = new Rect(r.xMax - 24 - 200, r.yMax - 74, 200, 54);
        Estilo.Tarjeta(pedir, puede ? Estilo.Verde : new Color(.55f, .55f, .55f), 10, 4, 2.5f);
        Estilo.Texto(pedir, puede ? $"Pedir {Mayuscula(elegido.nombre)}  ·  ${elegido.precio}" : $"No te alcanza ({Mayuscula(elegido.nombre)} · ${elegido.precio})", 18, Color.white, TextAnchor.MiddleCenter, true);
        Estilo.Tarjeta(guardar, Estilo.Crema, 10, 4, 2.5f);
        Estilo.Texto(guardar, "Guardar la carta", 16, tinta, TextAnchor.MiddleCenter, true);
        if (Clic(pedir)) Pedir(elegido);   // si no alcanza, Pedir avisa
        if (Clic(guardar)) menuAbierto = false;
    }

    void PintarMenu(float W)
    {
        float H = 720f;
        float sube = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.time - cartaAbierta) / 0.35f));
        float alto = 150 + Datos.Menu.Count * 34;
        var r = new Rect(40, Mathf.Lerp(H, H - alto - 20, sube), 380, alto);
        var antes = GUI.matrix;
        GUIUtility.RotateAroundPivot(-2.5f, r.center);
        // Sombra, papel y orilla
        GUI.DrawTexture(new Rect(r.x + 8, r.y + 10, r.width, r.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0, 0, 0, .35f), 0, 6);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.98f, .94f, .84f), 0, 6);
        GUI.DrawTexture(new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - 20), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.75f, .2f, .3f), 2, 4);
        // Mancha de café (detalle)
        GUI.DrawTexture(new Rect(r.xMax - 92, r.yMax - 84, 62, 62), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.6f, .4f, .2f, .18f), 4, 31);
        var tinta = new Color(.25f, .12f, .1f);
        Texto(new Rect(r.x, r.y + 18, r.width, 34), "<b>Flores y Plomería</b>", 24, new Color(.7f, .15f, .25f), TextAnchor.MiddleCenter);
        Texto(new Rect(r.x, r.y + 50, r.width, 20), "~ cocina con amor desde 1987 ~", 12, tinta, TextAnchor.MiddleCenter);
        string seccion = "";
        float y = r.y + 78;
        for (int i = 0; i < Datos.Menu.Count; i++)
        {
            var it = Datos.Menu[i];
            string sec = it.tipo == "plato" ? "PLATILLOS" : it.tipo == "bebida" ? "BEBIDAS" : it.tipo == "postre" ? "POSTRES" : "DETALLES";
            if (sec != seccion) { seccion = sec; Texto(new Rect(r.x + 28, y, r.width - 56, 18), $"<b>{sec}</b>", 11, new Color(.7f, .15f, .25f)); y += 18; }
            bool sel = i == menuSel;
            if (sel) GUI.DrawTexture(new Rect(r.x + 20, y - 1, r.width - 40, 26), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1f, .8f, .3f, .55f), 0, 6);
            Texto(new Rect(r.x + 30, y, r.width - 120, 24), (sel ? "<b>" : "") + Mayuscula(it.nombre) + (sel ? "</b>" : ""), 16, tinta);
            Texto(new Rect(r.x + 30, y + 3, r.width - 60, 20), new string('.', 60), 10, new Color(tinta.r, tinta.g, tinta.b, .35f), TextAnchor.MiddleRight);
            Texto(new Rect(r.xMax - 100, y, 70, 24), $"<b>${it.precio}</b>", 16, tinta, TextAnchor.MiddleRight);
            // Con el mouse: clic elige, clic otra vez pide
            if (Clic(new Rect(r.x + 20, y - 1, r.width - 40, 26))) { if (menuSel == i) Pedir(it); else { menuSel = i; Sonidos.I?.Pop(); } }
            y += 28;
        }
        GUI.matrix = antes;
        Texto(new Rect(r.x, r.yMax - 8 - 20 * (1 - sube), r.width, 22), "↑ ↓ o clic: elegir  ·  ENTER o clic otra vez: pedir  ·  M guardar", 13, Color.white, TextAnchor.MiddleCenter);
    }

    // ================= EL CELULAR =================
    // Un teléfono de verdad que sube desde abajo: barra de estado, fondo de pantalla y la app que toque
    // (llamada de mamá, chamba con su combinación de flechas, o la pantalla de bloqueo con tu saldo).
    float celAnim;

    void PintarCelular(float W, float H)
    {
        celAnim = Mathf.MoveTowards(celAnim, 1f, Time.unscaledDeltaTime * 6f);
        float sube = Mathf.SmoothStep(0, 1, celAnim);
        var r = new Rect(W - 330, H - 470 + (1 - sube) * 480, 280, 500);
        var m = GUI.matrix; GUIUtility.RotateAroundPivot(-4f * sube, r.center);
        // Cuerpo
        Estilo.Rect(new Rect(r.x + 8, r.y + 8, r.width, r.height), new Color(0, 0, 0, .45f), 36);
        Estilo.Rect(r, new Color(0.14f, 0.12f, 0.16f), 36);
        Estilo.Rect(r, Estilo.Tinta, 36, 3);
        var p = new Rect(r.x + 12, r.y + 12, r.width - 24, r.height - 24);
        // Fondo de pantalla: degradado de atardecer
        for (int i = 0; i < 10; i++)
            Estilo.Rect(new Rect(p.x, p.y + i * p.height / 10f, p.width, p.height / 10f + 1), Color.Lerp(new Color(1f, .55f, .45f), new Color(.35f, .2f, .5f), i / 9f), i == 0 || i == 9 ? 26 : 0);
        // Barra de estado y muesca
        Estilo.Rect(new Rect(p.center.x - 40, p.y + 6, 80, 18), new Color(0.14f, 0.12f, 0.16f), 9);
        Estilo.Texto(new Rect(p.x + 18, p.y + 4, 80, 20), System.DateTime.Now.ToString("HH:mm"), 13, Color.white, TextAnchor.MiddleLeft, true);
        float senal = Mundo.I ? Mundo.I.Senal : 1f;
        for (int i = 0; i < 4; i++)
            Estilo.Rect(new Rect(p.xMax - 62 + i * 6, p.y + 18 - (i + 1) * 3, 4, (i + 1) * 3), i < Mathf.CeilToInt(senal * 4) ? Color.white : new Color(1, 1, 1, .3f), 1);
        Estilo.Rect(new Rect(p.xMax - 32, p.y + 8, 20, 10), Color.white, 2, 1.5f);
        Estilo.Rect(new Rect(p.xMax - 30, p.y + 10, 11, 6), Color.white, 1);

        var app = new Rect(p.x + 12, p.y + 40, p.width - 24, p.height - 70);
        if (ellaMirando)
        {
            var b = new Rect(p.x + 10, p.y + 34, p.width - 20, 30);
            Estilo.Rect(b, Estilo.Rojo, 10);
            Estilo.Texto(b, "¡ELLA TE ESTÁ VIENDO!", 14, Color.white, TextAnchor.MiddleCenter, true);
            app.y += 36; app.height -= 36;
        }

        if (!alertaActiva)
        {
            Estilo.Texto(new Rect(p.x, app.y + 20, p.width, 70), System.DateTime.Now.ToString("HH:mm"), 58, Color.white, TextAnchor.MiddleCenter, true);
            Estilo.Texto(new Rect(p.x, app.y + 86, p.width, 20), "Sin notificaciones", 14, new Color(1, 1, 1, .85f), TextAnchor.MiddleCenter, true);
            var banco = new Rect(app.x, app.y + 130, app.width, 70);
            Estilo.Rect(banco, new Color(1, 1, 1, .9f), 14);
            Estilo.Texto(new Rect(banco.x + 14, banco.y + 8, 200, 18), "BANCO · SALDO", 11, new Color(.4f, .4f, .45f), TextAnchor.MiddleLeft, true);
            Estilo.Texto(new Rect(banco.x + 14, banco.y + 26, banco.width - 28, 36), $"${dinero}", 30, Estilo.Verde, TextAnchor.MiddleLeft, true);
            Estilo.Texto(new Rect(banco.x + 14, banco.y + 26, banco.width - 28, 36), $"−${cuenta}", 14, Estilo.Rojo, TextAnchor.MiddleRight, true);
            Estilo.Texto(new Rect(p.x, p.yMax - 34, p.width, 20), Tactil.Activo ? "toca TAB para guardarlo" : "suelta TAB para guardarlo", 12, new Color(1, 1, 1, .7f), TextAnchor.MiddleCenter, true);
            GUI.matrix = m;
            return;
        }

        if (alertaMama)
        {
            // Llamada entrante
            Estilo.Texto(new Rect(p.x, app.y + 10, p.width, 20), "llamada entrante...", 13, new Color(1, 1, 1, .8f), TextAnchor.MiddleCenter, true);
            var foto = new Rect(p.center.x - 46, app.y + 44, 92, 92);
            float pulso = 1f + Mathf.Sin(Time.time * 6f) * 0.06f;
            Estilo.Rect(new Rect(foto.center.x - 46 * pulso - 6, foto.center.y - 46 * pulso - 6, 104 * pulso, 104 * pulso), new Color(1, 1, 1, .25f), 52 * pulso + 6);
            Estilo.Rect(foto, new Color(.95f, .8f, .65f), 46);
            Estilo.Texto(foto, "♥", 46, Estilo.Rojo, TextAnchor.MiddleCenter);
            Estilo.Texto(new Rect(p.x, app.y + 146, p.width, 34), "MAMÁ", 30, Color.white, TextAnchor.MiddleCenter, true);
            Estilo.Texto(new Rect(p.x, app.y + 180, p.width, 20), "(si no contestas, se preocupa)", 12, new Color(1, 1, 1, .8f), TextAnchor.MiddleCenter, true);
            var si = new Rect(p.center.x + 22, p.yMax - 110, 56, 56);
            var no = new Rect(p.center.x - 78, p.yMax - 110, 56, 56);
            Estilo.Rect(si, Estilo.Verde, 28); Estilo.Texto(si, "☎", 26, Color.white, TextAnchor.MiddleCenter);
            Estilo.Rect(no, Estilo.Rojo, 28); Estilo.Texto(no, "✕", 24, Color.white, TextAnchor.MiddleCenter, true);
            Estilo.Texto(new Rect(si.x - 20, si.yMax + 4, 96, 18), Tactil.Activo ? "contestar" : "ENTER", 12, Color.white, TextAnchor.MiddleCenter, true);
            if (Clic(si)) mamaClic = true;
            Estilo.Texto(new Rect(no.x - 20, no.yMax + 4, 96, 18), "ignorar", 12, Color.white, TextAnchor.MiddleCenter, true);
            GUI.matrix = m;
            return;
        }

        // Chamba: tarjeta blanca con la paga y la combinación
        var card = new Rect(app.x, app.y + 6, app.width, app.height - 40);
        Estilo.Rect(card, new Color(1, 1, 1, .95f), 16);
        Estilo.Rect(new Rect(card.x, card.y, card.width, 34), Estilo.Mostaza, 16);
        Estilo.Rect(new Rect(card.x, card.y + 18, card.width, 16), Estilo.Mostaza);
        Estilo.Texto(new Rect(card.x + 14, card.y, card.width - 28, 34), "CHAMBITAS", 15, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(card.x + 14, card.y, card.width - 28, 34), $"{Mathf.CeilToInt(alertaHasta - Time.time)} s", 14, Estilo.Rojo, TextAnchor.MiddleRight, true);
        Estilo.Texto(new Rect(card.x + 14, card.y + 42, card.width - 28, 64), alertaTexto, 15, Estilo.Tinta, TextAnchor.UpperLeft, true);
        Estilo.Texto(new Rect(card.x + 14, card.y + 108, card.width - 28, 36), $"+${alertaPago}", 32, Estilo.Verde, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(card.x + 14, card.y + 150, card.width - 28, 18), Tactil.Activo ? "PARA ACEPTAR, TOCA LAS FLECHAS:" : "PARA ACEPTAR, TECLEA:", 11, new Color(.4f, .4f, .45f), TextAnchor.MiddleLeft, true);
        float tw = 44, tg = 8, tx = card.center.x - (secuencia.Count * (tw + tg) - tg) / 2;
        for (int i = 0; i < secuencia.Count; i++)
        {
            var k = new Rect(tx + i * (tw + tg), card.y + 174, tw, tw);
            bool hecha = i < secIdx, sigue = i == secIdx;
            Estilo.Rect(new Rect(k.x, k.y + 4, k.width, k.height), Estilo.Tinta, 8);
            Estilo.Rect(hecha ? new Rect(k.x, k.y + 3, k.width, k.height) : k, hecha ? Estilo.Verde : sigue ? Estilo.Mostaza : Estilo.Crema, 8);
            Estilo.Rect(hecha ? new Rect(k.x, k.y + 3, k.width, k.height) : k, Estilo.Tinta, 8, 2);
            Estilo.Texto(hecha ? new Rect(k.x, k.y + 3, k.width, k.height) : k, FlechasTxt[System.Array.IndexOf(Flechas, secuencia[i])], 24, hecha ? Color.white : Estilo.Tinta, TextAnchor.MiddleCenter, true);
        }
        if (Tactil.Activo)
        {
            // En el celular no hay flechas: se dibujan 4 teclas tocables (cada una cuenta como su flecha)
            float bw = 50, bx = card.center.x - (4 * (bw + 8) - 8) / 2;
            for (int i = 0; i < 4; i++) Estilo.Tecla(bx + i * (bw + 8), card.y + 238, FlechasTxt[i], false, 50);
        }
        float frac = Mathf.Clamp01((alertaHasta - Time.time) / 15f);
        Estilo.Rect(new Rect(card.x + 14, card.yMax - 18, (card.width - 28) * frac, 6), frac < .3f ? Estilo.Rojo : Estilo.Turquesa, 3);
        GUI.matrix = m;
    }

    void PintarFin(float W, float H)
    {
        Estilo.Rect(new Rect(0, 0, W, H), new Color(0.08f, 0.03f, 0.06f, 0.82f));
        var r = new Rect(W / 2 - 400, 120, 800, 380);
        var m = GUI.matrix; GUIUtility.RotateAroundPivot(-1f, r.center);
        Estilo.Tarjeta(r, Estilo.Crema, 10, 8, 3);
        Estilo.Rect(new Rect(r.x + 3, r.y + 3, r.width - 6, 70), gano ? Estilo.Turquesa : Estilo.Vino, 8);
        Estilo.Texto(new Rect(r.x, r.y + 3, r.width, 70), finTitulo.ToUpper(), 34, Estilo.Mostaza, TextAnchor.MiddleCenter, true);
        Estilo.Texto(new Rect(r.x + 50, r.y + 90, r.width - 100, 90), $"<b>{pj.nombre}:</b> “{finFrase}”", 21, Estilo.Tinta, TextAnchor.MiddleCenter, false);
        float x = r.x + 60;
        foreach (var (n, v, c) in new[] { ("QUÍMICA", q.ToString(), Estilo.Rojo), ("PACIENCIA", p.ToString(), Estilo.Turquesa), ("SOSPECHA", s.ToString(), Estilo.Morado), ("RED FLAGS", $"{rf}/5", Estilo.Rojo), ("CARTERA", $"${dinero}", Estilo.Verde) })
        {
            Estilo.Texto(new Rect(x, r.y + 200, 136, 20), n, 13, new Color(0, 0, 0, .6f), TextAnchor.MiddleCenter, true);
            Estilo.Texto(new Rect(x, r.y + 220, 136, 44), v, 34, c, TextAnchor.MiddleCenter, true);
            x += 136;
        }
        Estilo.Texto(new Rect(r.x, r.y + 270, r.width, 24), $"Gastaste ${cuenta} esta noche", 15, Estilo.Tinta, TextAnchor.MiddleCenter, true);
        float w = Estilo.Ficha(0, -100, "R", "Jugar otra vez", true);
        Estilo.Ficha(r.center.x - w / 2, r.yMax - 56, "R", "Jugar otra vez", true);
        GUI.matrix = m;
    }

    void Caja(Rect r, string texto, int tam, Color fondo, Color colorTexto, TextAnchor ancla)
    {
        // Lo oscuro se vuelve tarjeta de tinta; lo claro, de papel crema
        bool oscuro = fondo.r + fondo.g + fondo.b < 1.2f;
        var relleno = oscuro ? Color.Lerp(Estilo.Tinta, new Color(fondo.r, fondo.g, fondo.b), 0.6f) : Estilo.Crema;
        relleno.a = 0.97f;
        Estilo.Tarjeta(r, relleno, 8, 4, 2);
        if (!string.IsNullOrEmpty(texto))
            Estilo.Texto(new Rect(r.x + 10, r.y + 4, r.width - 20, r.height - 8), texto, tam, oscuro ? (colorTexto.r + colorTexto.g + colorTexto.b < 0.6f ? Estilo.Crema : colorTexto) : Estilo.Tinta, ancla, true);
    }

    void Texto(Rect r, string texto, int tam, Color color, TextAnchor ancla = TextAnchor.UpperLeft)
    {
        Estilo.Texto(r, texto, tam, color, ancla, true);
    }
}
