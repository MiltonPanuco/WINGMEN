// Ella con IA: cuando el jugador dice algo que no es una de las opciones (o platica libremente),
// Claude contesta en personaje y califica lo que dijiste. Sin clave, el juego usa sus reacciones de siempre.
// La clave la pega el jugador en Configuración (F1) o viene de la variable de entorno ANTHROPIC_API_KEY.
// Unity no puede cargar el SDK oficial de C# (.NET 8), así que esto habla con la API por HTTP directo.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class IaCita
{
    public const string ClaveIa = "wingmen_clave_ia";
    const string Url = "https://api.anthropic.com/v1/messages";
    const string Modelo = "claude-opus-5-5";

    public class Resultado { public string respuesta; public TipoResp tipo; public int sospecha; }

    static readonly List<(string rol, string texto)> historia = new List<(string, string)>();
    static bool sinRespaldo;          // si la API rechaza 'fallbacks', ya no se manda

    public static string Clave
    {
        get
        {
            var k = PlayerPrefs.GetString(ClaveIa, "");
            if (string.IsNullOrWhiteSpace(k)) k = System.Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") ?? "";
            return k.Trim();
        }
    }
    public static bool Activa => (Clave.Length > 20 || HayServidor) && PlayerPrefs.GetInt("wingmen_ia_on", 1) == 1;

    // Servidor intermedio opcional (ver la carpeta ServidorIA del repo): el juego le manda la petición sin clave
    // y el servidor la reenvía a Anthropic con la clave del dueño, con límite de gasto. Se configura con la
    // variable WINGMEN_IA_URL o con StreamingAssets/servidor_ia.txt. Vacío = no se usa.
    static string servidor;
    public static string Servidor
    {
        get
        {
            if (servidor != null) return servidor;
            servidor = (System.Environment.GetEnvironmentVariable("WINGMEN_IA_URL") ?? "").Trim();
            var archivo = System.IO.Path.Combine(Application.streamingAssetsPath, "servidor_ia.txt");
            if (servidor == "" && System.IO.File.Exists(archivo))
                foreach (var l in System.IO.File.ReadAllLines(archivo))
                    if (l.Trim().StartsWith("http")) { servidor = l.Trim().TrimEnd('/'); break; }
            return servidor;
        }
    }
    public static bool HayServidor => Servidor.Length > 0;
    // Identificador anónimo de esta instalación (para que el servidor reparta el límite por jugador)
    public static string Instalacion
    {
        get
        {
            var id = PlayerPrefs.GetString("wingmen_instalacion", "");
            if (id == "") { id = System.Guid.NewGuid().ToString("N"); PlayerPrefs.SetString("wingmen_instalacion", id); }
            return id;
        }
    }
    public static bool ClaveGuardada => PlayerPrefs.GetString(ClaveIa, "").Trim().Length > 20;
    public static bool ClaveDeEntorno => !ClaveGuardada && (System.Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") ?? "").Length > 20;

    public static void NuevaCita() => historia.Clear();

    // Lo que ella dijo (preguntas, pláticas) también entra a la historia para que la IA tenga contexto.
    public static void Anotar(string rol, string texto)
    {
        if (string.IsNullOrWhiteSpace(texto) || texto == "…") return;
        if (historia.Count > 0 && historia[historia.Count - 1].texto == texto) return;
        historia.Add((rol, texto));
        while (historia.Count > 24) historia.RemoveAt(0);
    }

    static string Sistema(Personaje pj, Dictionary<string, string> exp, string momento)
    {
        var sb = new StringBuilder();
        sb.Append($"Eres {pj.nombre}, en una cita a ciegas en un restaurante, dentro de un videojuego de comedia mexicano. ");
        sb.Append($"Cómo eres: {pj.descripcion}. ");
        if (pj.sarcastica) sb.Append("Eres sarcástica y te chocan las modas. ");
        if (pj.amaAnimales) sb.Append("Amas a los animales. ");
        sb.Append("\nTu expediente (no lo recites, solo úsalo para reaccionar con coherencia):\n");
        if (exp != null) foreach (var kv in exp) sb.Append($"- {kv.Key}: {kv.Value}\n");
        sb.Append("\nEl jugador es tu cita (un hombre algo torpe). Habla español mexicano casual. ");
        sb.Append("Contesta en UNA o DOS frases cortas (máximo 25 palabras), natural, con humor y en personaje. Sin acotaciones ni emojis. ");
        sb.Append("Nunca digas que eres una IA ni hables del juego.\n");
        sb.Append("Además califica lo último que dijo él con 'tipo':\n");
        sb.Append("- Acertada: conecta contigo, toca algo que te gusta o te hace sentir escuchada.\n");
        sb.Append("- Graciosa: te hizo reír de verdad.\n");
        sb.Append("- Cursi: halago o romanticismo exagerado.\n");
        sb.Append("- Neutral: plática normal, ni fu ni fa.\n");
        sb.Append("- Fallida: torpe, aburrido, monosílabos o fuera de lugar.\n");
        sb.Append("- Trampa: menciona algo que odias, a su ex, es grosero, o delata que alguien le ayuda (audífono, camioneta, su equipo).\n");
        sb.Append("'sospecha' es de 0 a 20: qué tanto te hace pensar que alguien le está dictando lo que dice (0 casi siempre).\n");
        if (!string.IsNullOrEmpty(momento)) sb.Append("\nMomento actual: ").Append(momento);
        return sb.ToString();
    }

    // Pide la respuesta de ella. 'fin' recibe null si no hay clave, falla la red o tarda demasiado.
    public static IEnumerator Responder(Personaje pj, Dictionary<string, string> exp, string momento, string dicho, System.Action<Resultado> fin)
    {
        if (!Activa) { fin(null); yield break; }
        Anotar("user", dicho);

        for (int intento = 0; intento < 2; intento++)
        {
            string cuerpo = Cuerpo(Sistema(pj, exp, momento));
            bool porServidor = Clave.Length <= 20 && HayServidor;   // la clave propia del jugador tiene prioridad
            using (var req = new UnityWebRequest(porServidor ? Servidor + "/v1/messages" : Url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpo));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = 15;
                req.SetRequestHeader("content-type", "application/json");
                if (porServidor) req.SetRequestHeader("x-wingmen-jugador", Instalacion);
                else req.SetRequestHeader("x-api-key", Clave);
                req.SetRequestHeader("anthropic-version", "2026-10-21");
                if (!sinRespaldo) req.SetRequestHeader("anthropic-beta", "server-side-fallback-2026-07-01");
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    var txt = req.downloadHandler?.text ?? "";
                    Debug.LogWarning($"WINGMEN-IA: {req.responseCode} {req.error} {Recortar(txt, 300)}");
                    // Si lo que molestó fue el parámetro de respaldo, se intenta una vez sin él
                    if (req.responseCode == 400 && !sinRespaldo && txt.Contains("fallback")) { sinRespaldo = true; continue; }
                    fin(null); yield break;
                }

                var r = Interpretar(req.downloadHandler.text);
                if (r != null) Anotar("assistant", r.respuesta);
                fin(r);
                yield break;
            }
        }
        fin(null);
    }

    static string Cuerpo(string sistema)
    {
        var sb = new StringBuilder("{");
        sb.Append("\"model\":\"").Append(Modelo).Append("\",\"max_tokens\":2048,");
        sb.Append("\"output_config\":{\"effort\":\"low\",\"format\":{\"type\":\"json_schema\",\"schema\":{");
        sb.Append("\"type\":\"object\",\"additionalProperties\":false,\"required\":[\"respuesta\",\"tipo\",\"sospecha\"],\"properties\":{");
        sb.Append("\"respuesta\":{\"type\":\"string\"},");
        sb.Append("\"tipo\":{\"type\":\"string\",\"enum\":[\"Acertada\",\"Fallida\",\"Neutral\",\"Graciosa\",\"Trampa\",\"Cursi\"]},");
        sb.Append("\"sospecha\":{\"type\":\"integer\"}}}}},");
        if (!sinRespaldo) sb.Append("\"fallbacks\":\"default\",");
        sb.Append("\"system\":").Append(Json(sistema)).Append(",\"messages\":[");

        // La API pide alternar user/assistant empezando por user: se juntan los seguidos del mismo rol.
        var turnos = new List<(string rol, string texto)>();
        foreach (var h in historia)
        {
            if (turnos.Count == 0 && h.rol != "user") { turnos.Add(("user", "(Empieza la cita)")); }
            if (turnos.Count > 0 && turnos[turnos.Count - 1].rol == h.rol)
                turnos[turnos.Count - 1] = (h.rol, turnos[turnos.Count - 1].texto + "\n" + h.texto);
            else turnos.Add(h);
        }
        for (int i = 0; i < turnos.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append("{\"role\":\"").Append(turnos[i].rol).Append("\",\"content\":").Append(Json(turnos[i].texto)).Append('}');
        }
        sb.Append("]}");
        return sb.ToString();
    }

    static Resultado Interpretar(string json)
    {
        try
        {
            var raiz = MiniJson.Leer(json) as Dictionary<string, object>;
            if (raiz == null) return null;
            if (raiz.TryGetValue("stop_reason", out var sr) && (sr as string) == "refusal") return null;
            if (!(raiz.TryGetValue("content", out var c) && c is List<object> bloques)) return null;
            foreach (var b in bloques)
            {
                if (!(b is Dictionary<string, object> blo) || (blo.TryGetValue("type", out var t) ? t as string : null) != "text") continue;
                var datos = MiniJson.Leer(blo["text"] as string) as Dictionary<string, object>;
                if (datos == null) continue;
                var res = new Resultado { respuesta = (datos.TryGetValue("respuesta", out var rr) ? rr as string : "") ?? "" };
                if (!(datos.TryGetValue("tipo", out var tp) && System.Enum.TryParse(tp as string, out res.tipo))) res.tipo = TipoResp.Neutral;
                if (datos.TryGetValue("sospecha", out var so) && so is double d) res.sospecha = Mathf.Clamp((int)d, 0, 20);
                if (res.respuesta.Trim().Length == 0) return null;
                return res;
            }
        }
        catch (System.Exception e) { Debug.LogWarning("WINGMEN-IA: no entendí la respuesta: " + e.Message); }
        return null;
    }

    static string Recortar(string s, int n) => s.Length > n ? s.Substring(0, n) : s;

    public static string Json(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (char ch in s)
        {
            switch (ch)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4"));
                    else sb.Append(ch);
                    break;
            }
        }
        return sb.Append('"').ToString();
    }
}

