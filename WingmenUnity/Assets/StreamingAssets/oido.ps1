# Reconocimiento de voz en español sin internet (el de Windows de escritorio).
# El juego lo arranca escondido y lee lo que imprime:  LISTO <idioma> · OYENDO <texto> · TEXTO <texto>|<confianza> · ERROR <motivo>
# Si el juego se conecta al PUERTO que imprime, oye el audio que le manda (16 kHz, 16 bits, mono): el mismo micrófono del chat.
# Por la entrada recibe:  OPCIONES a|b|c  (frases que conviene reconocer mejor)  ·  SALIR
param([string]$archivo = "")
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::InputEncoding = [System.Text.Encoding]::UTF8
try { Add-Type -AssemblyName System.Speech } catch { "ERROR no hay System.Speech"; exit }
Add-Type -ReferencedAssemblies System.Speech -TypeDefinition @"
using System;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.AudioFormat;
using System.IO;
using System.Net;
using System.Net.Sockets;

// El reconocedor necesita un flujo que llene siempre lo que pide (si no, cree que se acabó el audio)
public class Tubo : Stream
{
    readonly Stream s;
    public Tubo(Stream s) { this.s = s; }
    public override bool CanRead { get { return true; } }
    public override bool CanSeek { get { return false; } }
    public override bool CanWrite { get { return false; } }
    public override long Length { get { return -1; } }
    public override long Position { get { return 0; } set { } }
    public override void Flush() { }
    public override long Seek(long o, SeekOrigin r) { return 0; }
    public override void SetLength(long v) { }
    public override void Write(byte[] b, int o, int c) { }
    public override int Read(byte[] b, int o, int c)
    {
        int total = 0;
        while (total < c)
        {
            int n = 0;
            try { n = s.Read(b, o + total, c - total); } catch { n = 0; }
            if (n <= 0) { Array.Clear(b, o + total, c - total); return c; }
            total += n;
        }
        return total;
    }
}

public static class Oido
{
    static SpeechRecognitionEngine e;
    static Grammar opciones;
    static readonly object candado = new object();
    static void Decir(string s) { lock (candado) { Console.Out.WriteLine(s); Console.Out.Flush(); } }

    public static void Correr(string archivo)
    {
        var info = SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == "es");
        if (info == null) { Decir("ERROR no hay reconocedor de voz en español instalado en Windows"); return; }
        e = new SpeechRecognitionEngine(info);
        var dictado = new DictationGrammar(); dictado.Weight = 0.6f;
        e.LoadGrammar(dictado);
        e.SpeechHypothesized += (s, a) => Decir("OYENDO " + a.Result.Text);
        e.SpeechRecognized += (s, a) =>
        {
            var alt = string.Join("~", a.Result.Alternates.Take(6).Select(x => x.Text.Replace("|", " ").Replace("~", " ")).ToArray());
            Decir("TEXTO " + a.Result.Text.Replace("|", " ") + "|" + a.Result.Confidence.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                  + "|" + (a.Result.Grammar != null && a.Result.Grammar == opciones ? "opcion" : "dictado") + "|" + alt);
        };
        e.MaxAlternates = 6;
        try { e.EndSilenceTimeout = TimeSpan.FromSeconds(0.5); e.EndSilenceTimeoutAmbiguous = TimeSpan.FromSeconds(0.7); } catch { }
        if (archivo.Length > 0)
        {
            e.SetInputToWaveFile(archivo);
            Decir("LISTO " + info.Culture.Name);
            try { while (e.Recognize() != null) { } } catch { }
            return;
        }
        // Primero intenta oír el audio que manda el juego (el mismo micro del chat, con el volumen ajustado)
        bool conJuego = false;
        try
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            Decir("PUERTO " + ((IPEndPoint)l.LocalEndpoint).Port);
            var limite = DateTime.Now.AddSeconds(5);
            while (DateTime.Now < limite && !l.Pending()) System.Threading.Thread.Sleep(50);
            if (l.Pending())
            {
                var c = l.AcceptTcpClient();
                c.NoDelay = true;
                e.SetInputToAudioStream(new Tubo(c.GetStream()), new SpeechAudioFormatInfo(16000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
                conJuego = true;
            }
            l.Stop();
        }
        catch (Exception ex) { Decir("ERRORSUAVE " + ex.Message); }
        if (!conJuego)
        {
            try { e.SetInputToDefaultAudioDevice(); }
            catch (Exception ex) { Decir("ERROR no encuentro el micrófono de Windows: " + ex.Message); return; }
        }
        Decir("ENTRADA " + (conJuego ? "juego" : "windows"));
        e.RecognizeAsync(RecognizeMode.Multiple);
        Decir("LISTO " + info.Culture.Name);
        string linea;
        while ((linea = Console.In.ReadLine()) != null)
        {
            if (linea == "SALIR") break;
            if (linea.StartsWith("OPCIONES"))
            {
                var frases = linea.Substring(8).Trim().Split('|').Where(f => f.Trim().Length > 1).Select(f => f.Trim()).ToArray();
                e.RequestRecognizerUpdate();
                if (opciones != null) { e.UnloadGrammar(opciones); opciones = null; }
                if (frases.Length > 0)
                {
                    var gb = new GrammarBuilder(new Choices(frases)); gb.Culture = info.Culture;
                    opciones = new Grammar(gb); opciones.Weight = 1f;
                    e.LoadGrammar(opciones);
                }
            }
        }
        e.RecognizeAsyncCancel();
    }
}
"@
[Oido]::Correr($archivo)
