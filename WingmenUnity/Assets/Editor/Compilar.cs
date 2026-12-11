// Arma el juego:
//   Windows → C:\dev\Juego\Build\FloresYPlomeria.exe
//   Android → C:\dev\Juego\Build\Android\FloresYPlomeria.apk (necesita el módulo Android de Unity)
//   iPhone  → C:\dev\Juego\Build\iOS (proyecto de Xcode; el .ipa se arma en una Mac con Xcode)
// Menú de Unity: Flores y Plomería > Armar el juego (...)
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Compilar
{
    public const string Salida = "../Build/FloresYPlomeria.exe";
    public const string Nombre = "Flores y Plomería";
    public const string Identificador = "com.floresyplomeria.juego";

    // Lo que solo sirve en Windows (Whisper pesa 250 MB y la voz de Ella usa PowerShell): no va en el celular
    static readonly string[] SoloWindows = { "Assets/StreamingAssets/whisper", "Assets/StreamingAssets/habla.ps1", "Assets/StreamingAssets/oido.ps1" };
    const string Apartado = "../Build/_solo_windows";

    [MenuItem("Flores y Plomería/Armar el juego (Android)")]
    public static void Android()
    {
        ComunMovil(NamedBuildTarget.Android);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;
        EditorUserBuildSettings.buildAppBundle = false;      // .apk para instalarlo directo en el teléfono
        Armar(BuildTarget.Android, "../Build/Android/FloresYPlomeria.apk");
    }

    [MenuItem("Flores y Plomería/Armar el juego (iPhone, proyecto de Xcode)")]
    public static void iOS()
    {
        ComunMovil(NamedBuildTarget.iOS);
        PlayerSettings.iOS.microphoneUsageDescription = "Para hablar por voz con tu equipo durante la cita.";
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.requiresPersistentWiFi = true;
        Armar(BuildTarget.iOS, "../Build/iOS");
    }

    static void ComunMovil(NamedBuildTarget t)
    {
        PlayerSettings.productName = Nombre;
        PlayerSettings.SetApplicationIdentifier(t, Identificador);
        PlayerSettings.runInBackground = false;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        AssetDatabase.ImportAsset("Assets/Icono/icono.png");
        var icono = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icono/icono.png");
        if (icono) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icono });
    }

    static void Armar(BuildTarget destino, string salida)
    {
        var movidos = new List<(string desde, string hacia)>();
        BuildReport reporte = null;
        try
        {
            // Se apartan los archivos de Windows (con su .meta) y se regresan pase lo que pase
            Directory.CreateDirectory(Apartado);
            foreach (var p in SoloWindows)
                foreach (var f in new[] { p, p + ".meta" })
                {
                    if (!File.Exists(f) && !Directory.Exists(f)) continue;
                    string hacia = Path.Combine(Apartado, Path.GetFileName(f));
                    if (Directory.Exists(f)) Directory.Move(f, hacia); else File.Move(f, hacia);
                    movidos.Add((f, hacia));
                }
            AssetDatabase.Refresh();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(salida)));
            reporte = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Restaurante.unity" },
                locationPathName = salida,
                target = destino,
                options = BuildOptions.None,
            });
        }
        finally
        {
            foreach (var (desde, hacia) in movidos)
                if (Directory.Exists(hacia)) Directory.Move(hacia, desde); else if (File.Exists(hacia)) File.Move(hacia, desde);
            AssetDatabase.Refresh();
        }
        if (reporte == null) { if (Application.isBatchMode) EditorApplication.Exit(1); return; }
        var r = reporte.summary;
        if (r.result == BuildResult.Succeeded)
            Debug.Log($"WINGMEN: juego armado para {destino} en {Path.GetFullPath(salida)} ({r.totalSize / (1024 * 1024)} MB)");
        else
            Debug.LogError($"WINGMEN: falló el armado para {destino} ({r.result}, {r.totalErrors} errores)");
        if (Application.isBatchMode) EditorApplication.Exit(r.result == BuildResult.Succeeded ? 0 : 1);
    }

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
            options = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-limpio") >= 0 ? BuildOptions.CleanBuildCache : BuildOptions.None,
        };
        var reporte = BuildPipeline.BuildPlayer(opciones);
        if (reporte == null) { if (Application.isBatchMode) EditorApplication.Exit(1); return; }
        var r = reporte.summary;
        if (r.result == BuildResult.Succeeded)
            Debug.Log($"WINGMEN: juego armado en {System.IO.Path.GetFullPath(Salida)} ({r.totalSize / (1024 * 1024)} MB)");
        else
            Debug.LogError($"WINGMEN: falló el armado ({r.result}, {r.totalErrors} errores)");
        if (Application.isBatchMode) EditorApplication.Exit(r.result == BuildResult.Succeeded ? 0 : 1);
    }
}
