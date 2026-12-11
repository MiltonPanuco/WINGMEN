// Ojos de verdad (en 3D, como de títere): bolita blanca, pupila que te sigue, brillo y párpados de piel
// que bajan y suben según el ánimo. Parpadean solos. Ella los cambia con cada expresión; los NPCs según su cara.
using UnityEngine;

public class Mirada : MonoBehaviour
{
    public Transform[] blancos = new Transform[2], pupilas = new Transform[2], arriba = new Transform[2], abajo = new Transform[2];
    public Vector3[] centros = new Vector3[2];
    public float radio = 0.055f;
    public Transform objetivo;
    public bool siempreTeVe;          // ella (y los retratos) sí te ven siempre; los NPCs solo a ratos y de cerca

    [Header("Forma (0 a 1)")]
    public float abierto = 0.8f, abiertoDer = -1f, felizAbajo, inclinacion, pupila = 1f;
    public Vector2 desvio;            // hacia dónde ve aparte de ti (chismoso, presumido)
    public bool nervioso, dormido, enamorada;

    float parpadeo, siguienteParpadeo, abiertoVis = 0.8f, abiertoDerVis = 0.8f, abajoVis, inclVis, pupilaVis = 1f;
    Vector2 mirarVis;
    MaterialPropertyBlock mpb;

    public void Preset(string cara)
    {
        abierto = 0.93f; abiertoDer = -1f; felizAbajo = 0; inclinacion = 0; pupila = 1f; desvio = Vector2.zero;
        nervioso = dormido = enamorada = false;
        switch (cara)
        {
            case "feliz": abierto = 0.85f; felizAbajo = 0.45f; break;
            case "risa": abierto = 0.08f; felizAbajo = 0.5f; break;
            case "enamorada": abierto = 0.9f; pupila = 1.45f; enamorada = true; break;
            case "confundida": abierto = 1f; abiertoDer = 0.5f; desvio = new Vector2(0.5f, 0.3f); break;
            case "molesta": case "enojado": abierto = 0.55f; inclinacion = 22f; pupila = 0.8f; break;
            case "sorprendida": case "desesperado": abierto = 1.15f; pupila = 0.55f; break;
            case "aburrido": abierto = 0.42f; desvio = new Vector2(0, -0.4f); break;
            case "nervioso": abierto = 1f; pupila = 0.6f; nervioso = true; break;
            case "dormido": abierto = 0f; dormido = true; break;
            case "presumido": abierto = 0.45f; desvio = new Vector2(0, 0.5f); break;
            case "selfie": abierto = 0.9f; abiertoDer = 0.05f; felizAbajo = 0.3f; break;
            case "galan": abierto = 0.95f; pupila = 0.75f; nervioso = true; break;
            case "chismoso": abierto = 0.9f; desvio = new Vector2(0.8f, 0); break;
        }
    }

    public void Preset(Expresion e) => Preset(e.ToString().ToLower());

    void Start()
    {
        siguienteParpadeo = Time.time + Random.Range(1f, 4f);
        semilla = Random.value * 50f;
        cambioInteres = Time.time + Random.Range(0f, 4f);
        abiertoVis = abierto; abiertoDerVis = abiertoDer >= 0 ? abiertoDer : abierto;
    }

    bool rojaPuesta;
    bool interesado; float cambioInteres, semilla = -1f;

