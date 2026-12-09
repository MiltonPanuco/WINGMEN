// Reconocimiento de voz con Whisper (whisper.cpp, sin internet). Mucho mejor que el de Windows para el español.
// Arranca whisper-server.exe (StreamingAssets/whisper) escondido; el juego corta lo que dices por pausas
// (detector de voz por volumen), lo manda como WAV y recibe el texto. Modelos: base (rápido) o small (preciso).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public partial class OidoGalan
{
    public const string ClaveModelo = "wingmen_whisper_modelo";   // "base" o "small"
    System.Diagnostics.Process whisper;
    int whisperPuerto;
    bool whisperListo, whisperArrancando;

    // Audio
    AudioClip micPropio; int micLeido; readonly float[] cuadroPropio = new float[Voz.Cuadro];
    bool suscrito;
    readonly Queue<float[]> previo = new Queue<float[]>();
    readonly List<float> segmento = new List<float>();
    bool hablando; int silencio, cuadrosVoz; float pisoRuido = 0.004f;
    int enviando;

    [System.Serializable] class Respuesta { public string text; }

    static string Carpeta => System.IO.Path.Combine(Application.streamingAssetsPath, "whisper");

    public static string ModeloElegido => PlayerPrefs.GetString(ClaveModelo, "base");

    // Desde Configuración: cambia base/small y reinicia el servidor si ya estaba corriendo
    public static void CambiarModelo(string m)
    {
        PlayerPrefs.SetString(ClaveModelo, m); PlayerPrefs.Save();
        if (I == null || !(I.whisperListo || I.whisperArrancando)) return;
        I.StopAllCoroutines();
        I.whisperArrancando = false;
        I.ApagarWhisper();
        I.ArrancarWhisper();
    }

    string micNombre;
    void MicroCambiado() { if (micPropio) { Microphone.End(micNombre); micPropio = null; } }

    bool ArrancarWhisper()
    {
        Config.MicroCambiado -= MicroCambiado; Config.MicroCambiado += MicroCambiado;
        try
        {
            string exe = System.IO.Path.Combine(Carpeta, "whisper-server.exe");
            string modelo = System.IO.Path.Combine(Carpeta, ModeloElegido == "small" ? "ggml-small-q5_1.bin" : "ggml-base-q5_1.bin");
            if (!System.IO.File.Exists(modelo)) modelo = System.IO.Path.Combine(Carpeta, "ggml-base-q5_1.bin");
            if (!System.IO.File.Exists(exe) || !System.IO.File.Exists(modelo)) { Anotar("no está Whisper en " + Carpeta); return false; }
            var l = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            l.Start(); whisperPuerto = ((System.Net.IPEndPoint)l.LocalEndpoint).Port; l.Stop();
            int hilos = Mathf.Clamp(SystemInfo.processorCount - 2, 2, 8);
            var info = new System.Diagnostics.ProcessStartInfo(exe,
                $"-m \"{modelo}\" -l es --host 127.0.0.1 --port {whisperPuerto} -t {hilos} -nt")
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Carpeta,
                RedirectStandardOutput = true, RedirectStandardError = true,
            };
            whisper = new System.Diagnostics.Process { StartInfo = info };
            whisper.OutputDataReceived += (o, a) => { };
            whisper.ErrorDataReceived += (o, a) => { };
            whisper.Start();
            whisper.BeginOutputReadLine(); whisper.BeginErrorReadLine();
            whisperArrancando = true;
            Estado = "preparando el oído...";
            Anotar($"arrancando Whisper ({System.IO.Path.GetFileName(modelo)}) en el puerto {whisperPuerto}");
            StartCoroutine(EsperarWhisper());
            return true;
        }
        catch (System.Exception e) { Anotar("no pude arrancar Whisper: " + e.Message); return false; }
    }

    IEnumerator EsperarWhisper()
    {
        float limite = Time.realtimeSinceStartup + 60f;
        while (Time.realtimeSinceStartup < limite)
        {
            if (whisper == null || whisper.HasExited) break;
            using (var r = UnityWebRequest.Get($"http://127.0.0.1:{whisperPuerto}/"))
            {
                r.timeout = 2;
                yield return r.SendWebRequest();
                if (r.result == UnityWebRequest.Result.Success || r.responseCode > 0)
                {
                    whisperListo = true; whisperArrancando = false;
                    Estado = "listo"; Problema = "";
                    Anotar("Whisper listo");
                    yield break;
                }
            }
            yield return new WaitForSecondsRealtime(0.5f);
        }
        whisperArrancando = false;
        Anotar("Whisper no arrancó: uso el reconocedor de Windows");
        ApagarWhisper();
        ArrancarExterno();
        if (Activo && !externoListo) { Activo = false; Encender(); }
    }

    void ApagarWhisper()
    {
        whisperListo = false;
        if (suscrito) { Voz.AlCuadro -= AlCuadroWhisper; suscrito = false; }
        if (micPropio) { Microphone.End(micNombre); micPropio = null; }
        try { if (whisper != null && !whisper.HasExited) whisper.Kill(); } catch { }
        whisper = null;
    }

    void OnApplicationQuit() { ApagarWhisper(); }

    // ================= AUDIO =================
    void ActualizarWhisper()
    {
        if (!whisperListo) return;
        bool vozLista = Voz.I && Voz.I.EstadoActual == Voz.Estado.Lista;
        if (vozLista)
        {
            if (micPropio) { Microphone.End(micNombre); micPropio = null; }
            if (!suscrito) { Voz.AlCuadro += AlCuadroWhisper; suscrito = true; }
            return;
        }
        if (suscrito) { Voz.AlCuadro -= AlCuadroWhisper; suscrito = false; }
        // Sin chat de voz (jugando solo): abrimos el micro nosotros
        if (!micPropio)
        {
            if (Microphone.devices.Length == 0) { Problema = "No encuentro micrófono."; return; }
            micNombre = Config.Microfono;
            micPropio = Microphone.Start(micNombre, true, 2, Voz.Frecuencia); micLeido = 0;
        }
        int pos = Microphone.GetPosition(micNombre), largo = micPropio.samples;
        int disp = (pos - micLeido + largo) % largo;
        while (disp >= Voz.Cuadro)
        {
            if (micLeido + Voz.Cuadro <= largo) micPropio.GetData(cuadroPropio, micLeido);
            else
            {
                var a = new float[largo - micLeido]; var b = new float[Voz.Cuadro - a.Length];
                micPropio.GetData(a, micLeido); micPropio.GetData(b, 0);
                a.CopyTo(cuadroPropio, 0); b.CopyTo(cuadroPropio, a.Length);
            }
            micLeido = (micLeido + Voz.Cuadro) % largo; disp -= Voz.Cuadro;
            AlCuadroWhisper(cuadroPropio, Voz.I && Voz.I.Silenciado);
        }
    }

    // Detector de voz: junta lo que dices y lo manda cuando haces una pausa
    void AlCuadroWhisper(float[] c, bool mudo)
    {
        if (!Activo || mudo || CitaManager.GalanEscribiendo)
        {
            if (hablando) { hablando = false; segmento.Clear(); Escuchando = ""; }
            return;
        }
        float suma = 0;
        for (int i = 0; i < c.Length; i++) suma += c[i] * c[i];
        float rms = Mathf.Sqrt(suma / c.Length);
        if (!hablando) pisoRuido = Mathf.Lerp(pisoRuido, Mathf.Min(rms, 0.05f), rms < pisoRuido ? 0.2f : 0.01f);
        bool voz = rms > Mathf.Max(0.01f, pisoRuido * 3.2f);
        var copia = (float[])c.Clone();
        if (!hablando)
        {
            previo.Enqueue(copia);
            while (previo.Count > 15) previo.Dequeue();
            if (voz && ++cuadrosVoz >= 3)
            {
                hablando = true; silencio = 0; segmento.Clear();
                foreach (var p in previo) segmento.AddRange(p);
                previo.Clear();
                Escuchando = "…"; Estado = "te escucho...";
            }
            else if (!voz) cuadrosVoz = 0;
            return;
        }
        segmento.AddRange(copia);
        if (voz) { silencio = 0; cuadrosVoz++; } else silencio++;
        if (silencio > 36 || segmento.Count > Voz.Frecuencia * 9)
        {
            hablando = false;
            int voces = cuadrosVoz; cuadrosVoz = 0;
            if (voces >= 10) StartCoroutine(Transcribir(segmento.ToArray()));
            else Escuchando = "";
            segmento.Clear();
        }
    }

    IEnumerator Transcribir(float[] muestras)
    {
        enviando++;
        Escuchando = "…"; Estado = "entendiendo...";
        // Normaliza el volumen y arma un WAV de 16 bits
        float pico = 0.001f;
        foreach (var m in muestras) pico = Mathf.Max(pico, Mathf.Abs(m));
        float g = Mathf.Min(0.85f / pico, 20f);
        var wav = Wav(muestras, g);
        var form = new List<IMultipartFormSection>
        {
            new MultipartFormFileSection("file", wav, "voz.wav", "audio/wav"),
            new MultipartFormDataSection("response_format", "json"),
            new MultipartFormDataSection("language", "es"),
            new MultipartFormDataSection("temperature", "0.0"),
            new MultipartFormDataSection("audio_ctx", ModeloElegido == "small" ? "768" : "512"),
        };
        // Pista para que reconozca mejor lo que hay en pantalla
        if (extra.Count > 0)
            form.Add(new MultipartFormDataSection("prompt", "Cita romántica en México. " + string.Join(". ", extra)));
        float t0 = Time.realtimeSinceStartup;
        using (var r = UnityWebRequest.Post($"http://127.0.0.1:{whisperPuerto}/inference", form))
        {
            r.timeout = 20;
            yield return r.SendWebRequest();
            enviando--;
            if (r.result != UnityWebRequest.Result.Success) { Anotar("Whisper falló: " + r.error); Escuchando = ""; Estado = "listo"; yield break; }
            string texto = "";
            try { texto = JsonUtility.FromJson<Respuesta>(r.downloadHandler.text).text; } catch { }
            texto = Limpiar(texto);
            Anotar($"Whisper oyó \"{texto}\" en {Time.realtimeSinceStartup - t0:0.00} s");
            if (string.IsNullOrEmpty(texto)) { Escuchando = ""; Estado = "listo"; yield break; }
            Oido(texto);
        }
    }

    // Quita lo que Whisper "alucina" con el ruido ([Música], "Gracias por ver", etc.)
    static readonly string[] Basura =
    {
        "gracias por ver", "suscribete", "subtitulos", "amara.org", "gracias por su atencion", "musica", "aplausos", "risas",
        "gracias.", "¡gracias!", "...",
    };

    static string Limpiar(string t)
    {
        if (string.IsNullOrEmpty(t)) return "";
        t = System.Text.RegularExpressions.Regex.Replace(t, @"\[[^\]]*\]|\([^\)]*\)|\*[^\*]*\*", " ").Trim();
        t = System.Text.RegularExpressions.Regex.Replace(t, @"\s+", " ");
        var n = Normalizar(t).Trim();
        if (n.Length < 2) return "";
        foreach (var b in Basura) if (n == Normalizar(b).Trim() || (n.Length < 30 && n.Contains(Normalizar(b).Trim()) && b.Length > 8)) return "";
        return t;
    }

    static byte[] Wav(float[] m, float g)
    {
        int n = m.Length, bytes = n * 2;
        var w = new System.IO.MemoryStream(44 + bytes);
        var b = new System.IO.BinaryWriter(w);
        b.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); b.Write(36 + bytes);
        b.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); b.Write(16); b.Write((short)1); b.Write((short)1);
        b.Write(Voz.Frecuencia); b.Write(Voz.Frecuencia * 2); b.Write((short)2); b.Write((short)16);
        b.Write(System.Text.Encoding.ASCII.GetBytes("data")); b.Write(bytes);
        for (int i = 0; i < n; i++) b.Write((short)(Mathf.Clamp(m[i] * g, -1f, 1f) * 32000));
        b.Flush();
        return w.ToArray();
    }
}
