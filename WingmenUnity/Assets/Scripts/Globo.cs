// Globo de texto de un NPC: siempre mira a la cámara, flota, y aparece y desaparece con un "pop".
using UnityEngine;

public class Globo : MonoBehaviour
{
    public static Transform camaraExtra;   // la cámara oculta, en la pantalla del Wingman
    public float visible = 4f, oculto = 6f;

    float fase;
    Vector3 basePos, escala;

    void Start()
    {
        basePos = transform.localPosition;
        escala = transform.localScale;
        fase = Random.value * (visible + oculto);
    }

    void LateUpdate()
    {
        float ciclo = (Time.time + fase) % (visible + oculto);
        float k = ciclo < visible ? Mathf.Clamp01(ciclo * 5f) * Mathf.Clamp01((visible - ciclo) * 5f) : 0f;
        float pop = k <= 0 ? 0 : 1f + Mathf.Sin(k * Mathf.PI) * 0.15f;  // se pasa tantito y regresa
        transform.localScale = escala * (k * pop);
        transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * 2f + fase) * 0.03f;

        var cam = Camera.main ? Camera.main.transform : camaraExtra;
        if (cam) transform.rotation = Quaternion.LookRotation(transform.position - cam.position);
    }
}
