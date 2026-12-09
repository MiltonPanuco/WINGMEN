// Sonidos generados por código (sin archivos de audio): la "voz" de ella con blips,
// campanita de acierto, zumbido de red flag, vibración del celular, pop del menú.
using UnityEngine;

public class Sonidos : MonoBehaviour
{
    public static Sonidos I { get; private set; }

    AudioSource[] fuentes;
    int siguiente;
    AudioClip blip, ding, buzzer, vibra, pop, risa;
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
    }

    public void Blip(float tono) => Reproducir(blip, 0.35f, tono * Random.Range(0.9f, 1.15f));
    public void Risa(float tono) => Reproducir(risa, 0.4f, tono * Random.Range(0.95f, 1.2f));
    public void Papel() => Reproducir(pop, 0.35f, 0.55f);
    public void Ding() => Reproducir(ding, 0.6f, 1f);
    public void Buzzer() => Reproducir(buzzer, 0.6f, 1f);
    public void Vibra() => Reproducir(vibra, 0.7f, 1f);
    public void Pop() => Reproducir(pop, 0.6f, Random.Range(0.9f, 1.1f));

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
