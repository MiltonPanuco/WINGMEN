// La cocina armada con modelos de KayKit Restaurant Bits (CC0, Kay Lousberg) en lugar de cajas:
// estufas con campana, barras con tarja y alacenas, refris, isla de acero, huacales con verdura,
// ollas y sartenes con lumbre, vapor y tapas que brincan (VidaCocina).
// La cocina va de x=15 a 26 y de z=0 a 8. Los lugares donde se juega no cambian (Lugares.cs).
using UnityEditor;
using UnityEngine;

public static partial class ConstructorEscena
{
    const string RutaKayKit = "Assets/Realista/Cocina";
    const float K = 0.833f;   // en KayKit la barra mide 1.2 unidades; aquí mide 1 m

    static void CocinaModelos(Transform raiz)
    {
        var t = Grupo("Cocina modelos", raiz);
        var choques = Grupo("Choques cocina", t);

        // ---- Estufas en la pared del fondo (x=26), con su campana, olla y sartén con lumbre ----
        var lumbre = Mat("Lumbre", new Color(1f, 0.45f, 0.12f), emision: 3f, contorno: 0);
        var lumbreAzul = Mat("Lumbre azul", new Color(0.3f, 0.55f, 1f), emision: 3f, contorno: 0);
        int n = 0;
        foreach (var e in Lugares.Estufas)
        {
            var estufa = Modelo("stove_multi", new Vector3(25.4f, 0, e.z), -90, new Vector3(K, K, 0.4f), t);
            AlMuro(estufa, 'X', 25.9f);
            Choque(estufa, choques);
            var b = Limites(estufa);
            var campana = Modelo("extractorhood", new Vector3(25.4f, 1.95f, e.z), -90, new Vector3(K * 0.95f, K * 0.62f, 0.5f), t);
            AlMuro(campana, 'X', 25.9f);

            float arriba = Superficie(new Vector3(b.center.x + 0.1f, 1.6f, e.z), 0.9f);
            Vector3 atras = new Vector3(b.center.x + 0.12f, arriba, e.z - 0.38f);
            Vector3 frente = new Vector3(b.center.x - 0.12f, arriba, e.z + 0.38f);

            // Lumbre bajo la olla y bajo el sartén
            foreach (var p in new[] { atras, frente })
            {
                var flama = Esfera("Flama", p + Vector3.up * 0.02f, 0.3f, n % 2 == 0 ? lumbreAzul : lumbre, t, false);
                flama.transform.localScale = new Vector3(0.3f, 0.05f, 0.3f);
                flama.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var vf = flama.AddComponent<VidaCocina>();
                vf.tipo = VidaCocina.Tipo.Flama;
            }

            var olla = Modelo(n == 1 ? "pot_B_stew" : "pot_A_stew", atras + Vector3.up * 0.04f, -90, Vector3.one * 0.36f, t);
            var bo = Limites(olla);
            var tapa = Modelo(n == 1 ? "lid_B" : "lid_A", new Vector3(bo.center.x, bo.max.y - 0.01f, bo.center.z), -90, Vector3.one * 0.3f, t);
            if (n == 2) Object.DestroyImmediate(tapa);
            else tapa.AddComponent<VidaCocina>().tipo = VidaCocina.Tipo.Tapa;
            var vapor = new GameObject("Vapor");
            vapor.transform.SetParent(t, false);
            vapor.transform.position = new Vector3(bo.center.x, bo.max.y + 0.05f, bo.center.z);
            var vv = vapor.AddComponent<VidaCocina>();
            vv.tipo = VidaCocina.Tipo.Vapor;
            vv.fuerza = n == 2 ? 1.6f : 1f;

            var sarten = Modelo(n == 0 ? "pan_A" : "pan_B", frente + Vector3.up * 0.04f, -90, Vector3.one * 0.33f, t);
            sarten.AddComponent<VidaCocina>().tipo = VidaCocina.Tipo.Sarten;
            n++;
        }

        // ---- Barras en la pared de enfrente (z=0): repisa con frascos, tarja y escurridor, con alacenas arriba ----
        var barras = new[] { ("kitchencounter_straight_A_backsplash", 18.85f), ("kitchencounter_sink_backsplash", 20.52f), ("kitchencounter_straight_B_backsplash", 22.19f) };
        foreach (var (modelo, x) in barras)
        {
            var barra = Modelo(modelo, new Vector3(x, 0, 0.6f), 0, new Vector3(K, K, 0.45f), t);
            AlMuro(barra, 'z', 0.1f);
            Choque(barra, choques);
            var alacena = Modelo("kitchencabinet", new Vector3(x, 1.75f, 0.4f), 0, new Vector3(K, 0.55f, 0.42f), t);
            AlMuro(alacena, 'z', 0.1f);
        }
        float barraArriba = Superficie(new Vector3(18.85f, 1.5f, 0.6f), 0.9f);
        string[] frascos = { "jar_A_large", "jar_B_small", "jar_C_medium", "jar_D_large", "jar_D_small" };
        for (int i = 0; i < frascos.Length; i++)
            Modelo(frascos[i], new Vector3(18.3f + i * 0.24f, barraArriba, 0.42f), Random.Range(0, 360), Vector3.one * 0.32f, t);
        Modelo("ketchup", new Vector3(19.5f, barraArriba, 0.75f), 0, Vector3.one * 0.3f, t);
        Modelo("mustard", new Vector3(19.62f, barraArriba, 0.7f), 0, Vector3.one * 0.3f, t);
        float barra3 = Superficie(new Vector3(22.19f, 1.5f, 0.6f), 0.9f);
        Modelo("dishrack_plates", new Vector3(21.95f, barra3, 0.55f), 0, Vector3.one * 0.38f, t);
        Modelo("papertowel", new Vector3(22.7f, barra3, 0.4f), 0, Vector3.one * 0.32f, t);

        // ---- Refris en la pared del pasillo (z=8) ----
        foreach (var (modelo, x) in new[] { ("fridge_A", 15.95f), ("fridge_B", 17.45f) })
        {
            var refri = Modelo(modelo, new Vector3(x, 0, 7.4f), 180, new Vector3(0.72f, 0.85f, 0.42f), t);
            AlMuro(refri, 'Z', 7.9f);
            Choque(refri, choques);
            var cr = NuevaCosa(refri, Cosa.Tipo.Bisagra, "Abrir el refri", "Cerrar el refri", 1.4f, new Vector3(x, 0, 6.6f));
            cr.pieza = Hijo(refri, modelo == "fridge_A" ? "door_bottom" : "door");
            if (modelo == "fridge_A") cr.pieza2 = Hijo(refri, "door_top");
            cr.eje = Vector3.up;
            cr.angulo = -105f;
        }

        // ---- Anaquel de acero con huacales de verdura ----
        var aceroAnaquel = Mat("Acero anaquel", new Color(0.62f, 0.66f, 0.7f));
        foreach (float y in new[] { 0.42f, 1.12f })
            Caja("Entrepaño", new Vector3(20.6f, y, 7.62f), new Vector3(2.3f, 0.04f, 0.52f), aceroAnaquel, t, false);
        foreach (float x in new[] { 19.47f, 21.73f })
            foreach (float z in new[] { 7.38f, 7.86f })
                Caja("Pata anaquel", new Vector3(x, 0.72f, z), new Vector3(0.04f, 1.44f, 0.04f), aceroAnaquel, t, false);
        Caja("Anaquel", new Vector3(20.6f, 0.72f, 7.62f), new Vector3(2.3f, 1.44f, 0.52f), aceroAnaquel, choques, true).GetComponent<Renderer>().enabled = false;
        string[] huacales = { "crate_tomatoes", "crate_carrots", "crate_onions", "crate_lettuce", "crate_potatoes", "crate_cheese", "crate_buns", "crate_steak" };
        for (int i = 0; i < huacales.Length; i++)
        {
            float y = i < 4 ? 0.44f : 1.14f;
            Modelo(huacales[i], new Vector3(19.8f + (i % 4) * 0.55f, y, 7.62f), Random.Range(-6f, 6f), Vector3.one * 0.25f, t);
        }
        var h1 = Modelo("crate_potatoes", new Vector3(18.75f, 0, 7.5f), 8, Vector3.one * 0.27f, t);
        Choque(h1, choques);
        Modelo("crate", new Vector3(18.75f, Limites(h1).max.y, 7.5f), -5, Vector3.one * 0.27f, t);
        var repisaPapel = Modelo("shelf_papertowel_decorated", new Vector3(22.8f, 1.15f, 7.7f), 180, Vector3.one * 0.6f, t);
        AlMuro(repisaPapel, 'Z', 7.9f);

        // ---- Isla de acero para picar (la tabla está donde el chef pica: Lugares.TablaPicar) ----
        var isla = Modelo("kitchentable_A_large", new Vector3(20.2f, 0, 3.6f), 0, new Vector3(1.07f, 1f, 0.6f), t);
        Choque(isla, choques);
        float islaArriba = Superficie(new Vector3(20.2f, 1.6f, 3.6f), 0.9f);
        var tabla = Modelo("cuttingboard", new Vector3(19.7f, islaArriba, 3.35f), 0, Vector3.one * 0.38f, t);
        float tablaArriba = Limites(tabla).max.y;
        Modelo("food_ingredient_carrot_chopped", new Vector3(19.6f, tablaArriba, 3.35f), 0, Vector3.one * 0.18f, t);
        Modelo("knife", new Vector3(19.92f, tablaArriba, 3.3f), 0, Vector3.one * 0.3f, t, Quaternion.Euler(0, 90, 90));
        Modelo("food_ingredient_tomato_slices", new Vector3(19.85f, tablaArriba, 3.45f), 30, Vector3.one * 0.22f, t);
        Modelo("bowl", new Vector3(20.55f, islaArriba, 3.5f), 0, Vector3.one * 0.3f, t);
        Modelo("food_ingredient_tomato", new Vector3(20.5f, islaArriba + 0.03f, 3.5f), 0, Vector3.one * 0.18f, t);
        Modelo("food_ingredient_onion", new Vector3(20.62f, islaArriba + 0.03f, 3.55f), 0, Vector3.one * 0.16f, t);
        Modelo("food_ingredient_lettuce", new Vector3(21.0f, islaArriba, 3.75f), 20, Vector3.one * 0.22f, t);
        Modelo("food_ingredient_carrot", new Vector3(21.25f, islaArriba, 3.55f), 0, Vector3.one * 0.18f, t, Quaternion.Euler(0, 60, 90));
        Modelo("plate", new Vector3(21.3f, islaArriba, 3.85f), 0, Vector3.one * 0.3f, t);
        Modelo("plate", new Vector3(21.3f, islaArriba + 0.03f, 3.85f), 0, Vector3.one * 0.3f, t);

        // Sartenes colgados de la barra de utensilios (se columpian tantito)
        var oscuro = Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f));
        Caja("Barra utensilios", new Vector3(20.2f, 2.35f, 3.6f), new Vector3(2.6f, 0.04f, 0.04f), oscuro, t, false);
        for (int i = 0; i < 5; i++)
        {
            float x = 19.2f + i * 0.5f;
            var gancho = new GameObject("Gancho");
            gancho.transform.SetParent(t, false);
            gancho.transform.position = new Vector3(x, 2.33f, 3.6f);
            var colgado = Modelo(i % 2 == 0 ? "pan_A" : "pan_B", new Vector3(x, 1.85f, 3.6f), 0, Vector3.one * (i % 2 == 0 ? 0.3f : 0.26f), t, Quaternion.Euler(-90, 0, 0));
            var bc = Limites(colgado);
            colgado.transform.position += new Vector3(0, 2.3f - bc.max.y, 0);
            colgado.transform.SetParent(gancho.transform, true);
            var vc = gancho.AddComponent<VidaCocina>();
            vc.tipo = VidaCocina.Tipo.Columpio;
            vc.fuerza = 0.7f + i * 0.15f;
        }

        // Ya se acomodó todo: quitar las mallas de choque que sólo servían para medir superficies
        foreach (var mc in t.GetComponentsInChildren<MeshCollider>()) Object.DestroyImmediate(mc);
        Fijar(t);
    }

    // Lo que no se mueve se marca como fijo para que Unity lo dibuje junto (mucho más rápido),
    // y lo chiquito no proyecta sombra. Lo que anima VidaCocina se queda libre.
    static void Fijar(Transform t)
    {
        foreach (var mc in t.GetComponentsInChildren<MeshCollider>()) Object.DestroyImmediate(mc);
        int tris = 0, fijos = 0;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (r.GetComponentInParent<VidaCocina>() || r.GetComponentInParent<Cosa>()) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf && mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
            if (r.bounds.size.magnitude < 0.6f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            fijos++;
        }
        Debug.Log($"WINGMEN: {t.name}: {fijos} piezas fijas, {tris} triángulos");
    }

    // Pone un modelo de KayKit: el centro de su base queda en pos (x, y del piso, z).
    static GameObject Modelo(string nombre, Vector3 pos, float yaw, Vector3 escala, Transform padre, Quaternion? rot = null)
    {
        string carpeta = "Cocina", archivo = nombre;
        int barra = nombre.IndexOf('/');
        if (barra > 0) { carpeta = nombre.Substring(0, barra); archivo = nombre.Substring(barra + 1); }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Realista/{carpeta}/{archivo}.fbx");
        if (!prefab) { Debug.LogError("WINGMEN: falta el modelo " + nombre); return new GameObject("falta " + nombre); }
        var go = (GameObject)Object.Instantiate(prefab, padre);
        go.name = archivo;
        var mat = MatCarpeta(carpeta);
        go.transform.rotation = rot ?? Quaternion.Euler(0, yaw, 0);
        go.transform.localScale = escala;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
            if (r is MeshRenderer) r.gameObject.AddComponent<MeshCollider>();   // para medir superficies; se quitan al final
        }
        var b = Limites(go);
        go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        return go;
    }

    // Material caricatura con la textura (atlas) de cada paquete
    static readonly System.Collections.Generic.Dictionary<string, Material> matsCarpeta = new System.Collections.Generic.Dictionary<string, Material>();
    static Material MatCarpeta(string carpeta)
    {
        if (matsCarpeta.TryGetValue(carpeta, out var m) && m) return m;
        Texture2D tex = null;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Realista/" + carpeta }))
        {
            var ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (ruta.Contains("grass")) continue;
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            break;
        }
        if (!tex) Debug.LogError("WINGMEN: falta la textura de " + carpeta);
        m = carpeta == "Cocina" ? Mat("Cocina KayKit", Color.white, tex: tex) : Mat("Modelos " + carpeta, Color.white, tex: tex);
        matsCarpeta[carpeta] = m;
        return m;
    }

    // Igual que Modelo, pero se da la altura en metros y la escala sale sola (proporciones intactas)
    static GameObject ModeloAlto(string nombre, Vector3 pos, float yaw, float alto, Transform padre, Quaternion? rot = null)
    {
        var go = Modelo(nombre, pos, yaw, Vector3.one, padre, rot);
        var b = Limites(go);
        if (b.size.y > 0.0001f) go.transform.localScale = Vector3.one * (alto / b.size.y);
        b = Limites(go);
        go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        return go;
    }

    // Una cosa con la que se puede hacer algo con E (ver Cosa.cs). El número lo da el orden de construcción.
    static int siguienteCosa;
    static Cosa NuevaCosa(GameObject go, Cosa.Tipo tipo, string texto, string textoPrendida = "", float alcance = 1.5f, Vector3? punto = null)
    {
        var c = go.AddComponent<Cosa>();
        c.id = siguienteCosa++;
        c.tipo = tipo;
        c.texto = texto;
        c.textoPrendida = textoPrendida;
        c.alcance = alcance;
        var b = Limites(go);
        c.punto = punto ?? new Vector3(b.center.x, 0, b.center.z);
        return c;
    }

    static Transform Hijo(GameObject go, string contiene)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>()) if (t != go.transform && t.name.Contains(contiene)) return t;
        Debug.LogError($"WINGMEN: {go.name} no tiene la pieza {contiene}");
        return null;
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // Recorre el modelo para que su cara de ese lado toque la pared. 'X' = cara +x, 'x' = cara -x, igual con z.
    static void AlMuro(GameObject go, char lado, float plano)
    {
        var b = Limites(go);
        switch (lado)
        {
            case 'X': go.transform.position += Vector3.right * (plano - b.max.x); break;
            case 'x': go.transform.position += Vector3.right * (plano - b.min.x); break;
            case 'Z': go.transform.position += Vector3.forward * (plano - b.max.z); break;
            case 'z': go.transform.position += Vector3.forward * (plano - b.min.z); break;
        }
    }

    // Caja de choque invisible del tamaño del modelo (para no atravesar muebles)
    static void Choque(GameObject go, Transform padre)
    {
        var b = Limites(go);
        var c = new GameObject("Choque " + go.name).AddComponent<BoxCollider>();
        c.transform.SetParent(padre, false);
        c.transform.position = b.center;
        c.size = b.size;
    }

    // Altura de lo que haya debajo de un punto (la cubierta de una barra, la parrilla de una estufa...)
    static float Superficie(Vector3 desde, float siNoHay)
    {
        Physics.SyncTransforms();
        return Physics.Raycast(desde, Vector3.down, out var hit, 3f) ? hit.point.y : siNoHay;
    }
}
