// Hace girar algo sin parar (ventiladores del techo, el letrero de la taquería...).
using UnityEngine;

public class Girador : MonoBehaviour
{
    public Vector3 eje = Vector3.up;
    public float gradosPorSegundo = 120f;

    void Update() => transform.Rotate(eje, gradosPorSegundo * Time.deltaTime, Space.Self);
}
