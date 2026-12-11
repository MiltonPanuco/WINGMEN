// Multijugador: el Galán crea la partida (host) y simula la cita; los demás se unen (clientes) con un rol:
// Wingman (consola de la Van), Ayudante (laptop y uniforme de mesero) o Cliente de la barra.
// Si un rol ya está ocupado, el host le da al nuevo el siguiente libre. Los roles sin jugador los cubren NPCs.
// Por internet se conectan con Unity Relay: el Galán recibe un código de sala y el Wingman lo escribe.
// Si los servicios de Unity no responden, la partida se crea en la red local y el Wingman usa la IP.
// No usa objetos de red en la escena: el host manda una "foto" del estado de la cita varias veces por segundo
// y el Wingman manda señales de vuelta. Todo con mensajes con nombre de Netcode for GameObjects.
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

// Lo que el Wingman necesita saber de la cita en cada momento.
[System.Serializable]
public class Instantanea
{
    public int fase;            // 0 eligiendo, 1 explorando, 2 cita, 3 fin
    public string pj = "";
    public int q, p, rf, s, dinero, cuenta;
    public string subQuien = "", subTexto = "";
    public string audifono = "";   // lo que el Galán está oyendo por el audífono (para los subtítulos)
    public string[] opciones = new string[0];
    public float tiempo, tiempoMax;
    public bool asentir, celular, mirando, alerta, sentado, hablando, gano;
    public int expresion;
    public string finTitulo = "", finFrase = "";
    public string[] avisos = new string[0];
    public string[] metas = new string[0]; public bool[] metasOk = new bool[0];
}

[System.Serializable]
public class ExpedienteRed
{
    public string pj = "";
    public string[] claves = new string[0], valores = new string[0];
}

public enum ModoJuego { Ninguno, Solo, Galan, Wingman }

public class Red : MonoBehaviour
{
    public static Red I;

    public CitaManager cita;
    public JugadorFPS jugador;
    public Ella ella;
    public GameObject galanAvatar;     // el cuerpo del Galán que ve el Wingman
    public Van van;

    public const ushort Puerto = 7777;
    public static readonly string[] Senales =
    {
        "¡Di la 1!", "¡Di la 2!", "¡Di la 3!", "¡Di la 4!",
        "¡Asiente! Esto es importante", "¡Guarda el celular, te está viendo!", "Pide algo del menú", "No sé... improvisa",
    };

    public ModoJuego Modo { get; private set; }
    public RolJugador MiRol { get; private set; } = RolJugador.Galan;
    public bool RolAsignado { get; private set; }
    RolJugador rolPedido = RolJugador.Wingman;
    readonly Dictionary<ulong, RolJugador> roles = new Dictionary<ulong, RolJugador>();   // solo el host
    // Reconexión: cada copia del juego tiene una ficha; si alguien se cae, su rol se le guarda unos minutos
    // La ficha es la de esta instalación: si el juego se cierra y lo vuelves a abrir, recuperas tu rol
    public static string Ficha => IaCita.Instalacion.Substring(0, 16);
    readonly Dictionary<ulong, string> fichas = new Dictionary<ulong, string>();                       // host: id → ficha
    readonly Dictionary<ulong, string> nombres = new Dictionary<ulong, string>();                      // host: id → nombre
    readonly HashSet<ulong> listos = new HashSet<ulong>();                                             // host: quién dijo "listo"
    public bool YoListo { get; private set; }
    readonly Dictionary<string, (RolJugador rol, float hasta)> reservados = new Dictionary<string, (RolJugador, float)>();
    string ultimoDestino = ""; bool saliendo; public bool Reconectando { get; private set; } float reconectarHasta;
    public bool Conectado => nm != null && nm.IsListening && (nm.IsServer ? nm.ConnectedClientsIds.Count > 1 : nm.IsConnectedClient);
    public Instantanea UltimaFoto { get; private set; }
    public ExpedienteRed Expediente { get; private set; }

    public const int MaxWingmen = 6;   // Galán + Wingman, Ayudante, Chef, Mesero, DJ y Cliente

    NetworkManager nm;
    string ip = "";                    // lo que escribe el Wingman: código de sala o IP
    string error = "";
    string ocupado = "";               // "Creando sala..." mientras se espera a los servicios
    public string CodigoSala { get; private set; } = "";
    public string Ocupado => ocupado;
    public string Error => error;

    // Lo que llama el menú principal
    public void CrearSala() => IniciarGalan(false, true);
    public void Unirse(string codigoOIp, RolJugador rol)
    {
        rolPedido = rol;
        if (Descubrimiento.EsCodigo(codigoOIp)) BuscarSala(codigoOIp.Trim());
        else { ip = codigoOIp; IniciarWingman(); }
    }

    void OnApplicationQuit() => Descubrimiento.Detener();

    // ================= SALA DE ESPERA =================
    bool salaHost;                                  // el Galán está en la sala, todavía no empieza
    bool aparecerPendiente;                         // compañero: ya tiene rol, falta que el Galán empiece
    public InfoSala Info { get; private set; }      // compañero: lo último que mandó el Galán
    float siguienteSala;
    // ¿Se ve la sala de espera en vez del juego?
    public bool EnSala => Modo == ModoJuego.Galan ? salaHost : Modo == ModoJuego.Wingman && !(Info != null && Info.empezada);

