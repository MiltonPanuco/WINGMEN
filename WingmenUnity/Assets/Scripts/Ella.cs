// La cita: voltea a verte, parpadea, habla con blips y cambia de cara según lo que le dices.
using System.Collections;
using UnityEngine;

public enum Expresion { Neutral, Feliz, Risa, Enamorada, Confundida, Molesta, Sorprendida }

public class Ella : MonoBehaviour
{
    [Header("Partes")]
    public Transform cabeza;
    public Transform cuerpo;
    public Transform ojoIzq, ojoDer;
    public Transform cejaIzq, cejaDer;
    public Transform boca;
    public Renderer mejillaIzq, mejillaDer;
    public Transform mirarA;

    [Header("Voz")]
    public float tonoVoz = 1f;
    public bool hablando;

    public Expresion Actual { get; private set; }

    // Pose de cada parte para una expresión
    struct Pose
    {
        public float cejaY, cejaAng, ojoY, bocaX, bocaY, bocaOffY, inclinacion;
        public bool rubor;
    }

    Vector3 cejaIzqBase, cejaDerBase, bocaBase, ojoEscala, bocaEscala, cuerpoEscala, cuerpoPos;
    Quaternion cuerpoRot;
    Pose actual, objetivo;
    float volverEn, siguienteParpadeo, parpadeo, siguienteBlip, risaHasta, t;

    void Start()
    {
        if (!mirarA && Camera.main) mirarA = Camera.main.transform;
        cejaIzqBase = cejaIzq.localPosition; cejaDerBase = cejaDer.localPosition;
        bocaBase = boca.localPosition; bocaEscala = boca.localScale;
        ojoEscala = ojoIzq.localScale;
        cuerpoEscala = cuerpo.localScale; cuerpoPos = cuerpo.localPosition; cuerpoRot = cuerpo.localRotation;
        actual = objetivo = PoseDe(Expresion.Neutral);
        siguienteParpadeo = Time.time + Random.Range(1.5f, 4f);
    }

    public void Expresar(Expresion e, float duracion = 2.5f)
    {
        Actual = e;
        objetivo = PoseDe(e);
        volverEn = duracion > 0 ? Time.time + duracion : float.MaxValue;
        if (e == Expresion.Risa) risaHasta = Time.time + 1.2f;
    }

    // Reacción completa a una respuesta: cara, partículas y sonido.
    public void Reaccionar(TipoResp tipo, char personaje)
    {
        Vector3 sobreCabeza = cabeza.position + Vector3.up * 0.35f;
        switch (tipo)
        {
            case TipoResp.Acertada:
                Expresar(Expresion.Feliz);
                Efectos.Estallido(sobreCabeza, TipoEfecto.Corazones, 7);
                Sonidos.I?.Ding();
                break;
            case TipoResp.Graciosa:
                Expresar(Expresion.Risa);
                Efectos.Estallido(sobreCabeza, TipoEfecto.Estrellas, 8);
                StartCoroutine(Reir());
                break;
            case TipoResp.Cursi:
                if (personaje == 'M') { Expresar(Expresion.Enamorada, 3.5f); Efectos.Estallido(sobreCabeza, TipoEfecto.Corazones, 14); Sonidos.I?.Ding(); }
                else if (personaje == 'V') { Expresar(Expresion.Molesta); Efectos.Estallido(sobreCabeza, TipoEfecto.Gota, 3); }
                else Expresar(Expresion.Neutral);
                break;
            case TipoResp.Fallida:
                Expresar(Expresion.Confundida);
                Efectos.Estallido(sobreCabeza, TipoEfecto.Gota, 3);
                break;
            case TipoResp.Trampa:
                Expresar(Expresion.Molesta, 3f);
                Efectos.Estallido(sobreCabeza, TipoEfecto.Nube, 6);
                Sonidos.I?.Buzzer();
                break;
            default:
                Expresar(Expresion.Neutral);
                break;
        }
    }

    IEnumerator Reir()
    {
        for (int i = 0; i < 6; i++)
        {
            Sonidos.I?.Risa(tonoVoz);
            yield return new WaitForSeconds(0.11f);
        }
    }

    static Pose PoseDe(Expresion e)
    {
        switch (e)
        {
            case Expresion.Feliz: return new Pose { cejaY = 0.012f, cejaAng = -8f, ojoY = 0.85f, bocaX = 1.35f, bocaY = 1.4f, bocaOffY = 0f, inclinacion = 6f, rubor = true };
            case Expresion.Risa: return new Pose { cejaY = 0.018f, cejaAng = -10f, ojoY = 0.25f, bocaX = 1.4f, bocaY = 2.6f, bocaOffY = -0.008f, inclinacion = -6f, rubor = true };
            case Expresion.Enamorada: return new Pose { cejaY = 0.02f, cejaAng = -14f, ojoY = 1.15f, bocaX = 0.9f, bocaY = 1.3f, bocaOffY = 0f, inclinacion = 10f, rubor = true };
            case Expresion.Confundida: return new Pose { cejaY = 0.01f, cejaAng = 14f, ojoY = 0.9f, bocaX = 0.55f, bocaY = 0.8f, bocaOffY = 0f, inclinacion = 0f, rubor = false };
            case Expresion.Molesta: return new Pose { cejaY = -0.012f, cejaAng = 22f, ojoY = 0.6f, bocaX = 1.2f, bocaY = 0.35f, bocaOffY = -0.004f, inclinacion = -9f, rubor = false };
            case Expresion.Sorprendida: return new Pose { cejaY = 0.03f, cejaAng = -4f, ojoY = 1.25f, bocaX = 0.6f, bocaY = 1.9f, bocaOffY = -0.006f, inclinacion = -3f, rubor = false };
            default: return new Pose { cejaY = 0f, cejaAng = 0f, ojoY = 1f, bocaX = 1f, bocaY = 1f, bocaOffY = 0f, inclinacion = 2f, rubor = false };
        }
    }

