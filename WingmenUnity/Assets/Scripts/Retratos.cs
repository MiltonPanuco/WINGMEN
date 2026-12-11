// Fotos de las citas para la pantalla donde eliges: arma cada muñeco lejos de la vista, le toma una foto
// con una cámara (a una textura) y lo quita. Se hace una sola vez.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Retratos
{
    public static readonly Dictionary<char, RenderTexture> Fotos = new Dictionary<char, RenderTexture>();
    public static bool Listos { get; private set; }
    static bool tomando;

    public static IEnumerator Tomar(Ella ella)
    {
        if (Listos || tomando || !ella) yield break;
        tomando = true;
        var raiz = new GameObject("Estudio de fotos").transform;
        raiz.position = new Vector3(0, -300f, 0);
        var luz = new GameObject("Luz estudio").AddComponent<Light>();
        luz.type = LightType.Directional; luz.intensity = 0.75f; luz.color = new Color(1f, 0.93f, 0.85f);
        luz.transform.SetParent(raiz, false);
        luz.transform.rotation = Quaternion.Euler(25f, 200f, 0);
        luz.shadows = LightShadows.None;
        luz.cullingMask = 1 << 31;

        var camaras = new List<Camera>();
        int i = 0;
        foreach (var id in Datos.Orden)
        {
            var pj = Datos.Personajes[id];
            var p = Munecos.Construir(raiz, "Retrato " + pj.nombre, pj.look, Pose.Parado, false);
            p.raiz.localPosition = new Vector3(i * 4f, 0, 0);
            var cabeza = p.cabeza;
            int capa = 1;
            void Capa(Texture tex, float adelante)
            {
                if (!tex) return;
                var m = Munecos.Imagen(tex as Texture2D, capa++);
                Munecos.Calcomania("Cara", cabeza, m, adelante);
            }
            int feliz = (int)Expresion.Feliz;
            Capa(ella.ojos != null && ella.ojos.Length > 0 ? ella.ojos[0] : null, 0.006f);
            Capa(ella.bocas != null && ella.bocas.Length > feliz ? ella.bocas[feliz] : null, 0.007f);
            if (pj.rostro >= 0 && ella.rostros != null && pj.rostro < ella.rostros.Length) Capa(ella.rostros[pj.rostro], 0.05f);
            foreach (var r in p.raiz.GetComponentsInChildren<Transform>(true)) r.gameObject.layer = 31;

            var rt = new RenderTexture(256, 320, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            Fotos[id] = rt;
            var cam = new GameObject("Camara retrato").AddComponent<Camera>();
            cam.transform.SetParent(raiz, false);
            var objetivo = cabeza.position + Vector3.down * 0.2f;
            cam.transform.position = objetivo + new Vector3(0.18f, 0.12f, 1.55f);
            cam.transform.LookAt(objetivo);
            cam.fieldOfView = 32f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.Lerp(pj.look.ropa, Estilo.Crema, 0.72f);
            cam.cullingMask = 1 << 31;
            cam.targetTexture = rt;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 6f;
            var mir = cabeza.GetComponent<Mirada>();
            if (mir) { mir.Preset("feliz"); mir.objetivo = cam.transform; mir.siempreTeVe = true; }
            camaras.Add(cam);
            i++;
        }
        // Dos cuadros para que las cámaras rendericen
        yield return null;
        yield return null;
        foreach (var c in camaras) if (c) { c.targetTexture = null; Object.Destroy(c.gameObject); }
        Object.Destroy(raiz.gameObject);
        Listos = true;
        tomando = false;
    }
}
