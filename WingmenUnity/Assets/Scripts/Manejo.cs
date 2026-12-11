// Manejar la Van. Cualquiera del equipo (menos el Galán) se sube al volante desde adentro con E y la mueve
// por la calle con WASD (o el control); ESPACIO freno de mano, E para bajarse. Sirve para quitarla de la ventana cuando Ella voltea.
// Si la alejas demasiado, las cámaras ocultas pierden la señal.
// Quien esté adentro de la Van (parado o sentado en la consola o la laptop) se mueve con ella.
using UnityEngine;

public class Manejo : MonoBehaviour
{
    public static Manejo I;

    public Transform carroceria;     // la Van completa (su origen es el centro, el frente apunta a +X)
    public Transform volante;        // donde se para uno para subirse a manejar (adentro, junto a la cabina)

    public bool Manejando { get; private set; }
    public float BajoEn { get; private set; } = -10f;   // para que la misma E no lo vuelva a subir

    const float MitadLargo = 2.7f, MitadAncho = 1.45f;
    float velocidad, siguienteEnvio;
    Vector3 posAntes; Quaternion rotAntes;
    Vector3 camPos;

    void Awake() { I = this; }

    bool yaSubioPrueba;
    bool prueba;   // -wingmen-manejar: se sube solo y acelera (para capturas)

    void Start()
    {
        posAntes = carroceria.position; rotAntes = carroceria.rotation;
        prueba = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-manejar") >= 0;
    }

    public bool Adentro(Vector3 p)
    {
        var l = Quaternion.Inverse(carroceria.rotation) * (p - carroceria.position);
        return Mathf.Abs(l.x) < MitadLargo && Mathf.Abs(l.z) < MitadAncho && l.y < 3f;
    }

    // Las puertas de la cabina por fuera (lado = +1 la de la banqueta, -1 la de la calle), en coordenadas de la Van
    public Vector3 PuertaCabina(int lado) => carroceria.position + carroceria.rotation * new Vector3(3.05f, 0.05f, lado * 2.05f);
    int puertaUsada;   // 0 = se subió adentro (al volante); ±1 = por la puerta de la cabina

    public void Subir() => Subir(0);
    public void Subir(int puerta)
    {
        if (Manejando) return;
        puertaUsada = puerta;
        long c = Mundo.I.Conductor;
        if (c >= 0 && Unity.Netcode.NetworkManager.Singleton && c != (long)Unity.Netcode.NetworkManager.Singleton.LocalClientId) return;
        Manejando = true;
        velocidad = 0; volanteAng = 0; subidoEn = Time.time;
        Red.I.jugador.enabled = false;
        camPos = Red.I.jugador.camara.position;
        Sonidos.I?.Pop();
    }

    public void Bajar()
    {
        if (!Manejando) return;
        Manejando = false; BajoEn = Time.time;
        Mundo.I.Accion("bajar");
        var j = Red.I.jugador;
        // Afuera, por la puerta de atrás. Antes te dejaba parado junto al volante (adentro), donde lo más
        // cercano otra vez era "Manejar la Van": cada E te volvía a subir y parecía que no te podías bajar.
        // Si se subió por la puerta de la cabina, se baja por esa misma
        var afuera = puertaUsada != 0 ? PuertaCabina(puertaUsada) : carroceria.position + carroceria.rotation * new Vector3(-3.4f, 0.05f, 0);
        var mira = puertaUsada != 0 ? carroceria.rotation * new Vector3(0, 0, puertaUsada) : -carroceria.right;
        j.Teletransportar(afuera, Quaternion.LookRotation(mira));
        Debug.Log($"WINGMEN-VAN: te bajaste del volante; quedaste en {afuera} (¿adentro de la Van? {Adentro(afuera)})");
        j.enabled = true;
        Sonidos.I?.Pop();
    }

    // Modelo de bicicleta: el volante gira poco a poco, la Van dobla según su velocidad y la distancia entre ejes,
    // frena fuerte, y al pegar con la banqueta resbala a lo largo en vez de quedarse trabada.
    const float EntreEjes = 3.4f, MaxVolante = 40f, MaxAdelante = 9f, MaxReversa = 4.5f;
    float volanteAng, subidoEn, giroLlantas;
    readonly System.Collections.Generic.List<Transform> llantas = new System.Collections.Generic.List<Transform>();
    readonly System.Collections.Generic.List<Quaternion> basesLlantas = new System.Collections.Generic.List<Quaternion>();

