// Construye la escena del restaurante con figuras simples, siguiendo mapa.svg, con look de caricatura.
// Menú de Unity: WINGMEN > Construir escena del restaurante.
// Escala: 1 unidad = 1 metro. X va de oeste a este, Z de la calle (sur) hacia el fondo (norte).
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ConstructorEscena
{
    const string RutaEscena = "Assets/Scenes/Restaurante.unity";
    const string RutaMateriales = "Assets/Materiales";
    const float AltoMuro = 3.5f;
    const float Grosor = 0.2f;
    const float ContornoNormal = 1.6f;
    const float ContornoPersonaje = 2.2f;

    static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();

    // Colores vivos para los clientes
    static readonly Color[] Paleta =
    {
        new Color(0.2f, 0.75f, 0.65f), new Color(1f, 0.6f, 0.2f), new Color(0.45f, 0.5f, 1f), new Color(1f, 0.85f, 0.3f),
        new Color(0.6f, 0.85f, 0.3f), new Color(0.75f, 0.4f, 0.9f), new Color(0.95f, 0.45f, 0.45f), new Color(0.3f, 0.7f, 1f),
    };
    static int siguienteColor;

    static readonly Color[] TonosPiel =
    {
        new Color(0.98f, 0.8f, 0.66f), new Color(0.87f, 0.64f, 0.48f), new Color(0.66f, 0.45f, 0.32f), new Color(0.47f, 0.31f, 0.22f),
    };

    [MenuItem("WINGMEN/Construir escena del restaurante")]
    public static void Construir()
    {
        materiales.Clear();
        siguienteColor = 0;
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        AssetDatabase.DeleteAsset(RutaMateriales); // se regeneran todos
        AssetDatabase.CreateFolder("Assets", "Materiales");
        if (GraphicsSettings.defaultRenderPipeline == null) ConfigurarGraficos.Configurar();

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

        new GameObject("Sonidos").AddComponent<Sonidos>();

        EditorSceneManager.SaveScene(escena, RutaEscena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("WINGMEN: escena construida en " + RutaEscena);
    }

    // ================= ILUMINACIÓN Y POSTPROCESADO =================
    static void Iluminacion()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.3f, 0.25f, 0.38f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.08f, 0.06f, 0.16f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 18f;
        RenderSettings.fogEndDistance = 55f;

        new GameObject("Ambiente").AddComponent<Ambiente>().color = new Color(0.34f, 0.27f, 0.42f);

        var volumen = new GameObject("Postprocesado").AddComponent<Volume>();
        volumen.isGlobal = true;
        volumen.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ConfigurarGraficos.RutaPerfil);

        var luna = new GameObject("Luna").AddComponent<Light>();
        luna.type = LightType.Directional;
        luna.color = new Color(0.5f, 0.55f, 1f);
        luna.intensity = 0.45f;
        luna.shadows = LightShadows.Soft;
        luna.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var calida = new Color(1f, 0.72f, 0.45f);
        foreach (var pos in new[] { new Vector3(3, 3.1f, 3), new Vector3(3, 3.1f, 7.5f), new Vector3(9, 3.1f, 3), new Vector3(9, 3.1f, 7.5f), new Vector3(13, 3.1f, 5) })
            Luz("Lampara comedor", pos, calida, 1.5f, 7f);
        Luz("Luz cocina", new Vector3(18f, 3.1f, 2.3f), new Color(0.85f, 1f, 0.95f), 2f, 6f);
        Luz("Luz baño M", new Vector3(16.4f, 3.1f, 8.6f), new Color(0.7f, 0.9f, 1f), 1.6f, 4f);
        Luz("Luz baño H", new Vector3(19.3f, 3.1f, 8.6f), new Color(0.7f, 0.9f, 1f), 1.6f, 4f);
        Luz("Luz pasillo", new Vector3(18f, 3.1f, 5.9f), new Color(0.8f, 0.45f, 1f), 1.8f, 4.5f);
        Luz("Farol", new Vector3(10f, 4.2f, -0.4f), new Color(1f, 0.8f, 0.45f), 2.5f, 11f);
        Luz("Vela", new Vector3(6.6f, 1f, 2.6f), new Color(1f, 0.55f, 0.2f), 2.2f, 2.8f);
        Luz("Neon corazon", new Vector3(0.6f, 2.4f, 2.6f), new Color(1f, 0.25f, 0.6f), 1f, 3f);
        Luz("Neon barra", new Vector3(8.4f, 0.6f, 8.2f), new Color(0.2f, 0.9f, 1f), 1.4f, 3.5f);
        Luz("Letrero", new Vector3(13.4f, 3f, -0.8f), new Color(1f, 0.3f, 0.6f), 2.5f, 6f);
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
        Caja("Suelo", new Vector3(11f, -0.05f, 3f), new Vector3(70f, 0.1f, 40f), Mat("Pasto oscuro", new Color(0.16f, 0.2f, 0.22f), contorno: 0), t);
        Caja("Banqueta", new Vector3(11.2f, 0.02f, -0.7f), new Vector3(26f, 0.12f, 1.4f), Mat("Banqueta", new Color(0.6f, 0.58f, 0.62f), contorno: 0), t);
        Caja("Calle", new Vector3(11.2f, 0.005f, -3.4f), new Vector3(30f, 0.05f, 4f), Mat("Asfalto", new Color(0.2f, 0.19f, 0.25f), contorno: 0), t);
        var amarillo = Mat("Raya", new Color(1f, 0.83f, 0.3f), emision: 0.6f, contorno: 0);
        for (float x = -2f; x < 26f; x += 2.6f) Caja("Raya", new Vector3(x, 0.04f, -3.4f), new Vector3(1.4f, 0.01f, 0.12f), amarillo, t, false);
        Caja("Callejon", new Vector3(21.7f, 0.01f, 4.6f), new Vector3(1.8f, 0.06f, 10.8f), Mat("Callejon", new Color(0.36f, 0.32f, 0.36f), contorno: 0), t);

        // Edificios de enfrente y a los lados (también sirven de límite), con ventanas encendidas
        var ladrillo = Mat("Edificio", new Color(0.38f, 0.24f, 0.3f), contorno: 0);
        var ventana = Mat("Ventana encendida", new Color(1f, 0.8f, 0.45f), emision: 1.6f, contorno: 0);
        Caja("Edificio enfrente", new Vector3(11f, 4f, -7f), new Vector3(34f, 8f, 3f), ladrillo, t);
        for (float x = -3f; x < 26f; x += 3.1f)
            for (float y = 2f; y < 8f; y += 2.4f)
                if (Mathf.Abs(Mathf.Sin(x * 3.7f + y)) > 0.35f)
                    Caja("Ventana edificio", new Vector3(x, y, -5.48f), new Vector3(1f, 1.1f, 0.05f), ventana, t, false);
        Caja("Edificio oeste", new Vector3(-3.5f, 4f, 3f), new Vector3(3f, 8f, 18f), ladrillo, t);
        Caja("Edificio este", new Vector3(24f, 4f, 3f), new Vector3(2.8f, 8f, 18f), ladrillo, t);
        Caja("Barda fondo", new Vector3(11f, 2f, 11.5f), new Vector3(34f, 4f, 1f), ladrillo, t);

        // Farol
        Cilindro("Poste", new Vector3(10f, 2.1f, -0.2f), 0.12f, 4.2f, Mat("Metal", new Color(0.18f, 0.16f, 0.22f)), t);
        Esfera("Foco", new Vector3(10f, 4.25f, -0.2f), 0.4f, Mat("Foco", new Color(1f, 0.85f, 0.55f), emision: 3f, contorno: 0), t, false);
    }

    static void Edificio(Transform raiz)
    {
        var t = Grupo("Edificio", raiz);
        var muro = Mat("Muro", new Color(0.92f, 0.55f, 0.42f), contorno: 0);
        var muroInt = Mat("Muro interior", new Color(1f, 0.86f, 0.74f), contorno: 0);
        var lambrin = Mat("Lambrin", new Color(0.55f, 0.12f, 0.2f), contorno: 0);

        Caja("Piso comedor", new Vector3(7.5f, 0.02f, 5f), new Vector3(15f, 0.04f, 10f), Mat("Piso madera", new Color(0.72f, 0.4f, 0.22f), contorno: 0), t);
        Caja("Techo", new Vector3(10.4f, AltoMuro + 0.05f, 5f), new Vector3(21f, 0.1f, 10.2f), Mat("Techo", new Color(0.22f, 0.16f, 0.2f), contorno: 0), t);

        // Letrero de neón sobre la puerta
        var neonRosa = Mat("Neon rosa", new Color(1f, 0.25f, 0.6f), emision: 2.2f, contorno: 0);
        Caja("Letrero fondo", new Vector3(13.4f, 3.0f, -0.12f), new Vector3(3.4f, 0.8f, 0.08f), Mat("Letrero fondo", new Color(0.12f, 0.05f, 0.12f)), t, false);
        Caja("Letrero neon", new Vector3(13.4f, 3.0f, -0.18f), new Vector3(3f, 0.12f, 0.04f), neonRosa, t, false);
        Caja("Letrero neon 2", new Vector3(13.4f, 2.78f, -0.18f), new Vector3(2.2f, 0.06f, 0.04f), neonRosa, t, false);
        Caja("Toldo", new Vector3(13.4f, 2.55f, -0.45f), new Vector3(2f, 0.08f, 0.9f), Mat("Toldo", new Color(0.85f, 0.15f, 0.3f)), t, false);

        // Muro sur (calle): ventana de x=1 a x=11.4, puerta de x=12.8 a x=14
        MuroX(t, 0f, 1f, 0f, 0f, AltoMuro, muro);
        MuroX(t, 1f, 11.4f, 0f, 0f, 1f, muro);
        MuroX(t, 1f, 11.4f, 0f, 2.4f, AltoMuro, muro);
        Caja("Ventana", new Vector3(6.2f, 1.7f, 0f), new Vector3(10.4f, 1.4f, 0.05f), Mat("Vidrio", new Color(0.6f, 0.85f, 1f, 0.18f), transparente: true), t);
        MuroX(t, 11.4f, 12.8f, 0f, 0f, AltoMuro, muro);
        MuroX(t, 12.8f, 14f, 0f, 2.4f, AltoMuro, muro);
        MuroX(t, 14f, 20.8f, 0f, 0f, AltoMuro, muro);

        // Muro norte, oeste y este (con puerta trasera de z=0.6 a z=1.6)
        MuroX(t, 0f, 20.8f, 10f, 0f, AltoMuro, muro);
        MuroZ(t, 0f, 0f, 10f, 0f, AltoMuro, muro);
        MuroZ(t, 20.8f, 0f, 0.6f, 0f, AltoMuro, muro);
        MuroZ(t, 20.8f, 0.6f, 1.6f, 2.4f, AltoMuro, muro);
        MuroZ(t, 20.8f, 1.6f, 10f, 0f, AltoMuro, muro);

        // Por dentro, el comedor tiene pared clara con lambrín rojo
        Caja("Pared int oeste", new Vector3(0.12f, AltoMuro / 2, 5f), new Vector3(0.04f, AltoMuro, 9.8f), muroInt, t, false);
        Caja("Pared int norte", new Vector3(7.5f, AltoMuro / 2, 9.88f), new Vector3(14.8f, AltoMuro, 0.04f), muroInt, t, false);
        Caja("Lambrin oeste", new Vector3(0.15f, 0.5f, 5f), new Vector3(0.06f, 1f, 9.8f), lambrin, t, false);
        Caja("Lambrin norte", new Vector3(7.5f, 0.5f, 9.85f), new Vector3(14.8f, 1f, 0.06f), lambrin, t, false);
        Caja("Lambrin sur 1", new Vector3(0.5f, 0.5f, 0.13f), new Vector3(1f, 1f, 0.06f), lambrin, t, false);
        Caja("Lambrin sur 2", new Vector3(6.2f, 0.5f, 0.13f), new Vector3(10.4f, 1f, 0.06f), lambrin, t, false);

        // Corazón de neón en la pared detrás de ella (lo ve el Galán)
        var corazon = Grupo("Corazon neon", t);
        Esfera("Lobulo", new Vector3(0.16f, 2.32f, 2.45f), 0.32f, neonRosa, corazon, false).transform.localScale = new Vector3(0.05f, 0.32f, 0.32f);
        Esfera("Lobulo", new Vector3(0.16f, 2.32f, 2.75f), 0.32f, neonRosa, corazon, false).transform.localScale = new Vector3(0.05f, 0.32f, 0.32f);
        var punta = Caja("Punta", new Vector3(0.16f, 2.14f, 2.6f), new Vector3(0.05f, 0.34f, 0.34f), neonRosa, corazon, false);
        punta.transform.rotation = Quaternion.Euler(45f, 0, 0);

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
        var rojo = Mat("Camara", new Color(1f, 0.15f, 0.15f), emision: 2f);
        foreach (var pos in new[] { new Vector3(0.35f, 3.1f, 9.65f), new Vector3(14.65f, 3.1f, 9.65f), new Vector3(0.35f, 3.1f, 0.35f), new Vector3(14.65f, 3.1f, 0.35f) })
            Caja("Camara", pos, new Vector3(0.25f, 0.18f, 0.25f), rojo, t, false);
    }

    // ================= COMEDOR =================
    static void Comedor(Transform raiz)
    {
        var t = Grupo("Comedor", raiz);
        var mantel = Mat("Mantel", new Color(1f, 0.97f, 0.92f));
        var silla = Mat("Silla", new Color(0.62f, 0.16f, 0.18f));

        // Mesas normales (con NPCs o libres)
        Mesa(t, new Vector3(2.2f, 0, 6.4f), mantel, silla, true);
        Mesa(t, new Vector3(6.4f, 0, 6.2f), mantel, silla, true);
        Mesa(t, new Vector3(11f, 0, 6.2f), mantel, silla, false);
        Mesa(t, new Vector3(2f, 0, 2.8f), mantel, silla, true);
        Mesa(t, new Vector3(11.2f, 0, 2.8f), mantel, silla, false);

        // Mesa de la cita
        var mantelRosa = Mat("Mantel cita", new Color(1f, 0.45f, 0.65f));
        Cilindro("Mesa de la cita", new Vector3(6.6f, 0.37f, 2.6f), 1.3f, 0.74f, mantelRosa, t);
        Cilindro("Vela", new Vector3(6.6f, 0.82f, 2.6f), 0.08f, 0.16f, Mat("Cera", new Color(1f, 0.95f, 0.85f), emision: 0.5f), t, false);
        Esfera("Flama", new Vector3(6.6f, 0.93f, 2.6f), 0.05f, Mat("Flama", new Color(1f, 0.6f, 0.15f), emision: 6f, contorno: 0), t, false).transform.localScale = new Vector3(0.04f, 0.07f, 0.04f);
        Caja("Silla Galan", new Vector3(7.55f, 0.25f, 2.6f), new Vector3(0.5f, 0.5f, 0.5f), silla, t);
        Caja("Silla Ella", new Vector3(5.65f, 0.25f, 2.6f), new Vector3(0.5f, 0.5f, 0.5f), silla, t);
        Caja("Respaldo Ella", new Vector3(5.35f, 0.75f, 2.6f), new Vector3(0.08f, 0.6f, 0.5f), silla, t);
        Cilindro("Plato Galan", new Vector3(7.05f, 0.75f, 2.6f), 0.34f, 0.02f, mantel, t, false);
        Cilindro("Plato Ella", new Vector3(6.15f, 0.75f, 2.6f), 0.34f, 0.02f, mantel, t, false);
        Cilindro("Copa Ella", new Vector3(6.2f, 0.84f, 2.95f), 0.07f, 0.18f, Mat("Vino", new Color(0.6f, 0.05f, 0.2f)), t, false);
        Cilindro("Copa Galan", new Vector3(7.0f, 0.84f, 2.25f), 0.07f, 0.18f, Mat("Vino", new Color(0.6f, 0.05f, 0.2f)), t, false);

        // Barra con tira de neón
        var madera = Mat("Barra", new Color(0.45f, 0.24f, 0.16f));
        Caja("Barra", new Vector3(8.4f, 0.55f, 9.0f), new Vector3(6.8f, 1.1f, 0.8f), madera, t);
        Caja("Neon barra", new Vector3(8.4f, 0.95f, 8.58f), new Vector3(6.8f, 0.05f, 0.04f), Mat("Neon cian", new Color(0.2f, 0.95f, 1f), emision: 4f, contorno: 0), t, false);
        Caja("Repisa botellas", new Vector3(8.4f, 1.9f, 9.75f), new Vector3(6.4f, 0.08f, 0.25f), madera, t, false);
        var colores = new[] { new Color(0.2f, 0.7f, 0.35f), new Color(0.9f, 0.6f, 0.15f), new Color(0.5f, 0.2f, 0.6f) };
        int k = 0;
        for (float x = 5.6f; x < 11.2f; x += 0.45f, k++)
            Cilindro("Botella", new Vector3(x, 2.1f, 9.75f), 0.12f, 0.34f, Mat("Botella " + k % 3, colores[k % 3], emision: 0.5f), t, false);
        for (float x = 5.6f; x <= 10.7f; x += 1f) Cilindro("Banco", new Vector3(x, 0.35f, 8.2f), 0.4f, 0.7f, silla, t);
        Persona(t, "Cantinero", new Vector3(8f, 0, 9.6f), Mat("Cantinero", new Color(0.15f, 0.15f, 0.22f)), true, new Vector3(8f, 1.5f, 5f));

        // Rocola y recepción
        Caja("Rocola", new Vector3(0.6f, 0.8f, 9.3f), new Vector3(0.9f, 1.6f, 0.7f), Mat("Rocola", new Color(0.55f, 0.2f, 0.95f), emision: 1.8f), t);
        Caja("Recepcion", new Vector3(14.3f, 0.55f, 1.3f), new Vector3(1.0f, 1.1f, 0.6f), madera, t);
        Persona(t, "Hostess", new Vector3(14.4f, 0, 1.9f), Mat("Hostess", new Color(0.12f, 0.1f, 0.14f)), true, new Vector3(13.4f, 1.5f, 0f));

        // Plantas
        var maceta = Mat("Maceta", new Color(0.75f, 0.4f, 0.25f));
        var hoja = Mat("Planta", new Color(0.25f, 0.7f, 0.35f));
        foreach (var p in new[] { new Vector3(0.5f, 0, 0.5f), new Vector3(14.4f, 0, 9.4f), new Vector3(12.2f, 0, 0.5f) })
        {
            Cilindro("Maceta", p + Vector3.up * 0.25f, 0.4f, 0.5f, maceta, t);
            Esfera("Planta", p + Vector3.up * 0.75f, 0.7f, hoja, t, false);
        }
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
                var col = Paleta[siguienteColor++ % Paleta.Length];
                Persona(t, "Cliente", c + pos[i], Mat("Cliente " + ColorUtility.ToHtmlStringRGB(col), col), false, c + new Vector3(0, 1.2f, 0));
            }
        }
    }

    // ================= BAÑOS Y PASILLO =================
    static void Banios(Transform raiz)
    {
        var t = Grupo("Banos", raiz);
        var azulejo = Mat("Azulejo", new Color(0.6f, 0.85f, 0.95f), contorno: 0);
        var blanco = Mat("Porcelana", new Color(0.97f, 0.97f, 1f));
        Caja("Piso baños", new Vector3(17.9f, 0.02f, 8.6f), new Vector3(5.8f, 0.04f, 2.8f), azulejo, t);
        Caja("Piso pasillo", new Vector3(17.9f, 0.02f, 5.9f), new Vector3(5.8f, 0.04f, 2.6f), Mat("Piso pasillo", new Color(0.5f, 0.35f, 0.6f), contorno: 0), t);

        Caja("WC M", new Vector3(16.5f, 0.25f, 9.6f), new Vector3(0.45f, 0.5f, 0.6f), blanco, t);
        Caja("Lavabo M", new Vector3(17.5f, 0.8f, 9.75f), new Vector3(0.5f, 0.15f, 0.4f), blanco, t);
        Caja("WC H", new Vector3(19.3f, 0.25f, 9.6f), new Vector3(0.45f, 0.5f, 0.6f), blanco, t);
        Caja("Mingitorio", new Vector3(20.5f, 0.7f, 9f), new Vector3(0.4f, 0.6f, 0.3f), blanco, t);
        Caja("Letrero M", new Vector3(16.5f, 2.6f, 7.08f), new Vector3(0.35f, 0.35f, 0.04f), Mat("Senal M", new Color(1f, 0.4f, 0.7f), emision: 1.5f, contorno: 0), t, false);
        Caja("Letrero H", new Vector3(19.5f, 2.6f, 7.08f), new Vector3(0.35f, 0.35f, 0.04f), Mat("Senal H", new Color(0.3f, 0.6f, 1f), emision: 1.5f, contorno: 0), t, false);

        // Fila del baño
        Persona(t, "Cliente en la fila", new Vector3(16.5f, 0, 6.3f), Mat("Fila", new Color(0.95f, 0.6f, 0.2f)), true, new Vector3(16.5f, 1.5f, 8f));
    }

    // ================= COCINA =================
    static void Cocina(Transform raiz)
    {
        var t = Grupo("Cocina", raiz);
        var acero = Mat("Acero", new Color(0.72f, 0.78f, 0.82f));
        Caja("Piso cocina", new Vector3(17.9f, 0.02f, 2.3f), new Vector3(5.8f, 0.04f, 4.6f), Mat("Piso cocina", new Color(0.85f, 0.92f, 0.85f), contorno: 0), t);
        Caja("Barra cocina", new Vector3(17.4f, 0.5f, 4.1f), new Vector3(4f, 1f, 0.7f), acero, t);
        Caja("Estufa", new Vector3(20.3f, 0.5f, 3.3f), new Vector3(0.8f, 1f, 1.4f), Mat("Estufa", new Color(0.22f, 0.2f, 0.26f)), t);
        Caja("Mesa de trabajo", new Vector3(17.6f, 0.5f, 1.6f), new Vector3(2.4f, 1f, 1f), acero, t);
        Caja("Uniformes", new Vector3(15.4f, 1.1f, 0.4f), new Vector3(0.6f, 1.6f, 0.4f), Mat("Uniformes", new Color(0.12f, 0.12f, 0.16f)), t);
        Caja("Fusibles", new Vector3(20.6f, 1.6f, 4.2f), new Vector3(0.2f, 0.6f, 0.5f), Mat("Fusibles", new Color(1f, 0.85f, 0.3f), emision: 0.5f), t);
        Persona(t, "Chef", new Vector3(19.4f, 0, 2.6f), Mat("Chef", new Color(0.97f, 0.97f, 1f)), true, new Vector3(20.3f, 1.5f, 3.3f));
        Cilindro("Gorro chef", new Vector3(19.4f, 2.3f, 2.6f), 0.36f, 0.3f, Mat("Chef", Color.white), t, false);
    }

    // ================= LA VAN =================
    static void Van(Transform raiz)
    {
        var t = Grupo("Van", raiz);
        var cuerpo = Mat("Van", new Color(0.62f, 0.08f, 0.18f));
        var vidrio = Mat("Vidrio polarizado", new Color(0.05f, 0.05f, 0.08f));
        var llanta = Mat("Llanta", new Color(0.08f, 0.08f, 0.1f));
        Caja("Carroceria", new Vector3(5.5f, 1.15f, -2.3f), new Vector3(4.6f, 1.7f, 1.8f), cuerpo, t);
        Caja("Cabina", new Vector3(8.1f, 0.85f, -2.3f), new Vector3(0.8f, 1.1f, 1.8f), cuerpo, t);
        Caja("Parabrisas", new Vector3(7.82f, 1.6f, -2.3f), new Vector3(0.05f, 0.6f, 1.6f), Mat("Parabrisas", new Color(0.3f, 0.75f, 0.95f), emision: 0.4f, contorno: 0), t, false);
        Caja("Ventana lateral", new Vector3(5.5f, 1.5f, -1.39f), new Vector3(3.8f, 0.5f, 0.02f), vidrio, t, false);
        Caja("Antena", new Vector3(4.2f, 2.3f, -2.3f), new Vector3(0.04f, 0.6f, 0.04f), Mat("Metal", new Color(0.18f, 0.16f, 0.22f)), t, false);
        Esfera("Antena punta", new Vector3(4.2f, 2.62f, -2.3f), 0.08f, Mat("Camara", new Color(1f, 0.15f, 0.15f), emision: 2f), t, false);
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
        cam.backgroundColor = new Color(0.08f, 0.06f, 0.16f);
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 70f;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<Temblor>();

        var j = go.AddComponent<JugadorFPS>();
        j.camara = camGo.transform;
        return (j, cam);
    }

    static (Ella, Transform) CrearElla(Transform camara)
    {
        var go = new GameObject("Ella");
        go.transform.position = new Vector3(5.6f, 0, 2.6f);
        go.transform.rotation = Quaternion.LookRotation(Vector3.right); // mira hacia el Galán (y hacia la puerta)

        var vestido = Mat("Vestido", new Color(0.95f, 0.2f, 0.45f), contorno: ContornoPersonaje);
        var piel = Mat("Piel", TonosPiel[1], contorno: ContornoPersonaje);
        var pelo = Mat("Pelo", new Color(0.22f, 0.1f, 0.08f), contorno: ContornoPersonaje);
        var negro = Mat("Ojos", new Color(0.05f, 0.04f, 0.06f), contorno: 0);
        var blanco = Mat("Blanco ojos", Color.white, contorno: 0);
        var labios = Mat("Boca", new Color(0.55f, 0.08f, 0.15f), contorno: 0);
        var rubor = Mat("Rubor", new Color(1f, 0.45f, 0.55f), emision: 0.3f, contorno: 0);

        var ella = go.AddComponent<Ella>();

        // Cuerpo tipo "frijol" y brazos sobre la mesa
        var cuerpo = Primitiva(PrimitiveType.Capsule, "Cuerpo", go.transform, new Vector3(0, 0.78f, 0), new Vector3(0.62f, 0.5f, 0.55f), vestido);
        foreach (var x in new[] { -0.3f, 0.3f })
        {
            var brazo = Primitiva(PrimitiveType.Capsule, "Brazo", go.transform, new Vector3(x, 0.86f, 0.22f), new Vector3(0.15f, 0.22f, 0.15f), piel, false);
            brazo.localRotation = Quaternion.Euler(70f, 0, 0);
        }

        // Cabeza grande, estilo caricatura
        var cabeza = new GameObject("Cabeza").transform;
        cabeza.SetParent(go.transform, false);
        cabeza.localPosition = new Vector3(0, 1.42f, 0);
        Primitiva(PrimitiveType.Sphere, "Cara", cabeza, Vector3.zero, Vector3.one * 0.46f, piel, false);
        Primitiva(PrimitiveType.Sphere, "Cabello", cabeza, new Vector3(0, 0.04f, -0.05f), new Vector3(0.5f, 0.5f, 0.48f), pelo, false);
        Primitiva(PrimitiveType.Sphere, "Fleco", cabeza, new Vector3(0, 0.17f, 0.07f), new Vector3(0.44f, 0.14f, 0.3f), pelo, false);
        Primitiva(PrimitiveType.Sphere, "Chongo", cabeza, new Vector3(0, 0.27f, -0.12f), Vector3.one * 0.2f, pelo, false);

        Transform ojoIzq = null, ojoDer = null, cejaIzq = null, cejaDer = null;
        Renderer mejIzq = null, mejDer = null;
        foreach (var lado in new[] { -1f, 1f })
        {
            var ojo = new GameObject(lado < 0 ? "Ojo izq" : "Ojo der").transform;
            ojo.SetParent(cabeza, false);
            ojo.localPosition = new Vector3(0.085f * lado, 0.03f, 0.19f);
            Primitiva(PrimitiveType.Sphere, "Blanco", ojo, Vector3.zero, new Vector3(0.1f, 0.12f, 0.08f), blanco, false);
            Primitiva(PrimitiveType.Sphere, "Pupila", ojo, new Vector3(0, -0.005f, 0.035f), new Vector3(0.065f, 0.08f, 0.04f), negro, false);
            Primitiva(PrimitiveType.Sphere, "Brillo", ojo, new Vector3(0.015f, 0.02f, 0.055f), Vector3.one * 0.02f, Mat("Brillo ojo", Color.white, emision: 1.5f, contorno: 0), false);

            var ceja = Primitiva(PrimitiveType.Cube, lado < 0 ? "Ceja izq" : "Ceja der", cabeza, new Vector3(0.085f * lado, 0.12f, 0.2f), new Vector3(0.09f, 0.02f, 0.02f), pelo, false);
            var mejilla = Primitiva(PrimitiveType.Sphere, "Mejilla", cabeza, new Vector3(0.13f * lado, -0.04f, 0.185f), new Vector3(0.07f, 0.035f, 0.02f), rubor, false);
            mejilla.GetComponent<Renderer>().enabled = false;

            if (lado < 0) { ojoIzq = ojo; cejaIzq = ceja; mejIzq = mejilla.GetComponent<Renderer>(); }
            else { ojoDer = ojo; cejaDer = ceja; mejDer = mejilla.GetComponent<Renderer>(); }
        }
        var boca = Primitiva(PrimitiveType.Sphere, "Boca", cabeza, new Vector3(0, -0.085f, 0.205f), new Vector3(0.09f, 0.03f, 0.03f), labios, false);

        ella.cabeza = cabeza;
        ella.cuerpo = cuerpo;
        ella.ojoIzq = ojoIzq; ella.ojoDer = ojoDer;
        ella.cejaIzq = cejaIzq; ella.cejaDer = cejaDer;
        ella.boca = boca;
        ella.mejillaIzq = mejIzq; ella.mejillaDer = mejDer;
        ella.mirarA = camara;
        return (ella, cabeza);
    }

    static void Persona(Transform t, string nombre, Vector3 pies, Material ropa, bool parado, Vector3? mirarA = null)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(t, false);
        go.transform.position = pies;
        if (mirarA.HasValue)
        {
            var d = mirarA.Value - pies; d.y = 0;
            if (d.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(d);
        }

        var cuerpo = Primitiva(PrimitiveType.Capsule, "Cuerpo", go.transform,
            new Vector3(0, parado ? 0.9f : 0.78f, 0), parado ? new Vector3(0.6f, 0.9f, 0.52f) : new Vector3(0.6f, 0.5f, 0.52f), ropa);

        var piel = Mat("Piel " + (siguienteColor % TonosPiel.Length), TonosPiel[siguienteColor % TonosPiel.Length], contorno: ContornoPersonaje);
        var cabeza = Primitiva(PrimitiveType.Sphere, "Cabeza", go.transform, new Vector3(0, parado ? 2.0f : 1.42f, 0), Vector3.one * 0.44f, piel, false);
        var negro = Mat("Ojos", new Color(0.05f, 0.04f, 0.06f), contorno: 0);
        foreach (var lado in new[] { -1f, 1f })
            Primitiva(PrimitiveType.Sphere, "Ojo", cabeza, new Vector3(0.18f * lado, 0.06f, 0.44f), new Vector3(0.13f, 0.17f, 0.08f), negro, false);

        var vida = go.AddComponent<Bamboleo>();
        vida.cuerpo = cuerpo;
        vida.cabeza = cabeza;
    }

    // ================= AYUDANTES =================
    static Transform Grupo(string nombre, Transform padre)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        return t;
    }

    static Transform Primitiva(PrimitiveType tipo, string nombre, Transform padre, Vector3 posLocal, Vector3 escala, Material m, bool colision = true)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posLocal;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go.transform;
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

    // Material caricatura (o transparente para vidrios). Se guarda como asset en Assets/Materiales.
    static Material Mat(string nombre, Color c, bool transparente = false, float emision = 0f, float contorno = ContornoNormal)
    {
        if (materiales.TryGetValue(nombre, out var existente)) return existente;

        Material m;
        if (transparente)
        {
            m = new Material(Shader.Find("WINGMEN/Transparente")) { name = nombre };
            m.SetColor("_BaseColor", c);
        }
        else
        {
            m = new Material(Shader.Find("WINGMEN/Toon")) { name = nombre };
            m.SetColor("_BaseColor", c);
            m.SetColor("_EmissionColor", c * emision);
            m.SetFloat("_OutlineWidth", contorno);
            m.SetColor("_ShadowTint", Color.Lerp(new Color(0.45f, 0.35f, 0.75f), c, 0.25f));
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
