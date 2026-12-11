using UnityEngine;

// Los muñecos son recortes de papel: para que no se vean de canto (como una tira), giran un poco
// hacia la cámara, como los recortes que se acomodan para la foto. Respeta hacia dónde ve el muñeco
// (lo que pongan Caminante, Ella, etc.): solo le suma un giro, y si la cámara le queda por la espalda, no gira.
public class Papel : MonoBehaviour
{
    const float GiroMaximo = 45f;
    Quaternion aplicado, base_;
    bool tieneBase;
    float giroVis;

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam) return;
        // Si alguien más movió la rotación desde el último cuadro, esa es la nueva base
        if (!tieneBase || Quaternion.Angle(transform.rotation, aplicado) > 0.01f) { base_ = transform.rotation; tieneBase = true; }
        var dir = cam.transform.position - transform.position; dir.y = 0;
        var frente = base_ * Vector3.forward; frente.y = 0;
        float giro = 0;
        if (dir.sqrMagnitude > 0.04f && frente.sqrMagnitude > 0.01f)
        {
            float ang = Vector3.SignedAngle(frente, dir, Vector3.up);
            if (Mathf.Abs(ang) < 120f) giro = Mathf.Clamp(ang, -GiroMaximo, GiroMaximo);
        }
        giroVis = Mathf.LerpAngle(giroVis, giro, 1f - Mathf.Exp(-Time.deltaTime * 6f));
        aplicado = Quaternion.AngleAxis(giroVis, Vector3.up) * base_;
        transform.rotation = aplicado;
    }
}