    void LateUpdate()
    {
        if (blancos[0] == null) return;
        if (enamorada != rojaPuesta) { rojaPuesta = enamorada; PonerColorPupila(enamorada ? new Color(0.9f, 0.1f, 0.25f) : new Color(0.1f, 0.07f, 0.08f)); }
        float dt = Time.deltaTime;
        if (!dormido && Time.time > siguienteParpadeo) { parpadeo = 0.13f; siguienteParpadeo = Time.time + Random.Range(2f, 5.5f); }
        parpadeo -= dt;
        bool cerrado = parpadeo > 0;
        float k = 1f - Mathf.Exp(-dt * 18f);
        abiertoVis = Mathf.Lerp(abiertoVis, cerrado ? 0 : abierto, cerrado ? 1 : k);
        abiertoDerVis = Mathf.Lerp(abiertoDerVis, cerrado ? 0 : (abiertoDer >= 0 ? abiertoDer : abierto), cerrado ? 1 : k);
        abajoVis = Mathf.Lerp(abajoVis, felizAbajo, k);
        inclVis = Mathf.Lerp(inclVis, inclinacion, k);
        pupilaVis = Mathf.Lerp(pupilaVis, pupila, k);

        // Hacia dónde ve: a la cámara (o a su objetivo), más su desvío
        var o = objetivo ? objetivo : Camara.Activa;
        // Los NPCs no se quedan viéndote todos: solo si estás cerca, y a ratos (cada quien a su tiempo)
        if (!objetivo && !siempreTeVe && o)
        {
            float d = (o.position - transform.position).sqrMagnitude;
            if (Time.time > cambioInteres)
            {
                interesado = d < 16f && Random.value < 0.35f;
                cambioInteres = Time.time + (interesado ? Random.Range(1.2f, 2.8f) : Random.Range(3f, 8f));
            }
            if (!interesado || d >= 16f) o = null;
        }
        Vector2 mira = desvio;
        if (!o) mira += new Vector2(Mathf.PerlinNoise(Time.time * 0.25f + semilla, 0) - 0.5f, (Mathf.PerlinNoise(0, Time.time * 0.2f + semilla) - 0.5f) * 0.5f) * 1.2f;
        if (o)
        {
            var l = transform.InverseTransformPoint(o.position);
            if (l.z > 0.05f) mira += new Vector2(Mathf.Clamp(l.x / l.z, -1, 1), Mathf.Clamp(l.y / l.z, -1, 1));
        }
        if (nervioso) mira += new Vector2(Mathf.PerlinNoise(Time.time * 3f, 0) - 0.5f, Mathf.PerlinNoise(0, Time.time * 3f) - 0.5f) * 1.6f;
        mirarVis = Vector2.Lerp(mirarVis, Vector2.ClampMagnitude(mira, 1f), k);

        for (int i = 0; i < 2; i++)
        {
            var c = centros[i];
            float lado = c.x < 0 ? -1 : 1;
            float ab = i == 1 ? abiertoDerVis : abiertoVis;
            // Pupila
            if (pupilas[i])
            {
                float p = 0.5f * pupilaVis;
                var off = new Vector3(mirarVis.x, mirarVis.y, 0) * radio * 0.42f;
                pupilas[i].localPosition = c + off + new Vector3(0, 0, radio * 0.62f);
                pupilas[i].localScale = new Vector3(radio * 2 * p, radio * 2 * p, radio * 0.35f);
            }
            // Párpado de arriba: va del borde de arriba del ojo hasta la línea L
            float top = c.y + radio * 1.08f;
            float L = c.y - radio + 2f * radio * Mathf.Clamp01(ab);
            // Si el muñeco está escondido (el ojo apagado), los párpados tampoco se ven
            var ojo = blancos[i] ? blancos[i].GetComponent<Renderer>() : null;
            ojoVisible = !ojo || ojo.enabled;
            Lid(arriba[i], c, (top + L) / 2, top - L, lado * inclVis);
            float bot = c.y - radio * 1.08f;
            float Lb = c.y - radio + 2f * radio * Mathf.Clamp01(abajoVis) * 0.8f;
            Lid(abajo[i], c, (bot + Lb) / 2, Lb - bot, -lado * inclVis * 0.3f);
        }
    }

    bool ojoVisible = true;

    void Lid(Transform t, Vector3 c, float y, float alto, float giro)
    {
        if (!t) return;
        bool ver = alto > 0.006f && ojoVisible;
        var r = t.GetComponent<Renderer>();
        if (r && r.enabled != ver) r.enabled = ver;
        if (!ver) return;
        t.localPosition = new Vector3(c.x, y, c.z + radio * 0.05f);
        t.localRotation = Quaternion.Euler(0, 0, giro);
        t.localScale = new Vector3(radio * 2.35f, alto, radio * 1.6f);
    }

    public void PonerColorPupila(Color c)
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();
        foreach (var p in pupilas)
        {
            if (!p) continue;
            var r = p.GetComponent<Renderer>();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            r.SetPropertyBlock(mpb);
        }
    }
}
