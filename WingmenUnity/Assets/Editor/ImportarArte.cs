// Ajustes de importación para el arte bajado (Assets/Realista): texturas de Poly Haven y modelos 3D.
// Texturas: las que dicen _normal son mapas normales; 2048 en PC y 1024 en el celular.
// Modelos: sin cámaras ni luces, con sus materiales adentro.
using UnityEditor;

public class ImportarArte : AssetPostprocessor
{
    const string Carpeta = "Assets/Realista/";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Carpeta)) return;
        var mi = (ModelImporter)assetImporter;
        mi.importCameras = false;
        mi.importLights = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Carpeta)) return;
        var ti = (TextureImporter)assetImporter;
        if (assetPath.ToLowerInvariant().Contains("_normal")) ti.textureType = TextureImporterType.NormalMap;
        ti.maxTextureSize = 2048;
        foreach (var plataforma in new[] { "Android", "iPhone" })
        {
            var s = ti.GetPlatformTextureSettings(plataforma);
            s.overridden = true;
            s.maxTextureSize = 1024;
            s.format = TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(s);
        }
    }
}
