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
    static (Ella, Transform) CrearElla(Transform camara)
    {
        var go = new GameObject("Ella");
        go.transform.position = new Vector3(5.6f, 0, 2.6f);
        go.transform.rotation = Quaternion.LookRotation(Vector3.right); // mira hacia el Galán (y hacia la puerta)
        var ella = go.AddComponent<Ella>();

        var piel = Mat("Piel", TonosPiel[1], contorno: ContornoPersonaje);
        var trapecio = Tronco(0.78f);

        // Cabeza compartida: cubo de piel con la cara dibujada encima
        var cabeza = new GameObject("Cabeza").transform;
        cabeza.SetParent(go.transform, false);
        Cubo("Craneo", cabeza, Vector3.zero, TamCabeza, piel);
        var ojos = Cara("Cara ojos", cabeza, MatImagen("Ella ojos", Tex("ojos_neutral"), 0.92f, 1));
        var boca = Cara("Cara boca", cabeza, MatImagen("Ella boca", Tex("boca_neutral"), 0.92f, 1));
        var rostro = Cara("Cara detalles", cabeza, MatImagen("Ella rostro", Tex("rostro_V"), 0.92f, 2), 0.008f);

        var looks = new GameObject[3];
        var peinados = new GameObject[3];
        var cuerpos = new Transform[3];

        // ---- Valeria: alta, flaca, vestido vino, bob negro afilado, lentes de sol en la cabeza y arracadas ----
        {
            var l = Grupo("Look Valeria", go.transform);
            var vestido = Mat("Vestido Valeria", new Color(0.7f, 0.07f, 0.22f), contorno: ContornoPersonaje);
            cuerpos[0] = Bloque("Cuerpo", trapecio, l, new Vector3(0, 0.89f, 0), new Vector3(0.44f, 0.78f, 0.3f), vestido);
            Cubo("Cuello", l, new Vector3(0, 1.32f, 0), new Vector3(0.1f, 0.14f, 0.1f), piel);
            Brazos(l, piel, piel, 0.25f, 1.2f, 0.1f);
            looks[0] = l.gameObject;

            var p = Grupo("Peinado Valeria", cabeza);
            var negro = Mat("Pelo Valeria", new Color(0.07f, 0.05f, 0.08f), contorno: ContornoPersonaje);
            Cubo("Copete", p, new Vector3(0, 0.23f, -0.02f), new Vector3(0.47f, 0.1f, 0.42f), negro);
            Cubo("Nuca", p, new Vector3(0, 0.0f, -0.2f), new Vector3(0.47f, 0.46f, 0.1f), negro);
            Cubo("Lado izq", p, new Vector3(-0.245f, -0.04f, 0.01f), new Vector3(0.07f, 0.46f, 0.36f), negro, new Vector3(-12, 0, 0));
            Cubo("Lado der", p, new Vector3(0.245f, -0.04f, 0.01f), new Vector3(0.07f, 0.46f, 0.36f), negro, new Vector3(-12, 0, 0));
            Cubo("Fleco", p, new Vector3(0, 0.165f, 0.19f), new Vector3(0.44f, 0.08f, 0.05f), negro);
            var lentes = Mat("Lentes oscuros", new Color(0.05f, 0.05f, 0.07f), contorno: 1.2f);
            Cubo("Lente izq", p, new Vector3(-0.09f, 0.29f, 0.09f), new Vector3(0.15f, 0.035f, 0.1f), lentes, new Vector3(-15, 0, 0));
            Cubo("Lente der", p, new Vector3(0.09f, 0.29f, 0.09f), new Vector3(0.15f, 0.035f, 0.1f), lentes, new Vector3(-15, 0, 0));
            var oro = Mat("Oro", new Color(1f, 0.78f, 0.25f), emision: 0.4f, contorno: 0);
            foreach (var lado in new[] { -1f, 1f })
                for (int i = 0; i < 10; i++)
                {
                    float a = i / 10f * Mathf.PI * 2;
                    Cubo("Arracada", p, new Vector3(0.23f * lado, -0.17f + Mathf.Sin(a) * 0.055f, 0.02f + Mathf.Cos(a) * 0.055f), Vector3.one * 0.022f, oro);
                }
            peinados[0] = p.gameObject;
        }

        // ---- Renata: chef, bajita y ancha, filipina blanca, chongo altísimo con lápiz ----
        {
            var l = Grupo("Look Renata", go.transform);
            var filipina = Mat("Filipina", new Color(0.96f, 0.96f, 0.98f), contorno: ContornoPersonaje);
            cuerpos[1] = Bloque("Cuerpo", Tronco(0.86f), l, new Vector3(0, 0.8f, 0), new Vector3(0.64f, 0.6f, 0.42f), filipina);
            var boton = Mat("Boton", new Color(0.1f, 0.08f, 0.1f), contorno: 0);
            for (int i = 0; i < 3; i++)
                foreach (var x in new[] { -0.08f, 0.08f })
                    Cubo("Boton", l, new Vector3(x, 0.98f - i * 0.12f, 0.205f), new Vector3(0.035f, 0.035f, 0.02f), boton);
            Cubo("Paliacate", l, new Vector3(0, 1.08f, 0.17f), new Vector3(0.16f, 0.16f, 0.05f), Mat("Paliacate", new Color(0.9f, 0.12f, 0.15f)), new Vector3(0, 0, 45));
            Cubo("Cuello", l, new Vector3(0, 1.12f, 0), new Vector3(0.12f, 0.1f, 0.12f), piel);
            Brazos(l, filipina, piel, 0.33f, 1.02f, 0.15f);
            looks[1] = l.gameObject;

            var p = Grupo("Peinado Renata", cabeza);
            var cafe = Mat("Pelo Renata", new Color(0.22f, 0.11f, 0.06f), contorno: ContornoPersonaje);
            Cubo("Copete", p, new Vector3(0, 0.22f, -0.02f), new Vector3(0.46f, 0.08f, 0.41f), cafe);
            Cubo("Nuca", p, new Vector3(0, 0.08f, -0.2f), new Vector3(0.46f, 0.3f, 0.08f), cafe);
            Cubo("Chongo", p, new Vector3(0, 0.44f, -0.06f), new Vector3(0.2f, 0.36f, 0.2f), cafe, new Vector3(0, 12, 0));
            Cubo("Chongo punta", p, new Vector3(0, 0.66f, -0.06f), new Vector3(0.15f, 0.1f, 0.15f), cafe, new Vector3(0, 30, 0));
            Cubo("Lapiz", p, new Vector3(0.05f, 0.5f, -0.06f), new Vector3(0.025f, 0.34f, 0.025f), Mat("Lapiz", new Color(1f, 0.82f, 0.2f)), new Vector3(0, 0, -38));
            peinados[1] = p.gameObject;
        }

        // ---- Mariana: veterinaria, overol, coletas y diadema de orejas de gato (los lentes van en la cara) ----
        {
            var l = Grupo("Look Mariana", go.transform);
            var playera = Mat("Playera Mariana", new Color(1f, 0.6f, 0.75f), contorno: ContornoPersonaje);
            var mezclilla = Mat("Mezclilla", new Color(0.25f, 0.42f, 0.78f), contorno: 1.4f);
            cuerpos[2] = Bloque("Cuerpo", Tronco(0.8f), l, new Vector3(0, 0.84f, 0), new Vector3(0.5f, 0.68f, 0.34f), playera);
            Cubo("Peto", l, new Vector3(0, 0.98f, 0.165f), new Vector3(0.3f, 0.3f, 0.03f), mezclilla);
            Cubo("Tirante izq", l, new Vector3(-0.12f, 1.12f, 0.16f), new Vector3(0.05f, 0.24f, 0.03f), mezclilla);
            Cubo("Tirante der", l, new Vector3(0.12f, 1.12f, 0.16f), new Vector3(0.05f, 0.24f, 0.03f), mezclilla);
            Cubo("Parche", l, new Vector3(0.06f, 0.95f, 0.185f), new Vector3(0.07f, 0.07f, 0.01f), Mat("Parche huella", new Color(1f, 0.85f, 0.3f)));
            Cubo("Cuello", l, new Vector3(0, 1.24f, 0), new Vector3(0.1f, 0.12f, 0.1f), piel);
            Brazos(l, playera, piel, 0.27f, 1.12f, 0.12f);
            looks[2] = l.gameObject;

            var p = Grupo("Peinado Mariana", cabeza);
            var castano = Mat("Pelo Mariana", new Color(0.55f, 0.32f, 0.16f), contorno: ContornoPersonaje);
            Cubo("Copete", p, new Vector3(0, 0.22f, -0.02f), new Vector3(0.46f, 0.1f, 0.42f), castano);
            Cubo("Nuca", p, new Vector3(0, 0.03f, -0.2f), new Vector3(0.46f, 0.38f, 0.08f), castano);
            Cubo("Fleco", p, new Vector3(0.06f, 0.17f, 0.19f), new Vector3(0.3f, 0.07f, 0.05f), castano, new Vector3(0, 0, -8));
            Cubo("Coleta izq", p, new Vector3(-0.3f, -0.06f, -0.08f), new Vector3(0.12f, 0.24f, 0.12f), castano, new Vector3(0, 0, -18));
            Cubo("Coleta der", p, new Vector3(0.3f, -0.06f, -0.08f), new Vector3(0.12f, 0.24f, 0.12f), castano, new Vector3(0, 0, 18));
            var negro = Mat("Diadema", new Color(0.08f, 0.06f, 0.08f), contorno: 1.2f);
            var rosa = Mat("Oreja rosa", new Color(1f, 0.55f, 0.7f), contorno: 0);
            var piramide = Tronco(0.02f);
            Cubo("Diadema", p, new Vector3(0, 0.275f, 0.04f), new Vector3(0.47f, 0.03f, 0.05f), negro);
            foreach (var lado in new[] { -1f, 1f })
            {
                Bloque("Oreja gato", piramide, p, new Vector3(0.13f * lado, 0.36f, 0.04f), new Vector3(0.13f, 0.15f, 0.05f), negro, new Vector3(0, 0, -12 * lado));
                Bloque("Oreja dentro", piramide, p, new Vector3(0.13f * lado, 0.35f, 0.07f), new Vector3(0.07f, 0.09f, 0.01f), rosa, new Vector3(0, 0, -12 * lado));
            }
            peinados[2] = p.gameObject;
        }

        // Caras de cada expresión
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
        ella.looks = looks; ella.peinados = peinados; ella.cuerpos = cuerpos;
        ella.alturaCabeza = new[] { 1.58f, 1.36f, 1.5f };
        ella.mirarA = camara;
        cabeza.localPosition = new Vector3(0, 1.58f, 0);
        for (int i = 1; i < 3; i++) { looks[i].SetActive(false); peinados[i].SetActive(false); }
        return (ella, cabeza);
    }

    // Brazos recargados en la mesa: del hombro a la mano sobre el mantel (frente = +Z local).
    static void Brazos(Transform padre, Material manga, Material piel, float ancho, float altoHombro, float grosor)
    {
        foreach (var lado in new[] { -1f, 1f })
        {
            var hombro = new Vector3(ancho * lado, altoHombro, 0f);
            var mano = new Vector3((ancho - 0.04f) * lado, 0.8f, 0.4f);
            var centro = (hombro + mano) / 2f;
            var dir = hombro - mano;
            var brazo = Cubo("Brazo", padre, centro, new Vector3(grosor, dir.magnitude, grosor), manga);
            brazo.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            Cubo("Mano", padre, mano + new Vector3(0, -0.01f, 0.03f), new Vector3(0.1f, 0.06f, 0.12f), piel);
        }
    }

    // ================= GALÁN (lo que ve el Wingman) =================
    static GameObject GalanAvatar(Transform padre, Vector3 pies, Vector3 mirarA)
    {
        var go = new GameObject("GalanAvatar");
        go.transform.SetParent(padre, false);
        go.transform.position = pies;
        var d = mirarA - pies; d.y = 0;
        go.transform.rotation = Quaternion.LookRotation(d);

        var piel = Mat("Piel " + 0, TonosPiel[0], contorno: ContornoPersonaje);
        var saco = Mat("Saco Galan", new Color(0.22f, 0.3f, 0.7f), contorno: ContornoPersonaje);
        var cuerpo = Bloque("Cuerpo", Tronco(1.3f, 1.1f), go.transform, new Vector3(0, 0.82f, 0), new Vector3(0.5f, 0.62f, 0.38f), saco); // saco que le queda grande
        Cubo("Camisa", go.transform, new Vector3(0, 0.95f, 0.2f), new Vector3(0.16f, 0.34f, 0.02f), Mat("Camisa", Color.white, contorno: 0));
        Cubo("Corbata", go.transform, new Vector3(0, 0.93f, 0.215f), new Vector3(0.05f, 0.3f, 0.02f), Mat("Corbata", new Color(0.9f, 0.1f, 0.2f), contorno: 0));
        Brazos(go.transform, saco, piel, 0.36f, 1.08f, 0.14f);

        var cabeza = new GameObject("Cabeza").transform;
        cabeza.SetParent(go.transform, false);
        cabeza.localPosition = new Vector3(0, 1.38f, 0);
        Cubo("Craneo", cabeza, Vector3.zero, TamCabeza, piel);
        Cara("Cara", cabeza, MatImagen("npc_galan", Tex("npc_galan")));
        var pelo = Mat("Pelo Galan", new Color(0.1f, 0.07f, 0.06f), contorno: ContornoPersonaje);
        Cubo("Pelo", cabeza, new Vector3(0, 0.22f, -0.03f), new Vector3(0.46f, 0.08f, 0.4f), pelo);
        Cubo("Copete", cabeza, new Vector3(0, 0.3f, 0.08f), new Vector3(0.36f, 0.18f, 0.3f), pelo, new Vector3(-25, 0, 0));
        Cubo("Patilla izq", cabeza, new Vector3(-0.225f, 0.06f, 0.02f), new Vector3(0.04f, 0.2f, 0.2f), pelo);
        Cubo("Patilla der", cabeza, new Vector3(0.225f, 0.06f, 0.02f), new Vector3(0.04f, 0.2f, 0.2f), pelo);

        var vida = go.AddComponent<Bamboleo>();
        vida.cuerpo = cuerpo; vida.cabeza = cabeza; vida.voltea = false;
        return go;
    }

    // ================= NPCs =================
    // Gente del restaurante: cuerpo en trapecio, cabeza cuadrada con cara dibujada y un peinado.
    static (GameObject, Transform) Persona(Transform t, string nombre, Vector3 pies, Material ropa, bool parado, Vector3? mirarA = null,
                                           string cara = "feliz", int peinado = -1)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(t, false);
        go.transform.position = pies;
        if (mirarA.HasValue)
        {
            var d = mirarA.Value - pies; d.y = 0;
            if (d.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(d);
        }
        int n = siguienteColor++;
        var piel = Mat("Piel " + (n % TonosPiel.Length), TonosPiel[n % TonosPiel.Length], contorno: ContornoPersonaje);

        Transform cuerpo;
        float yCabeza;
        if (parado)
        {
            var pantalon = Mat("Pantalon", new Color(0.18f, 0.16f, 0.24f), contorno: ContornoPersonaje);
            Cubo("Pierna", go.transform, new Vector3(-0.12f, 0.3f, 0), new Vector3(0.17f, 0.6f, 0.2f), pantalon);
            Cubo("Pierna", go.transform, new Vector3(0.12f, 0.3f, 0), new Vector3(0.17f, 0.6f, 0.2f), pantalon);
            cuerpo = Bloque("Cuerpo", Tronco(0.8f), go.transform, new Vector3(0, 1.02f, 0), new Vector3(0.56f, 0.84f, 0.4f), ropa);
            yCabeza = 1.66f;
        }
        else
        {
            cuerpo = Bloque("Cuerpo", Tronco(0.8f), go.transform, new Vector3(0, 0.82f, 0), new Vector3(0.56f, 0.62f, 0.42f), ropa);
            Brazos(go.transform, ropa, piel, 0.27f, 1.08f, 0.12f);
            yCabeza = 1.36f;
        }

        var cabeza = new GameObject("Cabeza").transform;
        cabeza.SetParent(go.transform, false);
        cabeza.localPosition = new Vector3(0, yCabeza, 0);
        Cubo("Craneo", cabeza, Vector3.zero, TamCabeza, piel);
        Cara("Cara", cabeza, MatImagen("npc_" + cara, Tex("npc_" + cara)));
        Peinado(cabeza, peinado < 0 ? n % 7 : peinado, ColoresPelo[n % ColoresPelo.Length]);

        var vida = go.AddComponent<Bamboleo>();
        vida.cuerpo = cuerpo;
        vida.cabeza = cabeza;
        return (go, cabeza);
    }

    static void Peinado(Transform cabeza, int estilo, Color color)
    {
        var m = Mat("Pelo " + ColorUtility.ToHtmlStringRGB(color), color, contorno: ContornoPersonaje);
        switch (estilo)
        {
            case 0: // plano
                Cubo("Pelo", cabeza, new Vector3(0, 0.23f, -0.02f), new Vector3(0.46f, 0.1f, 0.41f), m);
                break;
            case 1: // chongo
                Cubo("Pelo", cabeza, new Vector3(0, 0.22f, -0.02f), new Vector3(0.46f, 0.08f, 0.41f), m);
                Cubo("Nuca", cabeza, new Vector3(0, 0.08f, -0.2f), new Vector3(0.46f, 0.3f, 0.08f), m);
                Cubo("Chongo", cabeza, new Vector3(0, 0.32f, -0.14f), new Vector3(0.2f, 0.18f, 0.2f), m, new Vector3(0, 45, 0));
                break;
            case 2: // calvo con cejas de pelo a los lados
                Cubo("Lado", cabeza, new Vector3(-0.225f, 0.04f, -0.06f), new Vector3(0.05f, 0.14f, 0.24f), m);
                Cubo("Lado", cabeza, new Vector3(0.225f, 0.04f, -0.06f), new Vector3(0.05f, 0.14f, 0.24f), m);
                Cubo("Nuca", cabeza, new Vector3(0, 0.02f, -0.2f), new Vector3(0.46f, 0.14f, 0.05f), m);
                break;
            case 3: // gorra
                var gorra = Mat("Gorra", new Color(0.95f, 0.3f, 0.25f), contorno: ContornoPersonaje);
                Cubo("Gorra", cabeza, new Vector3(0, 0.24f, -0.01f), new Vector3(0.46f, 0.12f, 0.4f), gorra);
                Cubo("Visera", cabeza, new Vector3(0, 0.19f, 0.27f), new Vector3(0.4f, 0.03f, 0.2f), gorra);
                break;
            case 4: // largo
                Cubo("Pelo", cabeza, new Vector3(0, 0.22f, -0.02f), new Vector3(0.47f, 0.1f, 0.42f), m);
                Cubo("Nuca", cabeza, new Vector3(0, -0.08f, -0.21f), new Vector3(0.48f, 0.6f, 0.08f), m);
                Cubo("Lado", cabeza, new Vector3(-0.245f, -0.08f, 0f), new Vector3(0.06f, 0.6f, 0.34f), m);
                Cubo("Lado", cabeza, new Vector3(0.245f, -0.08f, 0f), new Vector3(0.06f, 0.6f, 0.34f), m);
                break;
            case 5: // afro
                Cubo("Afro", cabeza, new Vector3(0, 0.2f, -0.06f), new Vector3(0.6f, 0.42f, 0.5f), m, new Vector3(0, 0, 0));
                break;
            default: // copete
                Cubo("Pelo", cabeza, new Vector3(0, 0.22f, -0.02f), new Vector3(0.46f, 0.08f, 0.41f), m);
                Cubo("Copete", cabeza, new Vector3(0, 0.29f, 0.07f), new Vector3(0.34f, 0.14f, 0.26f), m, new Vector3(-22, 0, 0));
                break;
        }
    }

    // Globo de texto sobre alguien (aparece y desaparece solo).
    static void GloboSobre(GameObject persona, Transform cabeza, string texto, float visible = 4f, float oculto = 6f)
    {
        var r = Imagen("Globo " + texto, persona.transform, cabeza.localPosition + new Vector3(0, 0.55f, 0), new Vector2(0.9f, 0.45f), MatImagen("globo_" + texto, Tex("globo_" + texto), 0.9f, 5), 180f);
        var g = r.gameObject.AddComponent<Globo>();
        g.visible = visible; g.oculto = oculto;
    }

    // ================= CHISTES DEL ESCENARIO =================
    static void Chistes(Transform raiz)
    {
        var t = Grupo("Chistes", raiz);

        // Letreros de neón en la fachada
        var cupido = Imagen("Letrero Cupido", t, new Vector3(13.4f, 3.0f, -0.17f), new Vector2(3.2f, 0.8f), MatImagen("letrero_cupido", Tex("letrero_cupido"), 2.2f, 1));
        cupido.gameObject.AddComponent<Parpadeo>().color = new Color(2.2f, 2.2f, 2.2f, 1f);
        Imagen("Letrero Nunca falla", t, new Vector3(12.1f, 2.05f, -0.12f), new Vector2(1.3f, 0.33f), MatImagen("letrero_nunca", Tex("letrero_nunca"), 1.6f, 1));

        // Adentro: pizarrón con el menú, empleado del mes y letrero del baño
        Imagen("Pizarron", t, new Vector3(0.17f, 1.75f, 7.3f), new Vector2(0.95f, 1.19f), MatImagen("pizarron", Tex("pizarron"), 0.85f), -90f);
        Imagen("Empleado del mes", t, new Vector3(3.2f, 2.0f, 9.85f), new Vector2(0.5f, 0.62f), MatImagen("cuadro_empleado", Tex("cuadro_empleado"), 0.85f));
        Imagen("Letrero baño", t, new Vector3(18.0f, 1.9f, 7.08f), new Vector2(0.9f, 0.45f), MatImagen("letrero_bano", Tex("letrero_bano"), 0.85f));

        // La Van "disfrazada"
        Imagen("Rotulo Van", t, new Vector3(5.5f, 0.78f, -1.385f), new Vector2(3.6f, 0.9f), MatImagen("van_rotulo", Tex("van_rotulo"), 1.0f, 1), 180f);

        // Un gato viendo la cita desde la banqueta
        var gato = Grupo("Gato", t);
        gato.position = new Vector3(4.3f, 0.08f, -0.45f);
        var naranja = Mat("Gato", new Color(0.95f, 0.55f, 0.22f), contorno: ContornoPersonaje);
        Cubo("Cuerpo", gato, new Vector3(0, 0.14f, -0.12f), new Vector3(0.22f, 0.22f, 0.34f), naranja);
        Cubo("Cola", gato, new Vector3(0, 0.3f, -0.3f), new Vector3(0.05f, 0.3f, 0.05f), naranja, new Vector3(-25, 0, 0));
        var cabezaGato = new GameObject("Cabeza").transform;
        cabezaGato.SetParent(gato, false);
        cabezaGato.localPosition = new Vector3(0, 0.34f, 0.05f);
        cabezaGato.localScale = Vector3.one * 0.62f;
        Cubo("Craneo", cabezaGato, Vector3.zero, TamCabeza, naranja);
        Cara("Cara", cabezaGato, MatImagen("npc_gato", Tex("npc_gato")));
        var piramide = Tronco(0.02f);
        Bloque("Oreja", piramide, cabezaGato, new Vector3(-0.13f, 0.27f, 0), new Vector3(0.14f, 0.16f, 0.08f), naranja);
        Bloque("Oreja", piramide, cabezaGato, new Vector3(0.13f, 0.27f, 0), new Vector3(0.14f, 0.16f, 0.08f), naranja);
        var colita = gato.gameObject.AddComponent<Bamboleo>();
        colita.cabeza = cabezaGato; colita.voltea = false;
    }
}
