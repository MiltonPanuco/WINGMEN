// La sala de espera: el código de números, los ajustes que el Galán puede cambiar y lo que ven todos
// antes de empezar (quién está, qué rol trae y si ya está listo).
// El código funciona en la misma red (WiFi o cable): el Galán "escucha" por UDP y quien escribe el código
// pregunta a toda la red "¿quién tiene la sala 4821?"; el Galán contesta y así se sabe su IP.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

[Serializable]
public class AjustesSala
{
    public bool impostor = true;      // alguien sabotea la cita y al final votan
    public bool antojos = true;       // a ella se le antojan cosas que el equipo tiene que ir a comprar
    public bool eventos = true;       // el ex, el mariachi, el apagón...
    public int tiempo = 0;            // 0 normal · 1 relajado (+5 s para contestar) · 2 apurado (-2 s)
    public int dinero = 0;            // 0 normal · 1 generoso (+$400) · 2 codo (-$300)
    public int dificultad = 1;        // 0 fácil · 1 medio · 2 difícil (ver Multiplicadores)

    public static AjustesSala Actual = new AjustesSala();
    public static readonly string[] NombresTiempo = { "Normal", "Relajado", "Apurado" };
    public static readonly string[] NombresDinero = { "Normal", "Generoso", "Codo" };
    public static readonly string[] NombresDificultad = { "Fácil", "Medio", "Difícil" };
    public static readonly string[] DescDificultad =
    {
        "Ella perdona más, la química sube rápido",
        "La cita como se diseñó",
        "Ella se desespera y sospecha rápido",
    };
    public int SegundosExtra => (tiempo == 1 ? 5 : tiempo == 2 ? -2 : 0) + (dificultad == 0 ? 3 : dificultad == 2 ? -1 : 0);
    public int DineroExtra => (dinero == 1 ? 400 : dinero == 2 ? -300 : 0) + (dificultad == 0 ? 200 : dificultad == 2 ? -200 : 0);

    // Cuánto pesan los efectos según la dificultad: lo bueno (subir química o paciencia) y lo malo
    // (bajarlas, o que ella sospeche).
    public float MultBueno => dificultad == 0 ? 1.3f : dificultad == 2 ? 0.85f : 1f;
    public float MultMalo => dificultad == 0 ? 0.6f : dificultad == 2 ? 1.4f : 1f;
    public static int Bueno(int v) => v <= 0 ? v : Mathf.Max(1, Mathf.RoundToInt(v * Actual.MultBueno));
    public static int Malo(int v) => v == 0 ? 0 : (int)Mathf.Sign(v) * Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(v) * Actual.MultMalo));

    const string K = "wingmen_sala_";
    public static void Cargar()
    {
        var a = new AjustesSala
        {
            impostor = PlayerPrefs.GetInt(K + "impostor", 1) == 1, antojos = PlayerPrefs.GetInt(K + "antojos", 1) == 1,
            eventos = PlayerPrefs.GetInt(K + "eventos", 1) == 1, tiempo = PlayerPrefs.GetInt(K + "tiempo", 0), dinero = PlayerPrefs.GetInt(K + "dinero", 0),
            dificultad = PlayerPrefs.GetInt(K + "dificultad", 1),
        };
        Actual = a;
    }
    public static void Guardar()
    {
        var a = Actual;
        PlayerPrefs.SetInt(K + "impostor", a.impostor ? 1 : 0); PlayerPrefs.SetInt(K + "antojos", a.antojos ? 1 : 0);
        PlayerPrefs.SetInt(K + "eventos", a.eventos ? 1 : 0); PlayerPrefs.SetInt(K + "tiempo", a.tiempo); PlayerPrefs.SetInt(K + "dinero", a.dinero); PlayerPrefs.SetInt(K + "dificultad", a.dificultad);
        PlayerPrefs.Save();
    }
}

[Serializable]
public class JugadorSala { public long id; public string nombre; public int rol; public bool listo; }

[Serializable]
public class InfoSala
{
    public string codigo = "";
    public bool empezada;
    public AjustesSala ajustes = new AjustesSala();
    public JugadorSala[] jugadores = new JugadorSala[0];
}

public static class Descubrimiento
{
    public const int PuertoUdp = 47777;
    static UdpClient servidor;
    static string codigo = "";

    public static string CodigoNuevo()
    {
        var a = Environment.GetCommandLineArgs();   // pruebas: -wingmen-codigo 4821
        int i = Array.IndexOf(a, "-wingmen-codigo");
        if (i >= 0 && i + 1 < a.Length) return a[i + 1];
        // El código lleva escondida la IP del Galán en la red de la casa (los dos últimos números):
        // 1 número al azar + 5 de la IP. Así el celular que se une puede preguntarle directo, aunque su
        // sistema no deje mandar avisos a toda la red (iPhone sin permiso especial, Androids que los tiran).
        var ip = MiIpCasa();
        if (ip != null)
        {
            var b = ip.GetAddressBytes();
            int n = b[2] * 256 + b[3];
            return UnityEngine.Random.Range(1, 10).ToString() + n.ToString("00000");
        }
        return UnityEngine.Random.Range(1000, 10000).ToString();
    }