    void Update()
    {
        t += Time.deltaTime;
        if (Time.time > volverEn) { objetivo = PoseDe(Expresion.Neutral); Actual = Expresion.Neutral; volverEn = float.MaxValue; }

        // Suavizar hacia la pose objetivo
        float k = Time.deltaTime * 10f;
        actual.cejaY = Mathf.Lerp(actual.cejaY, objetivo.cejaY, k);
        actual.cejaAng = Mathf.Lerp(actual.cejaAng, objetivo.cejaAng, k);
        actual.ojoY = Mathf.Lerp(actual.ojoY, objetivo.ojoY, k);
        actual.bocaX = Mathf.Lerp(actual.bocaX, objetivo.bocaX, k);
        actual.bocaY = Mathf.Lerp(actual.bocaY, objetivo.bocaY, k);
        actual.bocaOffY = Mathf.Lerp(actual.bocaOffY, objetivo.bocaOffY, k);
        actual.inclinacion = Mathf.Lerp(actual.inclinacion, objetivo.inclinacion, Time.deltaTime * 4f);

        // Mirar al jugador
        if (mirarA)
        {
            Vector3 d = mirarA.position - cabeza.position;
            d.y *= 0.5f;
            if (d.sqrMagnitude > 0.01f)
            {
                Quaternion mirar = Quaternion.LookRotation(d);
                if (Actual == Expresion.Confundida) mirar *= Quaternion.Euler(0, 0, 12f);
                if (Actual == Expresion.Molesta) mirar *= Quaternion.Euler(-6f, 18f, 0);
                cabeza.rotation = Quaternion.Slerp(cabeza.rotation, mirar, Time.deltaTime * 4f);
            }
        }

        // Cejas
        cejaIzq.localPosition = cejaIzqBase + Vector3.up * actual.cejaY;
        cejaDer.localPosition = cejaDerBase + Vector3.up * actual.cejaY;
        cejaIzq.localRotation = Quaternion.Euler(0, 0, actual.cejaAng);
        cejaDer.localRotation = Quaternion.Euler(0, 0, -actual.cejaAng);

        // Ojos y parpadeo
        if (Time.time > siguienteParpadeo) { parpadeo = 0.13f; siguienteParpadeo = Time.time + Random.Range(2f, 5f); }
        parpadeo -= Time.deltaTime;
        float ojo = parpadeo > 0 ? 0.1f : actual.ojoY;
        ojoIzq.localScale = new Vector3(ojoEscala.x, ojoEscala.y * ojo, ojoEscala.z);
        ojoDer.localScale = ojoIzq.localScale;

        // Boca (y hablar)
        float hablar = hablando ? 1f + Mathf.Abs(Mathf.Sin(t * 18f)) * 1.2f : 1f;
        boca.localScale = new Vector3(bocaEscala.x * actual.bocaX, bocaEscala.y * actual.bocaY * hablar, bocaEscala.z);
        boca.localPosition = bocaBase + Vector3.up * actual.bocaOffY;

        // Rubor
        if (mejillaIzq) mejillaIzq.enabled = actual.bocaX > 1.1f && objetivo.rubor || Actual == Expresion.Enamorada;
        if (mejillaDer) mejillaDer.enabled = mejillaIzq && mejillaIzq.enabled;

        // Cuerpo: respira, se inclina hacia ti si le interesas, y rebota al reír
        float respira = Mathf.Sin(t * 2f) * 0.015f;
        float rebote = Time.time < risaHasta ? Mathf.Abs(Mathf.Sin(t * 22f)) * 0.04f : 0f;
        cuerpo.localScale = new Vector3(cuerpoEscala.x * (1f - respira * 0.5f), cuerpoEscala.y * (1f + respira), cuerpoEscala.z);
        cuerpo.localPosition = cuerpoPos + Vector3.up * rebote;
        cuerpo.localRotation = cuerpoRot * Quaternion.Euler(actual.inclinacion, 0, 0);

        // Voz con blips mientras habla
        if (hablando && Time.time > siguienteBlip)
        {
            Sonidos.I?.Blip(tonoVoz);
            siguienteBlip = Time.time + Random.Range(0.07f, 0.11f);
        }
    }
}
