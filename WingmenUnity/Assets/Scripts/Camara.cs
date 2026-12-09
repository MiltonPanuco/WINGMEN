// La cámara con la que está viendo este jugador (Camera.main a veces es la de los monitores de la Van).
using UnityEngine;

public static class Camara
{
    public static Transform Activa
    {
        get
        {
            if (Red.I && Red.I.jugador && Red.I.jugador.camara && Red.I.jugador.camara.gameObject.activeInHierarchy)
            {
                var c = Red.I.jugador.camara.GetComponent<Camera>();
                if (!c || c.enabled) return Red.I.jugador.camara;
            }
            return Camera.main ? Camera.main.transform : null;
        }
    }
}
