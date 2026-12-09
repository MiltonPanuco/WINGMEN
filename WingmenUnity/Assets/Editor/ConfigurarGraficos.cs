// Crea el asset de URP, lo activa en todos los niveles de calidad y crea el perfil de postprocesado.
// Menú de Unity: Flores y Plomería > Configurar gráficos (URP).
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ConfigurarGraficos
{
    public const string Carpeta = "Assets/Render";
    public const string RutaPerfil = Carpeta + "/Postprocesado.asset";

    [MenuItem("Flores y Plomería/Configurar gráficos (URP)")]
    public static void Configurar()
    {
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets", "Render");

        // Renderer y asset de URP
        string rutaRenderer = Carpeta + "/Renderer.asset";
        string rutaAsset = Carpeta + "/URP.asset";
        AssetDatabase.DeleteAsset(rutaAsset);
        AssetDatabase.DeleteAsset(rutaRenderer);

        var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
        renderer.renderingMode = RenderingMode.Forward;
        if (renderer.postProcessData == null)
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        AssetDatabase.CreateAsset(renderer, rutaRenderer);

        var urp = UniversalRenderPipelineAsset.Create(renderer);
        urp.supportsHDR = true;
        urp.msaaSampleCount = 4;
        urp.shadowDistance = 35f;
        urp.mainLightShadowmapResolution = 2048;
        urp.maxAdditionalLightsCount = 8;
        AssetDatabase.CreateAsset(urp, rutaAsset);

        GraphicsSettings.defaultRenderPipeline = urp;
        int actual = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = urp;
        }
        QualitySettings.SetQualityLevel(actual, false);

        CrearPerfil();
        AssetDatabase.SaveAssets();
        Debug.Log("WINGMEN: URP configurado. Post-process data: " + (renderer.postProcessData != null));
    }

    // Look de caricatura nocturna: colores vivos, neones que brillan y bordes oscuros.
    static void CrearPerfil()
    {
        AssetDatabase.DeleteAsset(RutaPerfil);
        var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(perfil, RutaPerfil);

        var bloom = perfil.Add<Bloom>(true);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(1.1f);
        bloom.scatter.Override(0.65f);

        var tono = perfil.Add<Tonemapping>(true);
        tono.mode.Override(TonemappingMode.Neutral);

        var color = perfil.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.35f);
        color.contrast.Override(12f);
        color.saturation.Override(28f);

        var balance = perfil.Add<WhiteBalance>(true);
        balance.temperature.Override(12f);
        balance.tint.Override(6f);

        var vineta = perfil.Add<Vignette>(true);
        vineta.intensity.Override(0.32f);
        vineta.smoothness.Override(0.45f);
        vineta.color.Override(new Color(0.12f, 0.02f, 0.1f));

        foreach (var componente in perfil.components) AssetDatabase.AddObjectToAsset(componente, perfil);
        EditorUtility.SetDirty(perfil);
    }
}
