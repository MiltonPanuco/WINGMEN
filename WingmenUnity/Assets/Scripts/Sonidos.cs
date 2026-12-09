// Sonidos generados por código (sin archivos de audio): la "voz" de ella con blips,
// campanita de acierto, zumbido de red flag, vibración del celular, pop del menú.
using UnityEngine;

public class Sonidos : MonoBehaviour
{
    public static Sonidos I { get; private set; }

    AudioSource[] fuentes;
    int siguiente;
    AudioClip blip, ding, buzzer, vibra, pop, risa, rayon, suspiro, plato, campanita;
    AudioClip[] vocales;   // a e i o u: la "voz" de ella balbuceando (formantes)
    const int Frecuencia = 44100;

    void Awake()
    {
        I = this;
        fuentes = new AudioSource[8];
        for (int i = 0; i < fuentes.Length; i++)
        {
            fuentes[i] = gameObject.AddComponent<AudioSource>();
            fuentes[i].playOnAwake = false;
            fuentes[i].spatialBlend = 0f;
        }

        blip = Crear("blip", 0.06f, t => Onda(t, 520f) * Envolvente(t, 0.06f, 0.005f));
        ding = Crear("ding", 0.45f, t => Onda(t, t < 0.12f ? 880f : 1320f, true) * 0.6f * Envolvente(t, 0.45f, 0.005f));
        buzzer = Crear("buzzer", 0.45f, t => Cuadrada(t, 110f) * 0.35f * Envolvente(t, 0.45f, 0.01f));
        vibra = Crear("vibra", 0.5f, t => Cuadrada(t, 60f) * 0.25f * (Mathf.Sin(t * Mathf.PI * 2f * 8f) > 0 ? 1f : 0f));
        pop = Crear("pop", 0.1f, t => Onda(t, Mathf.Lerp(900f, 300f, t / 0.1f)) * Envolvente(t, 0.1f, 0.002f));
        risa = Crear("risa", 0.08f, t => Onda(t, 700f + Mathf.Sin(t * 300f) * 120f) * Envolvente(t, 0.08f, 0.004f));
        vocales = new[] { CrearVocal("a", 800, 1250), CrearVocal("e", 450, 1950), CrearVocal("i", 320, 2300), CrearVocal("o", 500, 850), CrearVocal("u", 340, 700) };
        // Rayón de tornamesa: ruido filtrado que sube y baja de tono (wika-wika)
        var rnd = new System.Random(7); float filtro = 0;
        rayon = Crear("rayon", 0.42f, t =>
        {
            float vel = Mathf.Sin(t * Mathf.PI * 2f * 4.8f);                       // va y viene
            float ruido = (float)(rnd.NextDouble() * 2 - 1);
            filtro = Mathf.Lerp(filtro, ruido, 0.08f + 0.5f * Mathf.Abs(vel));
            return (filtro * 1.6f + Onda(t, 180f + 260f * vel) * 0.35f * Mathf.Abs(vel)) * Envolvente(t, 0.42f, 0.01f);
        });
        // Suspiro: aire que baja
        var rnd2 = new System.Random(3); float f2 = 0;
        suspiro = Crear("suspiro", 0.7f, t => { f2 = Mathf.Lerp(f2, (float)(rnd2.NextDouble() * 2 - 1), Mathf.Lerp(0.25f, 0.05f, t / 0.7f)); return f2 * 0.9f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.7f)); });
        // Plato sobre la mesa: "tlin" de cerámica
        plato = Crear("plato", 0.3f, t => (Onda(t, 1800f) * 0.5f + Onda(t, 2650f) * 0.3f + Onda(t, 960f) * 0.4f) * Envolvente(t, 0.3f, 0.002f));
        campanita = Crear("campanita", 0.6f, t => (Onda(t, 1568f, true) * Envolvente(t, 0.3f, 0.003f) + (t > 0.15f ? Onda(t, 2093f, true) * Envolvente(t - 0.15f, 0.45f, 0.003f) : 0)) * 0.5f);
    }

    // Una sílaba balbuceada. 'consonante' le pone un chasquidito al inicio.
    public void Vocal(char v, float tono, float volumen = 0.5f)
    {
        int i = "aeiou".IndexOf(v);
        if (i < 0 || vocales == null) return;
        Reproducir(vocales[i], volumen, tono);
    }

    // Vocal sintetizada: pulsos de la garganta (armónicos de f0) filtrados por los dos formantes de cada vocal
    static AudioClip CrearVocal(string nombre, float f1, float f2)
    {
        const float f0 = 210f, dur = 0.085f;
        var amps = new float[24];
        for (int h = 1; h <= amps.Length; h++)
        {
            float f = h * f0;
            amps[h - 1] = Mathf.Exp(-Mathf.Pow((f - f1) / 140f, 2)) + 0.7f * Mathf.Exp(-Mathf.Pow((f - f2) / 220f, 2)) + 0.08f / h;
        }
        var rnd = new System.Random(nombre.GetHashCode());
        return Crear(nombre, dur, t =>
        {
            float s = 0;
            for (int h = 1; h <= amps.Length; h++) s += amps[h - 1] * Mathf.Sin(2f * Mathf.PI * h * f0 * t);
            float chasquido = t < 0.012f ? (float)(rnd.NextDouble() * 2 - 1) * 0.6f * (1f - t / 0.012f) : 0f;
            return (s * 0.45f + chasquido) * Envolvente(t, dur, 0.008f);
        });
    }

    public void Blip(float tono) => Reproducir(blip, 0.35f, tono * Random.Range(0.9f, 1.15f));
    public void Risa(float tono) => Reproducir(risa, 0.4f, tono * Random.Range(0.95f, 1.2f));
    public void Papel() => Reproducir(pop, 0.35f, 0.55f);
    public void Ding() => Reproducir(ding, 0.6f, 1f);
    public void Buzzer() => Reproducir(buzzer, 0.6f, 1f);
    public void Vibra() => Reproducir(vibra, 0.7f, 1f);
    public void Pop() => Reproducir(pop, 0.6f, Random.Range(0.9f, 1.1f));
    public void Rayon() => Reproducir(rayon, 0.8f, Random.Range(0.92f, 1.1f));
    public void Suspiro(float tono = 1f) => Reproducir(suspiro, 0.5f, tono);
    public void Plato() => Reproducir(plato, 0.55f, Random.Range(0.95f, 1.08f));
    public void Campanita() => Reproducir(campanita, 0.55f, 1f);

    void Reproducir(AudioClip clip, float volumen, float tono)
    {
        var f = fuentes[siguiente];
        siguiente = (siguiente + 1) % fuentes.Length;
        f.clip = clip;
        f.volume = volumen * Config.Efectos;
        f.pitch = tono;
        f.Play();
    }

    static float Onda(float t, float f, bool brillante = false)
    {
        float s = Mathf.Sin(2f * Mathf.PI * f * t);
        if (brillante) s += 0.4f * Mathf.Sin(2f * Mathf.PI * f * 2f * t);
        return s;
    }

    static float Cuadrada(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t) > 0 ? 1f : -1f;

    static float Envolvente(float t, float duracion, float ataque)
    {
        if (t < ataque) return t / ataque;
        return Mathf.Clamp01(1f - (t - ataque) / (duracion - ataque));
    }

    static AudioClip Crear(string nombre, float duracion, System.Func<float, float> f)
    {
        int n = Mathf.CeilToInt(duracion * Frecuencia);
        var datos = new float[n];
        for (int i = 0; i < n; i++) datos[i] = Mathf.Clamp(f(i / (float)Frecuencia) * 0.5f, -1f, 1f);
        var clip = AudioClip.Create(nombre, n, 1, Frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
