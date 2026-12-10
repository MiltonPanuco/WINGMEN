// Ajustes que solo aplican en Android y iPhone: cuadros por segundo, pantalla siempre prendida,
// resolución interna un poco menor (los celulares tienen pantallas enormes y se calientan)
// y, en Android, el permiso de oír los avisos de "¿quién tiene la sala?" en el WiFi.
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class Movil
{
#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject candadoWifi;   // se guarda para que no lo suelte el recolector
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Preparar()
    {
        if (!Application.isMobilePlatform) return;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
        {
            urp.renderScale = Screen.height > 900 ? 0.75f : 0.9f;
            // Lo que más cuesta en un teléfono: antialias x4, sombras lejanas y muchas luces por objeto
            urp.msaaSampleCount = 2;
            urp.shadowDistance = 22f;
            urp.maxAdditionalLightsCount = 4;
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        // Muchos Android tiran los paquetes de broadcast del WiFi si nadie tiene este "candado"
        try
        {
            using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var ctx = act.Call<AndroidJavaObject>("getApplicationContext"))
            using (var wifi = ctx.Call<AndroidJavaObject>("getSystemService", "wifi"))
            {
                candadoWifi = wifi.Call<AndroidJavaObject>("createMulticastLock", "wingmen-sala");
                candadoWifi.Call("setReferenceCounted", false);
                candadoWifi.Call("acquire");
            }
            Debug.Log("WINGMEN-MOVIL: candado de WiFi listo");
        }
        catch (System.Exception e) { Debug.LogWarning("WINGMEN-MOVIL: sin candado de WiFi: " + e.Message); }
#endif
        Debug.Log($"WINGMEN-MOVIL: {SystemInfo.deviceModel} · {Screen.width}x{Screen.height} · {SystemInfo.graphicsDeviceType}");
    }

    // Ya con la escena: el resplandor (bloom) a un cuarto de resolución y sin filtro fino; en un
    // teléfono es de lo más caro del postprocesado y casi no se nota la diferencia en pantalla chica.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AligerarPostprocesado()
    {
        if (!Application.isMobilePlatform) return;
        foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
        {
            var perfil = v.profile;   // copia propia: no toca el asset
            if (perfil != null && perfil.TryGet<Bloom>(out var bloom))
            {
                bloom.highQualityFiltering.Override(false);
                bloom.downscale.Override(BloomDownscaleMode.Quarter);
            }
        }
    }
}
