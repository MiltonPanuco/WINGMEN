// Arma el juego para Windows en C:\dev\Juego\Build\FloresYPlomeria.exe
// Menú de Unity: Flores y Plomería > Armar el juego (Windows)
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Compilar
{
    public const string Salida = "../Build/FloresYPlomeria.exe";
    public const string Nombre = "Flores y Plomería";

    [MenuItem("Flores y Plomería/Armar el juego (Windows)")]
    public static void Windows()
    {
        PlayerSettings.productName = Nombre;
        PlayerSettings.runInBackground = true;          // para que el Wingman y el Galán sigan corriendo sin foco
        PlayerSettings.visibleInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.forceSingleInstance = false;
        // Ícono del .exe y de la ventana (Assets/Icono/icono.png)
        AssetDatabase.ImportAsset("Assets/Icono/icono.png");
        var icono = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icono/icono.png");
        if (icono) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icono });
        else Debug.LogWarning("WINGMEN: no encontré Assets/Icono/icono.png");

        var opciones = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Restaurante.unity" },
            locationPathName = Salida,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var reporte = BuildPipeline.BuildPlayer(opciones);
        var r = reporte.summary;
        if (r.result == BuildResult.Succeeded)
            Debug.Log($"WINGMEN: juego armado en {System.IO.Path.GetFullPath(Salida)} ({r.totalSize / (1024 * 1024)} MB)");
        else
            Debug.LogError($"WINGMEN: falló el armado ({r.result}, {r.totalErrors} errores)");
        if (Application.isBatchMode) EditorApplication.Exit(r.result == BuildResult.Succeeded ? 0 : 1);
    }
}
