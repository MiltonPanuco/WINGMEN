// La canción del violinista: una melodía romántica (inventada) que se genera con código, con vibrato.
// Suena en 3D desde el violinista mientras está tocando; así la oyen todos los que estén cerca.
using UnityEngine;

public class MusicaViolin : MonoBehaviour
{
    public Caminante caminante;
    AudioSource fuente;
    static AudioClip clip;

    void Start()
    {
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.clip = clip ? clip : (clip = Generar());
        fuente.loop = true;
        fuente.spatialBlend = 1f;
        fuente.rolloffMode = AudioRolloffMode.Linear;
        fuente.minDistance = 2f; fuente.maxDistance = 18f;
        fuente.volume = 0.55f;
    }

    void Update()
    {
        bool toca = caminante && caminante.animo == Animo.Violin && !MenuPausa.Abierta;
        if (toca && !fuente.isPlaying) fuente.Play();
        else if (!toca && fuente.isPlaying) fuente.Stop();
    }

    // Notas (semitonos desde La 440) y duración en tiempos
    static readonly (int nota, float tiempos)[] Melodia =
    {
        (-2, 1), (2, 1), (5, 2), (3, 1), (2, 1), (0, 2), (-2, 1), (0, 1), (2, 1.5f), (0, 0.5f), (-2, 2),
        (-5, 1), (-2, 1), (2, 2), (0, 1), (-2, 1), (-3, 2), (-2, 1), (0, 1), (2, 1), (3, 1), (2, 3),
        (5, 1), (7, 1), (9, 2), (7, 1), (5, 1), (3, 2), (2, 1), (3, 1), (5, 1.5f), (3, 0.5f), (2, 2),
        (0, 1), (2, 1), (3, 2), (2, 1), (0, 1), (-2, 1), (-3, 1), (-2, 4),
    };

    static AudioClip Generar()
    {
        const int f = 44100;
        const float tiempo = 0.42f;
        float total = 0; foreach (var m in Melodia) total += m.tiempos * tiempo;
        int n = (int)(total * f) + f / 2;
        var datos = new float[n];
        float t0 = 0, fase = 0;
        foreach (var (nota, tiempos) in Melodia)
        {
            float dur = tiempos * tiempo, hz = 440f * Mathf.Pow(2f, nota / 12f);
            int a = (int)(t0 * f), b = Mathf.Min(n, (int)((t0 + dur) * f));
            for (int i = a; i < b; i++)
            {
                float t = (i - a) / (float)f;
                float vib = 1f + 0.006f * Mathf.Sin(2 * Mathf.PI * 5.5f * t) * Mathf.Clamp01(t * 4f);
                fase += hz * vib / f;
                float frac = fase - Mathf.Floor(fase);
                // Diente de sierra suavizado + un armónico: suena a cuerda frotada
                float s = (2f * frac - 1f) * 0.55f + Mathf.Sin(2 * Mathf.PI * fase) * 0.45f + Mathf.Sin(4 * Mathf.PI * fase) * 0.12f;
                float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((dur - t) / 0.06f);
                datos[i] += s * env * 0.32f;
            }
            t0 += dur;
        }
        // Un poquito de suavizado (pasa-bajos) para que no raspe
        float y = 0;
        for (int i = 0; i < n; i++) { y += (datos[i] - y) * 0.35f; datos[i] = y; }
        var c = AudioClip.Create("Violin", n, 1, f, false);
        c.SetData(datos, 0);
        return c;
    }
}
