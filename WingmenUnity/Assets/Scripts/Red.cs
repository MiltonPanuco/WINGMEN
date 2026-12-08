// Multijugador: el Galán crea la partida (host) y simula la cita; el Wingman se une desde la Van (cliente).
// No usa objetos de red en la escena: el host manda una "foto" del estado de la cita varias veces por segundo
// y el Wingman manda señales de vuelta. Todo con mensajes con nombre de Netcode for GameObjects.
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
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

    NetworkManager nm;
    string ip = "127.0.0.1";
    string error = "";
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
        Application.runInBackground = true;
        jugador.enabled = false;
        JugadorFPS.BloquearCursor(false);
        LeerArgumentos();
    }

    void Start()
    {
        if (Modo == ModoJuego.Galan) IniciarGalan();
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

    void IniciarGalan()
    {
        Modo = ModoJuego.Galan;
        nm = CrearNetworkManager();
        nm.GetComponent<UnityTransport>().SetConnectionData("0.0.0.0", Puerto, "0.0.0.0");
        if (!nm.StartHost()) { Fallo("No se pudo crear la partida. ¿El puerto 7777 está ocupado?"); return; }
        nm.CustomMessagingManager.RegisterNamedMessageHandler("senal", AlRecibirSenal);
        nm.OnClientConnectedCallback += id =>
        {
            if (id == nm.LocalClientId) return;
            Debug.Log("WINGMEN-RED: se conectó el Wingman " + id);
            cita.AvisoRed("¡Tu Wingman se conectó a la Van!");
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
        Debug.Log("WINGMEN-RED: partida creada en el puerto " + Puerto);
        if (autoPrueba) StartCoroutine(AutoGalan());
    }

    void IniciarWingman()
    {
        Modo = ModoJuego.Wingman;
        nm = CrearNetworkManager();
        nm.GetComponent<UnityTransport>().SetConnectionData(ip.Trim(), Puerto);
        nm.OnClientConnectedCallback += id =>
        {
            Debug.Log("WINGMEN-RED: conectado al Galán en " + ip);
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

    // ================= LOBBY =================
    Texture2D blanco;
    GUIStyle estilo, campo;

    void OnGUI()
    {
        GUI.depth = -10;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter };
            campo = new GUIStyle(GUI.skin.textField) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        }
        if (Modo != ModoJuego.Ninguno) { if (Modo == ModoJuego.Galan) EstadoHost(); return; }

        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala;

        GUI.color = new Color(0.07f, 0.03f, 0.08f, 0.92f); GUI.DrawTexture(new Rect(0, 0, W, 720), blanco); GUI.color = Color.white;
        Texto(new Rect(0, 70, W, 70), "<b>WINGMEN</b>", 54, new Color(1f, 0.45f, 0.7f));
        Texto(new Rect(0, 135, W, 30), "Una cita a ciegas. Un equipo escondido. Cero presión.", 20, new Color(1, 1, 1, 0.8f));

        float x = W / 2 - 260;
        if (Boton(new Rect(x, 200, 520, 70), "<b>Ser el Galán</b>\n<size=15>Creas la partida y vas a la cita</size>", new Color(0.85f, 0.15f, 0.4f)))
            IniciarGalan();

        Texto(new Rect(x, 292, 520, 26), "IP del Galán:", 16, new Color(1, 1, 1, 0.75f));
        ip = GUI.TextField(new Rect(x + 110, 318, 300, 40), ip, 40, campo);
        if (Boton(new Rect(x, 366, 520, 70), "<b>Ser el Wingman</b>\n<size=15>Te unes desde la Van con el expediente</size>", new Color(0.15f, 0.45f, 0.75f)))
            IniciarWingman();

        if (Boton(new Rect(x, 466, 520, 50), "Jugar solo (Wingman simulado)", new Color(1, 1, 1, 0.15f)))
            IniciarSolo();

        if (!string.IsNullOrEmpty(error)) Texto(new Rect(0, 530, W, 30), error, 17, new Color(1f, 0.5f, 0.5f));
        Texto(new Rect(0, 570, W, 110),
            "Para jugar en la misma red (Wi-Fi), el Wingman escribe la IP que le aparece al Galán.\n" +
            "Para jugar por internet, usen una red virtual como Tailscale, ZeroTier o Radmin VPN y pongan esa IP.\n" +
            "Hablen por Discord: la gracia es que el Wingman ve el expediente y el Galán no.",
            14, new Color(1, 1, 1, 0.6f));
    }

    // Recuadro chico arriba a la derecha con la IP y si ya llegó el Wingman.
    void EstadoHost()
    {
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala;
        string txt = Conectado ? "<color=#7CFC00>● Wingman en la Van</color>" : "<color=#FFD24C>● Esperando Wingman...</color>";
        txt += "\nTu IP: " + string.Join("  ", IPsLocales());
        GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(new Rect(W - 330, 10, 320, 48), blanco); GUI.color = Color.white;
        estilo.alignment = TextAnchor.MiddleCenter;
        Texto(new Rect(W - 330, 10, 320, 48), txt, 13, Color.white);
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

    bool Boton(Rect r, string texto, Color c)
    {
        bool encima = r.Contains(Event.current.mousePosition);
        GUI.color = encima ? Color.Lerp(c, Color.white, 0.2f) : c;
        GUI.DrawTexture(r, blanco);
        GUI.color = Color.white;
        Texto(r, texto, 22, Color.white);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void Texto(Rect r, string t, int tam, Color c)
    {
        estilo.fontSize = tam;
        estilo.normal.textColor = c;
        GUI.Label(r, t, estilo);
    }
}
