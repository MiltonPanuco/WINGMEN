// Movimiento de la cocina: lumbre que titila, vapor de las ollas, tapas que brincan con el hervor,
// sartenes que se sacuden y utensilios colgados que se columpian. Lo pone el constructor de la escena.
using UnityEngine;

public class VidaCocina : MonoBehaviour
{
    public enum Tipo { Flama, Vapor, Tapa, Sarten, Columpio }
    public Tipo tipo;
    public Light luz;            // para la flama: su luz titila con ella
    public float fuerza = 1f;

    float fase;
    Vector3 pos0, esc0;
    Quaternion rot0;
    float luz0;

    static Texture2D bolita;
    static Material matVapor;

    void Start()
    {
        fase = Random.value * 100f;
        pos0 = transform.localPosition;
        rot0 = transform.localRotation;
        esc0 = transform.localScale;
        if (luz) luz0 = luz.intensity;
        if (tipo == Tipo.Vapor) CrearVapor();
    }

    void Update()
    {
        float t = Time.time + fase;
        switch (tipo)
        {
            case Tipo.Flama:
            {
                float n = Mathf.PerlinNoise(t * 7f, fase);
                float m = Mathf.PerlinNoise(fase, t * 11f);
                transform.localScale = new Vector3(esc0.x * (0.9f + 0.2f * m), esc0.y * (0.7f + 0.6f * n), esc0.z * (0.9f + 0.2f * m));
                if (luz) luz.intensity = luz0 * (0.75f + 0.5f * n);
                break;
            }
            case Tipo.Tapa:
            {
                // Hierve: cada ratito la tapa da brinquitos y se ladea
                float ciclo = Mathf.Repeat(t, 2.4f);
                float brinco = ciclo < 0.9f ? Mathf.Abs(Mathf.Sin(ciclo * 21f)) * 0.025f * fuerza : 0f;
                transform.localPosition = pos0 + Vector3.up * brinco;
                transform.localRotation = rot0 * Quaternion.Euler(brinco * 160f * Mathf.Sin(t * 13f), 0, brinco * 160f * Mathf.Cos(t * 9f));
                break;
            }
            case Tipo.Sarten:
            {
                // Saltear: de vez en cuando se sacude adelante y atrás
                float ciclo = Mathf.Repeat(t, 5f);
                float s = ciclo < 1.2f ? Mathf.Sin(ciclo * 16f) * (1.2f - ciclo) : 0f;
                transform.localPosition = pos0 + transform.parent.InverseTransformDirection(transform.forward) * s * 0.04f * fuerza;
                transform.localRotation = rot0 * Quaternion.Euler(s * 6f * fuerza, 0, 0);
                break;
            }
            case Tipo.Columpio:
                transform.localRotation = rot0 * Quaternion.Euler(Mathf.Sin(t * 1.7f) * 4f * fuerza, 0, Mathf.Sin(t * 1.3f) * 3f * fuerza);
                break;
        }
    }

    void CrearVapor()
    {
        var ps = gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f) ;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = new Color(1f, 1f, 1f, 0.35f);
        main.gravityModifier = -0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;
        var em = ps.emission;
        em.rateOverTime = 7f * fuerza;
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Circle;
        forma.radius = 0.12f;
        forma.rotation = new Vector3(-90f, 0, 0);
        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.4f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.8f, 0.2f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var ruido = ps.noise;
        ruido.enabled = true;
        ruido.strength = 0.15f;
        ruido.frequency = 0.6f;
        var r = GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MaterialVapor();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    public static Material MaterialVapor()
    {
        if (matVapor) return matVapor;
        const int N = 64;
        bolita = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[N * N];
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                float x = (i + 0.5f) / N * 2f - 1f, y = (j + 0.5f) / N * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                px[j * N + i] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
        bolita.SetPixels32(px);
        bolita.Apply();
        matVapor = new Material(Shader.Find("WINGMEN/Transparente"));
        matVapor.SetColor("_BaseColor", Color.white);
        matVapor.SetTexture("_BaseMap", bolita);
        return matVapor;
    }
}
