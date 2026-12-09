// Cursor con el control: en cualquier menú con el ratón suelto (menú principal, F1, elegir cita, pausa,
// votación, tienda, tornamesa) el stick mueve el puntero de Windows y A hace clic.
// Así todos los menús funcionan con control sin rehacerlos. Solo en Windows y con la ventana del juego al frente.
using System.Runtime.InteropServices;
using UnityEngine;

public class CursorMando : MonoBehaviour
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Punto p);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, uint dx, uint dy, uint data, System.UIntPtr extra);
    [StructLayout(LayoutKind.Sequential)] struct Punto { public int x, y; }
    const uint Abajo = 0x02, Arriba = 0x04, Rueda = 0x800;
    const bool Disponible = true;
#else
    const bool Disponible = false;
#endif

    public static bool Activo { get; private set; }   // el último movimiento fue con el control
    Vector2 resto;
    bool apretado;
    float ruedaResto;

    void Update()
    {
        if (!Disponible || !Application.isFocused || !Mando.Conectado) { Activo = false; return; }
        if (Cursor.lockState == CursorLockMode.Locked) { Activo = false; SoltarSiHaceFalta(); return; }
        if (Input.GetAxis("Mouse X") != 0 || Input.GetAxis("Mouse Y") != 0) Activo = false;

        var st = Mando.StickIzq + Mando.StickDer;
        if (st.magnitude > 1f) st.Normalize();
        // Curva: lento para atinar, rápido para cruzar la pantalla
        float vel = Screen.height * 1.1f;
        Vector2 mov = st * st.magnitude * vel * Time.unscaledDeltaTime + resto;
        int dx = (int)mov.x, dy = (int)mov.y;
        resto = mov - new Vector2(dx, dy);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if (dx != 0 || dy != 0)
        {
            Activo = true;
            GetCursorPos(out var p);
            SetCursorPos(p.x + dx, p.y - dy);
        }
        // A = clic (se mantiene apretado mientras mantengas A, para poder arrastrar las barras)
        bool a = Mando.Boton(Mando.B.A, true);
        if (a && !apretado) { mouse_event(Abajo, 0, 0, 0, System.UIntPtr.Zero); Activo = true; }
        if (!a && apretado) mouse_event(Arriba, 0, 0, 0, System.UIntPtr.Zero);
        apretado = a;
        // Gatillos = rueda (para listas largas)
        float rueda = (Mando.Gatillo(false) - Mando.Gatillo(true)) * 600f * Time.unscaledDeltaTime + ruedaResto;
        int r = (int)rueda; ruedaResto = rueda - r;
        if (r != 0) mouse_event(Rueda, 0, 0, (uint)(r * 10), System.UIntPtr.Zero);
#endif
    }

    void SoltarSiHaceFalta()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if (apretado) { mouse_event(Arriba, 0, 0, 0, System.UIntPtr.Zero); apretado = false; }
#endif
    }

    void OnApplicationFocus(bool f) { if (!f) SoltarSiHaceFalta(); }

    // Un puntito para ver dónde está el cursor cuando se usa el control
    void OnGUI()
    {
        if (!Activo || Cursor.lockState == CursorLockMode.Locked) return;
        GUI.depth = -30;
        var m = Input.mousePosition;
        Estilo.Rect(new Rect(m.x - 9, Screen.height - m.y - 9, 18, 18), new Color(1f, 0.4f, 0.6f, 0.9f), 9, 2);
    }
}