    async void BuscarSala(string codigo)
    {
        if (ocupado != "") return;
        error = "";
        ocupado = "Buscando la sala " + codigo + "...";
        string encontrada = await Descubrimiento.Buscar(codigo);
        ocupado = "";
        if (encontrada == "") { error = $"No encontré la sala {codigo}. Revisa el número y que estén en la misma red WiFi."; return; }
        ip = encontrada;
        IniciarWingman();
    }

    // El Galán aprieta "Empezar": se cierra la sala y todos aparecen en su lugar
    public void EmpezarPartida()
    {
        if (Modo != ModoJuego.Galan) return;
        salaHost = false;
        AjustesSala.Guardar();
        galanAvatar.SetActive(false);
        jugador.enabled = true;
        JugadorFPS.BloquearCursor(true);
        cita.autoPrueba = autoPrueba;
        cita.Iniciar(true);
        EnviarSala();
        Debug.Log("WINGMEN-SALA: empieza la partida");
        if (autoPrueba) StartCoroutine(AutoGalan());
    }

    public InfoSala InfoLocal()
    {
        var l = new List<JugadorSala>();
        foreach (var (nombre, rol, listo) in Equipo()) l.Add(new JugadorSala { nombre = nombre, rol = (int)rol, listo = listo });
        int i = 1;
        foreach (var kv in roles) if (i < l.Count) l[i++].id = (long)kv.Key;
        return new InfoSala { codigo = CodigoSala, empezada = !salaHost, ajustes = AjustesSala.Actual, jugadores = l.ToArray() };
    }

    void EnviarSala() { if (nm && nm.IsServer) EnviarATodos("sala", JsonUtility.ToJson(InfoLocal())); }

