// Multijugador: el Galán crea la partida (host) y simula la cita; el Wingman se une desde la Van (cliente).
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
    public string[] opciones = new string[0];
    public float tiempo, tiempoMax;
    public bool asentir, celular, mirando, alerta, sentado, hablando, gano;
    public int expresion;
    public string finTitulo = "", finFrase = "";
    public string[] avisos = new string[0];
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
    public bool Conectado => nm != null && nm.IsListening && (nm.IsServer ? nm.ConnectedClientsIds.Count > 1 : nm.IsConnectedClient);
    public Instantanea UltimaFoto { get; private set; }
    public ExpedienteRed Expediente { get; private set; }

    public const int MaxWingmen = 5;   // el diseño llega a 6 jugadores

    NetworkManager nm;
    string ip = "";                    // lo que escribe el Wingman: código de sala o IP
    string error = "";
    string ocupado = "";               // "Creando sala..." mientras se espera a los servicios
    public string CodigoSala { get; private set; } = "";
    public string Ocupado => ocupado;
    public string Error => error;

    // Lo que llama el menú principal
    public void CrearSala() => IniciarGalan(true);
    public void Unirse(string codigoOIp) { ip = codigoOIp; IniciarWingman(); }
    string canalVoz = "";
    bool porRelay;
    bool abrirConfig;                  // pruebas: abrir el panel de configuración al iniciar                     // en pruebas desde la línea de comandos se usa la red local
    float siguienteFoto;
    string ultimoJson = "";
    float ultimoEnvio;

    // Pruebas automáticas desde la línea de comandos
    bool autoPrueba;
    string rutaCaptura;
    float capturaEn = 30f;

    void Awake()
    {
        I = this;
        gameObject.AddComponent<Voz>();
        gameObject.AddComponent<PanelConfig>();
        gameObject.AddComponent<MenuPrincipal>();
        Application.runInBackground = true;
        jugador.enabled = false;
        JugadorFPS.BloquearCursor(false);
        LeerArgumentos();
    }

    void Start()
    {
        if (abrirConfig) PanelConfig.I.Abrir();
        if (Modo == ModoJuego.Galan) IniciarGalan(porRelay);
        else if (Modo == ModoJuego.Wingman) IniciarWingman();
    }

    void LeerArgumentos()
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length; i++)
        {
            switch (a[i])
            {
                case "-wingmen-host": Modo = ModoJuego.Galan; break;
                case "-wingmen-cliente": Modo = ModoJuego.Wingman; if (i + 1 < a.Length) ip = a[i + 1]; break;
                case "-wingmen-auto": autoPrueba = true; break;
                case "-wingmen-relay": porRelay = true; break;
                case "-wingmen-config": abrirConfig = true; break;
                case "-wingmen-menu-solo": Invoke(nameof(IniciarSolo), 4f); break;   // pruebas: del menú a jugar solo
                case "-wingmen-captura": if (i + 1 < a.Length) rutaCaptura = a[i + 1]; break;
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
        galanAvatar.SetActive(false);
        jugador.enabled = true;
        JugadorFPS.BloquearCursor(true);
        cita.Iniciar(false);
    }

    async void IniciarGalan(bool usarRelay)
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
        if (CodigoSala == "") transporte.SetConnectionData("0.0.0.0", Puerto, "0.0.0.0");

        Modo = ModoJuego.Galan;
        if (!nm.StartHost()) { Fallo("No se pudo crear la partida. ¿El puerto 7777 está ocupado?"); return; }
        canalVoz = CodigoSala != "" ? CodigoSala : "lan" + Random.Range(100000, 999999);
        nm.CustomMessagingManager.RegisterNamedMessageHandler("senal", AlRecibirSenal);
        nm.OnClientConnectedCallback += id =>
        {
            if (id == nm.LocalClientId) return;
            Debug.Log("WINGMEN-RED: se conectó el Wingman " + id);
            cita.AvisoRed("¡Tu Wingman se conectó a la Van!");
            EnviarATodos("voz", canalVoz);
            EnviarExpediente();
            ultimoJson = "";
        };
        nm.OnClientDisconnectCallback += id =>
        {
            if (id == nm.LocalClientId) return;
            Debug.Log("WINGMEN-RED: se desconectó el Wingman " + id);
            cita.AvisoRed("Tu Wingman se desconectó");
        };

        galanAvatar.SetActive(false);
        jugador.enabled = true;
        JugadorFPS.BloquearCursor(true);
        cita.autoPrueba = autoPrueba;
        cita.Iniciar(true);
        cita.AlEmpezar += EnviarExpediente;
        Voz.I.Entrar(canalVoz, "Galán");
        Debug.Log(CodigoSala != "" ? "WINGMEN-RED: sala creada con el código " + CodigoSala
                                   : "WINGMEN-RED: partida creada en el puerto " + Puerto);
        if (autoPrueba) StartCoroutine(AutoGalan());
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
        };
        nm.OnClientDisconnectCallback += id =>
        {
            Debug.Log("WINGMEN-RED: desconectado");
            van.Aviso("Se perdió la conexión con el Galán");
        };
        if (!nm.StartClient()) { Fallo("No se pudo iniciar la conexión."); return; }

        // El Wingman no camina por el restaurante: ve todo desde la Van.
        jugador.gameObject.SetActive(false);
        cita.enabled = false;
        galanAvatar.SetActive(false);
        ella.mirarA = galanAvatar.transform.Find("Cabeza");
        van.Activar();
        if (autoPrueba) StartCoroutine(AutoWingman());
    }

    void Fallo(string texto)
    {
        error = texto;
        Debug.LogError("WINGMEN-RED: " + texto);
        Modo = ModoJuego.Ninguno;
        if (nm) { nm.Shutdown(); Destroy(nm.gameObject); nm = null; }
        jugador.enabled = false;
        jugador.gameObject.SetActive(true);
        cita.enabled = true;
        JugadorFPS.BloquearCursor(false);
    }

    // ================= HOST: mandar el estado =================
    void Update()
    {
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

        if (!string.IsNullOrEmpty(rutaCaptura) && Time.realtimeSinceStartup > capturaEn)
        {
            ScreenCapture.CaptureScreenshot(rutaCaptura);
            Debug.Log("WINGMEN-RED: captura en " + rutaCaptura);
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

    void EnviarATodos(string nombre, string texto)
    {
        var otros = nm.ConnectedClientsIds.Where(id => id != nm.LocalClientId).ToList();
        if (otros.Count == 0) return;
        using (var w = new FastBufferWriter(1024, Allocator.Temp, 65536))
        {
            w.WriteValueSafe(texto);
            nm.CustomMessagingManager.SendNamedMessage(nombre, otros, w, NetworkDelivery.ReliableFragmentedSequenced);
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
        ella.hablando = f.hablando;
        if (!string.IsNullOrEmpty(f.pj))
        {
            ella.tonoVoz = f.pj == "R" ? 0.85f : f.pj == "M" ? 1.25f : 1f;
            ella.SetPersonaje(f.pj[0]);
        }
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
    System.Collections.IEnumerator AutoGalan()
    {
        float limite = Time.realtimeSinceStartup + 20f;
        while (!Conectado && Time.realtimeSinceStartup < limite) yield return null;
        yield return new WaitForSeconds(1f);
        cita.Empezar('V');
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
        if (Modo == ModoJuego.Galan) EstadoHost();
        // Con Modo Ninguno, el menú lo dibuja MenuPrincipal.
    }

    // Recuadro chico arriba a la derecha con la IP y si ya llegó el Wingman.
    void EstadoHost()
    {
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala;
        string txt = Conectado ? "<color=#7CFC00>● Wingman en la Van</color>" : "<color=#FFD24C>● Esperando Wingman...</color>";
        txt += CodigoSala != "" ? "\nCódigo de sala: <size=20><b>" + CodigoSala + "</b></size>"
                                : "\nTu IP: " + string.Join("  ", IPsLocales());
        float alto = CodigoSala != "" ? 58 : 48;
        GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(new Rect(W - 330, 10, 320, alto), blanco); GUI.color = Color.white;
        estilo.alignment = TextAnchor.MiddleCenter;
        Texto(new Rect(W - 330, 10, 320, alto), txt, 13, Color.white);
        if (!string.IsNullOrEmpty(error)) Texto(new Rect(W - 330, 10 + alto, 320, 36), error, 12, new Color(1f, 0.6f, 0.6f));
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
