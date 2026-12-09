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
        camara.localPosition = new Vector3(0, 1.6f, 0);
        camara.localRotation = Quaternion.identity;
        pitch = velY = 0;
        cc.enabled = true;
    }

    void Start() { BloquearCursor(true); }

    public static void BloquearCursor(bool bloquear)
    {
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !bloquear;
    }

    void Update()
    {
        if (PanelConfig.Abierto) return;
        if (Input.GetKeyDown(KeyCode.Escape)) BloquearCursor(false);
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) BloquearCursor(true);

        float mx = 0, my = 0;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            mx = Input.GetAxis("Mouse X") * Config.Sensibilidad;
            my = Input.GetAxis("Mouse Y") * Config.Sensibilidad;
        }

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

        Vector3 mov = transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical");
        if (mov.sqrMagnitude > 1f) mov.Normalize();
        float v = velocidad * (Input.GetKey(KeyCode.LeftShift) ? 1.7f : 1f);

        if (cc.isGrounded) velY = -1f;
        else velY += Physics.gravity.y * Time.deltaTime;

        cc.Move((mov * v + Vector3.up * velY) * Time.deltaTime);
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