    bool Valida(Vector3 pos, Quaternion rot)
    {
        var frente = rot * Vector3.right * 2.1f;
        if (!Lugares.EnLaCalle(pos + frente, 0.75f) || !Lugares.EnLaCalle(pos - frente, 0.75f)) return false;
        if (Trafico.I && (Trafico.I.Choca(pos + frente * 0.8f, 0.9f) || Trafico.I.Choca(pos - frente * 0.8f, 0.9f))) return false;
        return true;
    }

    void Update()
    {
        if (prueba && !yaSubioPrueba && !Manejando && Red.I.RolAsignado && Red.I.MiRol != RolJugador.Galan && Time.realtimeSinceStartup > 9f) { yaSubioPrueba = true; Subir(); }
        if (!Manejando) return;
        if (Time.time - subidoEn > 0.3f && (Teclas.Abajo(KeyCode.E) || Mando.Boton(Mando.B.B))) { Bajar(); return; }
        // ¿Atorada? R la regresa a su lugar de siempre
        if (Teclas.Abajo(KeyCode.R) || Mando.Boton(Mando.B.Y))
        {
            velocidad = 0; volanteAng = 0;
            carroceria.SetPositionAndRotation(new Vector3(Lugares.VanInicio.x, carroceria.position.y, Lugares.VanInicio.z), Quaternion.identity);
            Sonidos.I?.Pop();
            return;
        }
        float dt = Time.deltaTime;
        float acel = prueba && !Tactil.Activo ? 1f : Mathf.Clamp(Input.GetAxisRaw("Vertical") + Tactil.Mover.y + Mando.Gatillo(true) - Mando.Gatillo(false), -1f, 1f);
        float giro = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + Tactil.Mover.x + Mando.StickIzq.x, -1f, 1f);
        bool freno = Teclas.Mantiene(KeyCode.Space) || Mando.Boton(Mando.B.A, true);

        // Acelerar / frenar / reversa
        if (freno) velocidad = Mathf.MoveTowards(velocidad, 0, 18f * dt);
        else if (acel != 0)
        {
            bool frenando = Mathf.Sign(acel) != Mathf.Sign(velocidad) && Mathf.Abs(velocidad) > 0.2f;
            float fuerza = frenando ? 16f : acel > 0 ? Mathf.Lerp(6f, 2.5f, velocidad / MaxAdelante) : 5f;
            velocidad += acel * fuerza * dt;
        }
        else velocidad = Mathf.MoveTowards(velocidad, 0, (2.5f + Mathf.Abs(velocidad) * 0.15f) * dt);
        velocidad = Mathf.Clamp(velocidad, -MaxReversa, MaxAdelante);

        // Volante: se mueve suave y gira menos a alta velocidad (para que no se voltee de lado)
        // Más fácil: el volante responde rápido y regresa solo al soltarlo
        float maximo = Mathf.Lerp(MaxVolante, 20f, Mathf.Abs(velocidad) / MaxAdelante);
        volanteAng = Mathf.MoveTowards(volanteAng, giro * maximo, (giro != 0 ? 220f : 300f) * dt);

        float giroYaw = velocidad / EntreEjes * Mathf.Tan(volanteAng * Mathf.Deg2Rad) * Mathf.Rad2Deg * dt;
        var rot = Quaternion.Euler(0, carroceria.eulerAngles.y + giroYaw, 0);
        var paso = rot * Vector3.right * velocidad * dt;
        var pos = carroceria.position + paso;

        bool atorada = !Valida(carroceria.position, carroceria.rotation);   // si ya está mal puesta, se deja salir
        if (!atorada && !Valida(pos, rot))
        {
            // Resbala: intenta moverse solo en X o solo en Z, conservando el giro si se puede
            var px = carroceria.position + new Vector3(paso.x, 0, 0);
            var pz = carroceria.position + new Vector3(0, 0, paso.z);
            if (Mathf.Abs(velocidad) > 5f) { Temblor.Temblar(0.04f, 0.25f); Sonidos.I?.Buzzer(); }
            if (Valida(px, rot)) pos = px;
            else if (Valida(pz, rot)) pos = pz;
            else if (Valida(carroceria.position, rot)) pos = carroceria.position;
            else { pos = carroceria.position; rot = carroceria.rotation; }
            velocidad *= 0.55f;
            if (pos == carroceria.position) velocidad = -velocidad * 0.15f;
        }
        float avance = Vector3.Dot(pos - carroceria.position, carroceria.right);
        carroceria.SetPositionAndRotation(pos, rot);
        if (llantas.Count == 0) Autos.BuscarLlantas(carroceria, llantas, basesLlantas);
        Autos.GirarLlantas(llantas, basesLlantas, avance, volanteAng, ref giroLlantas);

