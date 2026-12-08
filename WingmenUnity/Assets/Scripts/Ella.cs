// La cita: voltea a ver al jugador y "habla" moviendo un poco la cabeza.
using UnityEngine;

public class Ella : MonoBehaviour
{
    public Transform cabeza;
    public Transform mirarA;
    public bool hablando;

    Vector3 escalaBase;
    float t;

    void Start()
    {
        if (cabeza) escalaBase = cabeza.localScale;
        if (!mirarA && Camera.main) mirarA = Camera.main.transform;
    }

    void Update()
    {
        if (!cabeza) return;
        if (mirarA)
        {
            Vector3 d = mirarA.position - cabeza.position;
            d.y *= 0.4f;
            if (d.sqrMagnitude > 0.01f)
                cabeza.rotation = Quaternion.Slerp(cabeza.rotation, Quaternion.LookRotation(d), Time.deltaTime * 3f);
        }

        if (hablando)
        {
            t += Time.deltaTime * 14f;
            cabeza.localScale = new Vector3(escalaBase.x, escalaBase.y * (1f + Mathf.Abs(Mathf.Sin(t)) * 0.05f), escalaBase.z);
        }
        else cabeza.localScale = Vector3.Lerp(cabeza.localScale, escalaBase, Time.deltaTime * 10f);
    }
}
