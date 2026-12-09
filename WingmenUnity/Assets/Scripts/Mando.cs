// Control de Xbox (o cualquiera tipo XInput) con el Input Manager clásico de Unity.
// Ejes "Mando*" están dados de alta en ProjectSettings/InputManager.asset.
// Botones en Windows: A=0 B=1 X=2 Y=3 LB=4 RB=5 BACK=6 START=7 L3=8 R3=9.
using UnityEngine;

public static class Mando
{
    public enum B { A = 0, B = 1, X = 2, Y = 3, LB = 4, RB = 5, Back = 6, Start = 7, L3 = 8, R3 = 9, Arriba = 20, Abajo = 21, Izq = 22, Der = 23 }

    static float revisado; static bool conectado;
    public static bool Conectado
    {
        get
        {
            if (Time.unscaledTime > revisado)
            {
                revisado = Time.unscaledTime + 2f;
                conectado = false;
                foreach (var n in Input.GetJoystickNames()) if (!string.IsNullOrEmpty(n)) { conectado = true; break; }
            }
            return conectado;
        }
    }

    static float Eje(string n) { try { return Input.GetAxisRaw(n); } catch { return 0; } }

    public static Vector2 StickIzq => Conectado ? new Vector2(Eje("MandoLX"), Eje("MandoLY")) : Vector2.zero;
    public static Vector2 StickDer => Conectado ? new Vector2(Eje("MandoRX"), Eje("MandoRY")) : Vector2.zero;
    public static float Gatillo(bool derecho) => Conectado ? Mathf.Clamp01(Eje(derecho ? "MandoRT" : "MandoLT")) : 0;

    // Cruceta: se lee como eje; se convierte en "botón presionado este cuadro"
    static int cuadroCruceta = -1; static Vector2 crucetaAntes, crucetaAhora;
    static void LeerCruceta()
    {
        if (cuadroCruceta == Time.frameCount) return;
        cuadroCruceta = Time.frameCount;
        crucetaAntes = crucetaAhora;
        crucetaAhora = Conectado ? new Vector2(Mathf.Round(Eje("MandoDX")), Mathf.Round(Eje("MandoDY"))) : Vector2.zero;
    }

    // Equivalencias teclado → control para la mesa de la cita (respuestas, carta, iniciativa, celular...)
    // 1-4 = A B X Y · 5 = cruceta → · M carta = LB · I iniciativa = RB · C comodín = cruceta ← · B baño = L3
    // Flechas = cruceta · ENTER / ESPACIO = A
    public static bool Equivale(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.Alpha1: return Boton(B.A);
            case KeyCode.Alpha2: return Boton(B.B);
            case KeyCode.Alpha3: return Boton(B.X);
            case KeyCode.Alpha4: return Boton(B.Y);
            case KeyCode.Alpha5: return Boton(B.Der);
            case KeyCode.M: return Boton(B.LB);
            case KeyCode.I: return Boton(B.RB);
            case KeyCode.C: return Boton(B.Izq);
            case KeyCode.B: return Boton(B.L3);
            case KeyCode.UpArrow: return Boton(B.Arriba);
            case KeyCode.DownArrow: return Boton(B.Abajo);
            case KeyCode.LeftArrow: return Boton(B.Izq);
            case KeyCode.RightArrow: return Boton(B.Der);
            case KeyCode.Return: case KeyCode.Space: return Boton(B.A);
            default: return false;
        }
    }
    public static bool Tecla(KeyCode k) => Input.GetKeyDown(k) || Equivale(k);

    // Para la pantalla de prueba: todos los ejes que conocemos y los 20 botones
    public static readonly string[] Ejes = { "MandoLX", "MandoLY", "MandoE3", "MandoRX", "MandoRY", "MandoDX", "MandoDY", "MandoE8", "MandoLT", "MandoRT" };
    public static float LeerEje(string n) => Eje(n);

    // mantener=false: solo el cuadro en que se presiona
    public static bool Boton(B b, bool mantener = false)
    {
        if (!Conectado) return false;
        if ((int)b >= 20)
        {
            LeerCruceta();
            Vector2 dir = b == B.Arriba ? Vector2.up : b == B.Abajo ? Vector2.down : b == B.Izq ? Vector2.left : Vector2.right;
            bool ahora = Vector2.Dot(crucetaAhora, dir) > 0.5f, antes = Vector2.Dot(crucetaAntes, dir) > 0.5f;
            return mantener ? ahora : ahora && !antes;
        }
        var k = KeyCode.JoystickButton0 + (int)b;
        return mantener ? Input.GetKey(k) : Input.GetKeyDown(k);
    }
}