    // La IP de esta máquina en la red de la casa (192.168.x.x, 10.x.x.x o 172.16-31.x.x); null si no hay
    public static IPAddress MiIpCasa()
    {
        IPAddress mejor = null;
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var u in ni.GetIPProperties().UnicastAddresses)
                {
                    if (u.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    if (Rango(u.Address) == 0 && mejor == null) mejor = u.Address;
                }
            }
        }
        catch { }
        return mejor;
    }

    // Con un código de 6 números: la IP del Galán armada con el principio de mis propias IPs
    static IEnumerable<IPAddress> IpsDelCodigo(string cod)
    {
        var lista = new List<IPAddress>();
        if (cod.Length != 6 || !int.TryParse(cod.Substring(1), out int n) || n > 65535) return lista;
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                foreach (var u in ni.GetIPProperties().UnicastAddresses)
                {
                    if (u.Address.AddressFamily != AddressFamily.InterNetwork || Rango(u.Address) > 1) continue;
                    var b = u.Address.GetAddressBytes();
                    var ip = new IPAddress(new[] { b[0], b[1], (byte)(n / 256), (byte)(n % 256) });
                    if (!lista.Contains(ip)) lista.Add(ip);
                }
            }
        }
        catch { }
        return lista;
    }
    public static bool EsCodigo(string t) { t = t.Trim(); if (t.Length < 4 || t.Length > 6) return false; foreach (char c in t) if (!char.IsDigit(c)) return false; return true; }

    // Galán: contestar a quien pregunte por esta sala
    public static void Anunciar(string cod)
    {
        Detener();
        codigo = cod;
        try
        {
            servidor = new UdpClient();
            servidor.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            servidor.Client.Bind(new IPEndPoint(IPAddress.Any, PuertoUdp));
            servidor.BeginReceive(Recibir, servidor);
            Debug.Log("WINGMEN-SALA: anunciando la sala " + cod);
        }
        catch (Exception e) { Debug.LogWarning("WINGMEN-SALA: no se pudo anunciar la sala: " + e.Message); servidor = null; }
    }

    static void Recibir(IAsyncResult ar)
    {
        var s = (UdpClient)ar.AsyncState;
        try
        {
            IPEndPoint de = null;
            var datos = s.EndReceive(ar, ref de);
            if (Encoding.UTF8.GetString(datos) == "WINGMEN?" + codigo)
            {
                var r = Encoding.UTF8.GetBytes("WINGMEN!" + codigo);
                s.Send(r, r.Length, de);
            }
            s.BeginReceive(Recibir, s);
        }
        catch { }   // se cerró
    }

    public static void Detener()
    {
        try { servidor?.Close(); } catch { }
        servidor = null;
    }

    // Compañero: ¿quién tiene esta sala? Devuelve la IP del Galán o "" si nadie contestó
    public static async Task<string> Buscar(string cod, float segundos = 3.5f)
    {
        cod = cod.Trim();
        var destinos = new List<IPAddress> { IPAddress.Broadcast, IPAddress.Loopback };
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                foreach (var u in ni.GetIPProperties().UnicastAddresses)
                {
                    if (u.Address.AddressFamily != AddressFamily.InterNetwork || u.IPv4Mask == null) continue;
                    var ip = u.Address.GetAddressBytes(); var m = u.IPv4Mask.GetAddressBytes();
                    var b = new byte[4];
                    for (int i = 0; i < 4; i++) b[i] = (byte)(ip[i] | ~m[i]);
                    destinos.Add(new IPAddress(b));
                }
            }
        }
        catch { }
        destinos.AddRange(IpsDelCodigo(cod));

        var respuestas = new List<IPAddress>();
        using (var c = new UdpClient(new IPEndPoint(IPAddress.Any, 0)))
        {
            c.EnableBroadcast = true;
            var msg = Encoding.UTF8.GetBytes("WINGMEN?" + cod);
            float hasta = Time.realtimeSinceStartup + segundos;
            Task<UdpReceiveResult> recibe = null;
            // La sala contesta por cada red de la PC: se juntan las respuestas un ratito y se escoge la mejor
            // (las 169.254.x.x que Windows inventa cuando una red no tiene router no sirven para conectarse)
            float cierre = float.MaxValue;
            while (Time.realtimeSinceStartup < hasta && Time.realtimeSinceStartup < cierre)
            {
                foreach (var d in destinos) { try { c.Send(msg, msg.Length, new IPEndPoint(d, PuertoUdp)); } catch { } }
                float ronda = Time.realtimeSinceStartup + 0.6f;
                while (Time.realtimeSinceStartup < ronda && Time.realtimeSinceStartup < cierre)
                {
                    if (recibe == null) { try { recibe = c.ReceiveAsync(); } catch { return ""; } }
                    var gano = await Task.WhenAny(recibe, Task.Delay(150));
                    if (gano != recibe) continue;
                    UdpReceiveResult res;
                    try { res = recibe.Result; } catch { recibe = null; continue; }
                    recibe = null;
                    if (Encoding.UTF8.GetString(res.Buffer) == "WINGMEN!" + cod)
                    {
                        var a = res.RemoteEndPoint.Address;
                        if (!respuestas.Contains(a)) respuestas.Add(a);
                        if (cierre == float.MaxValue) cierre = Time.realtimeSinceStartup + 0.5f;
                    }
                }
            }
        }
        if (respuestas.Count == 0) return "";
        respuestas.Sort((x, y) => Rango(x).CompareTo(Rango(y)));
        string elegida = respuestas[0].ToString();
        Debug.Log($"WINGMEN-SALA: la sala {cod} está en {elegida} (contestó por: {string.Join(", ", respuestas)})");
        return elegida;
    }

    // Mejor primero: red de la casa (192.168, 10, 172.16-31), luego otras, luego la misma PC, y al final 169.254
    static int Rango(IPAddress a)
    {
        var b = a.GetAddressBytes();
        if (b[0] == 169 && b[1] == 254) return 3;
        if (IPAddress.IsLoopback(a)) return 2;
        if (b[0] == 192 && b[1] == 168 || b[0] == 10 || b[0] == 172 && b[1] >= 16 && b[1] <= 31) return 0;
        return 1;
    }
}
