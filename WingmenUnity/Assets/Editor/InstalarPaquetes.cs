// Instala los paquetes que necesita el proyecto (URP). Se corre una vez desde la línea de comandos:
// Unity -batchmode -projectPath ... -executeMethod InstalarPaquetes.Instalar
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

public static class InstalarPaquetes
{
    static AddRequest solicitud;

    public static void Instalar()
    {
        solicitud = Client.Add("com.unity.render-pipelines.universal");
        EditorApplication.update += Revisar;
    }

    static void Revisar()
    {
        if (!solicitud.IsCompleted) return;
        EditorApplication.update -= Revisar;
        if (solicitud.Status == StatusCode.Success)
        {
            Debug.Log("WINGMEN: instalado " + solicitud.Result.packageId);
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError("WINGMEN: no se pudo instalar: " + solicitud.Error.message);
            EditorApplication.Exit(1);
        }
    }
}