// Lector de JSON mínimo: objetos -> Dictionary, arreglos -> List, números -> double.
public static class MiniJson
{
    public static object Leer(string s)
    {
        if (string.IsNullOrEmpty(s)) return null;
        int i = 0;
        return Valor(s, ref i);
    }

    static void Espacios(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

    static object Valor(string s, ref int i)
    {
        Espacios(s, ref i);
        if (i >= s.Length) return null;
        char c = s[i];
        if (c == '{')
        {
            var d = new Dictionary<string, object>(); i++;
            while (true)
            {
                Espacios(s, ref i);
                if (s[i] == '}') { i++; return d; }
                string k = Cadena(s, ref i);
                Espacios(s, ref i); i++;          // ':'
                d[k] = Valor(s, ref i);
                Espacios(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; return d;                    // '}'
            }
        }
        if (c == '[')
        {
            var l = new List<object>(); i++;
            while (true)
            {
                Espacios(s, ref i);
                if (s[i] == ']') { i++; return l; }
                l.Add(Valor(s, ref i));
                Espacios(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; return l;
            }
        }
        if (c == '"') return Cadena(s, ref i);
        if (s.Length - i >= 4 && s.Substring(i, 4) == "true") { i += 4; return true; }
        if (s.Length - i >= 5 && s.Substring(i, 5) == "false") { i += 5; return false; }
        if (s.Length - i >= 4 && s.Substring(i, 4) == "null") { i += 4; return null; }
        int ini = i;
        while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        double.TryParse(s.Substring(ini, i - ini), NumberStyles.Float, CultureInfo.InvariantCulture, out double v);
        return v;
    }

    static string Cadena(string s, ref int i)
    {
        var sb = new StringBuilder();
        i++;                                      // '"'
        while (i < s.Length)
        {
            char c = s[i++];
            if (c == '"') break;
            if (c != '\\') { sb.Append(c); continue; }
            char e = s[i++];
            switch (e)
            {
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case 'b': sb.Append('\b'); break;
                case 'f': sb.Append('\f'); break;
                case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                default: sb.Append(e); break;
            }
        }
        return sb.ToString();
    }
}
