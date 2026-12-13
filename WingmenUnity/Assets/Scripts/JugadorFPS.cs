// Movimiento en primera persona: WASD para caminar, mouse para mirar, Shift para correr.
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class JugadorFPS : MonoBehaviour
{
    public Transform camara;
    public float velocidad = 3.2f;

    public bool Sentado { get; private set; }

    CharacterController cc;
    float pitch, velY;
    float yawSentado, pitchSentado;
    Quaternion rotacionSentado;

    Vector3 inicioPos; Quaternion inicioRot;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        inicioPos = transform.position;
        inicioRot = transform.rotation;
    }

    // Regresa a la entrada, de pie (para jugar otra vez sin recargar la escena).
    public void Reiniciar()
    {
        Sentado = false;
        cc.enabled = false;
        transform.SetPositionAndRotation(inicioPos, inicioRot);
        camara.localPosition = new Vector3(0, 1.55f, 0);
        camara.localRotation = Quaternion.identity;
        pitch = velY = 0;
        cc.enabled = true;
    }

    // Mueve al jugador a otro lugar (por ejemplo, adentro de la Van). Ese lugar pasa a ser su inicio.
    public void Teletransportar(Vector3 pos, Quaternion rot)
    {
        Sentado = false;
        cc.enabled = false;
        var yaw = Quaternion.Euler(0, rot.eulerAngles.y, 0);
        transform.SetPositionAndRotation(pos, yaw);
        inicioPos = pos; inicioRot = yaw;
        camara.localPosition = new Vector3(0, 1.55f, 0);
        camara.localRotation = Quaternion.identity;
        pitch = velY = 0;
        cc.enabled = true;
    }

    // Lo mueve junto con la Van cuando la manejan (sin cambiar su punto de inicio).
    public void Arrastrar(Vector3 pos, Quaternion giro)
    {
        bool habia = cc.enabled;
        cc.enabled = false;
        var yaw = Quaternion.Euler(0, (giro * transform.rotation).eulerAngles.y, 0);
        transform.SetPositionAndRotation(pos, yaw);
        if (Sentado) rotacionSentado = giro * rotacionSentado;
        cc.enabled = habia;
    }

    // Ángulo vertical de la mirada (para que los demás vean hacia dónde ves).
    public float Pitch => Sentado ? pitchSentado : pitch;

    void Start() { BloquearCursor(true); }

    public static bool PantallaConMouse()
    {
        var r = Red.I;
        if (r == null) return false;
        return MiniCocina.Abierta || PanelProgreso.Abierto || r.EnSala || CitaManager.EnPeriodico || CitaManager.GalanEscribiendo ||
               (r.cita && r.cita.enabled && (r.cita.Eligiendo || r.cita.PanelAbierto || r.cita.Votando)) || (Rocola.I && Rocola.I.Abierta);
    }

    static int ignorarRatonHasta; static float ignorarRatonT;

    public static void BloquearCursor(bool bloquear)
    {
        if (bloquear && Cursor.lockState != CursorLockMode.Locked) { ignorarRatonHasta = Time.frameCount + 4; ignorarRatonT = Time.unscaledTime + 0.3f; }   // al centrarse el mouse da un jalón: no mover la cámara
        if (Tactil.Activo) bloquear = false;   // en el celular no hay cursor que encerrar
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !bloquear;
    }

    void Update()
    {
        if (PanelConfig.Abierto || MenuPausa.Abierta) return;
        // Pantallas que se usan con el mouse: el clic es para sus botones, no para "volver a mirar"
        if (PantallaConMouse()) { if (Cursor.lockState == CursorLockMode.Locked) BloquearCursor(false); return; }
        if (Input.GetKeyDown(KeyCode.Escape)) BloquearCursor(false);
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked && !Tactil.Activo) BloquearCursor(true);

        float mx = 0, my = 0;
        // En el celular el teléfono convierte el primer dedo (casi siempre el del joystick) en "mouse":
        // si se leyera, la palanca giraría la cámara. Ahí solo mira el arrastre de la mitad derecha.
        if (!Tactil.Activo && Cursor.lockState == CursorLockMode.Locked && Time.frameCount > ignorarRatonHasta && Time.unscaledTime > ignorarRatonT && Application.isFocused)
        {
            mx = Input.GetAxis("Mouse X") * Config.Sensibilidad;
            my = Input.GetAxis("Mouse Y") * Config.Sensibilidad;
        }
        // Celular: arrastrar en la mitad derecha
        mx += Tactil.Mirar.x; my += Tactil.Mirar.y;
        // Control: stick derecho para mirar (con curva para apuntar fino)
        var sd = Mando.StickDer;
        mx += Mathf.Sign(sd.x) * sd.x * sd.x * 160f * Config.Sensibilidad * 0.5f * Time.deltaTime;
        my += Mathf.Sign(sd.y) * sd.y * sd.y * 110f * Config.Sensibilidad * 0.5f * Time.deltaTime;

        if (Sentado)
        {
            // Sentado solo puedes mover un poco la cabeza.
            yawSentado = Mathf.Clamp(yawSentado + mx, -60f, 60f);
            pitchSentado = Mathf.Clamp(pitchSentado - my, -35f, 35f);
            camara.rotation = rotacionSentado * Quaternion.Euler(pitchSentado, yawSentado, 0);
            return;
        }

        transform.Rotate(0, mx, 0);
        pitch = Mathf.Clamp(pitch - my, -80f, 80f);
        camara.localRotation = Quaternion.Euler(pitch, 0, 0);

        var si = Mando.StickIzq + Tactil.Mover;
        Vector3 mov = transform.right * Mathf.Clamp(Input.GetAxisRaw("Horizontal") + si.x, -1, 1) + transform.forward * Mathf.Clamp(Input.GetAxisRaw("Vertical") + si.y, -1, 1);
        if (mov.sqrMagnitude > 1f) mov.Normalize();
        float v = velocidad * (Teclas.Mantiene(KeyCode.LeftShift) || Mando.Boton(Mando.B.L3, true) ? 1.7f : 1f);

        if (cc.isGrounded) velY = -1f;
        else velY += Physics.gravity.y * Time.deltaTime;

        cc.Move((mov * v + Vector3.up * velY) * Time.deltaTime);
    }

    // Se para de la silla y queda de pie en 'pos' (sin cambiar su punto de inicio).
    public void Levantar(Vector3 pos, Quaternion rot)
    {
        Sentado = false;
        cc.enabled = false;
        transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rot.eulerAngles.y, 0));
        camara.localPosition = new Vector3(0, 1.55f, 0);
        camara.localRotation = Quaternion.identity;
        pitch = velY = 0;
        cc.enabled = true;
    }

    public void Sentar(Vector3 posicionOjos, Vector3 mirarA)
    {
        Sentado = true;
        cc.enabled = false;
        transform.position = new Vector3(posicionOjos.x, transform.position.y, posicionOjos.z);
        camara.position = posicionOjos;
        rotacionSentado = Quaternion.LookRotation(mirarA - posicionOjos);
        yawSentado = pitchSentado = 0;
        camara.rotation = rotacionSentado;
    }
}
