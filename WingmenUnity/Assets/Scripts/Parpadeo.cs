// Neón que falla de vez en cuando (como todo buen letrero de restaurante).
using UnityEngine;

public class Parpadeo : MonoBehaviour
{
    public Color color = Color.white;
    public float cadaCuanto = 6f;

    Renderer r;
    MaterialPropertyBlock mpb;
    float siguiente, hasta;

    void Start()
    {
        r = GetComponent<Renderer>();
        mpb = new MaterialPropertyBlock();
        siguiente = Time.time + Random.Range(1f, cadaCuanto);
    }

    void Update()
    {
        if (Time.time > siguiente) { hasta = Time.time + Random.Range(0.3f, 0.9f); siguiente = Time.time + Random.Range(cadaCuanto * 0.5f, cadaCuanto * 1.5f); }
        float k = Time.time < hasta ? (Mathf.PerlinNoise(Time.time * 30f, 0) > 0.5f ? 1f : 0.15f) : 1f;
        r.GetPropertyBlock(mpb);
        mpb.SetColor("_BaseColor", new Color(color.r * k, color.g * k, color.b * k, color.a));
        r.SetPropertyBlock(mpb);
    }
}
