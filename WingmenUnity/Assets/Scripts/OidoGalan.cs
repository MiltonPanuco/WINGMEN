// El Galán le puede contestar a su cita con su voz. Usa el reconocimiento de voz de Windows:
//   · Dictado (lo que digas, en el idioma de Windows). Necesita "Reconocimiento de voz en línea"
//     activado en Configuración > Privacidad > Voz.
//   · Si el dictado no está disponible, entiende frases fijas: "la uno", "la dos", "sí", "voy al baño",
//     "te cuento un chiste", y las respuestas que estén en pantalla.
// Lo que reconoce se lo pasa a CitaManager.Dicho(texto). V apaga el micrófono (también para esto).
using System.Collections.Generic;
using UnityEngine;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using UnityEngine.Windows.Speech;
#endif

public partial class OidoGalan : MonoBehaviour
{
    public static OidoGalan I;

    public System.Action<string> AlDecir;
    public string Escuchando { get; private set; } = "";      // lo que va entendiendo mientras hablas
    public string UltimoDicho { get; private set; } = ""; public float UltimoHasta { get; private set; }
    public bool Activo { get; private set; }
    public bool SoloFrases { get; private set; }               // sin dictado: solo frases fijas
    public string Problema { get; private set; } = "";
    public string Estado { get; private set; } = "";           // para mostrarlo en pantalla (diagnóstico)

    static readonly string[] FrasesBase =
    {
        "uno", "dos", "tres", "cuatro", "la uno", "la dos", "la tres", "la cuatro", "la primera", "la segunda", "la tercera", "la cuarta",
        "sí", "claro", "ajá", "órale", "qué padre", "en serio", "no manches",
        "voy al baño", "ahorita vengo", "ya regresé",
        "te cuento un chiste", "un chiste", "una adivinanza", "te cuento algo", "una anécdota", "salud", "brindemos",
        "qué bonita", "qué guapa", "me encanta tu sonrisa",
    };

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    DictationRecognizer dictado;
    KeywordRecognizer frases;
#endif
    readonly List<string> extra = new List<string>();
    float reintentar;

    void Awake() { I = this; }

    // ================= RECONOCEDOR SIN INTERNET (StreamingAssets/oido.ps1) =================
    // El de escritorio de Windows (System.Speech). Corre en un proceso aparte y nos manda lo que oye.
    System.Diagnostics.Process proceso;
    readonly System.Collections.Concurrent.ConcurrentQueue<string> lineas = new System.Collections.Concurrent.ConcurrentQueue<string>();
    bool externoListo, externoFallo;
    float ultimoResultado;
    string bitacora;

    // Audio para el reconocedor: el mismo micro del chat, con el volumen ajustado (así no depende del micro de Windows)
    System.Net.Sockets.TcpClient tubo;
    System.Net.Sockets.NetworkStream tuboFlujo;
    int puertoPendiente; float puertoHasta;
    float ganancia = 3f, picoLento = 0.05f;
    byte[] pcm = new byte[Voz.Cuadro * 2];

    void Conectar(int puerto)
    {
        try
        {
            tubo = new System.Net.Sockets.TcpClient { NoDelay = true };
            tubo.Connect(System.Net.IPAddress.Loopback, puerto);
            tuboFlujo = tubo.GetStream();
            Voz.AlCuadro += AlCuadro;
            Anotar("le mando al reconocedor el audio del micro del juego");
        }
        catch (System.Exception e) { Anotar("no pude conectar el audio: " + e.Message); tubo = null; tuboFlujo = null; }
    }

