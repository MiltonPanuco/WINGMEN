// Instala los paquetes que necesita el proyecto. Se corre desde la línea de comandos (sin -quit):
// Unity -batchmode -projectPath ... -executeMethod InstalarPaquetes.Instalar
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

public static class InstalarPaquetes
{
    static readonly string[] Paquetes =
    {
        "com.unity.render-pipelines.universal",
        "com.unity.netcode.gameobjects",   // multijugador
        "com.unity.multiplayer.playmode",  // probar varios jugadores dentro del editor
        "com.unity.services.multiplayer",  // Relay: unirse con un código de sala por internet
        "com.unity.services.vivox",        // chat de voz
    };

    static AddAndRemoveRequest solicitud;

    public static void Instalar()
    {
        solicitud = Client.AddAndRemove(Paquetes, null);
        EditorApplication.update += Revisar;
    }

    static void Revisar()
    {
        if (!solicitud.IsCompleted) return;
        EditorApplication.update -= Revisar;
        if (solicitud.Status == StatusCode.Success)
        {
            foreach (var p in solicitud.Result)
                if (System.Array.IndexOf(Paquetes, p.name) >= 0) Debug.Log("WINGMEN: instalado " + p.packageId);
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError("WINGMEN: no se pudo instalar: " + solicitud.Error.message);
            EditorApplication.Exit(1);
        }
    }
}