    void AlRecibirSala(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string json);
        Info = JsonUtility.FromJson<InfoSala>(json);
        if (Info.ajustes != null) AjustesSala.Actual = Info.ajustes;
        if (Info.empezada && aparecerPendiente) { aparecerPendiente = false; Aparecer(); }
    }

    // ¿Alguien está jugando este rol? (si no, lo cubre un NPC)
    public RolJugador RolDe(ulong id)
    {
        if (NetworkManager.Singleton && id == NetworkManager.Singleton.LocalClientId) return MiRol;
        return roles.TryGetValue(id, out var r) ? r : RolJugador.Cliente;
    }

    public bool HayJugador(RolJugador r)
    {
        if (Modo == ModoJuego.Ninguno || Modo == ModoJuego.Solo) return false;
        if (RolAsignado && MiRol == r) return true;
        if (roles.ContainsValue(r)) return true;
        return Cuerpos.I && Cuerpos.I.HayRol(r);
    }
    string canalVoz = "";
    bool porRelay;
    bool abrirConfig;
    Vector3? posPrueba; float yawPrueba;                  // pruebas: abrir el panel de configuración al iniciar                     // en pruebas desde la línea de comandos se usa la red local
    float siguienteFoto;
    string ultimoJson = "";
    float ultimoEnvio;

    // Pruebas automáticas desde la línea de comandos
    bool autoPrueba, salaPrueba;
    [System.NonSerialized] public bool autoLog;
    static string rutaCaptura;
    static float capturaEn = 30f;

    void Awake()
    {
        I = this;
        AjustesSala.Cargar();
        if (errorAlVolver != "") { error = errorAlVolver; errorAlVolver = ""; }
        gameObject.AddComponent<Voz>();
        gameObject.AddComponent<PanelImpostor>();
        gameObject.AddComponent<MenuPausa>();
        gameObject.AddComponent<CursorMando>();
        if (VozElla.I == null) gameObject.AddComponent<VozElla>();
        gameObject.AddComponent<PanelProgreso>();
        gameObject.AddComponent<Subtitulos>();
        gameObject.AddComponent<PanelConfig>();
        gameObject.AddComponent<MenuPrincipal>();
        gameObject.AddComponent<Mundo>();
        gameObject.AddComponent<Interaccion>();
        gameObject.AddComponent<OidoGalan>();
        Application.runInBackground = true;
        jugador.enabled = false;
        JugadorFPS.BloquearCursor(false);
        LeerArgumentos();
    }

    void Start()
    {
        if (abrirConfig) PanelConfig.I.Abrir();
        if (Modo == ModoJuego.Galan) IniciarGalan(porRelay, salaPrueba);
        else if (Modo == ModoJuego.Wingman) { if (Descubrimiento.EsCodigo(ip)) { Modo = ModoJuego.Ninguno; BuscarSala(ip.Trim()); } else IniciarWingman(); }
    }

    void LeerArgumentos()
    {
        var a = System.Environment.GetCommandLineArgs();
        // Las banderas de prueba se leen una sola vez (al volver al menú la escena se recarga)
        if (banderasLeidas) a = new string[0];
        banderasLeidas = true;
        for (int i = 0; i < a.Length; i++)
        {
            switch (a[i])
            {
                case "-wingmen-host": Modo = ModoJuego.Galan; break;
                case "-wingmen-sala": Modo = ModoJuego.Galan; salaPrueba = true; break;   // pruebas: crear la sala y quedarse en la espera
                case "-wingmen-cliente": Modo = ModoJuego.Wingman; if (i + 1 < a.Length) ip = a[i + 1]; break;
                case "-wingmen-auto": autoPrueba = true; break;
                case "-wingmen-teclas": autoLog = true; break;   // pruebas: registrar las teclas
                case "-wingmen-rol":
                    if (i + 1 < a.Length)
                        rolPedido = a[i + 1] == "ayudante" ? RolJugador.Ayudante : a[i + 1] == "cliente" ? RolJugador.Cliente
                                  : a[i + 1] == "chef" ? RolJugador.Chef : a[i + 1] == "mesero" ? RolJugador.Mesero : a[i + 1] == "dj" ? RolJugador.DJ : RolJugador.Wingman;
                    break;
                case "-wingmen-relay": porRelay = true; break;
                case "-wingmen-config": abrirConfig = true; if (i + 1 < a.Length && int.TryParse(a[i + 1], out int pc)) PanelConfig.PestanaInicial = pc; break;
                case "-wingmen-pausa": Invoke(nameof(PruebaPausa), 9f); break;
                case "-wingmen-version": if (i + 1 < a.Length) versionPrueba = a[i + 1]; break;   // pruebas: fingir otra versión
                case "-wingmen-volver": if (!yaVolvio) { yaVolvio = true; Invoke(nameof(VolverAlMenu), 9f); } break;   // pruebas: salir al menú una vez
                case "-wingmen-progreso": Invoke(nameof(PruebaProgreso), 5.5f); break;
                case "-wingmen-tienda": Invoke(nameof(PruebaProgreso), 1.5f); break;   // pruebas: la tienda desde el menú
                case "-wingmen-pos":   // pruebas: "x,z,yaw" para pararse ahí a los 3 segundos
                    if (i + 1 < a.Length)
                    {
                        var v = a[i + 1].Split(',');
                        posPrueba = new Vector3(float.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture), 0.3f,
                                                float.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture));
                        yawPrueba = float.Parse(v[2], System.Globalization.CultureInfo.InvariantCulture);
                    }
                    break;
                case "-wingmen-menu-solo": Invoke(nameof(IniciarSolo), 4f); break;   // pruebas: del menú a jugar solo
                case "-wingmen-captura": if (i + 1 < a.Length) rutaCaptura = a[i + 1]; break;
                case "-wingmen-registro": if (i + 1 < a.Length) { string d = a[i + 1]; Debug.Log("WINGMEN-PRUEBA: clave sk-ant-api03-ESTONOESUNACLAVE123 en C:/Users/" + System.Environment.UserName + "/x"); Debug.Log(Registro.CopiarAlEscritorio(d, false)); } break;   // pruebas
                case "-wingmen-segundos": if (i + 1 < a.Length) float.TryParse(a[i + 1], out capturaEn); break;
            }
        }
    }

    // ================= ARRANQUE =================
    NetworkManager CrearNetworkManager()
    {
        var go = new GameObject("NetworkManager");
        var transporte = go.AddComponent<UnityTransport>();
        var m = go.AddComponent<NetworkManager>();
        m.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = transporte,
            EnableSceneManagement = false,   // los dos ya tienen la misma escena
            ConnectionApproval = false,
        };
        return m;
    }

    public void IniciarSolo()
    {
        Modo = ModoJuego.Solo;
        MiRol = RolJugador.Galan; RolAsignado = true;
        galanAvatar.SetActive(false);
        jugador.enabled = true;
        JugadorFPS.BloquearCursor(true);
        cita.Iniciar(false);
    }

    async void IniciarGalan(bool usarRelay, bool sala = false)
    {
        if (ocupado != "") return;
        Modo = ModoJuego.Ninguno;
        error = "";
        nm = CrearNetworkManager();
        var transporte = nm.GetComponent<UnityTransport>();
        CodigoSala = "";

        if (usarRelay)
        {
            ocupado = "Creando la sala...";
            try
            {
                if (await Servicios.Iniciar())
                {
                    var asignacion = await RelayService.Instance.CreateAllocationAsync(MaxWingmen);
                    CodigoSala = await RelayService.Instance.GetJoinCodeAsync(asignacion.AllocationId);
                    transporte.SetRelayServerData(asignacion.ToRelayServerData("dtls"));
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("WINGMEN-RED: Relay falló, se usa la red local: " + e.Message);
                CodigoSala = "";
            }
            ocupado = "";
            if (CodigoSala == "") error = "No se pudo crear la sala en internet: la partida es solo en red local.";
        }
        bool lan = CodigoSala == "";
        if (lan) { transporte.SetConnectionData("0.0.0.0", Puerto, "0.0.0.0"); CodigoSala = Descubrimiento.CodigoNuevo(); }

        Modo = ModoJuego.Galan;
        MiRol = RolJugador.Galan; RolAsignado = true;
        roles.Clear();
        if (!nm.StartHost()) { Fallo("No se pudo crear la partida. ¿El puerto 7777 está ocupado?"); return; }
        if (lan) Descubrimiento.Anunciar(CodigoSala);
        canalVoz = (lan ? "lan" : "") + CodigoSala + Random.Range(100, 999);
        nm.CustomMessagingManager.RegisterNamedMessageHandler("senal", AlRecibirSenal);
        nm.CustomMessagingManager.RegisterNamedMessageHandler("rol", AlPedirRol);
        nm.CustomMessagingManager.RegisterNamedMessageHandler("listo", (quien, r) =>
        {
            r.ReadValueSafe(out string t);
            if (t == "1") listos.Add(quien); else listos.Remove(quien);
            if (t == "1" && nombres.TryGetValue(quien, out var n)) cita.AvisoRed($"{n} está listo");
        });
        nm.OnClientConnectedCallback += id =>
        {
            if (id == nm.LocalClientId) return;
            Debug.Log("WINGMEN-RED: se conectó el jugador " + id);
            EnviarATodos("voz", canalVoz);
            EnviarExpediente();
            EnviarSala();
            ultimoJson = "";
        };
        nm.OnClientDisconnectCallback += id =>
        {
            if (id == nm.LocalClientId) return;
            Debug.Log("WINGMEN-RED: se desconectó el jugador " + id);
            if (roles.TryGetValue(id, out var r))
            {
                cita.AvisoRed($"Se desconectó tu {Cuerpos.NombreRol(r)} (lo cubre un NPC mientras regresa)");
                if (fichas.TryGetValue(id, out var f)) reservados[f] = (r, Time.time + 300f);
            }
            roles.Remove(id); fichas.Remove(id); nombres.Remove(id); listos.Remove(id);
            Personal.I?.SoltarCarga(id);
            Personal.I?.SoltarChef(id);
        };

        cita.AlEmpezar += EnviarExpediente;
        Voz.I.Entrar(canalVoz, "Galán");
        Debug.Log("WINGMEN-RED: partida creada en el puerto " + Puerto + " · código de sala " + CodigoSala);
        if (sala) { salaHost = true; JugadorFPS.BloquearCursor(false); }
        else EmpezarPartida();
    }

    // Una IP tiene puntos; un código de sala de Relay son 6 letras y números.
    static bool EsIP(string t) => t.Contains(".") || t.Contains(":");

    async void IniciarWingman()
    {
        if (ocupado != "") return;
        string destino = ip.Trim();
        if (destino == "") { error = "Escribe el código de sala que le salió al Galán."; return; }
        error = "";
        nm = CrearNetworkManager();
        var transporte = nm.GetComponent<UnityTransport>();
        if (EsIP(destino)) transporte.SetConnectionData(destino, Puerto);
        else
        {
            destino = destino.ToUpperInvariant();
            ocupado = "Buscando la sala " + destino + "...";
            try
            {
                if (!await Servicios.Iniciar()) { ocupado = ""; Fallo(Servicios.Error); return; }
                var union = await RelayService.Instance.JoinAllocationAsync(destino);
                transporte.SetRelayServerData(union.ToRelayServerData("dtls"));
            }
            catch (System.Exception e)
            {
                ocupado = "";
                Debug.LogWarning("WINGMEN-RED: no se pudo unir a la sala: " + e.Message);
                Fallo("No existe la sala " + destino + ". Revisa el código (o pídele al Galán que cree otra).");
                return;
            }
            ocupado = "";
        }

        Modo = ModoJuego.Wingman;
        nm.OnClientConnectedCallback += id =>
        {
            Debug.Log("WINGMEN-RED: conectado al Galán en " + destino);
            nm.CustomMessagingManager.RegisterNamedMessageHandler("voz", AlRecibirVoz);
            nm.CustomMessagingManager.RegisterNamedMessageHandler("foto", AlRecibirFoto);
            nm.CustomMessagingManager.RegisterNamedMessageHandler("expediente", AlRecibirExpediente);
            nm.CustomMessagingManager.RegisterNamedMessageHandler("efecto", AlRecibirEfecto);
            nm.CustomMessagingManager.RegisterNamedMessageHandler("rol", AlRecibirRol);
            nm.CustomMessagingManager.RegisterNamedMessageHandler("sala", AlRecibirSala);
            EnviarAlHost("rol", ((int)rolPedido) + "|" + Ficha + "|" + Version + "|" + Config.Nombre.Replace("|", ""));
            if (Reconectando) { Reconectando = false; van.Aviso("¡Reconectado!"); }
        };
        nm.OnClientDisconnectCallback += id =>
        {
            Debug.Log("WINGMEN-RED: desconectado");
            if (saliendo) return;
            van.Aviso("Se perdió la conexión con el Galán: reconectando...");
            if (!Reconectando) { Reconectando = true; reconectarHasta = Time.time + 90f; if (RolAsignado) rolPedido = MiRol; StartCoroutine(Reconectar()); }
        };
        ultimoDestino = destino;
        if (!nm.StartClient()) { Fallo("No se pudo iniciar la conexión."); return; }

        // Mientras llega el rol, se ve la cita de lejos; luego cada rol aparece en su lugar.
        cita.enabled = false;
        galanAvatar.SetActive(false);
        ella.mirarA = galanAvatar.transform.Find("Cabeza");
        RolAsignado = false;
    }

    // Cliente: se cayó la conexión. Reintenta cada pocos segundos con el mismo código/IP y pide su mismo rol.
    System.Collections.IEnumerator Reconectar()
    {
        while (Reconectando && Time.time < reconectarHasta)
        {
            yield return new WaitForSeconds(3f);
            if (!Reconectando) yield break;
            yield return CerrarRed();
            ip = ultimoDestino;
            IniciarWingman();
            float hasta = Time.time + 8f;
            while (Time.time < hasta && !(nm && nm.IsConnectedClient)) yield return null;
            if (nm && nm.IsConnectedClient) yield break;
        }
        if (Reconectando) { Reconectando = false; StartCoroutine(SalirConError("No se pudo volver a conectar con el Galán.")); }
    }

    // Pausa: pedir otro rol (el host lo da si está libre)
    public void CambiarRol(RolJugador r)
    {
        if (Modo != ModoJuego.Wingman) return;
        rolPedido = r;
        EnviarAlHost("rol", ((int)r) + "|" + Ficha + "|" + Version + "|" + Config.Nombre.Replace("|", ""));
    }

    // A media partida algo salió mal: de regreso al menú principal, con el aviso a la vista
    static string errorAlVolver = "";
    string finalOido = "";
    static bool banderasLeidas;
    System.Collections.IEnumerator SalirConError(string texto)
    {
        yield return null;   // no cerrar la red dentro de su propio aviso
        Debug.LogWarning("WINGMEN-RED: " + texto);
        errorAlVolver = texto;
        VolverAlMenu();
    }

    // Pausa: salir al menú principal (cierra la red y vuelve a cargar la escena)
    public void VolverAlMenu()
    {
        if (volviendo) return;
        volviendo = true;
        saliendo = true; Reconectando = false;
        StartCoroutine(Volver());
    }
    bool volviendo;

    // Apagar la red con calma: si se destruye en el mismo cuadro en que se apaga, el transporte de Unity truena
    System.Collections.IEnumerator CerrarRed()
    {
        if (!nm) yield break;
        var viejo = nm; nm = null;
        if (viejo.IsListening && !viejo.ShutdownInProgress) viejo.Shutdown();
        float hasta = Time.realtimeSinceStartup + 3f;
        while (viejo && viejo.ShutdownInProgress && Time.realtimeSinceStartup < hasta) yield return null;
        yield return null;
        if (viejo) Destroy(viejo.gameObject);
        yield return null;
    }

    System.Collections.IEnumerator Volver()
    {
        Descubrimiento.Detener();
        yield return CerrarRed();
        Extras.Limpiar();
        // Lo estatico sobrevive a la recarga de la escena: se deja limpio
        Time.timeScale = 1f;
        CitaManager.GalanEscribiendo = CitaManager.EnPeriodico = CitaManager.PintaMicro = false;
        PanelProgreso.Cerrar(); Progreso.PuestaRemota = "";
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    void PruebaPausa() { Debug.Log("WINGMEN-PRUEBA: abrir pausa"); GetComponent<MenuPausa>()?.Abrir(); }
    void PruebaProgreso() { PanelProgreso.Abrir(); }

    // Versión del juego para comparar al conectarse (sube "Version" en Project Settings › Player al publicar)
    public static string Version => versionPrueba ?? Application.version + "-p" + Protocolo;
    static string versionPrueba;
    static bool yaVolvio;
    const int Protocolo = 4;   // súbelo si cambia lo que se manda por la red

    System.Collections.IEnumerator Sacar(ulong quien)
    {
        yield return new WaitForSeconds(1f);
        if (nm && nm.IsServer && nm.ConnectedClientsIds.Contains(quien)) nm.DisconnectClient(quien);
    }

    // Sala de espera: quién está, con qué rol y si ya dijo "listo" (solo lo sabe el Galán)
    public List<(string nombre, RolJugador rol, bool listo)> Equipo()
    {
        var l = new List<(string, RolJugador, bool)> { (Config.Nombre, RolJugador.Galan, true) };
        foreach (var kv in roles)
            l.Add((nombres.TryGetValue(kv.Key, out var n) ? n : "Jugador " + kv.Key, kv.Value, listos.Contains(kv.Key)));
        return l;
    }
    string NombreDeRol(RolJugador r) { foreach (var kv in roles) if (kv.Value == r && nombres.TryGetValue(kv.Key, out var n)) return n; return ""; }

    public void LimpiarListos() { listos.Clear(); }

    // Compañero: avisar que ya está listo (mientras el Galán elige cita)
    public void AlternarListo()
    {
        if (Modo != ModoJuego.Wingman || !RolAsignado) return;
        YoListo = !YoListo;
        EnviarAlHost("listo", YoListo ? "1" : "0");
        Sonidos.I?.Pop();
    }

    // ================= ROLES =================
    // Host: alguien pidió un rol. Si ya está ocupado, le toca el siguiente libre (el Cliente puede repetirse).
    void AlPedirRol(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string texto);
        var partes = texto.Split('|');
        var pedido = (RolJugador)int.Parse(partes[0]);
        string ficha = partes.Length > 1 ? partes[1] : "";
        // Versión distinta: la sincronización fallaría en silencio, así que mejor se le avisa y se le saca
        string suVersion = partes.Length > 2 ? partes[2] : "vieja";
        if (suVersion != Version)
        {
            Debug.LogWarning($"WINGMEN-RED: el jugador {quien} tiene la versión {suVersion} (yo {Version})");
            using (var w = new FastBufferWriter(256, Allocator.Temp))
            {
                w.WriteValueSafe($"-1|Tu juego es la versión {suVersion} y el del Galán es la {Version}. Actualicen los dos a la misma versión.");
                nm.CustomMessagingManager.SendNamedMessage("rol", quien, w, NetworkDelivery.ReliableSequenced);
            }
            StartCoroutine(Sacar(quien));
            return;
        }
        bool regresa = false, cambio = roles.ContainsKey(quien);
        if (cambio)
        {
            // Cambio de rol desde la pausa: suelta lo que traía
            Personal.I?.SoltarCarga(quien); Personal.I?.SoltarChef(quien);
            roles.Remove(quien);
        }
        // ¿Viene de regreso? Recupera su rol si sigue libre
        foreach (var k in new List<string>(reservados.Keys)) if (reservados[k].hasta < Time.time) reservados.Remove(k);
        if (ficha != "" && reservados.TryGetValue(ficha, out var res) && !roles.Values.Contains(res.rol)) { pedido = res.rol; regresa = true; reservados.Remove(ficha); }
        if (ficha != "") fichas[quien] = ficha;
        nombres[quien] = partes.Length > 3 && partes[3].Trim() != "" ? partes[3].Trim() : "Jugador " + quien;
        bool Reservado(RolJugador o) { foreach (var v in reservados.Values) if (v.rol == o && o != RolJugador.Cliente) return true; return false; }
        var orden = new[] { pedido, RolJugador.Wingman, RolJugador.Ayudante, RolJugador.Chef, RolJugador.Mesero, RolJugador.DJ, RolJugador.Cliente };
        var dado = RolJugador.Cliente;
        foreach (var o in orden)
            if (o != RolJugador.Galan && !roles.Values.Contains(o) && (o == pedido && regresa || !Reservado(o))) { dado = o; break; }
        roles[quien] = dado;
        Debug.Log($"WINGMEN-RED: el jugador {quien} pidió {pedido} y le tocó {dado}{(regresa ? " (regresó)" : "")}");
        cita.AvisoRed(regresa ? $"¡Regresó tu {Cuerpos.NombreRol(dado)}!" : cambio ? $"Alguien se cambió a {Cuerpos.NombreRol(dado)}" : $"¡Llegó tu {Cuerpos.NombreRol(dado)}!");
        using (var w = new FastBufferWriter(64, Allocator.Temp))
        {
            w.WriteValueSafe(((int)dado).ToString());
            nm.CustomMessagingManager.SendNamedMessage("rol", quien, w, NetworkDelivery.ReliableSequenced);
        }
    }

    // Cliente: el host le dijo su rol.
    void AlRecibirRol(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string texto);
        if (texto.StartsWith("-1|")) { saliendo = true; Reconectando = false; StartCoroutine(SalirConError(texto.Substring(3))); return; }
        MiRol = (RolJugador)int.Parse(texto);
        RolAsignado = true;
        Debug.Log("WINGMEN-RED: mi rol es " + MiRol);
        if (!(Info != null && Info.empezada)) { aparecerPendiente = true; return; }   // todavía en la sala
        Aparecer();
    }

    // Compañero: aparecer en el lugar de su rol
    void Aparecer()
    {
        jugador.enabled = true;
        JugadorFPS.BloquearCursor(true);
        switch (MiRol)
        {
            case RolJugador.Wingman:
                van.Preparar(van.puntoInicio);
                if (autoPrueba) van.Sentarse();
                break;
            case RolJugador.Ayudante:
                van.Preparar(van.puntoAyudante);
                if (autoPrueba && Laptop.I) Laptop.I.Sentarse();
                break;
            case RolJugador.Chef:
                van.Preparar(null);
                jugador.Teletransportar(Lugares.InicioChef, Quaternion.Euler(0, 90, 0));
                break;
            case RolJugador.Mesero:
                van.Preparar(null);
                jugador.Teletransportar(Lugares.EsperaMeseros[0] + new Vector3(0, 0, 1.0f), Quaternion.Euler(0, -90, 0));
                Interaccion.I.PonerUniforme();
                break;
            case RolJugador.DJ:
                van.Preparar(null);
                jugador.Teletransportar(Lugares.CabinaDJ + new Vector3(0, 0.1f, 0), Quaternion.LookRotation(Vector3.back));
                break;
            default:
                van.Preparar(null);
                Interaccion.I.SentarseEnBarra();
                break;
        }
        van.Aviso($"Eres el {Cuerpos.NombreRol(MiRol)}");
        if (rolPedido != MiRol) van.Aviso($"El rol que pediste ya estaba ocupado: te tocó {Cuerpos.NombreRol(MiRol)}");
        if (autoPrueba && MiRol == RolJugador.Wingman) StartCoroutine(AutoWingman());
    }

    void Fallo(string texto)
    {
        error = texto;
        Debug.LogError("WINGMEN-RED: " + texto);
        Modo = ModoJuego.Ninguno;
        RolAsignado = false;
        if (nm) StartCoroutine(CerrarRed());
        jugador.enabled = false;
        jugador.gameObject.SetActive(true);
        cita.enabled = true;
        JugadorFPS.BloquearCursor(false);
    }

    // ================= HOST: mandar el estado =================
    float siguienteFps; int cuadrosFps;
    void Update()
    {
        // Cuadros por segundo en el registro (para saber si algo se traba)
        if (Time.unscaledTime >= siguienteFps)
        {
            if (siguienteFps > 0) Debug.Log($"WINGMEN-FPS: {(Time.frameCount - cuadrosFps) / 15f:0} cuadros/s ({Modo}, {MiRol})");
            siguienteFps = Time.unscaledTime + 15f; cuadrosFps = Time.frameCount;
        }
        if (Modo == ModoJuego.Galan && nm && nm.IsServer && Time.time >= siguienteSala) { siguienteSala = Time.time + (salaHost ? 0.4f : 2f); EnviarSala(); }
        if (Modo == ModoJuego.Galan && nm && nm.IsServer)
        {
            if (Time.time >= siguienteFoto)
            {
                siguienteFoto = Time.time + 0.1f;
                var json = JsonUtility.ToJson(cita.Foto());
                // Solo manda si algo cambió, o cada segundo para no perder nada.
                if (json != ultimoJson || Time.time - ultimoEnvio > 1f)
                {
                    ultimoJson = json;
                    ultimoEnvio = Time.time;
                    EnviarATodos("foto", json);
                }
            }
        }

        if (posPrueba.HasValue && Modo != ModoJuego.Ninguno && RolAsignado && Time.realtimeSinceStartup > 6f)
        {
            jugador.Teletransportar(posPrueba.Value, Quaternion.Euler(0, yawPrueba, 0));
            Debug.Log($"WINGMEN-RED: prueba: jugador movido a {posPrueba.Value}");
            posPrueba = null;
        }

        if (!string.IsNullOrEmpty(rutaCaptura) && Time.time > capturaEn)   // mismo reloj que los trazos de prueba
        {
            ScreenCapture.CaptureScreenshot(rutaCaptura);
            Debug.Log($"WINGMEN-RED: jugador en {jugador.transform.position} mirando {jugador.camara.eulerAngles}");
            Debug.Log("WINGMEN-RED: captura en " + rutaCaptura);
            Debug.Log($"WINGMEN-GENTE: esquivaron {Caminante.Esquives} veces, pasaron atorados {Caminante.Pasadas}");
            if (Camera.main)   // pruebas: qué hay pegado a la cámara
                foreach (var rr in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    if (rr.enabled && rr.gameObject.activeInHierarchy && rr.bounds.SqrDistance(Camera.main.transform.position) < 0.8f * 0.8f)
                        Debug.Log($"WINGMEN-CERCA: {RutaDe(rr.transform)} a {Mathf.Sqrt(rr.bounds.SqrDistance(Camera.main.transform.position)):0.00} m");
            rutaCaptura = null;
            Invoke(nameof(Salir), 2f);
        }
    }

    void Salir() => Application.Quit();

    void EnviarExpediente()
    {
        var e = cita.Expediente;
        if (e == null) return;
        var datos = new ExpedienteRed { pj = cita.Pj.id.ToString(), claves = e.Keys.ToArray(), valores = e.Values.ToArray() };
        EnviarATodos("expediente", JsonUtility.ToJson(datos));
    }

    void ReenviarEfecto(Vector3 pos, TipoEfecto tipo, int cantidad)
    {
        if (Modo != ModoJuego.Galan || !Conectado) return;
        EnviarATodos("efecto", JsonUtility.ToJson(new EfectoRed { pos = pos, tipo = (int)tipo, cantidad = cantidad }));
    }

    [System.Serializable] class EfectoRed { public Vector3 pos; public int tipo, cantidad; }

    void OnEnable() { Efectos.AlEstallar += ReenviarEfecto; }
    void OnDisable() { Efectos.AlEstallar -= ReenviarEfecto; }

    public void EnviarATodos(string nombre, string texto, bool soloListos = false)
    {
        if (nm == null || !nm.IsServer) return;
        var otros = nm.ConnectedClientsIds.Where(id => id != nm.LocalClientId).ToList();
        if (otros.Count == 0) return;
        using (var w = new FastBufferWriter(1024, Allocator.Temp, 65536))
        {
            w.WriteValueSafe(texto);
            nm.CustomMessagingManager.SendNamedMessage(nombre, otros, w, NetworkDelivery.ReliableFragmentedSequenced);
        }
    }

    public void EnviarAlHost(string nombre, string texto)
    {
        if (nm == null || !nm.IsConnectedClient) return;
        using (var w = new FastBufferWriter(256, Allocator.Temp, 4096))
        {
            w.WriteValueSafe(texto);
            nm.CustomMessagingManager.SendNamedMessage(nombre, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableSequenced);
        }
    }

    void AlRecibirSenal(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string texto);
        Debug.Log("WINGMEN-RED: señal del Wingman: " + texto);
        cita.RecibirSenal(texto);
    }

    // ================= WINGMAN: recibir y mandar =================
    void AlRecibirFoto(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string json);
        var f = JsonUtility.FromJson<Instantanea>(json);
        if (UltimaFoto == null) Debug.Log($"WINGMEN-RED: primera foto recibida (fase {f.fase})");
        if (f.fase != 0) YoListo = false;
        UltimaFoto = f;
        AplicarFoto(f);
    }

    void AlRecibirVoz(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string canal);
        Voz.I.Entrar(canal, "Wingman");
    }

    void AlRecibirExpediente(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string json);
        Expediente = JsonUtility.FromJson<ExpedienteRed>(json);
        Debug.Log($"WINGMEN-RED: expediente recibido ({Expediente.claves.Length} datos de {Expediente.pj})");
        van.Aviso("Llegó el expediente de la cita");
    }

    void AlRecibirEfecto(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string json);
        var e = JsonUtility.FromJson<EfectoRed>(json);
        Efectos.Estallido(e.pos, (TipoEfecto)e.tipo, e.cantidad);
    }

    void AplicarFoto(Instantanea f)
    {
        galanAvatar.SetActive(f.sentado);
        if (!string.IsNullOrEmpty(f.pj)) ella.SetPersonaje(f.pj[0]);
        // Lo que ella dice: cada compañero genera la voz en su propia PC a partir del subtítulo
        if (f.hablando && !string.IsNullOrEmpty(f.pj) && Datos.Personajes.TryGetValue(f.pj[0], out var quien) && f.subQuien == quien.nombre)
            ella.dicho = f.subTexto;
        if (f.fase == 3 && f.subTexto == f.finFrase && f.subTexto != finalOido && !string.IsNullOrEmpty(f.subTexto)) { finalOido = f.subTexto; ella.Pronunciar(f.subTexto); }
        ella.hablando = f.hablando;
        if ((int)ella.Actual != f.expresion) ella.Expresar((Expresion)f.expresion, 0);
    }

    public void MandarSenal(string texto)
    {
        if (Modo != ModoJuego.Wingman || nm == null || !nm.IsConnectedClient || string.IsNullOrWhiteSpace(texto)) return;
        using (var w = new FastBufferWriter(256, Allocator.Temp, 4096))
        {
            w.WriteValueSafe(texto.Trim());
            nm.CustomMessagingManager.SendNamedMessage("senal", NetworkManager.ServerClientId, w, NetworkDelivery.ReliableSequenced);
        }
    }

    // ================= PRUEBAS AUTOMÁTICAS =================
    static string RutaDe(Transform t) { var r = t.name; while (t.parent) { t = t.parent; r = t.name + "/" + r; } return r; }

    System.Collections.IEnumerator AutoGalan()
    {
        float limite = Time.realtimeSinceStartup + 20f;
        while (!Conectado && Time.realtimeSinceStartup < limite) yield return null;
        yield return new WaitForSeconds(1f);
        cita.Empezar(Datos.Orden[Random.Range(0, Datos.Orden.Length)]);
        yield return new WaitForSeconds(1f);
        cita.Sentarse();
    }

    System.Collections.IEnumerator AutoWingman()
    {
        while (true)
        {
            yield return new WaitForSeconds(4f);
            if (nm && nm.IsConnectedClient) MandarSenal(Senales[Random.Range(0, 4)]);
        }
    }

    // ================= ESTADO DE LA SALA =================
    Texture2D blanco;
    GUIStyle estilo;

    void OnGUI()
    {
        GUI.depth = -10;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null)
            estilo = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter };
        if (Modo == ModoJuego.Galan && !CitaManager.EnPeriodico && !EnSala) EstadoHost();
        // Con Modo Ninguno, el menú lo dibuja MenuPrincipal.
    }

    // Recuadro chico abajo a la izquierda: el código de sala y qué está haciendo cada quien del equipo.
    void EstadoHost()
    {
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala;
        if (cita && cita.Eligiendo && string.IsNullOrEmpty(error)) return;   // en la pizarra lo muestra la tarjeta "Tu equipo"
        var lineas = new List<string>();
        if (!Conectado) lineas.Add("<color=#FFD24C>● Esperando a tu equipo...</color>");
        if (Cuerpos.I)
            foreach (var (rol, estado, enComedor, uniforme) in Cuerpos.I.Equipo())
            {
                if (rol == RolJugador.Galan) continue;
                string que = estado == EstadoCuerpo.Consola ? "<color=#7CFC00>en la radio</color>"
                           : estado == EstadoCuerpo.Laptop ? "<color=#7CFC00>en la laptop</color>"
                           : estado == EstadoCuerpo.Manejando ? "<color=#7CC8FF>manejando la Van</color>"
                           : estado == EstadoCuerpo.Barra ? "<color=#7CFC00>en la barra</color>"
                           : uniforme ? "<color=#7CC8FF>de mesero</color>"
                           : enComedor && rol != RolJugador.Cliente ? "<color=#FF9C5C>en el comedor (¡que no lo vea!)</color>"
                           : "<color=#FFD24C>caminando</color>";
                string quien = NombreDeRol(rol);
                lineas.Add($"● {(quien != "" ? quien + " · " : "")}{Cuerpos.NombreRol(rol)}: {que}");
            }
        string txt = string.Join("\n", lineas);
        txt += (txt != "" ? "\n" : "") + (CodigoSala != "" ? "Código de sala: <size=20><b>" + CodigoSala + "</b></size>"
                                                         : "Tu IP: " + string.Join("  ", IPsLocales()));
        float alto = 18 * (lineas.Count + 1) + (CodigoSala != "" ? 18 : 10);
        // Abajo a la izquierda, arriba del micrófono (arriba a la derecha van las metas y el audífono; abajo a la derecha las teclas)
        var caja = new Rect(16, 720 - 84 - alto - (string.IsNullOrEmpty(error) ? 0 : 36), 300, alto);
        Estilo.Rect(caja, new Color(0.08f, 0.03f, 0.08f, 0.62f), 12);
        estilo.alignment = TextAnchor.MiddleCenter;
        Texto(caja, txt, 13, Color.white);
        if (!string.IsNullOrEmpty(error)) Texto(new Rect(caja.x, caja.yMax, caja.width, 36), error, 12, new Color(1f, 0.6f, 0.6f));
    }

    static string[] ips;
    public static string[] IPsLocales()
    {
        if (ips != null) return ips;
        try
        {
            ips = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.Address.ToString()).Where(x => !x.StartsWith("169.254.")).Distinct().Take(3).ToArray();
        }
        catch { ips = new string[0]; }
        if (ips.Length == 0) ips = new[] { "127.0.0.1" };
        return ips;
    }

    void Texto(Rect r, string t, int tam, Color c)
    {
        estilo.fontSize = tam;
        estilo.normal.textColor = c;
        GUI.Label(r, t, estilo);
    }
}