    void AlCuadro(float[] c, bool mudo)
    {
        if (tuboFlujo == null) return;
        // Control automático de volumen: sube los micros bajitos sin saturar
        float pico = 0;
        for (int i = 0; i < c.Length; i++) pico = Mathf.Max(pico, Mathf.Abs(c[i]));
        picoLento = pico > picoLento ? Mathf.Lerp(picoLento, pico, 0.3f) : Mathf.Lerp(picoLento, pico, 0.004f);
        float objetivo = Mathf.Clamp(0.5f / Mathf.Max(picoLento, 0.01f), 1f, 12f);
        ganancia = Mathf.Lerp(ganancia, objetivo, 0.05f);
        for (int i = 0; i < c.Length; i++)
        {
            float v = mudo ? 0 : Mathf.Clamp(c[i] * ganancia, -1f, 1f);
            short m = (short)(v * 32000);
            pcm[i * 2] = (byte)(m & 0xff); pcm[i * 2 + 1] = (byte)((m >> 8) & 0xff);
        }
        try { tuboFlujo.Write(pcm, 0, c.Length * 2); }
        catch { Voz.AlCuadro -= AlCuadro; tuboFlujo = null; Anotar("se cortó el audio al reconocedor"); }
    }

    void Start()
    {
        bitacora = System.IO.Path.Combine(Application.persistentDataPath, "oido.log");
        try { System.IO.File.WriteAllText(bitacora, "Oído del Galán " + System.DateTime.Now + "\n"); } catch { }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (!ArrancarWhisper()) ArrancarExterno();
#endif
    }

    void Anotar(string s)
    {
        Debug.Log("WINGMEN-OIDO: " + s);
        try { System.IO.File.AppendAllText(bitacora, System.DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); } catch { }
    }

