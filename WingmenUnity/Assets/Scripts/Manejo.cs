// Manejar la Van. Cualquiera del equipo (menos el Galán) se sube al volante desde adentro con E y la mueve
// por la calle con WASD; ESPACIO para bajarse. Sirve para quitarla de la ventana cuando Ella voltea.
// Si la alejas demasiado, las cámaras ocultas pierden la señal.
// Quien esté adentro de la Van (parado o sentado en la consola o la laptop) se mueve con ella.
using UnityEngine;

public class Manejo : MonoBehaviour
{
    public static Manejo I;

    public Transform carroceria;     // la Van completa (su origen es el centro, el frente apunta a +X)
    public Transform volante;        // donde se para uno para subirse a manejar (adentro, junto a la cabina)

    public bool Manejando { get; private set; }

    const float MitadLargo = 2.7f, MitadAncho = 1.45f;
    float velocidad, siguienteEnvio;
    Vector3 posAntes; Quaternion rotAntes;
    Vector3 camPos;

    void Awake() { I = this; }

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

    public void Subir()
    {
        if (Manejando) return;
        long c = Mundo.I.Conductor;
        if (c >= 0 && Unity.Netcode.NetworkManager.Singleton && c != (long)Unity.Netcode.NetworkManager.Singleton.LocalClientId) return;
        Manejando = true;
        velocidad = 0;
        Red.I.jugador.enabled = false;
        camPos = Red.I.jugador.camara.position;
        Sonidos.I?.Pop();
    }

    public void Bajar()
    {
        if (!Manejando) return;
        Manejando = false;
        Mundo.I.Accion("bajar");
        var j = Red.I.jugador;
        j.Teletransportar(volante.position, Quaternion.LookRotation(-carroceria.right));
        j.enabled = true;
        Sonidos.I?.Pop();
    }

    void Update()
    {
        if (prueba && !Manejando && Red.I.RolAsignado && Red.I.MiRol != RolJugador.Galan && Time.realtimeSinceStartup > 9f) Subir();
        if (!Manejando) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)) { Bajar(); return; }
        float dt = Time.deltaTime;
        float acel = prueba ? 1f : Input.GetAxisRaw("Vertical");
        float giro = Input.GetAxisRaw("Horizontal");
        if (acel != 0) velocidad += acel * (Mathf.Sign(acel) != Mathf.Sign(velocidad) && Mathf.Abs(velocidad) > 0.1f ? 14f : 6f) * dt;
        else velocidad = Mathf.MoveTowards(velocidad, 0, 5f * dt);
        velocidad = Mathf.Clamp(velocidad, -3.5f, 9f);

        float yaw = carroceria.eulerAngles.y + giro * 70f * dt * Mathf.Clamp(velocidad / 3f, -1f, 1f);
        var rot = Quaternion.Euler(0, yaw, 0);
        var pos = carroceria.position + rot * Vector3.right * velocidad * dt;
        // Solo por la calle: se revisan el frente y la cola de la Van; si se saldría, choca y se detiene.
        var frente = rot * Vector3.right * 1.9f;
        var limitada = pos;
        if (!Lugares.EnLaCalle(pos + frente, 1.1f) || !Lugares.EnLaCalle(pos - frente, 1.1f))
        {
            if (Mathf.Abs(velocidad) > 4f) { Temblor.Temblar(0.04f, 0.25f); Sonidos.I?.Buzzer(); }
            velocidad = -velocidad * 0.2f;
            limitada = carroceria.position;
            // girar sin avanzar solo si no se mete a la banqueta
            if (!Lugares.EnLaCalle(limitada + frente, 1.1f) || !Lugares.EnLaCalle(limitada - frente, 1.1f)) rot = carroceria.rotation;
        }
        carroceria.SetPositionAndRotation(limitada, rot);

        if (Time.time > siguienteEnvio)
        {
            siguienteEnvio = Time.time + 1f / 15f;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            Mundo.I.Accion($"van {limitada.x.ToString("0.###", ci)} {limitada.z.ToString("0.###", ci)} {carroceria.eulerAngles.y.ToString("0.#", ci)}");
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
            // Cámara detrás de la Van, en tercera persona
            var meta = carroceria.position + carroceria.rotation * new Vector3(-7.5f, 4.2f, 0);
            camPos = Vector3.Lerp(camPos, meta, Time.deltaTime * 5f);
            j.camara.position = camPos;
            j.camara.rotation = Quaternion.LookRotation(carroceria.position + Vector3.up * 1.2f + carroceria.right * 2f - camPos);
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
        GUI.Label(new Rect(0, 720 - 34, W, 24), "W/S acelerar y frenar  ·  A/D girar  ·  ESPACIO bajarse", estilo);
    }
}
