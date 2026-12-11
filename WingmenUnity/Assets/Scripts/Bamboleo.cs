// Movimiento de "vida" para los NPCs: respiran, se balancean y a veces voltean a verte.
using UnityEngine;

public class Bamboleo : MonoBehaviour
{
    public Transform cuerpo;
    public Transform cabeza;
    public float velocidad = 1.6f;
    public float amplitud = 0.025f;
    public bool voltea = true;   // si te voltea a ver cuando pasas cerca

    float fase;
    Vector3 escalaCuerpo, posCabeza;
    Quaternion rotCabeza;
    Transform camara;
    bool curioso; float hastaMirar, siguienteMirada;   // solo algunos voltean, y por poquito

    void Start()
    {
        fase = Random.value * 10f;
        velocidad *= Random.Range(0.8f, 1.25f);
        if (cuerpo) escalaCuerpo = cuerpo.localScale;
        if (cabeza) { posCabeza = cabeza.localPosition; rotCabeza = cabeza.localRotation; }
        if (Camera.main) camara = Camera.main.transform;
        curioso = Random.value < 0.4f;
        siguienteMirada = Time.time + Random.Range(2f, 8f);
    }

    void Update()
    {
        float t = Time.time * velocidad + fase;
        float s = Mathf.Sin(t);
        if (cuerpo) cuerpo.localScale = new Vector3(escalaCuerpo.x * (1f - s * amplitud * 0.5f), escalaCuerpo.y * (1f + s * amplitud), escalaCuerpo.z);
        if (!cabeza) return;

        cabeza.localPosition = posCabeza + Vector3.up * s * amplitud * 0.6f;

        // Si pasas cerca, te voltean a ver (es lo que en el juego sube la sospecha).
        Quaternion objetivo = rotCabeza * Quaternion.Euler(0, Mathf.Sin(t * 0.37f) * 25f, Mathf.Sin(t * 0.5f) * 5f);
        bool cerca = voltea && curioso && camara && Vector3.Distance(camara.position, cabeza.position) < 3f;
        if (cerca && Time.time > siguienteMirada && hastaMirar < Time.time) { hastaMirar = Time.time + Random.Range(1.2f, 2.5f); siguienteMirada = hastaMirar + Random.Range(6f, 14f); }
        if (cerca && Time.time < hastaMirar)
        {
            Vector3 d = camara.position - cabeza.position;
            if (d.sqrMagnitude > 0.01f) objetivo = Quaternion.LookRotation(d);
            cabeza.rotation = Quaternion.Slerp(cabeza.rotation, objetivo, Time.deltaTime * 4f);
        }
        else cabeza.localRotation = Quaternion.Slerp(cabeza.localRotation, objetivo, Time.deltaTime * 2f);
    }
}
