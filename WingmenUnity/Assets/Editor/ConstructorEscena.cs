// Construye la escena del restaurante con figuras simples, siguiendo mapa.svg.
// Menú de Unity: WINGMEN > Construir escena del restaurante.
// Escala: 1 unidad = 1 metro. X va de oeste a este, Z de la calle (sur) hacia el fondo (norte).
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ConstructorEscena
{
    const string RutaEscena = "Assets/Scenes/Restaurante.unity";
    const string RutaMateriales = "Assets/Materiales";
    const float AltoMuro = 3.5f;
    const float Grosor = 0.2f;

    static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();

    [MenuItem("WINGMEN/Construir escena del restaurante")]
    public static void Construir()
    {
        materiales.Clear();
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        if (!AssetDatabase.IsValidFolder(RutaMateriales)) AssetDatabase.CreateFolder("Assets", "Materiales");

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Iluminacion();
        var raiz = new GameObject("Mundo").transform;
        Calle(raiz);
        Edificio(raiz);
        Comedor(raiz);
        Banios(raiz);
        Cocina(raiz);
        Van(raiz);

        var (jugador, camara) = CrearJugador();
        var (ella, cabeza) = CrearElla(camara.transform);

        var asiento = new GameObject("AsientoGalan").transform;
        asiento.position = new Vector3(7.6f, 0f, 2.6f);

        var cita = new GameObject("Cita").AddComponent<CitaManager>();
        cita.jugador = jugador;
        cita.ella = ella;
        cita.asientoGalan = asiento;
        cita.cabezaElla = cabeza;

        EditorSceneManager.SaveScene(escena, RutaEscena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("WINGMEN: escena construida en " + RutaEscena);
    }

    // ================= ILUMINACIÓN =================
    static void Iluminacion()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.22f, 0.3f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.12f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 20f;
        RenderSettings.fogEndDistance = 60f;

        var luna = new GameObject("Luna").AddComponent<Light>();
        luna.type = LightType.Directional;
        luna.color = new Color(0.55f, 0.62f, 0.9f);
        luna.intensity = 0.35f;
        luna.shadows = LightShadows.Soft;
        luna.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var calida = new Color(1f, 0.78f, 0.52f);
        foreach (var pos in new[] { new Vector3(3, 3.2f, 3), new Vector3(3, 3.2f, 7.5f), new Vector3(9, 3.2f, 3), new Vector3(9, 3.2f, 7.5f), new Vector3(13, 3.2f, 5) })
            Luz("Lampara comedor", pos, calida, 1.3f, 7f);
        Luz("Luz cocina", new Vector3(18f, 3.2f, 2.3f), new Color(0.9f, 0.95f, 1f), 1.2f, 6f);
        Luz("Luz baño M", new Vector3(16.4f, 3.2f, 8.6f), new Color(0.85f, 0.95f, 1f), 0.9f, 4f);
        Luz("Luz baño H", new Vector3(19.3f, 3.2f, 8.6f), new Color(0.85f, 0.95f, 1f), 0.9f, 4f);
        Luz("Luz pasillo", new Vector3(18f, 3.2f, 5.9f), new Color(0.8f, 0.6f, 1f), 0.8f, 4f);
        Luz("Farol", new Vector3(10f, 4.2f, -0.4f), new Color(1f, 0.85f, 0.5f), 1.5f, 11f);
        Luz("Vela", new Vector3(6.6f, 0.95f, 2.6f), new Color(1f, 0.6f, 0.25f), 1.8f, 2.6f);
    }

    static void Luz(string nombre, Vector3 pos, Color c, float intensidad, float rango)
    {
        var l = new GameObject(nombre).AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensidad;
        l.range = rango;
        l.transform.position = pos;
    }

    // ================= EXTERIOR =================
    static void Calle(Transform raiz)
    {
        var t = Grupo("Calle", raiz);
        Caja("Suelo", new Vector3(11f, -0.05f, 3f), new Vector3(70f, 0.1f, 40f), Mat("Pasto oscuro", new Color(0.12f, 0.14f, 0.12f)), t);
        Caja("Banqueta", new Vector3(11.2f, 0.02f, -0.7f), new Vector3(26f, 0.12f, 1.4f), Mat("Banqueta", new Color(0.62f, 0.62f, 0.6f)), t);
        Caja("Calle", new Vector3(11.2f, 0.005f, -3.4f), new Vector3(30f, 0.05f, 4f), Mat("Asfalto", new Color(0.18f, 0.18f, 0.19f)), t);
        var amarillo = Mat("Raya", new Color(1f, 0.83f, 0.3f), emision: 0.3f);
        for (float x = -2f; x < 26f; x += 2.6f) Caja("Raya", new Vector3(x, 0.04f, -3.4f), new Vector3(1.4f, 0.01f, 0.12f), amarillo, t, false);
        Caja("Callejon", new Vector3(21.7f, 0.01f, 4.6f), new Vector3(1.8f, 0.06f, 10.8f), Mat("Callejon", new Color(0.4f, 0.38f, 0.35f)), t);

        // Edificios de enfrente y a los lados (también sirven de límite)
        var ladrillo = Mat("Edificio", new Color(0.3f, 0.22f, 0.2f));
        Caja("Edificio enfrente", new Vector3(11f, 4f, -7f), new Vector3(34f, 8f, 3f), ladrillo, t);
        Caja("Edificio oeste", new Vector3(-3.5f, 4f, 3f), new Vector3(3f, 8f, 18f), ladrillo, t);
        Caja("Edificio este", new Vector3(24f, 4f, 3f), new Vector3(2.8f, 8f, 18f), ladrillo, t);
        Caja("Barda fondo", new Vector3(11f, 2f, 11.5f), new Vector3(34f, 4f, 1f), ladrillo, t);

        // Farol
        Cilindro("Poste", new Vector3(10f, 2.1f, -0.2f), 0.12f, 4.2f, Mat("Metal", new Color(0.15f, 0.15f, 0.17f)), t);
        Esfera("Foco", new Vector3(10f, 4.25f, -0.2f), 0.4f, Mat("Foco", new Color(1f, 0.9f, 0.6f), emision: 1.5f), t, false);
    }

    static void Edificio(Transform raiz)
    {
        var t = Grupo("Edificio", raiz);
        var muro = Mat("Muro", new Color(0.86f, 0.78f, 0.66f));
        var muroInt = Mat("Muro interior", new Color(0.93f, 0.89f, 0.82f));

        Caja("Piso comedor", new Vector3(7.5f, 0.02f, 5f), new Vector3(15f, 0.04f, 10f), Mat("Piso madera", new Color(0.55f, 0.36f, 0.22f)), t);
        Caja("Techo", new Vector3(10.4f, AltoMuro + 0.05f, 5f), new Vector3(21f, 0.1f, 10.2f), Mat("Techo", new Color(0.25f, 0.2f, 0.18f)), t);
        Caja("Letrero", new Vector3(13.4f, 3.0f, -0.15f), new Vector3(3.2f, 0.6f, 0.1f), Mat("Letrero", new Color(0.8f, 0.1f, 0.3f), emision: 1.2f), t, false);

        // Muro sur (calle): ventana de x=1 a x=11.4, puerta de x=12.8 a x=14
        MuroX(t, 0f, 1f, 0f, 0f, AltoMuro, muro);
        MuroX(t, 1f, 11.4f, 0f, 0f, 1f, muro);
        MuroX(t, 1f, 11.4f, 0f, 2.4f, AltoMuro, muro);
        Caja("Ventana", new Vector3(6.2f, 1.7f, 0f), new Vector3(10.4f, 1.4f, 0.05f), Mat("Vidrio", new Color(0.6f, 0.8f, 0.95f, 0.25f), transparente: true), t);
        MuroX(t, 11.4f, 12.8f, 0f, 0f, AltoMuro, muro);
        MuroX(t, 12.8f, 14f, 0f, 2.4f, AltoMuro, muro);
        MuroX(t, 14f, 20.8f, 0f, 0f, AltoMuro, muro);

        // Muro norte, oeste y este (con puerta trasera de z=0.6 a z=1.6)
        MuroX(t, 0f, 20.8f, 10f, 0f, AltoMuro, muro);
        MuroZ(t, 0f, 0f, 10f, 0f, AltoMuro, muro);
        MuroZ(t, 20.8f, 0f, 0.6f, 0f, AltoMuro, muro);
        MuroZ(t, 20.8f, 0.6f, 1.6f, 2.4f, AltoMuro, muro);
        MuroZ(t, 20.8f, 1.6f, 10f, 0f, AltoMuro, muro);

        // Muros interiores
        MuroZ(t, 15f, 0f, 2.6f, 0f, AltoMuro, muroInt);            // comedor | cocina
        MuroZ(t, 15f, 2.6f, 3.6f, 2.4f, AltoMuro, muroInt);        // puerta de servicio
        MuroZ(t, 15f, 3.6f, 4.6f, 0f, AltoMuro, muroInt);
        MuroZ(t, 15f, 7.2f, 10f, 0f, AltoMuro, muroInt);           // comedor | baños
        MuroX(t, 15f, 19f, 4.6f, 0f, AltoMuro, muroInt);           // cocina | pasillo (puerta en x 19-20)
        MuroX(t, 19f, 20f, 4.6f, 2.4f, AltoMuro, muroInt);
        MuroX(t, 20f, 20.8f, 4.6f, 0f, AltoMuro, muroInt);
        MuroX(t, 15f, 16f, 7.2f, 0f, AltoMuro, muroInt);           // pasillo | baños (puertas M y H)
        MuroX(t, 16f, 17f, 7.2f, 2.4f, AltoMuro, muroInt);
        MuroX(t, 17f, 19f, 7.2f, 0f, AltoMuro, muroInt);
        MuroX(t, 19f, 20f, 7.2f, 2.4f, AltoMuro, muroInt);
        MuroX(t, 20f, 20.8f, 7.2f, 0f, AltoMuro, muroInt);
        MuroZ(t, 17.9f, 7.2f, 10f, 0f, AltoMuro, muroInt);         // baño M | baño H

        // Cámaras en las esquinas del comedor
        var rojo = Mat("Camara", new Color(0.8f, 0.1f, 0.1f), emision: 0.8f);
        foreach (var pos in new[] { new Vector3(0.3f, 3.1f, 9.7f), new Vector3(14.7f, 3.1f, 9.7f), new Vector3(0.3f, 3.1f, 0.3f), new Vector3(14.7f, 3.1f, 0.3f) })
            Caja("Camara", pos, new Vector3(0.25f, 0.18f, 0.25f), rojo, t, false);
    }

    // ================= COMEDOR =================
    static void Comedor(Transform raiz)
    {
        var t = Grupo("Comedor", raiz);
        var mantel = Mat("Mantel", new Color(0.95f, 0.93f, 0.88f));
        var silla = Mat("Silla", new Color(0.35f, 0.22f, 0.14f));

        // Mesas normales (con NPCs o libres)
        Mesa(t, new Vector3(2.2f, 0, 6.4f), mantel, silla, true);
        Mesa(t, new Vector3(6.4f, 0, 6.2f), mantel, silla, true);
        Mesa(t, new Vector3(11f, 0, 6.2f), mantel, silla, false);
        Mesa(t, new Vector3(2f, 0, 2.8f), mantel, silla, true);
        Mesa(t, new Vector3(11.2f, 0, 2.8f), mantel, silla, false);

        // Mesa de la cita
        var mantelRosa = Mat("Mantel cita", new Color(0.95f, 0.55f, 0.7f));
        Cilindro("Mesa de la cita", new Vector3(6.6f, 0.37f, 2.6f), 1.3f, 0.74f, mantelRosa, t);
        Cilindro("Vela", new Vector3(6.6f, 0.82f, 2.6f), 0.08f, 0.16f, Mat("Cera", new Color(1f, 0.95f, 0.85f), emision: 0.4f), t, false);
        Caja("Silla Galan", new Vector3(7.55f, 0.25f, 2.6f), new Vector3(0.5f, 0.5f, 0.5f), silla, t);
        Caja("Silla Ella", new Vector3(5.65f, 0.25f, 2.6f), new Vector3(0.5f, 0.5f, 0.5f), silla, t);
        Caja("Respaldo Ella", new Vector3(5.35f, 0.75f, 2.6f), new Vector3(0.08f, 0.6f, 0.5f), silla, t);
        Caja("Plato Galan", new Vector3(7.05f, 0.76f, 2.6f), new Vector3(0.32f, 0.02f, 0.32f), mantel, t, false);
        Caja("Plato Ella", new Vector3(6.15f, 0.76f, 2.6f), new Vector3(0.32f, 0.02f, 0.32f), mantel, t, false);

        // Barra
        var madera = Mat("Barra", new Color(0.45f, 0.28f, 0.18f));
        Caja("Barra", new Vector3(8.4f, 0.55f, 9.35f), new Vector3(6.8f, 1.1f, 0.8f), madera, t);
        Caja("Repisa botellas", new Vector3(8.4f, 1.9f, 9.85f), new Vector3(6.4f, 0.08f, 0.25f), madera, t, false);
        var verde = Mat("Botella", new Color(0.2f, 0.5f, 0.3f), emision: 0.2f);
        for (float x = 5.6f; x < 11.2f; x += 0.45f) Cilindro("Botella", new Vector3(x, 2.1f, 9.85f), 0.1f, 0.34f, verde, t, false);
        for (float x = 5.6f; x <= 10.7f; x += 1f) Cilindro("Banco", new Vector3(x, 0.35f, 8.65f), 0.4f, 0.7f, silla, t);
        Persona(t, "Cantinero", new Vector3(8f, 0, 9.9f), Mat("Cantinero", new Color(0.15f, 0.15f, 0.2f)), true);

        // Rocola y recepción
        Caja("Rocola", new Vector3(0.6f, 0.8f, 9.3f), new Vector3(0.9f, 1.6f, 0.7f), Mat("Rocola", new Color(0.45f, 0.2f, 0.7f), emision: 0.8f), t);
        Caja("Recepcion", new Vector3(14.3f, 0.55f, 1.3f), new Vector3(1.0f, 1.1f, 0.6f), madera, t);
        Persona(t, "Hostess", new Vector3(14.4f, 0, 1.9f), Mat("Hostess", new Color(0.1f, 0.1f, 0.1f)), true);
    }

    static void Mesa(Transform t, Vector3 c, Material mantel, Material silla, bool conNPCs)
    {
        Cilindro("Mesa", c + new Vector3(0, 0.37f, 0), 1.1f, 0.74f, mantel, t);
        var pos = new[] { new Vector3(-0.85f, 0, 0), new Vector3(0.85f, 0, 0) };
        for (int i = 0; i < 2; i++)
        {
            Caja("Silla", c + pos[i] + new Vector3(0, 0.25f, 0), new Vector3(0.45f, 0.5f, 0.45f), silla, t);
            if (conNPCs)
            {
                var col = Color.HSVToRGB(Random.value, 0.45f, 0.7f);
                Persona(t, "Cliente", c + pos[i], Mat("Cliente " + ColorUtility.ToHtmlStringRGB(col), col), false, c + new Vector3(0, 1.2f, 0));
            }
        }
    }

    // ================= BAÑOS Y PASILLO =================
    static void Banios(Transform raiz)
    {
        var t = Grupo("Banos", raiz);
        var azulejo = Mat("Azulejo", new Color(0.78f, 0.88f, 0.95f));
        var blanco = Mat("Porcelana", new Color(0.97f, 0.97f, 0.97f));
        Caja("Piso baños", new Vector3(17.9f, 0.02f, 8.6f), new Vector3(5.8f, 0.04f, 2.8f), azulejo, t);
        Caja("Piso pasillo", new Vector3(17.9f, 0.02f, 5.9f), new Vector3(5.8f, 0.04f, 2.6f), Mat("Piso pasillo", new Color(0.55f, 0.45f, 0.6f)), t);

        Caja("WC M", new Vector3(16.5f, 0.25f, 9.6f), new Vector3(0.45f, 0.5f, 0.6f), blanco, t);
        Caja("Lavabo M", new Vector3(17.5f, 0.8f, 9.75f), new Vector3(0.5f, 0.15f, 0.4f), blanco, t);
        Caja("WC H", new Vector3(19.3f, 0.25f, 9.6f), new Vector3(0.45f, 0.5f, 0.6f), blanco, t);
        Caja("Mingitorio", new Vector3(20.5f, 0.7f, 9f), new Vector3(0.4f, 0.6f, 0.3f), blanco, t);

        // Fila del baño
        Persona(t, "Cliente en la fila", new Vector3(16.5f, 0, 6.3f), Mat("Fila", new Color(0.6f, 0.4f, 0.2f)), true);
    }

    // ================= COCINA =================
    static void Cocina(Transform raiz)
    {
        var t = Grupo("Cocina", raiz);
        var acero = Mat("Acero", new Color(0.7f, 0.72f, 0.75f));
        Caja("Piso cocina", new Vector3(17.9f, 0.02f, 2.3f), new Vector3(5.8f, 0.04f, 4.6f), Mat("Piso cocina", new Color(0.85f, 0.88f, 0.8f)), t);
        Caja("Barra cocina", new Vector3(17.4f, 0.5f, 4.1f), new Vector3(4f, 1f, 0.7f), acero, t);
        Caja("Estufa", new Vector3(20.3f, 0.5f, 3.3f), new Vector3(0.8f, 1f, 1.4f), Mat("Estufa", new Color(0.2f, 0.2f, 0.22f)), t);
        Caja("Mesa de trabajo", new Vector3(17.6f, 0.5f, 1.6f), new Vector3(2.4f, 1f, 1f), acero, t);
        Caja("Uniformes", new Vector3(15.4f, 1.1f, 0.4f), new Vector3(0.6f, 1.6f, 0.4f), Mat("Uniformes", new Color(0.1f, 0.1f, 0.1f)), t);
        Caja("Fusibles", new Vector3(20.6f, 1.6f, 4.2f), new Vector3(0.2f, 0.6f, 0.5f), Mat("Fusibles", new Color(1f, 0.85f, 0.4f)), t);
        Persona(t, "Chef", new Vector3(19.4f, 0, 2.6f), Mat("Chef", new Color(0.97f, 0.97f, 0.97f)), true);
    }

    // ================= LA VAN =================
    static void Van(Transform raiz)
    {
        var t = Grupo("Van", raiz);
        var cuerpo = Mat("Van", new Color(0.48f, 0.06f, 0.12f));
        var vidrio = Mat("Vidrio polarizado", new Color(0.05f, 0.05f, 0.08f));
        var llanta = Mat("Llanta", new Color(0.08f, 0.08f, 0.08f));
        Caja("Carroceria", new Vector3(5.5f, 1.15f, -2.3f), new Vector3(4.6f, 1.7f, 1.8f), cuerpo, t);
        Caja("Cabina", new Vector3(8.1f, 0.85f, -2.3f), new Vector3(0.8f, 1.1f, 1.8f), cuerpo, t);
        Caja("Parabrisas", new Vector3(7.82f, 1.6f, -2.3f), new Vector3(0.05f, 0.6f, 1.6f), Mat("Parabrisas", new Color(0.3f, 0.75f, 0.95f), emision: 0.3f), t, false);
        Caja("Ventana lateral", new Vector3(5.5f, 1.5f, -1.39f), new Vector3(3.8f, 0.5f, 0.02f), vidrio, t, false);
        foreach (var x in new[] { 4f, 7.3f })
            foreach (var z in new[] { -1.4f, -3.2f })
            {
                var l = Cilindro("Llanta", new Vector3(x, 0.35f, z), 0.7f, 0.25f, llanta, t, false);
                l.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
    }

    // ================= JUGADOR Y ELLA =================
    static (JugadorFPS, Camera) CrearJugador()
    {
        var go = new GameObject("Jugador");
        go.transform.position = new Vector3(13.4f, 0.1f, -1f);
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(go.transform, false);
        camGo.transform.localPosition = new Vector3(0, 1.6f, 0);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.12f);
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 70f;
        camGo.AddComponent<AudioListener>();

        var j = go.AddComponent<JugadorFPS>();
        j.camara = camGo.transform;
        return (j, cam);
    }

    static (Ella, Transform) CrearElla(Transform camara)
    {
        var go = new GameObject("Ella");
        go.transform.position = new Vector3(5.6f, 0, 2.6f);
        var vestido = Mat("Vestido", new Color(0.85f, 0.15f, 0.4f));
        var piel = Mat("Piel", new Color(0.87f, 0.68f, 0.55f));
        var pelo = Mat("Pelo", new Color(0.18f, 0.1f, 0.06f));
        var negro = Mat("Ojos", new Color(0.05f, 0.05f, 0.05f));

        var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cuerpo.name = "Cuerpo";
        cuerpo.transform.SetParent(go.transform, false);
        cuerpo.transform.localPosition = new Vector3(0, 0.8f, 0);
        cuerpo.transform.localScale = new Vector3(0.5f, 0.5f, 0.45f);
        cuerpo.GetComponent<Renderer>().sharedMaterial = vestido;

        var cabeza = new GameObject("Cabeza").transform;
        cabeza.SetParent(go.transform, false);
        cabeza.localPosition = new Vector3(0, 1.5f, 0);
        cabeza.rotation = Quaternion.LookRotation(Vector3.right);

        var cara = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cara.name = "Cara";
        Object.DestroyImmediate(cara.GetComponent<Collider>());
        cara.transform.SetParent(cabeza, false);
        cara.transform.localScale = Vector3.one * 0.38f;
        cara.GetComponent<Renderer>().sharedMaterial = piel;

        var cabello = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cabello.name = "Cabello";
        Object.DestroyImmediate(cabello.GetComponent<Collider>());
        cabello.transform.SetParent(cabeza, false);
        cabello.transform.localPosition = new Vector3(0, 0.05f, -0.06f);
        cabello.transform.localScale = new Vector3(0.42f, 0.42f, 0.4f);
        cabello.GetComponent<Renderer>().sharedMaterial = pelo;

        foreach (var x in new[] { -0.07f, 0.07f })
        {
            var ojo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ojo.name = "Ojo";
            Object.DestroyImmediate(ojo.GetComponent<Collider>());
            ojo.transform.SetParent(cabeza, false);
            ojo.transform.localPosition = new Vector3(x, 0.03f, 0.17f);
            ojo.transform.localScale = Vector3.one * 0.05f;
            ojo.GetComponent<Renderer>().sharedMaterial = negro;
        }

        var ella = go.AddComponent<Ella>();
        ella.cabeza = cabeza;
        ella.mirarA = camara;
        return (ella, cabeza);
    }

    static void Persona(Transform t, string nombre, Vector3 pies, Material ropa, bool parado, Vector3? mirarA = null)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(t, false);
        go.transform.position = pies;
        float alturaCuerpo = parado ? 0.9f : 0.8f;
        var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cuerpo.transform.SetParent(go.transform, false);
        cuerpo.transform.localPosition = new Vector3(0, alturaCuerpo, 0);
        cuerpo.transform.localScale = parado ? new Vector3(0.5f, 0.9f, 0.45f) : new Vector3(0.5f, 0.5f, 0.45f);
        cuerpo.GetComponent<Renderer>().sharedMaterial = ropa;
        var cabeza = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(cabeza.GetComponent<Collider>());
        cabeza.transform.SetParent(go.transform, false);
        cabeza.transform.localPosition = new Vector3(0, parado ? 1.95f : 1.5f, 0);
        cabeza.transform.localScale = Vector3.one * 0.36f;
        cabeza.GetComponent<Renderer>().sharedMaterial = Mat("Piel NPC", new Color(0.8f, 0.62f, 0.5f));
        if (mirarA.HasValue)
        {
            var d = mirarA.Value - pies; d.y = 0;
            if (d.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(d);
        }
    }

    // ================= AYUDANTES =================
    static Transform Grupo(string nombre, Transform padre)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        return t;
    }

    static void MuroX(Transform t, float x0, float x1, float z, float y0, float y1, Material m) =>
        Caja("Muro", new Vector3((x0 + x1) / 2, (y0 + y1) / 2, z), new Vector3(x1 - x0, y1 - y0, Grosor), m, t);

    static void MuroZ(Transform t, float x, float z0, float z1, float y0, float y1, Material m) =>
        Caja("Muro", new Vector3(x, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(Grosor, y1 - y0, z1 - z0), m, t);

    static GameObject Caja(string nombre, Vector3 centro, Vector3 tam, Material m, Transform padre, bool colision = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = centro;
        go.transform.localScale = tam;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Cilindro(string nombre, Vector3 centro, float diametro, float alto, Material m, Transform padre, bool colision = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = centro;
        go.transform.localScale = new Vector3(diametro, alto / 2f, diametro);
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Esfera(string nombre, Vector3 centro, float diametro, Material m, Transform padre, bool colision = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = centro;
        go.transform.localScale = Vector3.one * diametro;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Material Mat(string nombre, Color c, bool transparente = false, float emision = 0f)
    {
        if (materiales.TryGetValue(nombre, out var existente)) return existente;
        var m = new Material(Shader.Find("Standard")) { name = nombre, color = c };
        m.SetFloat("_Glossiness", 0.15f);
        if (transparente)
        {
            m.SetFloat("_Mode", 3);
            m.SetInt("_SrcBlend", (int)BlendMode.One);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
        }
        if (emision > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emision);
        }
        string archivo = nombre;
        foreach (char ch in System.IO.Path.GetInvalidFileNameChars()) archivo = archivo.Replace(ch, '_');
        string ruta = $"{RutaMateriales}/{archivo}.mat";
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(m, ruta);
        materiales[nombre] = m;
        return m;
    }
}
