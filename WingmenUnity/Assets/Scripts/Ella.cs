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
    public string dicho = "";          // lo que está diciendo: se balbucea sílaba por sílaba
    float rapidezVoz = 14f, saltoVoz = 0.08f;   // según su personalidad
    int letra; float siguienteLetra; string dichoAntes = "";
    // Voz real (Windows): el audio, su volumen por cuadrito (para la boca) y cómo suena según quién la oye
    AudioSource fuente; AudioLowPassFilter radio; float[] envolvente;
    bool esperandoVoz, balbuceoForzado; float esperaDesde; int pedidoVoz;
    float tonoReal = 1f, rapidezReal = 1f;
    public bool VozSonando => fuente && fuente.isPlaying;
    public bool VozOcupada => esperandoVoz || VozSonando;
    // Gestos con los brazos mientras habla y al aplaudir
    Quaternion baseHombroIzq, baseHombroDer; bool basesListas;
    Vector3 gestoIzq, gestoDer; float siguienteGesto, aplaudirHasta;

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
        // Las sarcásticas hablan más plano y lento; las risueñas, rápido y brincando de tono
        rapidezVoz = pj.sarcastica ? 11f : pj.humor >= 7 ? 17f : 14f;
        // Voz real: más aguda o grave según su "tono", y cada una con un toque propio para que no suenen igual
        tonoReal = Mathf.Clamp(1f + (pj.tono - 1f) * 1.6f + ((id * 7) % 5 - 2) * 0.025f, 0.8f, 1.35f);
        rapidezReal = pj.sarcastica ? 0.92f : pj.humor >= 7 ? 1.12f : 1f;
        saltoVoz = pj.sarcastica ? 0.03f : pj.humor >= 7 ? 0.14f : 0.08f;
        if (partes == null) partes = Munecos.Partes(transform);
        Munecos.Vestir(partes, pj.look, Pose.SentadoMesa);
        basesListas = false;
        cabeza.localRotation = Quaternion.identity;
        cuerpo = partes.cuerpo;
        cuerpoEscala = cuerpo.localScale; cuerpoPos = cuerpo.localPosition; cuerpoRot = cuerpo.localRotation;
        Poner(caraRostro, pj.rostro >= 0 && pj.rostro < rostros.Length ? rostros[pj.rostro] : null);
        mirada = cabeza.GetComponentInChildren<Mirada>();
        if (!mirada && partes != null && partes.cabeza) mirada = partes.cabeza.GetComponent<Mirada>();
        if (mirada) mirada.siempreTeVe = true;
        if (caraRostro) { var lp = caraRostro.transform.localPosition; lp.z = Munecos.TamCabeza.z * Munecos.Plano / 2 + 0.05f; caraRostro.transform.localPosition = lp; }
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

        bool abierta;
        if (VozSonando)
        {
            // La boca sigue el volumen de su voz
            int c = Mathf.Clamp((int)(fuente.time * VozElla.CuadrosEnvolvente), 0, envolvente != null ? envolvente.Length - 1 : 0);
            abierta = envolvente != null && envolvente.Length > 0 && envolvente[c] > 0.22f;
        }
        else abierta = hablando && !esperandoVoz && Mathf.Sin(t * 19f) > -0.3f;
        abierta |= Time.time < risaHasta;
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

        // ---- Voz: la real de Windows si hay; si no (o si tarda), balbucea las vocales de lo que dice ----
        if (hablando)
        {
            if (dicho != dichoAntes)
            {
                dichoAntes = dicho; letra = 0; siguienteLetra = 0; balbuceoForzado = false;
                if (VozElla.Disponible && !string.IsNullOrEmpty(dicho)) Pronunciar(dicho);
            }
            if (esperandoVoz && Time.time - esperaDesde > 1.6f) { esperandoVoz = false; balbuceoForzado = true; pedidoVoz++; }
            bool conVoz = VozElla.Disponible && !balbuceoForzado && !string.IsNullOrEmpty(dicho);
            if (!conVoz)
            {
                if (!string.IsNullOrEmpty(dicho)) Balbucear();
                else if (Time.time > siguienteBlip) { Sonidos.I?.Blip(tonoVoz); siguienteBlip = Time.time + Random.Range(0.07f, 0.11f); }
            }
        }
        if (VozSonando) Rutear();
        Gesticular();
    }

    // Pide la voz a Windows y la reproduce en cuanto llega (si para entonces ya dijo otra cosa, se descarta)
    public void Pronunciar(string texto)
    {
        if (!VozElla.Disponible || string.IsNullOrWhiteSpace(texto)) return;
        if (!fuente)
        {
            fuente = cabeza.gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false; fuente.spatialBlend = 1f; fuente.minDistance = 1.6f; fuente.maxDistance = 22f;
            fuente.rolloffMode = AudioRolloffMode.Linear; fuente.dopplerLevel = 0;
            radio = cabeza.gameObject.AddComponent<AudioLowPassFilter>();
            radio.cutoffFrequency = 3200f; radio.enabled = false;
        }
        int este = ++pedidoVoz;
        esperandoVoz = true; esperaDesde = Time.time;
        if (fuente.isPlaying) fuente.Stop();
        VozElla.I.Pedir(texto, tonoReal, rapidezReal, (clip, env) =>
        {
            if (este != pedidoVoz || !this) return;
            esperandoVoz = false;
            if (clip == null) { balbuceoForzado = true; return; }
            envolvente = env;
            fuente.clip = clip;
            fuente.pitch = tonoReal;
            Rutear();
            fuente.Play();
            Debug.Log($"WINGMEN-HABLA: dice {clip.length:0.0} s · tono {tonoReal:0.00} · {(fuente.spatialBlend < 0.5f ? "por el audífono" : "en la mesa")}");
        });
    }

    // ¿Quién la oye y cómo? Cerca de la mesa, en 3D. El equipo de la Van, por el audífono (más bajito con la señal débil).
    void Rutear()
    {
        bool porRadio = false; float senal = 1f;
        var r = Red.I;
        if (r != null && r.Modo == ModoJuego.Wingman && (r.MiRol == RolJugador.Wingman || r.MiRol == RolJugador.Ayudante) && r.jugador)
        {
            // En la Van (o lejos de la mesa) se oye por el micrófono escondido, no a través de la pared
            var yo = r.jugador.transform.position;
            porRadio = (Manejo.I && (Manejo.I.Adentro(yo) || Manejo.I.Manejando)) || (r.van && r.van.EnConsola) || (Laptop.I && Laptop.I.Sentado)
                       || Lugares.DistPlano(yo, Lugares.MesaCita) > 7f;
        }
        if (porRadio)
        {
            senal = Mundo.I ? Mundo.I.Senal : 1f;
        }
        fuente.spatialBlend = porRadio ? 0f : 1f;
        fuente.volume = Config.Efectos * (porRadio ? 0.85f * senal : 1f);
        radio.enabled = porRadio;
    }

    // Recorre el texto: cada vocal (después de una consonante) es una sílaba con su tono; la puntuación es pausa.
    void Balbucear()
    {
        if (Time.time < siguienteLetra || letra >= dicho.Length) return;
        char c = char.ToLowerInvariant(Quitar(dicho[letra]));
        char antes = letra > 0 ? char.ToLowerInvariant(Quitar(dicho[letra - 1])) : ' ';
        letra++;
        float paso = 1f / rapidezVoz;
        if (".,!?…;:".IndexOf(c) >= 0) { siguienteLetra = Time.time + paso * (c == ',' ? 3f : 5f); return; }
        siguienteLetra = Time.time + paso;
        if ("aeiou".IndexOf(c) < 0 || "aeiou".IndexOf(antes) >= 0) return;
        // El tono sube con la emoción: feliz/enamorada más agudo, molesta más grave; la pregunta sube al final
        float emo = Actual == Expresion.Feliz || Actual == Expresion.Risa ? 1.08f : Actual == Expresion.Enamorada ? 1.05f : Actual == Expresion.Molesta ? 0.9f : 1f;
        bool pregunta = dicho.TrimEnd().EndsWith("?") && letra > dicho.Length - 6;
        float tono = tonoVoz * emo * (pregunta ? 1.15f : 1f) * (1f + Random.Range(-saltoVoz, saltoVoz));
        Sonidos.I?.Vocal(c, tono, 0.45f);
    }

    static char Quitar(char c) => c switch { 'á' => 'a', 'é' => 'e', 'í' => 'i', 'ó' => 'o', 'ú' => 'u', 'Á' => 'a', 'É' => 'e', 'Í' => 'i', 'Ó' => 'o', 'Ú' => 'u', _ => c };

    // Aplaude emocionada (cuando le sirven algo o le traen su antojo)
    public void Aplaudir(float duracion = 1.2f) { aplaudirHasta = Time.time + duracion; }

    void Gesticular()
    {
        if (partes == null || !partes.hombroIzq || !partes.hombroDer) return;
        if (!basesListas) { baseHombroIzq = partes.hombroIzq.localRotation; baseHombroDer = partes.hombroDer.localRotation; basesListas = true; }
        Vector3 izq = Vector3.zero, der = Vector3.zero;
        if (Time.time < aplaudirHasta)
        {
            float palma = Mathf.Abs(Mathf.Sin(Time.time * 16f));
            izq = new Vector3(-30f, 0, -25f + palma * 18f); der = new Vector3(-30f, 0, 25f - palma * 18f);
        }
        else if (hablando || VozSonando)
        {
            // Cada tanto cambia de gesto: mano arriba explicando, las dos manos abiertas, mano al pecho
            if (Time.time > siguienteGesto)
            {
                siguienteGesto = Time.time + Random.Range(0.9f, 1.8f);
                switch (Random.Range(0, 4))
                {
                    case 0: gestoIzq = Vector3.zero; gestoDer = new Vector3(-35f, 0, 18f); break;
                    case 1: gestoIzq = new Vector3(-22f, 0, -22f); gestoDer = new Vector3(-22f, 0, 22f); break;
                    case 2: gestoIzq = Vector3.zero; gestoDer = new Vector3(-28f, 0, 38f); break;
                    default: gestoIzq = gestoDer = Vector3.zero; break;
                }
            }
            float vaiven = Mathf.Sin(Time.time * 6f) * 6f;
            izq = gestoIzq + new Vector3(vaiven * (gestoIzq == Vector3.zero ? 0 : 1), 0, 0);
            der = gestoDer + new Vector3(vaiven * (gestoDer == Vector3.zero ? 0 : 1), 0, 0);
        }
        partes.hombroIzq.localRotation = Quaternion.Slerp(partes.hombroIzq.localRotation, baseHombroIzq * Quaternion.Euler(izq), Time.deltaTime * 8f);
        partes.hombroDer.localRotation = Quaternion.Slerp(partes.hombroDer.localRotation, baseHombroDer * Quaternion.Euler(der), Time.deltaTime * 8f);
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
