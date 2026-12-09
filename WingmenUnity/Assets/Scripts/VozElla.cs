// La voz de la cita con las voces de Windows (StreamingAssets/habla.ps1): gratis, sin internet y sin descargas.
// Cada computadora genera la voz por su cuenta a partir del texto (el Galán y sus compañeros), así no se manda audio por la red.
// Si Windows no tiene voces en español, ella sigue balbuceando como antes.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class VozElla : MonoBehaviour
{
    public static VozElla I { get; private set; }
    public static bool Disponible => I != null && I.voz != "" && Config.VozReal;
    public static string Estado { get; private set; } = "preparando...";
    public static string NombreVoz => I != null ? I.voz : "";

    System.Diagnostics.Process proceso;
    readonly ConcurrentQueue<string> lineas = new ConcurrentQueue<string>();
    readonly Dictionary<int, Action<AudioClip, float[]>> pendientes = new Dictionary<int, Action<AudioClip, float[]>>();
    readonly List<(string nombre, string idioma, string genero)> voces = new List<(string, string, string)>();
    string voz = "";
    string carpeta;
    int siguiente;

    public const int CuadrosEnvolvente = 50;   // volumen medido 50 veces por segundo (para mover la boca)

    void Awake()
    {
        I = this;
        Arrancar();
    }

    void Arrancar()
    {
        string script = Path.Combine(Application.streamingAssetsPath, "habla.ps1");
        if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor) { Estado = "solo en Windows"; return; }
        if (!File.Exists(script)) { Estado = "falta habla.ps1"; return; }
        LimpiarViejas();
        try
        {
            carpeta = Path.Combine(Path.GetTempPath(), "wingmen_habla_" + System.Diagnostics.Process.GetCurrentProcess().Id);
            var info = new System.Diagnostics.ProcessStartInfo("powershell.exe",
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\" \"" + carpeta + "\"")
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardInput = true, RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
            };
            proceso = new System.Diagnostics.Process { StartInfo = info };
            proceso.OutputDataReceived += (o, a) => { if (a.Data != null) lineas.Enqueue(a.Data); };
            proceso.ErrorDataReceived += (o, a) => { if (!string.IsNullOrWhiteSpace(a.Data)) lineas.Enqueue("ERROR " + a.Data); };
            proceso.Start();
            proceso.BeginOutputReadLine();
            proceso.BeginErrorReadLine();
        }
        catch (Exception e) { Estado = "no arrancó"; Debug.LogWarning("WINGMEN-HABLA: " + e.Message); proceso = null; }
    }

    void Update()
    {
        while (lineas.TryDequeue(out var l))
        {
            if (l.StartsWith("VOZ "))
            {
                var p = l.Substring(4).Split('|');
                if (p.Length >= 3) voces.Add((p[0], p[1], p[2]));
            }
            else if (l == "LISTAS") ElegirVoz();
            else if (l.StartsWith("LISTO "))
            {
                var p = l.Substring(6).Split('|');
                if (int.TryParse(p[0], out int id) && pendientes.TryGetValue(id, out var listo))
                {
                    pendientes.Remove(id);
                    var clip = CargarWav(p[1], out var env);
                    listo?.Invoke(clip, env);
                }
            }
            else if (l.StartsWith("ERROR "))
            {
                Debug.LogWarning("WINGMEN-HABLA: " + l);
                var p = l.Substring(6).Split('|');
                if (int.TryParse(p[0], out int id) && pendientes.TryGetValue(id, out var listo)) { pendientes.Remove(id); listo?.Invoke(null, null); }
            }
        }
    }

    // Prefiere una voz de mujer de México; si no hay, cualquier voz en español
    void ElegirVoz()
    {
        int Puntos((string nombre, string idioma, string genero) v) =>
            (v.idioma.StartsWith("es") ? 10 : 0) + (v.idioma == "es-MX" ? 5 : 0) + (v.genero == "Female" ? 2 : 0);
        var mejor = ("", "", ""); int max = 9;
        foreach (var v in voces) if (Puntos(v) > max) { max = Puntos(v); mejor = v; }
        voz = mejor.Item1;
        Estado = voz != "" ? voz.Replace("Microsoft ", "").Replace(" Desktop", "") + " (" + mejor.Item2 + ")" : "tu Windows no tiene voces en español";
        Debug.Log("WINGMEN-HABLA: voces " + voces.Count + " · usando " + (voz == "" ? "ninguna (balbuceo)" : voz));
    }

    // tono: 1 normal (más alto, más agudo) · rapidez: 1 normal. El tono se hace en Unity (pitch del AudioSource)
    // y la voz de Windows se pide más lenta o rápida para que al final hable a la velocidad que queremos.
    public void Pedir(string texto, float tono, float rapidez, Action<AudioClip, float[]> listo)
    {
        if (proceso == null || proceso.HasExited || voz == "" || string.IsNullOrWhiteSpace(texto)) { listo?.Invoke(null, null); return; }
        int rate = Mathf.Clamp(Mathf.RoundToInt(10f * Mathf.Log(rapidez / tono) / Mathf.Log(3f)), -10, 10);
        int id = ++siguiente;
        pendientes[id] = listo;
        string b64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(Limpiar(texto)));
        try { proceso.StandardInput.WriteLine($"DI {id}|{rate}|{voz}|{b64}"); proceso.StandardInput.Flush(); }
        catch { pendientes.Remove(id); listo?.Invoke(null, null); }
    }

    // Lo que no se debe leer en voz alta: acotaciones entre paréntesis y asteriscos, emojis
    static string Limpiar(string t)
    {
        t = System.Text.RegularExpressions.Regex.Replace(t, @"\([^)]*\)|\*[^*]*\*", " ");
        var sb = new System.Text.StringBuilder();
        foreach (char c in t) if (!char.IsSurrogate(c)) sb.Append(c);
        return sb.ToString().Trim();
    }

    // WAV PCM de 16 bits → AudioClip, y de paso cuánto suena cada cuadrito (para la boca)
    static AudioClip CargarWav(string ruta, out float[] envolvente)
    {
        envolvente = null;
        try
        {
            var b = File.ReadAllBytes(ruta);
            int canales = BitConverter.ToInt16(b, 22), frecuencia = BitConverter.ToInt32(b, 24);
            int i = 12;
            while (i + 8 <= b.Length)
            {
                string tag = System.Text.Encoding.ASCII.GetString(b, i, 4);
                int tam = BitConverter.ToInt32(b, i + 4);
                if (tag == "data")
                {
                    int n = Mathf.Min(tam, b.Length - i - 8) / 2;
                    var datos = new float[n];
                    for (int k = 0; k < n; k++) datos[k] = BitConverter.ToInt16(b, i + 8 + k * 2) / 32768f;
                    int porCuadro = Mathf.Max(1, frecuencia * canales / CuadrosEnvolvente);
                    envolvente = new float[n / porCuadro + 1];
                    float max = 0.0001f;
                    for (int c = 0; c < envolvente.Length; c++)
                    {
                        double sum = 0; int cnt = 0;
                        for (int k = c * porCuadro; k < Mathf.Min(n, (c + 1) * porCuadro); k++) { sum += datos[k] * datos[k]; cnt++; }
                        envolvente[c] = cnt > 0 ? Mathf.Sqrt((float)(sum / cnt)) : 0;
                        max = Mathf.Max(max, envolvente[c]);
                    }
                    for (int c = 0; c < envolvente.Length; c++) envolvente[c] /= max;   // 0..1
                    var clip = AudioClip.Create("voz", n / canales, canales, frecuencia, false);
                    clip.SetData(datos, 0);
                    return clip;
                }
                i += 8 + tam + (tam & 1);
            }
        }
        catch (Exception e) { Debug.LogWarning("WINGMEN-HABLA: no se pudo leer el audio: " + e.Message); }
        return null;
    }

    // Si el juego se cerró de golpe, su carpeta de audios quedó en Temp: se borran las de juegos que ya no están abiertos
    static void LimpiarViejas()
    {
        try
        {
            foreach (var d in Directory.GetDirectories(Path.GetTempPath(), "wingmen_habla_*"))
            {
                if (!int.TryParse(Path.GetFileName(d).Substring("wingmen_habla_".Length), out int pid)) continue;
                bool vivo;
                try { vivo = !System.Diagnostics.Process.GetProcessById(pid).HasExited; } catch { vivo = false; }
                if (!vivo) Directory.Delete(d, true);
            }
        }
        catch { }
    }

    void OnDestroy() => Apagar();
    void OnApplicationQuit() => Apagar();

    void Apagar()
    {
        if (proceso == null) return;
        try { if (!proceso.HasExited) { proceso.StandardInput.WriteLine("SALIR"); if (!proceso.WaitForExit(300)) proceso.Kill(); } } catch { }
        proceso = null;
        try { if (carpeta != null && Directory.Exists(carpeta)) Directory.Delete(carpeta, true); } catch { }
    }
}