        if (Time.time > siguienteEnvio)
        {
            siguienteEnvio = Time.time + 1f / 15f;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            Mundo.I.Accion($"van {pos.x.ToString("0.###", ci)} {pos.z.ToString("0.###", ci)} {carroceria.eulerAngles.y.ToString("0.#", ci)}");
        }
    }

    void LateUpdate()
    {
        // Lleva consigo a quien esté adentro
        var j = Red.I ? Red.I.jugador : null;
        bool cambio = (carroceria.position - posAntes).sqrMagnitude > 1e-8f || Quaternion.Angle(carroceria.rotation, rotAntes) > 0.001f;
        if (j && cambio && (Manejando || Adentro(j.transform.position)))
        {
            var giro = carroceria.rotation * Quaternion.Inverse(rotAntes);
            var nueva = carroceria.position + giro * (j.transform.position - posAntes);
            j.Arrastrar(nueva, giro);
        }
        posAntes = carroceria.position; rotAntes = carroceria.rotation;

        if (Manejando && j)
        {
            // Cámara detrás de la Van: se aleja con la velocidad, se adelanta un poco hacia donde da vuelta
            // y no se mete a los edificios (se queda sobre la calle).
            float lejos = 6.5f + Mathf.Abs(velocidad) * 0.2f;
            var atras = velocidad < -0.5f ? 1f : -1f;
            var meta = carroceria.position + carroceria.rotation * new Vector3(atras * lejos, 3.6f, -volanteAng * 0.04f);
            camPos = Vector3.Lerp(camPos, meta, 1f - Mathf.Exp(-Time.deltaTime * 4f));
            j.camara.position = camPos;
            var mira = carroceria.position + Vector3.up * 1.1f + carroceria.right * (2f + velocidad * 0.25f) * -atras;
            j.camara.rotation = Quaternion.Slerp(j.camara.rotation, Quaternion.LookRotation(mira - camPos), 1f - Mathf.Exp(-Time.deltaTime * 8f));
        }
    }

    // ================= INTERFAZ =================
    Texture2D blanco; GUIStyle estilo;
    void OnGUI()
    {
        if (!Manejando) return;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter };
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala;
        bool ventana = Mundo.VanEnLaVentana(carroceria.position);
        bool senal = Mundo.I.VanConSenal;
        float nivel = Mundo.I.Senal;
        string estado = ventana ? "<color=#B0182E>Enfrente de la ventana: Ella la puede ver</color>"
                      : !senal ? "<color=#B0182E>¡Muy lejos: se perdió la conexión con la mesa!</color>"
                      : nivel < 1f ? $"<color=#8A5A00>Señal débil ({nivel * 100:0}%): se oye bajito y con estática</color>"
                      : "<color=#1E6B2E>Escondida y con buena señal</color>";
        var r = new Rect(W / 2 - 260, 16, 520, 64);
        Estilo.Tarjeta(r, Estilo.Crema, 10, 5, 2.5f);
        estilo.fontSize = 18; estilo.normal.textColor = Estilo.Tinta; estilo.font = Estilo.Titulo; estilo.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(r.x, r.y + 4, r.width, 30), $"<b>MANEJANDO LA VAN</b>   {Mathf.Abs(velocidad) * 3.6f:0} km/h", estilo);
        estilo.fontSize = 14;
        GUI.Label(new Rect(r.x, r.y + 32, r.width, 26), estado, estilo);
        var e = Mundo.I.Estado;
        if (e.ventanaQueda > 0)
        {
            var a = new Rect(W / 2 - 260, 90, 520, 36);
            GUI.DrawTexture(a, blanco, ScaleMode.StretchToFill, true, 0, new Color(0.8f, 0.15f, 0.2f, 0.85f), 0, 10);
            estilo.fontSize = 16;
            GUI.Label(a, $"¡Ella va a voltear a la calle en {e.ventanaQueda:0} s!", estilo);
        }
        estilo.fontSize = 13; estilo.normal.textColor = new Color(1, 1, 1, 0.7f);
        if (!Tactil.Activo) GUI.Label(new Rect(0, 720 - 34, W, 24), Mando.Conectado ? "RT acelerar  ·  LT frenar/reversa  ·  stick girar  ·  A freno de mano  ·  Y regresar a su lugar  ·  B soltar el volante" : "W/S acelerar y frenar  ·  A/D girar  ·  ESPACIO freno  ·  R regresar a su lugar  ·  E soltar el volante", estilo);
    }
}
