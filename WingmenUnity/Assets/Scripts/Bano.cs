// Cosas que se pueden hacer en los baños (además de sentarse en el excusado):
// lavarse las manos (sale el chorro de agua), secárselas en el secador y jalarle al excusado.
// Lo usan el Galán (en su escapada al baño) y el equipo (Interaccion). Solo se ve en tu pantalla.
using System.Collections;
using UnityEngine;

public class Bano : MonoBehaviour
{
    static Bano yo;
    public static Bano I { get { if (!yo) yo = new GameObject("Baño (acciones)").AddComponent<Bano>(); return yo; } }

    // Mientras te lavas o te secas no te mueves (dura unos segundos)
    public static bool Ocupado { get; private set; }
    public static string Aviso { get; private set; } = "";
    public static float AvisoHasta { get; private set; }

    // ¿Hay algo del baño aquí cerca? Devuelve el texto de la acción y qué hacer
    public static bool Cerca(Vector3 pos, out string texto, out System.Action hacer)
    {
        texto = null; hacer = null;
        if (Ocupado) return false;
        for (int i = 0; i < Lugares.Lavabos.Length; i++)
        {
            var l = Lugares.Lavabos[i];
            if (Lugares.DistPlano(pos, l.parado) < 0.9f) { texto = "Lavarte las manos"; hacer = () => I.StartCoroutine(I.Lavar(l.parado, l.llave)); return true; }
        }
        for (int i = 0; i < Lugares.Secadores.Length; i++)
        {
            var s = Lugares.Secadores[i];
            if (Lugares.DistPlano(pos, s.parado) < 0.9f) { texto = "Secarte las manos"; hacer = () => I.StartCoroutine(I.Secar(s.parado, s.aparato)); return true; }
        }
        return false;
    }

    public static void Jalarle()
    {
        I.Descarga();
        Decir("*FUUUSH*  Le jalaste.");
    }

    static void Decir(string t) { Aviso = t; AvisoHasta = Time.time + 2.5f; }

    JugadorFPS Jugador => Red.I ? Red.I.jugador : null;

    IEnumerator Lavar(Vector3 parado, Vector3 llave)
    {
        var j = Jugador; if (!j) yield break;
        Ocupado = true;
        var mira = llave - parado; mira.y = 0;
        j.Teletransportar(parado + Vector3.up * 0.1f, Quaternion.LookRotation(mira));
        bool antes = j.enabled; j.enabled = false;
        // Mirar hacia la llave
        var rot0 = j.camara.rotation;
        var rot1 = Quaternion.LookRotation(llave + Vector3.down * 0.1f - j.camara.position);
        // El chorro: un cilindro de agua que cae de la llave
        var chorro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(chorro.GetComponent<Collider>());
        chorro.name = "Chorro de agua";
        chorro.GetComponent<Renderer>().material = Munecos.Toon(new Color(0.55f, 0.8f, 1f), 0.6f, 0.6f);
        chorro.transform.position = llave + Vector3.down * 0.07f;
        chorro.transform.localScale = new Vector3(0.025f, 0.07f, 0.025f);
        Agua(2.2f);
        float t = 0;
        while (t < 2.3f)
        {
            t += Time.deltaTime;
            j.camara.rotation = Quaternion.Slerp(rot0, rot1, Mathf.SmoothStep(0, 1, Mathf.Min(1, t / 0.35f)));
            chorro.transform.localScale = new Vector3(0.025f + Mathf.Sin(t * 40f) * 0.003f, 0.07f, 0.025f);
            yield return null;
        }
        Destroy(chorro);
        j.camara.rotation = rot0;
        j.enabled = antes || j.enabled;
        Ocupado = false;
        Decir("Manos limpias. ¡Así sí!");
    }

    IEnumerator Secar(Vector3 parado, Vector3 aparato)
    {
        var j = Jugador; if (!j) yield break;
        Ocupado = true;
        var mira = aparato - parado; mira.y = 0;
        j.Teletransportar(parado + Vector3.up * 0.1f, Quaternion.LookRotation(mira));
        bool antes = j.enabled; j.enabled = false;
        Secador(1.8f);
        float t = 0;
        while (t < 1.9f) { t += Time.deltaTime; Temblor.Temblar(0.004f, 0.05f); yield return null; }
        j.enabled = antes || j.enabled;
        Ocupado = false;
        Decir("Manos secas (más o menos).");
    }

    // ================= SONIDOS (hechos con código, como todos los demás) =================
    AudioSource fuente;
    AudioClip agua, secador, descarga;

    void Awake()
    {
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.spatialBlend = 0;
        var r = new System.Random(11); float f = 0, g = 0;
        agua = Clip("agua", 2.3f, t =>
        {
            f = Mathf.Lerp(f, (float)(r.NextDouble() * 2 - 1), 0.35f);                  // siseo
            g = Mathf.Lerp(g, (float)(r.NextDouble() * 2 - 1), 0.04f);                  // gorgoteo grave
            return (f * 0.5f + g * 1.2f * (0.6f + 0.4f * Mathf.Sin(t * 37f))) * Borde(t, 2.3f, 0.08f);
        });
        float h = 0;
        secador = Clip("secador", 1.9f, t =>
        {
            h = Mathf.Lerp(h, (float)(r.NextDouble() * 2 - 1), 0.12f);
            return (h * 0.9f + Mathf.Sin(t * 2 * Mathf.PI * 120f) * 0.15f) * Borde(t, 1.9f, 0.15f);
        });
        float k = 0;
        descarga = Clip("descarga", 1.8f, t =>
        {
            float a = Mathf.Lerp(0.5f, 0.03f, t / 1.8f);                                // de ruido fuerte a remolino
            k = Mathf.Lerp(k, (float)(r.NextDouble() * 2 - 1), a);
            return k * 1.4f * (0.7f + 0.3f * Mathf.Sin(t * 22f)) * Borde(t, 1.8f, 0.03f);
        });
    }

    void Agua(float s) => Tocar(agua);
    void Secador(float s) => Tocar(secador);
    void Descarga() => Tocar(descarga);
    public void SonarDescarga() => Tocar(descarga);
    public void SonarSecador() => Tocar(secador);
    public void SonarAgua() => Tocar(agua);
    void Tocar(AudioClip c) { fuente.clip = c; fuente.volume = 0.55f * Config.Efectos; fuente.Play(); }

    static float Borde(float t, float d, float a) => Mathf.Clamp01(t / a) * Mathf.Clamp01((d - t) / 0.25f);

    static AudioClip Clip(string nombre, float dur, System.Func<float, float> f)
    {
        const int hz = 44100;
        int n = Mathf.CeilToInt(dur * hz);
        var datos = new float[n];
        for (int i = 0; i < n; i++) datos[i] = Mathf.Clamp(f(i / (float)hz) * 0.5f, -1f, 1f);
        var c = AudioClip.Create(nombre, n, 1, hz, false);
        c.SetData(datos, 0);
        return c;
    }

    // El aviso chiquito al centro ("Manos limpias")
    void OnGUI()
    {
        if (Time.time > AvisoHasta || string.IsNullOrEmpty(Aviso)) return;
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala;
        float w = Estilo.Ancho(Aviso, 16, true) + 28;
        Estilo.Etiqueta(W / 2 - w / 2, 720 / 2 + 90, Aviso, Estilo.Turquesa, Estilo.Crema, 16);
    }
}