    void ArrancarExterno()
    {
        try
        {
            var script = System.IO.Path.Combine(Application.streamingAssetsPath, "oido.ps1");
            if (!System.IO.File.Exists(script)) { externoFallo = true; Anotar("no encuentro " + script); return; }
            var info = new System.Diagnostics.ProcessStartInfo("powershell.exe",
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\"")
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardInput = true, RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
            };
            proceso = new System.Diagnostics.Process { StartInfo = info, EnableRaisingEvents = true };
            proceso.OutputDataReceived += (o, a) => { if (a.Data != null) lineas.Enqueue(a.Data); };
            proceso.ErrorDataReceived += (o, a) => { if (!string.IsNullOrWhiteSpace(a.Data)) lineas.Enqueue("ERROR " + a.Data); };
            proceso.Exited += (o, a) => lineas.Enqueue("TERMINO");
            proceso.Start();
            proceso.BeginOutputReadLine();
            proceso.BeginErrorReadLine();
            Estado = "preparando el oído...";
            Anotar("arrancando el reconocedor sin internet");
        }
        catch (System.Exception e) { externoFallo = true; Anotar("no pude arrancar el reconocedor: " + e.Message); }
    }

    void Mandar(string linea)
    {
        try { if (proceso != null && !proceso.HasExited) { proceso.StandardInput.WriteLine(linea); proceso.StandardInput.Flush(); } } catch { }
    }

    void LeerExterno()
    {
        while (lineas.TryDequeue(out var l))
        {
            if (l.StartsWith("PUERTO "))
            {
                if (int.TryParse(l.Substring(7).Trim(), out var pto)) { puertoPendiente = pto; puertoHasta = Time.unscaledTime + 4.5f; }
            }
            else if (l.StartsWith("ENTRADA ") || l.StartsWith("ERRORSUAVE")) Anotar(l);
            else if (l.StartsWith("LISTO"))
            {
                externoListo = true; Estado = "listo"; Problema = "";
                Anotar("reconocedor listo (" + l.Substring(5).Trim() + ")");
                // Ya no hace falta el dictado de Windows (así no se oye doble)
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if (dictado != null) { try { if (dictado.Status == SpeechSystemStatus.Running) dictado.Stop(); dictado.Dispose(); } catch { } dictado = null; }
                if (frases != null) { try { if (frases.IsRunning) frases.Stop(); frases.Dispose(); } catch { } frases = null; }
#endif
                SoloFrases = false;
                MandarOpciones();
            }
            else if (l.StartsWith("OYENDO ")) { if (Activo) { Escuchando = l.Substring(7); Estado = "te estoy entendiendo..."; } }
            else if (l.StartsWith("TEXTO "))
            {
                var partes = l.Substring(6).Split('|');
                var t = partes[0];
                float conf = 0;
                if (partes.Length > 1) float.TryParse(partes[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out conf);
                bool deOpcion = partes.Length > 2 && partes[2] == "opcion";
                var alternas = partes.Length > 3 ? partes[3].Split('~') : new string[0];
                // Si hay respuestas en pantalla, se queda con la primera versión de lo oído que se parezca a una
                string elegido = t;
                if (extra.Count > 0 && Elegir(t, extra) < 0)
                    foreach (var a in alternas)
                        if (!string.IsNullOrWhiteSpace(a) && Elegir(a, extra) >= 0) { elegido = a; conf = Mathf.Max(conf, 0.3f); break; }
                Anotar($"oí \"{t}\" ({conf:0.00}{(deOpcion ? ", frase" : "")})" + (elegido != t ? $" → \"{elegido}\"" : "") + (Activo ? "" : " [no estás en la cita]"));
                if (Activo && (conf >= 0.12f || deOpcion || elegido != t)) Oido(elegido);
                else Escuchando = "";
            }
            else if (l.StartsWith("ERROR") || l == "TERMINO")
            {
                Anotar(l);
                if (!externoListo || l == "TERMINO")
                {
                    externoFallo = true; externoListo = false;
                    if (l.StartsWith("ERROR")) Problema = "Reconocimiento de voz: " + l.Substring(5).Trim();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    if (Activo && dictado == null && frases == null) { if (!SoloFrases) IniciarDictado(); else IniciarFrases(); }
#endif
                }
            }
        }
    }

    void MandarOpciones()
    {
        if (whisperListo) return;
        if (!externoListo) return;
        var todas = new List<string>(FrasesBase);
        todas.AddRange(extra);
        Mandar("OPCIONES " + string.Join("|", todas.ConvertAll(x => x.Replace("|", " "))));
    }

    public string Motor => whisperListo ? "Whisper (sin internet)" : externoListo ? "sin internet (Windows)" : SoloFrases ? "frases cortas" : "dictado de Windows";
    public string Bitacora => bitacora;

    // Empieza a escuchar (solo en la máquina del Galán, durante la cita).
    public void Encender()
    {
        if (Activo) return;
        Activo = true;
        Anotar("escuchando al Galán (" + Motor + ")");
        if (whisperListo || whisperArrancando) return;
        if (externoListo || (!externoFallo && proceso != null)) return;   // el reconocedor sin internet ya está (o casi)
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (!SoloFrases) IniciarDictado();
        else IniciarFrases();
#else
        Problema = "El reconocimiento de voz solo funciona en Windows.";
#endif
    }

    public void Apagar()
    {
        Activo = false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (dictado != null && dictado.Status == SpeechSystemStatus.Running) dictado.Stop();
        if (frases != null && frases.IsRunning) frases.Stop();
#endif
    }

    // Las respuestas que hay en pantalla (en modo de frases fijas se agregan para poder decirlas).
    public void Opciones(IEnumerable<string> textos)
    {
        extra.Clear();
        if (textos != null)
            foreach (var t in textos)
            {
                var corto = t.Trim().TrimEnd('.', '!', '?', '…');
                if (corto.Length > 2) extra.Add(corto);
            }
        MandarOpciones();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (SoloFrases && Activo && !externoListo) IniciarFrases();
#endif
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    void IniciarDictado()
    {
        try
        {
            dictado = new DictationRecognizer(ConfidenceLevel.Low, DictationTopicConstraint.Dictation)
            {
                InitialSilenceTimeoutSeconds = 30f, AutoSilenceTimeoutSeconds = 30f,
            };
            dictado.DictationHypothesis += t => { Escuchando = t; Estado = "te estoy entendiendo..."; };
            dictado.DictationResult += (t, c) => Oido(t);
            dictado.DictationComplete += causa =>
            {
                if (causa != DictationCompletionCause.Complete && causa != DictationCompletionCause.TimeoutExceeded
                    && causa != DictationCompletionCause.PauseLimitExceeded && causa != DictationCompletionCause.Canceled)
                    CambiarAFrases("Dictado no disponible (" + causa + ").");
                else reintentar = Time.unscaledTime + 0.3f;
                Debug.Log("WINGMEN-OIDO: dictado terminó (" + causa + ")");
            };
            dictado.DictationError += (error, h) => CambiarAFrases(error);
            dictado.Start();
            Estado = "listo";
            Debug.Log("WINGMEN-OIDO: dictado encendido (idioma de Windows)");
        }
        catch (System.Exception e) { CambiarAFrases(e.Message); }
    }

    void CambiarAFrases(string porque)
    {
        Debug.LogWarning("WINGMEN-OIDO: " + porque + " Uso frases fijas.");
        Problema = "Para decir cualquier cosa, activa \"Reconocimiento de voz en línea\" en Windows (Privacidad > Voz). Por ahora entiendo frases cortas.";
        SoloFrases = true;
        if (dictado != null) { try { dictado.Dispose(); } catch { } dictado = null; }
        if (Activo) IniciarFrases();
    }

    void IniciarFrases()
    {
        try
        {
            if (frases != null) { if (frases.IsRunning) frases.Stop(); frases.Dispose(); }
            if (PhraseRecognitionSystem.Status != SpeechSystemStatus.Running) PhraseRecognitionSystem.Restart();
            var lista = new List<string>(FrasesBase);
            foreach (var e in extra) if (!lista.Contains(e)) lista.Add(e);
            frases = new KeywordRecognizer(lista.ToArray(), ConfidenceLevel.Low);
            frases.OnPhraseRecognized += a => Oido(a.text);
            frases.Start();
        }
        catch (System.Exception e)
        {
            Problema = "No se pudo usar el reconocimiento de voz de Windows: " + e.Message;
            Debug.LogWarning("WINGMEN-OIDO: " + e);
            frases = null;
        }
    }
#endif

    void Oido(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return;
        if (Voz.I && Voz.I.Silenciado) return;
        if (Time.unscaledTime - ultimoResultado < 0.4f && texto == UltimoDicho) return;
        ultimoResultado = Time.unscaledTime;
        Escuchando = ""; Estado = "listo";
        UltimoDicho = texto; UltimoHasta = Time.time + 3f;
        Debug.Log("WINGMEN-OIDO: \"" + texto + "\"");
        AlDecir?.Invoke(texto);
    }

    void Update()
    {
        LeerExterno();
        ActualizarWhisper();
        if (puertoPendiente > 0)
        {
            if (Voz.I && Voz.I.EstadoActual == Voz.Estado.Lista) { Conectar(puertoPendiente); puertoPendiente = 0; }
            else if (Time.unscaledTime > puertoHasta) { puertoPendiente = 0; Anotar("sin micro del juego: el reconocedor usa el micro de Windows"); }
        }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        // El dictado se detiene solo después de un rato: lo volvemos a prender
        if (Activo && !externoListo && dictado != null && dictado.Status == SpeechSystemStatus.Stopped && Time.unscaledTime > reintentar)
        {
            reintentar = Time.unscaledTime + 2f;
            try { dictado.Start(); } catch { }
        }
#endif
    }

    void OnDestroy()
    {
        ApagarWhisper();
        Voz.AlCuadro -= AlCuadro;
        try { tubo?.Close(); } catch { }
        Mandar("SALIR");
        try { if (proceso != null && !proceso.HasExited) proceso.Kill(); } catch { }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try { dictado?.Dispose(); frases?.Dispose(); } catch { }
#endif
    }

    // ================= ENTENDER =================
    // Quita acentos, signos y mayúsculas.
    public static string Normalizar(string s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char ch in s.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD))
        {
            var cat = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
        }
        return " " + string.Join(" ", sb.ToString().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)) + " ";
    }

    public static bool Tiene(string normal, params string[] palabras)
    {
        foreach (var p in palabras) if (normal.Contains(" " + p + " ") || (p.Contains(" ") && normal.Contains(p))) return true;
        return false;
    }

    static readonly HashSet<string> Vacias = new HashSet<string>
    {
        "el", "la", "los", "las", "un", "una", "unos", "unas", "de", "del", "que", "y", "a", "en", "me", "te", "se", "lo", "le",
        "mi", "tu", "su", "es", "por", "con", "para", "al", "yo", "pero", "muy", "mas", "ya", "no", "si", "eso", "esto", "o",
    };

    static readonly string[][] Numeros =
    {
        new[] { "uno", "1", "primera", "primero", "la uno" }, new[] { "dos", "2", "segunda", "segundo", "la dos" },
        new[] { "tres", "3", "tercera", "tercero", "la tres" }, new[] { "cuatro", "4", "cuarta", "cuarto", "la cuatro" },
        new[] { "cinco", "5", "quinta", "quinto" },
    };

    // ¿Dijo un número ("la dos", "la primera", "3")? -1 si no.
    public static int Numero(string dicho, int cuantas)
    {
        var n = Normalizar(dicho);
        if (n.Trim().Split(' ').Length > 4) return -1;
        for (int i = 0; i < cuantas && i < Numeros.Length; i++)
            if (Tiene(n, Numeros[i])) return i;
        return -1;
    }

    // Dos palabras se parecen si empiezan igual o si casi no hay que cambiarles letras (el reconocedor se equivoca en una o dos)
    static bool Parecida(string a, string b)
    {
        if (a.Length > 4 && b.Length > 4 && a.Substring(0, 4) == b.Substring(0, 4)) return true;
        int n = a.Length, m = b.Length;
        if (Mathf.Abs(n - m) > 2) return false;
        var d = new int[n + 1, m + 1];
        for (int i = 0; i <= n; i++) d[i, 0] = i;
        for (int j = 0; j <= m; j++) d[0, j] = j;
        for (int i = 1; i <= n; i++)
            for (int j = 1; j <= m; j++)
                d[i, j] = Mathf.Min(Mathf.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[n, m] <= (Mathf.Max(n, m) >= 7 ? 2 : 1);
    }

    // ¿Cuál de las opciones dijo? -1 si no se parece a ninguna.
    public static int Elegir(string dicho, IList<string> opciones)
    {
        int num = Numero(dicho, opciones.Count);
        if (num >= 0) return num;
        var n = Normalizar(dicho);
        var palabras = n.Trim().Split(' ');

        var dichas = new HashSet<string>(palabras);
        int mejor = -1; float mejorPuntos = 0, segundo = 0;
        for (int i = 0; i < opciones.Count; i++)
        {
            var claves = new List<string>();
            foreach (var w in Normalizar(opciones[i]).Trim().Split(' ')) if (w.Length > 2 && !Vacias.Contains(w)) claves.Add(w);
            if (claves.Count == 0) continue;
            int iguales = 0;
            foreach (var w in claves)
                if (dichas.Contains(w) || (w.Length > 3 && System.Linq.Enumerable.Any(dichas, d => d.Length > 3 && Parecida(d, w)))) iguales++;
            float puntos = iguales / (float)claves.Count + iguales * 0.05f;
            if (puntos > mejorPuntos) { segundo = mejorPuntos; mejorPuntos = puntos; mejor = i; }
            else if (puntos > segundo) segundo = puntos;
        }
        return mejorPuntos >= 0.25f && mejorPuntos - segundo > 0.01f ? mejor : -1;
    }
}
