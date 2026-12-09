// La cita: voltea a verte, parpadea, habla con blips y cambia de cara según lo que le dices.
// La cara es dibujada (texturas en capas: ojos, boca y detalles del personaje) sobre una cabeza cuadrada.
using System.Collections;
using UnityEngine;

public enum Expresion { Neutral, Feliz, Risa, Enamorada, Confundida, Molesta, Sorprendida }

public class Ella : MonoBehaviour
{
    [Header("Cabeza y cara")]
    public Transform cabeza;
    public Renderer caraOjos, caraBoca, caraRostro;
    public Transform mirarA;
    [HideInInspector] public Transform mirarAlterno;   // a veces voltea a otro lado (la ventana)

    [Header("Detalles dibujados de la cara: 0 Valeria, 1 Renata, 2 Mariana")]
    public Texture2D[] rostros;

    [Header("Caras dibujadas, en el orden de Expresion")]
    public Texture2D[] ojos, ojosCerrados, bocas, bocasAbiertas;

    [Header("Voz")]
    public float tonoVoz = 1f;
    public bool hablando;

    public Expresion Actual { get; private set; }
    public char Personaje { get; private set; }
    PartesMuneco partes;

    Transform cuerpo;
    Vector3 cuerpoEscala, cuerpoPos, cabezaEscala;
    Quaternion cuerpoRot;
    MaterialPropertyBlock mpb;
    Texture ojosPuestos, bocaPuesta;
    float inclinacion, inclinacionObj, volverEn = float.MaxValue, siguienteParpadeo, parpadeo, siguienteBlip, risaHasta, t, golpe;

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        cabezaEscala = cabeza.localScale;
        if (Personaje == default(char)) SetPersonaje('V');
    }

    void Start()
    {
        if (!mirarA && Camera.main) mirarA = Camera.main.transform;
        siguienteParpadeo = Time.time + Random.Range(1.5f, 4f);
        Expresar(Expresion.Neutral, 0);
    }

    // Arma el cuerpo, la ropa y el peinado de la cita elegida con la fábrica de muñecos.
    public void SetPersonaje(char id)
    {
        if (id == Personaje) return;
        if (!Datos.Personajes.TryGetValue(id, out var pj)) return;
        Personaje = id;
        tonoVoz = pj.tono;
        if (partes == null) partes = Munecos.Partes(transform);
        Munecos.Vestir(partes, pj.look, Pose.SentadoMesa);
        cabeza.localRotation = Quaternion.identity;
        cuerpo = partes.cuerpo;
        cuerpoEscala = cuerpo.localScale; cuerpoPos = cuerpo.localPosition; cuerpoRot = cuerpo.localRotation;
        Poner(caraRostro, pj.rostro >= 0 && pj.rostro < rostros.Length ? rostros[pj.rostro] : null);
        mirada = cabeza.GetComponentInChildren<Mirada>();
        if (!mirada && partes != null && partes.cabeza) mirada = partes.cabeza.GetComponent<Mirada>();
        if (caraRostro) { var lp = caraRostro.transform.localPosition; lp.z = Munecos.TamCabeza.z / 2 + 0.05f; caraRostro.transform.localPosition = lp; }
    }
    Mirada mirada;

    public void Expresar(Expresion e, float duracion = 2.5f)
    {
        if (e != Actual) golpe = 1f; // la cabeza "rebota" al cambiar de cara
        Actual = e;
        volverEn = duracion > 0 ? Time.time + duracion : float.MaxValue;
        if (e == Expresion.Risa) risaHasta = Time.time + 1.2f;
        switch (e)
        {
            case Expresion.Feliz: inclinacionObj = 6f; break;
            case Expresion.Risa: inclinacionObj = -8f; break;
            case Expresion.Enamorada: inclinacionObj = 12f; break;   // se acerca a ti
            case Expresion.Molesta: inclinacionObj = -10f; break;    // se echa para atrás
            case Expresion.Sorprendida: inclinacionObj = -5f; break;
            default: inclinacionObj = 2f; break;
        }
    }

    // Reacción completa a una respuesta: cara, partículas y sonido.
    public void Reaccionar(TipoResp tipo, char personaje)
    {
        var cursi = Datos.Personajes[personaje].cursi;
        Vector3 sobreCabeza = cabeza.position + Vector3.up * 0.4f;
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
                if (cursi.q >= 8) { Expresar(Expresion.Enamorada, 3.5f); Efectos.Estallido(sobreCabeza, TipoEfecto.Corazones, 14); Sonidos.I?.Ding(); }
                else if (cursi.p < 0) { Expresar(Expresion.Molesta); Efectos.Estallido(sobreCabeza, TipoEfecto.Gota, 3); }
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

    void Update()
    {
        t += Time.deltaTime;
        if (Time.time > volverEn) { Expresar(Expresion.Neutral, 0); }

        // ---- Cara ----
        int e = (int)Actual;
        if (mirada) { mirada.objetivo = mirarAlterno ? mirarAlterno : mirarA; mirada.Preset(Actual); }
        if (Time.time > siguienteParpadeo) { parpadeo = 0.12f; siguienteParpadeo = Time.time + Random.Range(2f, 5f); }
        parpadeo -= Time.deltaTime;
        var ojosAhora = parpadeo > 0 ? ojosCerrados[e] : ojos[e];
        if (ojosAhora != ojosPuestos) { Poner(caraOjos, ojosAhora); ojosPuestos = ojosAhora; }

        bool abierta = (hablando && Mathf.Sin(t * 19f) > -0.3f) || Time.time < risaHasta;
        var bocaAhora = abierta ? bocasAbiertas[e] : bocas[e];
        if (bocaAhora != bocaPuesta) { Poner(caraBoca, bocaAhora); bocaPuesta = bocaAhora; }

        // ---- Cabeza: te ve, ladea la cabeza y rebota al cambiar de cara ----
        var mira = mirarAlterno ? mirarAlterno : mirarA;
        if (mira)
        {
            Vector3 d = mira.position - cabeza.position;
            d.y *= 0.5f;
            if (d.sqrMagnitude > 0.01f)
            {
                Quaternion mirar = Quaternion.LookRotation(d);
                if (Actual == Expresion.Confundida) mirar *= Quaternion.Euler(0, 0, 14f);
                if (Actual == Expresion.Molesta) mirar *= Quaternion.Euler(-6f, 22f, 0);  // te voltea la cara
                if (Actual == Expresion.Enamorada) mirar *= Quaternion.Euler(0, 0, -8f);
                cabeza.rotation = Quaternion.Slerp(cabeza.rotation, mirar, Time.deltaTime * 5f);
            }
        }
        golpe = Mathf.MoveTowards(golpe, 0, Time.deltaTime * 3f);
        float rebote = Mathf.Sin((1f - golpe) * Mathf.PI * 4f) * golpe * 0.14f;
        cabeza.localScale = new Vector3(cabezaEscala.x * (1f + rebote), cabezaEscala.y * (1f - rebote), cabezaEscala.z * (1f + rebote));

        // ---- Cuerpo: respira, se inclina hacia ti si le interesas, y rebota al reír ----
        inclinacion = Mathf.Lerp(inclinacion, inclinacionObj, Time.deltaTime * 4f);
        float respira = Mathf.Sin(t * 2f) * 0.015f;
        float brinco = Time.time < risaHasta ? Mathf.Abs(Mathf.Sin(t * 22f)) * 0.04f : 0f;
        cuerpo.localScale = new Vector3(cuerpoEscala.x * (1f - respira * 0.5f), cuerpoEscala.y * (1f + respira), cuerpoEscala.z);
        cuerpo.localPosition = cuerpoPos + Vector3.up * brinco;
        cuerpo.localRotation = cuerpoRot * Quaternion.Euler(inclinacion, 0, 0);

        // ---- Voz con blips mientras habla ----
        if (hablando && Time.time > siguienteBlip)
        {
            Sonidos.I?.Blip(tonoVoz);
            siguienteBlip = Time.time + Random.Range(0.07f, 0.11f);
        }
    }

    // Para fotos desde el editor (sin darle Play): pone personaje y cara de una vez.
    public void VistaPrevia(char id, Expresion e, bool bocaAbierta = false)
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();
        Personaje = default(char);
        SetPersonaje(id);
        Actual = e;
        Poner(caraOjos, ojos[(int)e]);
        Poner(caraBoca, bocaAbierta ? bocasAbiertas[(int)e] : bocas[(int)e]);
    }

    void Poner(Renderer r, Texture tex)
    {
        if (!r) return;
        r.GetPropertyBlock(mpb);
        if (tex) mpb.SetTexture("_BaseMap", tex);
        r.SetPropertyBlock(mpb);
        r.enabled = tex;
    }
}
