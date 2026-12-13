// Toma capturas de la escena desde varios puntos de vista (para revisar cómo quedó sin abrir Unity).
// Se guardan en la carpeta Capturas/ junto al proyecto.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class Capturas
{
    [MenuItem("Flores y Plomería/Tomar capturas de la escena")]
    public static void Tomar()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Restaurante.unity");
        string carpeta = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Capturas"));
        Directory.CreateDirectory(carpeta);

        var go = new GameObject("CamaraCaptura");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.12f);
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.05f;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        // El Galán no se ve a sí mismo: escondemos su cuerpo para las fotos en primera persona.
        var avatar = GameObject.Find("GalanAvatar");
        if (avatar) avatar.SetActive(false);
        var ella = Object.FindFirstObjectByType<Ella>();

        Foto(cam, carpeta, "1-llegada", new Vector3(13.4f, 1.7f, -1f), new Vector3(10f, 1.4f, 6f));
        Foto(cam, carpeta, "2-sentado-con-ella", new Vector3(7.6f, 1.25f, 2.6f), new Vector3(5.6f, 1.45f, 2.6f));
        if (ella)
        {
            var mirar = new Vector3(5.6f, 1.3f, 2.6f);
            ella.VistaPrevia('V', Expresion.Molesta);
            Foto(cam, carpeta, "6-valeria-molesta", new Vector3(6.9f, 1.4f, 2.75f), mirar + Vector3.up * 0.2f);
            ella.VistaPrevia('R', Expresion.Risa, true);
            Foto(cam, carpeta, "7-renata-risa", new Vector3(6.9f, 1.3f, 2.75f), mirar + Vector3.up * 0.08f);
            ella.VistaPrevia('M', Expresion.Enamorada);
            Foto(cam, carpeta, "8-mariana-enamorada", new Vector3(6.9f, 1.38f, 2.75f), mirar + Vector3.up * 0.15f);
            ella.VistaPrevia('V', Expresion.Neutral);
        }
        if (avatar) avatar.SetActive(true);
        Foto(cam, carpeta, "9-camara-del-wingman", new Vector3(6.6f, 2.0f, 0.45f), new Vector3(6.6f, 1.15f, 2.6f));
        Foto(cam, carpeta, "3-comedor", new Vector3(13.5f, 1.7f, 8.5f), new Vector3(3f, 0.8f, 2f));
        Foto(cam, carpeta, "4-desde-arriba", new Vector3(10.4f, 24f, 2f), new Vector3(10.4f, 0f, 4.2f), sinTecho: true);
        Foto(cam, carpeta, "10-cabina-dj", new Vector3(5.5f, 1.7f, 11.8f), new Vector3(2.4f, 1.1f, 15.2f));
        Foto(cam, carpeta, "11-cocina", new Vector3(16.2f, 1.8f, 1.0f), new Vector3(24f, 1.2f, 5f));
        Foto(cam, carpeta, "12-ventana", new Vector3(9f, 1.6f, 5.5f), new Vector3(4f, 1.5f, 0.2f));
        Foto(cam, carpeta, "15-banos", new Vector3(15.6f, 1.7f, 8.7f), new Vector3(24f, 2.1f, 10.3f));
        Foto(cam, carpeta, "16-flores", new Vector3(-1.2f, 1.7f, -4.2f), new Vector3(-3.6f, 1.2f, -0.3f));
        Foto(cam, carpeta, "17-autos", new Vector3(17.5f, 2.2f, -18.5f), new Vector3(22f, 0.6f, -22.4f));
        Foto(cam, carpeta, "5-van", new Vector3(2f, 2.2f, -0.6f), new Vector3(6f, 1f, -2.3f));

        Object.DestroyImmediate(go);
        Debug.Log("WINGMEN: capturas guardadas en " + carpeta);
    }

    // Pruebas: -wingmen-fotos "nombre:px,py,pz,mx,my,mz;..." -wingmen-carpeta C:/ruta  (fotos libres, sin abrir el juego)
    public static void Lista()
    {
        var args = System.Environment.GetCommandLineArgs();
        string Arg(string k) { int i = System.Array.IndexOf(args, k); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        EditorSceneManager.OpenScene("Assets/Scenes/Restaurante.unity");
        string carpeta = Arg("-wingmen-carpeta");
        Directory.CreateDirectory(carpeta);
        var go = new GameObject("CamaraCaptura");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.12f);
        cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        // Para las fotos desde arriba: un "sol" que ilumine todo el barrio (la escena es de noche)
        var sol = new GameObject("Sol prueba").AddComponent<Light>();
        sol.type = LightType.Directional; sol.intensity = 1.6f; sol.transform.rotation = Quaternion.Euler(60, 30, 0);
        sol.enabled = false;
        foreach (var f in Arg("-wingmen-fotos").Split(';'))
        {
            var partes = f.Split(':');
            var v = System.Array.ConvertAll(partes[1].Split(','), float.Parse);
            sol.enabled = v[1] > 15f;
            Foto(cam, carpeta, partes[0], new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5]), v[1] > 15f);
        }
        Object.DestroyImmediate(go); Object.DestroyImmediate(sol.gameObject);
    }

    static void Foto(Camera cam, string carpeta, string nombre, Vector3 pos, Vector3 mirar, bool sinTecho = false)
    {
        GameObject techo = GameObject.Find("Techo");
        if (sinTecho && techo) techo.SetActive(false);

        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(mirar - pos);
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(carpeta, nombre + ".png"), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);

        if (sinTecho && techo) techo.SetActive(true);
    }
}
