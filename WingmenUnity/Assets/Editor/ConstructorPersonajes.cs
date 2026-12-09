// Personajes, caras dibujadas, globos de texto, letreros y chistes del escenario.
// Es parte de ConstructorEscena (misma clase, otro archivo).
// Estilo: cuerpos en trapecio y cabezas cuadradas con la cara dibujada encima, como calcomanía.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class ConstructorEscena
{
    const string RutaMallas = "Assets/Mallas";
    const string RutaArte = "Assets/Arte";
    static readonly Dictionary<string, Mesh> mallas = new Dictionary<string, Mesh>();
    static readonly Vector3 TamCabeza = new Vector3(0.42f, 0.4f, 0.36f);

    static readonly Color[] ColoresPelo =
    {
        new Color(0.12f, 0.08f, 0.07f), new Color(0.35f, 0.18f, 0.08f), new Color(0.85f, 0.65f, 0.3f),
        new Color(0.55f, 0.25f, 0.12f), new Color(0.6f, 0.6f, 0.65f), new Color(0.95f, 0.35f, 0.55f),
    };

    // ================= PREPARAR ARTE =================
    static void PrepararArte()
    {
        mallas.Clear();
        AssetDatabase.DeleteAsset(RutaMallas);
        AssetDatabase.CreateFolder("Assets", "Mallas");
        AssetDatabase.Refresh();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { RutaArte }))
        {
            var ruta = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            bool patron = ruta.Contains("piso_") || ruta.Contains("papel_") || ruta.Contains("mantel_");
            var wrap = patron ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (imp.alphaIsTransparency && imp.wrapMode == wrap && imp.maxTextureSize == 1024) continue;
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.wrapMode = wrap;
            imp.anisoLevel = 4;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }
    }

    static Texture2D Tex(string nombre)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{RutaArte}/{nombre}.png");
        if (!t) Debug.LogError("WINGMEN: falta la imagen " + nombre + " (corre ArteFuente/generar.py)");
        return t;
    }

    // Material sin luz con una imagen (caras, globos, letreros). brillo > 1 hace que el bloom lo haga brillar.
    static Material MatImagen(string nombre, Texture2D tex, float brillo = 0.92f, int capa = 0)
    {
        string clave = "Img " + nombre;
        if (materiales.TryGetValue(clave, out var m)) return m;
        m = new Material(Shader.Find("WINGMEN/Transparente")) { name = clave };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(brillo, brillo, brillo, 1f));
        m.renderQueue = 3000 + capa;
        AssetDatabase.CreateAsset(m, $"{RutaMateriales}/{clave}.mat");
        materiales[clave] = m;
        return m;
    }

    // ================= MALLAS =================
    // Caja que se angosta hacia arriba (arriba < 1) o se ensancha (arriba > 1). Con arriba ~0 es una pirámide.
    static Mesh Tronco(float arriba, float profArriba = -1)
    {
        if (profArriba < 0) profArriba = arriba;
        string clave = $"Tronco {arriba:0.00} {profArriba:0.00}";
        if (mallas.TryGetValue(clave, out var m)) return m;

        float ab = 0.5f, ax = 0.5f * arriba, az = 0.5f * profArriba;
        var v = new[]
        {
            new Vector3(-ab, -0.5f, -ab), new Vector3(ab, -0.5f, -ab), new Vector3(ab, -0.5f, ab), new Vector3(-ab, -0.5f, ab),
            new Vector3(-ax, 0.5f, -az), new Vector3(ax, 0.5f, -az), new Vector3(ax, 0.5f, az), new Vector3(-ax, 0.5f, az),
        };
        int[][] caras =
        {
            new[] { 0, 1, 2, 3 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 }, new[] { 1, 2, 6, 5 }, new[] { 2, 3, 7, 6 }, new[] { 3, 0, 4, 7 },
        };
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        foreach (var c in caras)
        {
            Vector3 a = v[c[0]], b = v[c[1]], cc = v[c[2]], d = v[c[3]];
            Vector3 centro = (a + b + cc + d) / 4f;
            bool alReves = Vector3.Dot(Vector3.Cross(b - a, cc - a), centro) < 0;
            int i0 = verts.Count;
            verts.AddRange(new[] { a, b, cc, d });
            uvs.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            if (!alReves) tris.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
            else tris.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 });
        }
        m = new Mesh { name = clave };
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, $"{RutaMallas}/{clave.Replace(' ', '_')}.asset");
        mallas[clave] = m;
        return m;
    }

    static Transform Bloque(string nombre, Mesh malla, Transform padre, Vector3 posLocal, Vector3 escala, Material mat, Vector3? rotLocal = null)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posLocal;
        go.transform.localScale = escala;
        if (rotLocal.HasValue) go.transform.localRotation = Quaternion.Euler(rotLocal.Value);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Transform Cubo(string nombre, Transform padre, Vector3 posLocal, Vector3 escala, Material mat, Vector3? rotLocal = null)
    {
        var t = Primitiva(PrimitiveType.Cube, nombre, padre, posLocal, escala, mat, false);
        if (rotLocal.HasValue) t.localRotation = Quaternion.Euler(rotLocal.Value);
        return t;
    }

    // Una imagen plana. Por defecto mira hacia -Z; giroY la voltea.
    static Renderer Imagen(string nombre, Transform padre, Vector3 posLocal, Vector2 tam, Material mat, float giroY = 0)
    {
        var t = Primitiva(PrimitiveType.Quad, nombre, padre, posLocal, new Vector3(tam.x, tam.y, 1), mat, false);
        t.localRotation = Quaternion.Euler(0, giroY, 0);
        var r = t.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    // Cara pegada al frente de una cabeza cuadrada (el frente es +Z, por eso se voltea 180°).
    static Renderer Cara(string nombre, Transform cabeza, Material mat, float adelante = 0.004f)
    {
        return Imagen(nombre, cabeza, new Vector3(0, 0, TamCabeza.z / 2 + adelante), new Vector2(0.42f, 0.42f), mat, 180f);
    }

    // ================= ELLA =================
    // Muñeca redonda de la fábrica; la cara va en capas (ojos, boca y detalles de cada cita) para poder
    // cambiar de expresión. El cuerpo, la ropa y el peinado los pone Ella.SetPersonaje según la cita.
    static (Ella, Transform) CrearElla(Transform camara)
    {
        var look = Datos.Personajes['V'].look;
        var p = Munecos.Construir(null, "Ella", look, Pose.SentadoMesa, conCara: false);
        var go = p.raiz.gameObject;
        go.transform.SetPositionAndRotation(Lugares.SillaElla, Quaternion.LookRotation(Vector3.right)); // mira hacia el Galán
        var ella = go.AddComponent<Ella>();
        var cabeza = p.cabeza;
        var ojos = Munecos.Calcomania("Cara ojos", cabeza, MatImagen("Ella ojos", Tex("ojos_neutral"), 0.92f, 1));
        var boca = Munecos.Calcomania("Cara boca", cabeza, MatImagen("Ella boca", Tex("boca_neutral"), 0.92f, 1));
        var rostro = Munecos.Calcomania("Cara detalles", cabeza, MatImagen("Ella rostro", Tex("rostro_V"), 0.92f, 2), 0.01f);

        string[] nombres = { "neutral", "feliz", "risa", "enamorada", "confundida", "molesta", "sorprendida" };
        ella.ojos = new Texture2D[7]; ella.ojosCerrados = new Texture2D[7]; ella.bocas = new Texture2D[7]; ella.bocasAbiertas = new Texture2D[7];
        for (int i = 0; i < 7; i++)
        {
            ella.ojos[i] = Tex($"ojos_{nombres[i]}");
            ella.ojosCerrados[i] = Tex($"ojos_{nombres[i]}_cerrados");
            ella.bocas[i] = Tex($"boca_{nombres[i]}");
            ella.bocasAbiertas[i] = Tex($"boca_{nombres[i]}_abierta");
        }
        ella.rostros = new[] { Tex("rostro_V"), Tex("rostro_R"), Tex("rostro_M") };
        ella.cabeza = cabeza;
        ella.caraOjos = ojos; ella.caraBoca = boca; ella.caraRostro = rostro;
        ella.mirarA = camara;
        return (ella, cabeza);
    }

    // ================= GALÁN (lo que ven los demás) =================
    static GameObject GalanAvatar(Transform padre, Vector3 pies, Vector3 mirarA)
    {
        var p = Munecos.Construir(padre, "GalanAvatar", Looks.Galan, Pose.SentadoMesa);
        var d = mirarA - pies; d.y = 0;
        p.raiz.SetPositionAndRotation(pies, Quaternion.LookRotation(d));
        var vida = p.raiz.gameObject.AddComponent<Bamboleo>();
        vida.cuerpo = p.cuerpo; vida.cabeza = p.cabeza; vida.voltea = false;
        return p.raiz.gameObject;
    }

    // ================= NPCs FIJOS =================
    static readonly Color[] TonosCara = { new Color(0.98f, 0.8f, 0.66f), new Color(0.87f, 0.64f, 0.48f), new Color(0.66f, 0.45f, 0.32f), new Color(0.47f, 0.31f, 0.22f) };

    // Look rápido: cara dibujada, peinado, prenda y un tono (0..1) para el color de la ropa.
    static Look Persona(string cara, Peinado peinado, Prenda prenda, float tono, Accesorio acc = 0)
    {
        int h = cara.GetHashCode() & 0xffff;
        return new Look
        {
            cara = cara, peinado = peinado, prenda = prenda, accesorios = acc,
            piel = TonosCara[h % TonosCara.Length],
            ropa = Color.HSVToRGB(tono, 0.62f, 0.92f),
            ropa2 = Color.HSVToRGB((tono + 0.5f) % 1f, 0.35f, 0.35f),
            pelo = Munecos.ColoresPelo[h % Munecos.ColoresPelo.Length],
            ancho = 1f + (h % 5) * 0.06f,
        };
    }

    // Sentado en una silla de la mesa (lado -1 = oeste, 1 = este), viendo hacia la mesa.
    static PartesMuneco Sentado(Transform t, Vector3 mesa, float lado, Look look)
    {
        var p = Munecos.Construir(t, "Cliente " + look.cara, look, Pose.SentadoMesa);
        p.raiz.SetPositionAndRotation(mesa + new Vector3(lado * Lugares.SeparacionSillas, 0, 0), Quaternion.LookRotation(new Vector3(-lado, 0, 0)));
        Vida(p);
        return p;
    }

    static Bamboleo Vida(PartesMuneco p)
    {
        var vida = p.raiz.gameObject.AddComponent<Bamboleo>();
        vida.cuerpo = p.cuerpo; vida.cabeza = p.cabeza;
        return vida;
    }

    // Globo de texto sobre alguien (aparece y desaparece solo).
    static void GloboSobre(PartesMuneco p, string texto, float visible = 4f, float oculto = 6f)
    {
        var r = Imagen("Globo " + texto, p.raiz, p.cabeza.localPosition + new Vector3(0, 0.62f, 0), new Vector2(0.9f, 0.45f), MatImagen("globo_" + texto, Tex("globo_" + texto), 0.9f, 5), 180f);
        var g = r.gameObject.AddComponent<Globo>();
        g.visible = visible; g.oculto = oculto;
    }

    // ================= CHISTES DEL ESCENARIO =================
    static void Chistes(Transform raiz, Transform van)
    {
        var t = Grupo("Chistes", raiz);

        // Letreros de neón en la fachada
        var cupido = Imagen("Letrero Cupido", t, new Vector3(13.4f, 3.0f, -0.17f), new Vector2(3.2f, 0.8f), MatImagen("letrero_cupido", Tex("letrero_cupido"), 2.2f, 1));
        cupido.gameObject.AddComponent<Parpadeo>().color = new Color(2.2f, 2.2f, 2.2f, 1f);
        Imagen("Letrero Nunca falla", t, new Vector3(12.1f, 2.05f, -0.12f), new Vector2(1.3f, 0.33f), MatImagen("letrero_nunca", Tex("letrero_nunca"), 1.6f, 1));

        // Adentro: pizarrón con el menú, empleado del mes y letrero del baño
        Imagen("Pizarron", t, new Vector3(0.17f, 1.75f, 7.3f), new Vector2(0.95f, 1.19f), MatImagen("pizarron", Tex("pizarron"), 0.85f), -90f);
        Imagen("Empleado del mes", t, new Vector3(4.2f, 2.0f, 15.85f), new Vector2(0.5f, 0.62f), MatImagen("cuadro_empleado", Tex("cuadro_empleado"), 0.85f));
        // En el pasillo, en la pared de la cocina, viendo hacia las puertas de los baños
        Imagen("Letrero baño", t, new Vector3(19.0f, 1.75f, 8.13f), new Vector2(0.9f, 0.45f), MatImagen("letrero_bano", Tex("letrero_bano"), 0.85f), 180f);

        // La Van "disfrazada" (el rótulo se mueve con ella)
        Imagen("Rotulo Van", van, new Vector3(5.5f, 0.75f, -1.553f) - Lugares.VanInicio, new Vector2(3.6f, 0.9f), MatImagen("van_rotulo", Tex("van_rotulo"), 1.0f, 1), 180f);

        // Un gato viendo la cita desde la banqueta
        var gato = Grupo("Gato", t);
        gato.position = new Vector3(4.3f, 0.08f, -0.45f);
        var naranja = Munecos.Toon(new Color(0.95f, 0.55f, 0.22f));
        Munecos.Pieza("Cuerpo", gato, new Vector3(0, 0.15f, -0.12f), new Vector3(0.24f, 0.24f, 0.36f), naranja, radio: 0.4f);
        Munecos.Pieza("Cola", gato, new Vector3(0, 0.3f, -0.3f), new Vector3(0.06f, 0.32f, 0.06f), naranja, new Vector3(-25, 0, 0), 0.45f);
        var cabezaGato = new GameObject("Cabeza").transform;
        cabezaGato.SetParent(gato, false);
        cabezaGato.localPosition = new Vector3(0, 0.36f, 0.05f);
        cabezaGato.localScale = Vector3.one * 0.55f;
        Munecos.Pieza("Craneo", cabezaGato, Vector3.zero, Munecos.TamCabeza, naranja, radio: 0.35f);
        Munecos.Calcomania("Cara", cabezaGato, MatImagen("npc_gato", Tex("npc_gato")));
        Munecos.Pieza("Oreja", cabezaGato, new Vector3(-0.15f, 0.29f, 0), new Vector3(0.15f, 0.17f, 0.08f), naranja, radio: 0.2f, arriba: 0.1f);
        Munecos.Pieza("Oreja", cabezaGato, new Vector3(0.15f, 0.29f, 0), new Vector3(0.15f, 0.17f, 0.08f), naranja, radio: 0.2f, arriba: 0.1f);
        var colita = gato.gameObject.AddComponent<Bamboleo>();
        colita.cabeza = cabezaGato; colita.voltea = false;
    }
}
