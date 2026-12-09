// Partículas de reacción: corazones, estrellas, nubecita de enojo, gota de sudor.
// Las texturas se dibujan por código para no depender de archivos.
using System.Collections.Generic;
using UnityEngine;

public enum TipoEfecto { Corazones, Estrellas, Nube, Gota, Dinero }

public static class Efectos
{
    static readonly Dictionary<TipoEfecto, Material> materiales = new Dictionary<TipoEfecto, Material>();

    // Avisa cada estallido para que la red pueda repetirlo en la pantalla del Wingman.
    public static System.Action<Vector3, TipoEfecto, int> AlEstallar;

    // red = false: solo se ve en esta computadora (cada quien dibuja el vapor de la cocina, por ejemplo).
    public static void Estallido(Vector3 posicion, TipoEfecto tipo, int cantidad = 8, bool red = true)
    {
        if (red) AlEstallar?.Invoke(posicion, tipo, cantidad);
        var go = new GameObject("Efecto " + tipo);
        go.transform.position = posicion;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        main.gravityModifier = tipo == TipoEfecto.Gota ? 0.25f : -0.12f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.startColor = ColorDe(tipo);

        var emision = ps.emission;
        emision.rateOverTime = 0;
        emision.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cantidad) });

        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Hemisphere;
        forma.radius = 0.12f;
        forma.rotation = new Vector3(-90f, 0, 0);

        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.15f, 1.25f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.6f)));

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = g;

        var render = go.GetComponent<ParticleSystemRenderer>();
        render.sharedMaterial = MaterialDe(tipo);
        render.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
    }

    static Color ColorDe(TipoEfecto t)
    {
        switch (t)
        {
            case TipoEfecto.Corazones: return new Color(1f, 0.3f, 0.55f);
            case TipoEfecto.Estrellas: return new Color(1f, 0.88f, 0.3f);
            case TipoEfecto.Nube: return new Color(0.25f, 0.22f, 0.28f);
            case TipoEfecto.Gota: return new Color(0.5f, 0.8f, 1f);
            default: return new Color(0.4f, 1f, 0.45f);
        }
    }

    static Material MaterialDe(TipoEfecto t)
    {
        if (materiales.TryGetValue(t, out var m) && m) return m;
        m = new Material(Shader.Find("WINGMEN/Transparente"));
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", Textura(t));
        materiales[t] = m;
        return m;
    }

    static Texture2D Textura(TipoEfecto t)
    {
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[N * N];
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                float x = (i + 0.5f) / N * 2f - 1f, y = (j + 0.5f) / N * 2f - 1f;
                float a = Mathf.Clamp01(Forma(t, x, y));
                // borde oscuro de caricatura
                float borde = Mathf.Clamp01(Forma(t, x * 0.85f, y * 0.85f));
                byte v = (byte)(Mathf.Lerp(40f, 255f, borde));
                px[j * N + i] = new Color32(v, v, v, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    // Devuelve ~1 dentro de la figura y ~0 fuera, con borde suave.
    static float Forma(TipoEfecto t, float x, float y)
    {
        switch (t)
        {
            case TipoEfecto.Corazones:
            {
                float hx = x * 1.25f, hy = (y + 0.1f) * 1.25f;
                float f = Mathf.Pow(hx * hx + hy * hy - 1f, 3f) - hx * hx * hy * hy * hy;
                return Mathf.InverseLerp(0.02f, -0.02f, f);
            }
            case TipoEfecto.Estrellas:
            case TipoEfecto.Dinero:
            {
                float r = Mathf.Sqrt(x * x + y * y), ang = Mathf.Atan2(y, x) + Mathf.PI / 2f;
                float limite = 0.45f + 0.45f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2.5f)), 3f);
                return Mathf.InverseLerp(limite + 0.04f, limite - 0.04f, r);
            }
            case TipoEfecto.Nube:
            {
                float d = Mathf.Min(Mathf.Min(Dist(x, y, -0.35f, -0.1f) - 0.45f, Dist(x, y, 0.35f, -0.1f) - 0.45f), Dist(x, y, 0f, 0.2f) - 0.55f);
                return Mathf.InverseLerp(0.04f, -0.04f, d);
            }
            default: // gota
            {
                float circulo = Dist(x, y, 0f, -0.3f) - 0.5f;
                float punta = (y > -0.3f && y < 0.95f) ? Mathf.Abs(x) - (0.95f - y) * 0.42f : 1f;
                float d = Mathf.Min(circulo, punta);
                return Mathf.InverseLerp(0.04f, -0.04f, d);
            }
        }
    }

    static float Dist(float x, float y, float cx, float cy) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
}
