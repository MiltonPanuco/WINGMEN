// Temblor de cámara para momentos de impacto (red flags, te cachan con el celular).
using UnityEngine;

public class Temblor : MonoBehaviour
{
    public static Temblor I { get; private set; }

    float fuerza, restante, duracion;
    Vector3 ultimo;

    void Awake() { I = this; }

    public static void Temblar(float fuerza, float duracion)
    {
        if (!I) return;
        I.fuerza = Mathf.Max(I.fuerza * (I.restante / Mathf.Max(I.duracion, 0.001f)), fuerza);
        I.restante = I.duracion = duracion;
    }

    void LateUpdate()
    {
        transform.localPosition -= ultimo;
        ultimo = Vector3.zero;
        if (restante <= 0) return;
        restante -= Time.deltaTime;
        float f = fuerza * Mathf.Clamp01(restante / duracion);
        ultimo = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * f;
        transform.localPosition += ultimo;
    }
}
