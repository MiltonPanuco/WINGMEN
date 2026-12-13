// Pruebas: lista los objetos de la escena que tocan una caja (-wingmen-caja "x0,y0,z0,x1,y1,z1").
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Inspeccion
{
    public static void Listar()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-wingmen-caja");
        var v = System.Array.ConvertAll(args[i + 1].Split(','), float.Parse);
        var caja = new Bounds(); caja.SetMinMax(new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5]));
        EditorSceneManager.OpenScene("Assets/Scenes/Restaurante.unity");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.bounds.Intersects(caja))
            {
                string ruta = r.name; for (var p = r.transform.parent; p; p = p.parent) ruta = p.name + "/" + ruta;
                Debug.Log($"WINGMEN-CAJA: {ruta}  {r.bounds.center} {r.bounds.size}");
            }
    }
}
