// Construye la escena del restaurante con figuras simples, siguiendo mapa.svg, con look de caricatura.
// Menú de Unity: Flores y Plomería > Construir escena del restaurante.
// Escala: 1 unidad = 1 metro. X va de oeste a este, Z de la calle (sur) hacia el fondo (norte).
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class ConstructorEscena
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

    [MenuItem("Flores y Plomería/Construir escena del restaurante")]
    public static void Construir()
    {
        materiales.Clear();
        materialTexto = null;
        siguienteColor = 0;
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        AssetDatabase.DeleteAsset(RutaMateriales); // se regeneran todos
        AssetDatabase.CreateFolder("Assets", "Materiales");
        PrepararArte();
        if (GraphicsSettings.defaultRenderPipeline == null) ConfigurarGraficos.Configurar();

        // La fábrica de muñecos guarda sus mallas y materiales como archivos (para que la escena los tenga)
        Munecos.Limpiar();
        Munecos.GuardarMalla = m => AssetDatabase.CreateAsset(m, $"{RutaMallas}/{Archivo(m.name)}.asset");
        Munecos.GuardarMaterial = m => AssetDatabase.CreateAsset(m, $"{RutaMateriales}/{Archivo(m.name)}.mat");
        Munecos.BuscarCara = Tex;
        try { ConstruirEscena(); }
        finally { Munecos.GuardarMalla = null; Munecos.GuardarMaterial = null; Munecos.Limpiar(); }
    }

    static string Archivo(string nombre)
    {
        foreach (char ch in System.IO.Path.GetInvalidFileNameChars()) nombre = nombre.Replace(ch, '_');
        return nombre;
    }

    static void ConstruirEscena()
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Iluminacion();
        var raiz = new GameObject("Mundo").transform;
        Calle(raiz);
        Edificio(raiz);
        var fijos = Comedor(raiz);
        Banios(raiz);
        Cocina(raiz);
        Detalles(raiz);
        ComedorRealista(raiz);
        CocinaRealista(raiz);
        var partesVan = Van(raiz);
        Chistes(raiz, partesVan.carroceria);

        var (jugador, camara) = CrearJugador();
        var (ella, cabeza) = CrearElla(camara.transform);

        var asiento = new GameObject("AsientoGalan").transform;
        asiento.position = Lugares.SillaGalan;

        var cita = new GameObject("Cita").AddComponent<CitaManager>();
        cita.jugador = jugador;
        cita.ella = ella;
        cita.asientoGalan = asiento;
        cita.cabezaElla = cabeza;

        new GameObject("Sonidos").AddComponent<Sonidos>();

        // ---- Multijugador ----
        // Cuerpo del Galán sentado: lo ven los demás jugadores.
        var avatar = GalanAvatar(raiz, Lugares.SillaGalan, Lugares.SillaElla);
        var van = partesVan.carroceria.gameObject.AddComponent<Van>();
        van.camaraMesa = CamaraOculta("Camara oculta mesa", new Vector3(6.6f, 2.0f, 0.45f), new Vector3(6.6f, 1.15f, 2.6f), 62f);
        van.camaraComedor = CamaraOculta("Camara oculta comedor", new Vector3(0.6f, 3.1f, 0.5f), new Vector3(7.5f, 0.6f, 8f), 80f);
        van.monitorMesa = partesVan.monitorMesa;
        van.monitorComedor = partesVan.monitorComedor;
        van.consola = partesVan.consola;
        van.puntoInicio = partesVan.inicio;
        van.puntoAyudante = partesVan.inicioAyudante;
        van.carroceria = partesVan.carroceria;
        var manejo = partesVan.carroceria.gameObject.AddComponent<Manejo>();
        manejo.carroceria = partesVan.carroceria;
        manejo.volante = partesVan.volante;
        var laptop = partesVan.carroceria.gameObject.AddComponent<Laptop>();
        laptop.asiento = partesVan.laptop;

        new GameObject("Cuerpos").AddComponent<Cuerpos>();
        new GameObject("Personal del restaurante").AddComponent<Personal>();
        new GameObject("Rocola (musica)").AddComponent<Rocola>();
        var gente = new GameObject("Gente").AddComponent<Gente>();
        var caras = new List<Texture2D>();
        foreach (var n in new[] { "feliz", "aburrido", "chismoso", "nervioso", "presumido", "selfie", "desesperado", "enojado", "dormido", "galan" })
            caras.Add(Tex("npc_" + n));
        gente.caras = caras.ToArray();
        gente.mesasFijas = fijos.mesas;
        gente.clienteBarra = fijos.clienteBarra;

        var red = new GameObject("Red").AddComponent<Red>();
        red.cita = cita;
        red.jugador = jugador;
        red.ella = ella;
        red.galanAvatar = avatar;
        red.van = van;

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
        RenderSettings.fogStartDistance = 30f;
        RenderSettings.fogEndDistance = 95f;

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
        foreach (var x in new[] { 3f, 8f, 12.5f })
            foreach (var z in new[] { 3.5f, 8f, 12.5f })
                Luz("Lampara comedor", new Vector3(x, 3.1f, z), calida, 1.35f, 7.5f);
        Luz("Luz cocina", new Vector3(18.5f, 3.1f, 3.5f), new Color(0.85f, 1f, 0.95f), 2f, 7f);
        Luz("Luz cocina", new Vector3(23.5f, 3.1f, 4f), new Color(0.85f, 1f, 0.95f), 2f, 7f);
        Luz("Luz baño M", new Vector3(17.7f, 3.1f, 13.2f), new Color(0.7f, 0.9f, 1f), 1.6f, 5f);
        Luz("Luz baño H", new Vector3(23.2f, 3.1f, 13.2f), new Color(0.7f, 0.9f, 1f), 1.6f, 5f);
        Luz("Luz pasillo", new Vector3(20.5f, 3.1f, 9.2f), new Color(0.8f, 0.45f, 1f), 1.8f, 6f);
        Luz("Vela", new Vector3(6.6f, 1.05f, 2.6f), new Color(1f, 0.55f, 0.2f), 0.45f, 2.0f);
        Luz("Neon corazon", new Vector3(0.6f, 2.4f, 2.6f), new Color(1f, 0.25f, 0.6f), 1f, 3f);
        Luz("Neon barra", new Vector3(10.4f, 0.6f, 14.2f), new Color(0.2f, 0.9f, 1f), 1.4f, 4.5f);
        Luz("Rocola", Lugares.Rocola + new Vector3(0.6f, 1.2f, -0.6f), new Color(0.8f, 0.3f, 1f), 1.2f, 3.5f);
        Luz("Letrero", new Vector3(13.4f, 3f, -0.8f), new Color(1f, 0.3f, 0.6f), 2.5f, 6f);
    }

    static Light Luz(string nombre, Vector3 pos, Color c, float intensidad, float rango, Transform padre = null)
    {
        var l = new GameObject(nombre).AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensidad;
        l.range = rango;
        if (padre) l.transform.SetParent(padre, false);
        l.transform.position = pos;
        return l;
    }

    // ================= EXTERIOR: EL BARRIO =================
    // La avenida del restaurante, dos calles que bajan y la calle de atrás forman una vuelta a la manzana
    // por donde se puede manejar la Van (Lugares.Calles). Adentro de la manzana: casas, un parque, una
    // taquería y una gasolinera. Entre más lejos del restaurante, peor la señal de las cámaras.
    static void Calle(Transform raiz)
    {
        var t = Grupo("Barrio", raiz);
        var pasto = Mat("Pasto oscuro", new Color(0.16f, 0.2f, 0.22f), contorno: 0);
        var asfalto = Mat("Asfalto", new Color(0.2f, 0.19f, 0.25f), contorno: 0);
        var banqueta = Mat("Banqueta", new Color(0.6f, 0.58f, 0.62f), contorno: 0);
        var amarillo = Mat("Raya", new Color(1f, 0.83f, 0.3f), emision: 0.6f, contorno: 0);
        var ladrillo = Mat("Edificio", new Color(0.38f, 0.24f, 0.3f), contorno: 0);
        var ventana = Mat("Ventana encendida", new Color(1f, 0.8f, 0.45f), emision: 1.6f, contorno: 0);
        var metal = Mat("Metal", new Color(0.18f, 0.16f, 0.22f));
        var foco = Mat("Foco", new Color(1f, 0.85f, 0.55f), emision: 3f, contorno: 0);

        Caja("Suelo", new Vector3(8f, -0.05f, -14f), new Vector3(84f, 0.1f, 74f), pasto, t);

        // Calles (asfalto) con su raya
        foreach (var c in Lugares.Calles)
            Caja("Calle", new Vector3(c.center.x, 0.005f, c.center.y), new Vector3(c.width, 0.05f, c.height), asfalto, t);
        for (float x = -14f; x < 31f; x += 2.6f)
        {
            Caja("Raya", new Vector3(x, 0.04f, -4.4f), new Vector3(1.4f, 0.01f, 0.12f), amarillo, t, false);
            Caja("Raya", new Vector3(x, 0.04f, -37f), new Vector3(1.4f, 0.01f, 0.12f), amarillo, t, false);
        }
        for (float z = -32f; z < -9f; z += 2.6f)
        {
            Caja("Raya", new Vector3(-18f, 0.04f, z), new Vector3(0.12f, 0.01f, 1.4f), amarillo, t, false);
            Caja("Raya", new Vector3(34f, 0.04f, z), new Vector3(0.12f, 0.01f, 1.4f), amarillo, t, false);
        }
        // Banquetas: la del restaurante y la que rodea la manzana
        Caja("Banqueta", new Vector3(8f, 0.02f, -0.7f), new Vector3(58f, 0.12f, 1.4f), banqueta, t);
        Caja("Banqueta manzana", new Vector3(8f, 0.02f, -8.1f), new Vector3(46f, 0.12f, 1.4f), banqueta, t);
        Caja("Banqueta manzana", new Vector3(8f, 0.02f, -33.3f), new Vector3(46f, 0.12f, 1.4f), banqueta, t);
        Caja("Banqueta manzana", new Vector3(-14.3f, 0.02f, -20.7f), new Vector3(1.4f, 0.12f, 24f), banqueta, t);
        Caja("Banqueta manzana", new Vector3(30.3f, 0.02f, -20.7f), new Vector3(1.4f, 0.12f, 24f), banqueta, t);
        Caja("Callejon", new Vector3(26.9f, 0.01f, 8f), new Vector3(1.8f, 0.06f, 16f), Mat("Callejon", new Color(0.36f, 0.32f, 0.36f), contorno: 0), t);

        // Cajones pintados donde se puede esconder la Van (fuera de la vista de la ventana y con señal)
        var linea = Mat("Cajon", new Color(0.95f, 0.95f, 1f), emision: 0.3f, contorno: 0);
        foreach (var x in new[] { -2.5f, 17f, 20f })
            foreach (var dx in new[] { -1.4f, 1.4f })
                Caja("Cajon", new Vector3(x + dx, 0.035f, -2.9f), new Vector3(0.08f, 0.01f, 2.2f), linea, t, false);

        // ---- Lado del restaurante (norte de la avenida) ----
        Caja("Edificio oeste", new Vector3(-3.5f, 4f, 9f), new Vector3(3f, 8f, 18f), ladrillo, t);
        Caja("Edificio este", new Vector3(29.4f, 4f, 9f), new Vector3(3f, 8f, 18f), ladrillo, t);
        Casa(t, new Vector3(-9f, 0, 3.5f), 6f, 5f, 3.2f, new Color(0.45f, 0.75f, 0.7f), Vector3.back);
        Casa(t, new Vector3(-17f, 0, 3.5f), 6f, 5f, 3.6f, new Color(0.95f, 0.7f, 0.35f), Vector3.back);
        Tienda(t, new Vector3(35.5f, 0, 3f), "Abarrotes Don Chuy", new Color(0.3f, 0.55f, 0.9f));

        // ---- La manzana (entre las cuatro calles) ----
        Casa(t, new Vector3(-10f, 0, -12.5f), 6f, 5.5f, 3.4f, new Color(0.9f, 0.45f, 0.55f), Vector3.forward);
        Casa(t, new Vector3(-3f, 0, -12.5f), 5.5f, 5.5f, 3f, new Color(0.55f, 0.5f, 0.9f), Vector3.forward);
        Casa(t, new Vector3(-10f, 0, -28.5f), 6f, 5.5f, 3.2f, new Color(0.7f, 0.85f, 0.4f), Vector3.back);
        Casa(t, new Vector3(-3f, 0, -28.5f), 5.5f, 5.5f, 3.6f, new Color(0.95f, 0.85f, 0.5f), Vector3.back);
        Parque(t, new Vector3(10f, 0, -21f));
        Taqueria(t, new Vector3(22.5f, 0, -10.2f));
        Gasolinera(t, new Vector3(24.5f, 0, -25f));

        // ---- Afuera de la vuelta: edificios que cierran el barrio ----
        float[] xs = { -12f, -2f, 8f, 18f, 28f };
        foreach (var x in xs) Edificio(t, new Vector3(x, 0, -44f), 9f, 6f, 6f + Mathf.Abs(x % 7f), ladrillo, ventana, Vector3.forward);
        foreach (var z in new[] { -36f, -26f, -16f, -6f })
        {
            Edificio(t, new Vector3(-24f, 0, z), 9f, 5f, 7f, ladrillo, ventana, Vector3.right);
            Edificio(t, new Vector3(40f, 0, z), 9f, 5f, 6f, ladrillo, ventana, Vector3.left);
        }
        // Bardas para que nadie se salga caminando
        Caja("Barda fondo", new Vector3(8f, 2f, 18.5f), new Vector3(70f, 4f, 1f), ladrillo, t);
        Caja("Barda oeste", new Vector3(-28.5f, 2f, -14f), new Vector3(1f, 4f, 66f), ladrillo, t);
        Caja("Barda este", new Vector3(44.5f, 2f, -14f), new Vector3(1f, 4f, 66f), ladrillo, t);
        Caja("Barda sur", new Vector3(8f, 2f, -48f), new Vector3(74f, 4f, 1f), ladrillo, t);
        Caja("Barda norte oeste", new Vector3(-22f, 2f, 8f), new Vector3(1f, 4f, 20f), ladrillo, t);
        Caja("Barda norte este", new Vector3(39.5f, 2f, 8f), new Vector3(1f, 4f, 20f), ladrillo, t);

        // Faroles (solo algunos con luz de verdad: las luces cuestan)
        var faroles = new[]
        {
            (new Vector3(10f, 0, -0.2f), true), (new Vector3(22f, 0, -0.2f), true), (new Vector3(-8f, 0, -0.2f), false),
            (new Vector3(-14.4f, 0, -20f), true), (new Vector3(30.4f, 0, -16f), true), (new Vector3(8f, 0, -33.4f), true),
            (new Vector3(-14.4f, 0, -31f), false), (new Vector3(30.4f, 0, -31f), false), (new Vector3(4f, 0, -8.2f), false),
        };
        foreach (var (p, luz) in faroles)
        {
            Cilindro("Poste", p + new Vector3(0, 2.1f, 0), 0.12f, 4.2f, metal, t);
            Esfera("Foco", p + new Vector3(0, 4.25f, 0), 0.4f, foco, t, false);
            if (luz) Luz("Farol", p + new Vector3(0, 4.1f, 0), new Color(1f, 0.8f, 0.45f), 2.5f, 12f, t);
        }
        // Letreros de calle
        Letrero(t, new Vector3(-14.6f, 0, -1.9f), "Av. del Amor");
        Letrero(t, new Vector3(30.6f, 0, -33f), "Calle Plomeros");
    }

    static void Casa(Transform t, Vector3 pos, float ancho, float fondo, float alto, Color color, Vector3 frente)
    {
        var g = Grupo("Casa", t);
        g.position = pos;
        g.rotation = Quaternion.LookRotation(frente);
        var muro = Mat("Casa " + ColorUtility.ToHtmlStringRGB(color), color, contorno: 1.4f);
        var techo = Mat("Techo casa", new Color(0.55f, 0.2f, 0.2f));
        var cuerpo = Caja("Cuerpo casa", Vector3.zero, new Vector3(ancho, alto, fondo), muro, g);
        cuerpo.transform.localPosition = new Vector3(0, alto / 2, 0);
        Munecos.Pieza("Techo", g, new Vector3(0, alto + 0.6f, 0), new Vector3(ancho + 0.5f, 1.2f, fondo + 0.5f), techo, radio: 0.1f, arriba: 0.15f);
        var puerta = Caja("Puerta", Vector3.zero, new Vector3(1f, 2f, 0.06f), Mat("Puerta casa", new Color(0.4f, 0.22f, 0.12f)), g, false);
        puerta.transform.localPosition = new Vector3(0, 1f, fondo / 2 + 0.03f);
        var luz = Mat("Ventana encendida", new Color(1f, 0.8f, 0.45f), emision: 1.6f, contorno: 0);
        foreach (var x in new[] { -ancho / 3, ancho / 3 })
        {
            var v = Caja("Ventana casa", Vector3.zero, new Vector3(1f, 0.9f, 0.06f), luz, g, false);
            v.transform.localPosition = new Vector3(x, 1.6f, fondo / 2 + 0.03f);
        }
    }

    static void Edificio(Transform t, Vector3 pos, float ancho, float fondo, float alto, Material muro, Material ventana, Vector3 frente)
    {
        var g = Grupo("Edificio", t);
        g.position = pos;
        g.rotation = Quaternion.LookRotation(frente);
        Caja("Cuerpo edificio", Vector3.zero, new Vector3(ancho, alto, fondo), muro, g).transform.localPosition = new Vector3(0, alto / 2, 0);
        for (float x = -ancho / 2 + 1.2f; x < ancho / 2 - 0.8f; x += 2f)
            for (float y = 1.8f; y < alto - 0.8f; y += 2.2f)
                if (Mathf.Abs(Mathf.Sin(pos.x * 1.7f + pos.z + x * 3.1f + y)) > 0.4f)
                    Caja("Ventana edificio", Vector3.zero, new Vector3(1f, 1.1f, 0.05f), ventana, g, false).transform.localPosition = new Vector3(x, y, fondo / 2 + 0.03f);
    }

    static void Arbol(Transform t, Vector3 p, float tam = 1f)
    {
        Cilindro("Tronco", p + new Vector3(0, 1f * tam, 0), 0.3f * tam, 2f * tam, Mat("Tronco", new Color(0.4f, 0.26f, 0.16f)), t);
        var hoja = Mat("Copa", new Color(0.2f, 0.55f, 0.3f));
        Esfera("Copa", p + new Vector3(0, 2.6f * tam, 0), 2f * tam, hoja, t, false);
        Esfera("Copa", p + new Vector3(0.5f * tam, 3.2f * tam, 0.2f), 1.3f * tam, hoja, t, false);
    }

    static void Parque(Transform t, Vector3 c)
    {
        var g = Grupo("Parque", t);
        Caja("Pasto parque", c + new Vector3(0, 0.03f, 0), new Vector3(20f, 0.06f, 20f), Mat("Pasto parque", new Color(0.25f, 0.45f, 0.3f), contorno: 0), g, false);
        var piedra = Mat("Piedra", new Color(0.7f, 0.68f, 0.72f));
        Cilindro("Fuente", c + new Vector3(0, 0.35f, 0), 3f, 0.7f, piedra, g);
        Cilindro("Agua", c + new Vector3(0, 0.66f, 0), 2.6f, 0.06f, Mat("Agua", new Color(0.35f, 0.7f, 1f), emision: 0.6f, contorno: 0), g, false);
        Cilindro("Pilar fuente", c + new Vector3(0, 1f, 0), 0.4f, 1.3f, piedra, g);
        foreach (var d in new[] { new Vector3(-6, 0, -6), new Vector3(6, 0, -6), new Vector3(-6, 0, 6), new Vector3(6, 0, 6), new Vector3(0, 0, 8), new Vector3(-8, 0, 0) })
            Arbol(g, c + d, 1f + Mathf.Abs(d.x) * 0.02f);
        var madera = Mat("Banca", new Color(0.55f, 0.32f, 0.18f));
        foreach (var d in new[] { new Vector3(-3, 0, 0), new Vector3(3, 0, 0) })
        {
            Caja("Banca", c + d + new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.1f, 1.8f), madera, g);
            Caja("Respaldo banca", c + d + new Vector3(Mathf.Sign(d.x) * 0.25f, 0.75f, 0), new Vector3(0.08f, 0.5f, 1.8f), madera, g, false);
        }
        // Una pareja en la banca (¿otra cita a ciegas?)
        var a = Munecos.Construir(g, "Pareja del parque", Persona("feliz", Peinado.Largo, Prenda.Blusa, 0.85f), Pose.Sentado);
        a.raiz.SetPositionAndRotation(c + new Vector3(-3, 0.1f, 0.4f), Quaternion.LookRotation(Vector3.right));
        Vida(a);
        var b = Munecos.Construir(g, "Pareja del parque", Persona("nervioso", Peinado.Copete, Prenda.Saco, 0.6f, Accesorio.Corbata), Pose.Sentado);
        b.raiz.SetPositionAndRotation(c + new Vector3(-3, 0.1f, -0.4f), Quaternion.LookRotation(Vector3.right));
        Vida(b);
    }

    static void Taqueria(Transform t, Vector3 c)
    {
        var g = Grupo("Taqueria", t);
        var rojo = Mat("Puesto tacos", new Color(0.9f, 0.2f, 0.2f));
        Caja("Mostrador tacos", c + new Vector3(0, 0.55f, -1.2f), new Vector3(3f, 1.1f, 0.9f), rojo, g);
        Caja("Toldo tacos", c + new Vector3(0, 2.5f, -1.4f), new Vector3(3.6f, 0.1f, 2.2f), Mat("Toldo tacos", new Color(1f, 0.85f, 0.25f)), g, false);
        foreach (var x in new[] { -1.6f, 1.6f })
            Cilindro("Palo toldo", c + new Vector3(x, 1.25f, -0.4f), 0.08f, 2.5f, Mat("Metal", new Color(0.18f, 0.16f, 0.22f)), g, false);
        Cilindro("Trompo", c + new Vector3(1f, 1.4f, -1.4f), 0.45f, 0.7f, Mat("Pastor", new Color(0.95f, 0.45f, 0.15f), emision: 0.4f), g, false);
        Esfera("Piña", c + new Vector3(1f, 1.85f, -1.4f), 0.25f, Mat("Piña", new Color(1f, 0.85f, 0.2f)), g, false);
        Caja("Letrero tacos", c + new Vector3(0, 2.8f, -0.3f), new Vector3(2.6f, 0.45f, 0.06f), Mat("Letrero tacos", new Color(1f, 0.35f, 0.2f), emision: 1.2f), g, false);
        var taquero = Munecos.Construir(g, "Taquero", new Look
        {
            piel = Munecos.TonosPiel[2], ropa = Color.white, ropa2 = new Color(0.2f, 0.2f, 0.3f), pelo = new Color(0.1f, 0.08f, 0.07f),
            prenda = Prenda.Playera, peinado = Peinado.Gorra, accesorios = Accesorio.Bigote | Accesorio.Mandil, cara = "feliz", ancho = 1.2f,
        });
        taquero.raiz.SetPositionAndRotation(c + new Vector3(0, 0, -2f), Quaternion.LookRotation(Vector3.forward));
        Vida(taquero);
        var cliente = Munecos.Construir(g, "Cliente de tacos", Persona("presumido", Peinado.Calvo, Prenda.Chamarra, 0.1f), Pose.Parado);
        cliente.raiz.SetPositionAndRotation(c + new Vector3(-0.5f, 0, -0.2f), Quaternion.LookRotation(Vector3.back));
        Vida(cliente);
    }

    static void Gasolinera(Transform t, Vector3 c)
    {
        var g = Grupo("Gasolinera", t);
        var blanco = Mat("Gasolinera", new Color(0.92f, 0.92f, 0.95f));
        var verde = Mat("Gasolinera verde", new Color(0.15f, 0.65f, 0.35f), emision: 0.5f);
        Caja("Techo gasolinera", c + new Vector3(0, 4f, 0), new Vector3(8f, 0.4f, 6f), blanco, g, false);
        Caja("Franja gasolinera", c + new Vector3(0, 4.25f, 0), new Vector3(8.05f, 0.15f, 6.05f), verde, g, false);
        foreach (var x in new[] { -2.5f, 2.5f })
        {
            Cilindro("Columna", c + new Vector3(x, 2f, 0), 0.4f, 4f, blanco, g);
            Caja("Bomba", c + new Vector3(x, 0.8f, 1.2f), new Vector3(0.7f, 1.6f, 0.5f), verde, g);
        }
        Caja("Tiendita", c + new Vector3(0, 1.6f, -5f), new Vector3(7f, 3.2f, 3f), blanco, g);
        Caja("Vidrio tiendita", c + new Vector3(0, 1.4f, -3.48f), new Vector3(5f, 1.6f, 0.05f), Mat("Ventana encendida", new Color(1f, 0.8f, 0.45f), emision: 1.6f, contorno: 0), g, false);
        Luz("Luz gasolinera", c + new Vector3(0, 3.6f, 0), new Color(0.85f, 1f, 0.9f), 2f, 9f, g);
        Coche(g, c + new Vector3(-2.5f, 0, 2.6f), new Color(0.2f, 0.4f, 0.9f), 90f);
    }

    static void Tienda(Transform t, Vector3 c, string nombre, Color color)
    {
        var g = Grupo(nombre, t);
        Caja("Tienda", c + new Vector3(0, 2f, 2f), new Vector3(7f, 4f, 6f), Mat("Tienda", color), g);
        Caja("Cortina", c + new Vector3(0, 1.2f, -1.03f), new Vector3(4f, 2.4f, 0.05f), Mat("Ventana encendida", new Color(1f, 0.8f, 0.45f), emision: 1.6f, contorno: 0), g, false);
        Caja("Letrero tienda", c + new Vector3(0, 3.3f, -1.05f), new Vector3(5f, 0.6f, 0.06f), Mat("Letrero tienda", new Color(1f, 0.9f, 0.3f), emision: 0.8f), g, false);
        Coche(g, c + new Vector3(-1f, 0, -0.2f), new Color(0.9f, 0.85f, 0.2f), 0f);
    }

    static void Coche(Transform t, Vector3 p, Color color, float yaw)
    {
        var g = Grupo("Coche", t);
        g.position = p; g.rotation = Quaternion.Euler(0, yaw, 0);
        var m = Munecos.Toon(color, 1.6f);
        Munecos.Pieza("Carroceria", g, new Vector3(0, 0.6f, 0), new Vector3(3.6f, 0.8f, 1.7f), m, radio: 0.35f);
        Munecos.Pieza("Cabina", g, new Vector3(-0.2f, 1.2f, 0), new Vector3(2f, 0.6f, 1.5f), m, radio: 0.3f, arriba: 0.8f);
        var llanta = Mat("Llanta", new Color(0.08f, 0.08f, 0.1f));
        foreach (var x in new[] { -1.2f, 1.2f })
            foreach (var z in new[] { -0.85f, 0.85f })
            {
                var l = Cilindro("Llanta", Vector3.zero, 0.6f, 0.22f, llanta, g, false);
                l.transform.localPosition = new Vector3(x, 0.3f, z);
                l.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
        var col = g.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.8f, 0); col.size = new Vector3(3.6f, 1.6f, 1.7f);
    }

    static void Letrero(Transform t, Vector3 p, string nombre)
    {
        Cilindro("Poste letrero", p + new Vector3(0, 1.3f, 0), 0.08f, 2.6f, Mat("Metal", new Color(0.18f, 0.16f, 0.22f)), t, false);
        Caja("Letrero " + nombre, p + new Vector3(0, 2.6f, 0), new Vector3(1.4f, 0.3f, 0.05f), Mat("Letrero calle", new Color(0.15f, 0.5f, 0.3f), emision: 0.3f), t, false);
    }

    static void Edificio(Transform raiz)
    {
        var t = Grupo("Edificio", raiz);
        var muro = Mat("Muro", new Color(0.92f, 0.55f, 0.42f), contorno: 0);
        var muroInt = Mat("Muro interior", new Color(1f, 0.86f, 0.74f), contorno: 0);
        var lambrin = Mat("Lambrin", new Color(0.55f, 0.12f, 0.2f), contorno: 0);
        const float X = Lugares.AnchoEdificio, Z = Lugares.FondoEdificio, C = Lugares.AnchoComedor;

        Caja("Piso comedor", new Vector3(C / 2, 0.02f, Z / 2), new Vector3(C, 0.04f, Z), Mat("Piso ajedrez", Color.white, contorno: 0, tex: Tex("piso_ajedrez"), repetir: new Vector2(C / 2, Z / 2)), t);
        Caja("Techo", new Vector3(X / 2, AltoMuro + 0.05f, Z / 2), new Vector3(X + 0.2f, 0.1f, Z + 0.2f), Mat("Techo", new Color(0.22f, 0.16f, 0.2f), contorno: 0), t);

        // Letrero de neón sobre la puerta
        var neonRosa = Mat("Neon rosa", new Color(1f, 0.25f, 0.6f), emision: 2.2f, contorno: 0);
        Caja("Letrero fondo", new Vector3(13.4f, 3.0f, -0.12f), new Vector3(3.4f, 0.8f, 0.08f), Mat("Letrero fondo", new Color(0.12f, 0.05f, 0.12f)), t, false);
        Caja("Toldo", new Vector3(13.4f, 2.55f, -0.45f), new Vector3(2f, 0.08f, 0.9f), Mat("Toldo", new Color(0.85f, 0.15f, 0.3f)), t, false);

        // Muro sur (calle): ventana de x=1 a x=11.4, puerta de x=12.8 a x=14
        MuroX(t, 0f, 1f, 0f, 0f, AltoMuro, muro);
        MuroX(t, 1f, 11.4f, 0f, 0f, 1f, muro);
        MuroX(t, 1f, 11.4f, 0f, 2.4f, AltoMuro, muro);
        Caja("Ventana", new Vector3(6.2f, 1.7f, 0f), new Vector3(10.4f, 1.4f, 0.05f), Mat("Vidrio", new Color(0.6f, 0.85f, 1f, 0.18f), transparente: true), t);
        MuroX(t, 11.4f, 12.8f, 0f, 0f, AltoMuro, muro);
        MuroX(t, 12.8f, 14f, 0f, 2.4f, AltoMuro, muro);
        MuroX(t, 14f, X, 0f, 0f, AltoMuro, muro);

        // Muro norte, oeste y este (con puerta trasera de la cocina de z=0.6 a z=1.6)
        MuroX(t, 0f, X, Z, 0f, AltoMuro, muro);
        MuroZ(t, 0f, 0f, Z, 0f, AltoMuro, muro);
        MuroZ(t, X, 0f, 0.6f, 0f, AltoMuro, muro);
        MuroZ(t, X, 0.6f, 1.6f, 2.4f, AltoMuro, muro);
        MuroZ(t, X, 1.6f, Z, 0f, AltoMuro, muro);

        // Por dentro, el comedor tiene pared clara con lambrín rojo
        var papelO = Mat("Papel tapiz oeste", Color.white, contorno: 0, tex: Tex("papel_tapiz"), repetir: new Vector2(Z, 3.5f));
        var papelN = Mat("Papel tapiz norte", Color.white, contorno: 0, tex: Tex("papel_tapiz"), repetir: new Vector2(C, 3.5f));
        Caja("Pared int oeste", new Vector3(0.12f, AltoMuro / 2, Z / 2), new Vector3(0.04f, AltoMuro, Z - 0.2f), papelO, t, false);
        Caja("Pared int norte", new Vector3(C / 2, AltoMuro / 2, Z - 0.12f), new Vector3(C - 0.2f, AltoMuro, 0.04f), papelN, t, false);
        Caja("Lambrin oeste", new Vector3(0.15f, 0.5f, Z / 2), new Vector3(0.06f, 1f, Z - 0.2f), lambrin, t, false);
        Caja("Lambrin norte", new Vector3(C / 2, 0.5f, Z - 0.15f), new Vector3(C - 0.2f, 1f, 0.06f), lambrin, t, false);
        Caja("Lambrin sur 1", new Vector3(0.5f, 0.5f, 0.13f), new Vector3(1f, 1f, 0.06f), lambrin, t, false);
        Caja("Lambrin sur 2", new Vector3(6.2f, 0.5f, 0.13f), new Vector3(10.4f, 1f, 0.06f), lambrin, t, false);

        // Corazón de neón en la pared detrás de ella (lo ve el Galán)
        var corazon = Grupo("Corazon neon", t);
        Esfera("Lobulo", new Vector3(0.16f, 2.32f, 2.45f), 0.32f, neonRosa, corazon, false).transform.localScale = new Vector3(0.05f, 0.32f, 0.32f);
        Esfera("Lobulo", new Vector3(0.16f, 2.32f, 2.75f), 0.32f, neonRosa, corazon, false).transform.localScale = new Vector3(0.05f, 0.32f, 0.32f);
        var punta = Caja("Punta", new Vector3(0.16f, 2.14f, 2.6f), new Vector3(0.05f, 0.34f, 0.34f), neonRosa, corazon, false);
        punta.transform.rotation = Quaternion.Euler(45f, 0, 0);

        // Muro comedor | cocina y pasillo (x=15): puerta de servicio, ventana del pase y entrada al pasillo
        MuroZ(t, C, 0f, 2.6f, 0f, AltoMuro, muroInt);
        MuroZ(t, C, 2.6f, 3.6f, 2.4f, AltoMuro, muroInt);           // puerta de servicio
        MuroZ(t, C, 3.6f, 5.2f, 0f, AltoMuro, muroInt);
        MuroZ(t, C, 5.2f, 6.9f, 0f, 0.95f, muroInt);                // ventana del pase
        MuroZ(t, C, 5.2f, 6.9f, 2.1f, AltoMuro, muroInt);
        MuroZ(t, C, 6.9f, 8.4f, 0f, AltoMuro, muroInt);
        MuroZ(t, C, 8.4f, 10.2f, 2.4f, AltoMuro, muroInt);          // entrada al pasillo de los baños
        MuroZ(t, C, 10.2f, Z, 0f, AltoMuro, muroInt);
        Caja("Repisa del pase", new Vector3(C, 1.0f, 6.05f), new Vector3(1.1f, 0.08f, 1.7f), Mat("Acero", new Color(0.72f, 0.78f, 0.82f)), t);
        Caja("Lampara del pase", new Vector3(C + 0.2f, 2.0f, 6.05f), new Vector3(0.3f, 0.1f, 1.5f), Mat("Lampara calor", new Color(1f, 0.55f, 0.25f), emision: 2.5f, contorno: 0), t, false);
        Luz("Luz del pase", new Vector3(C + 0.1f, 1.8f, 6.05f), new Color(1f, 0.6f, 0.3f), 1.2f, 2.6f, t);

        // Cocina | pasillo (z=8, puerta en x 23.5-24.5) y pasillo | baños (z=10.4, puertas M y H)
        MuroX(t, C, 23.5f, 8f, 0f, AltoMuro, muroInt);
        MuroX(t, 23.5f, 24.5f, 8f, 2.4f, AltoMuro, muroInt);
        MuroX(t, 24.5f, X, 8f, 0f, AltoMuro, muroInt);
        MuroX(t, C, 17f, 10.4f, 0f, AltoMuro, muroInt);
        MuroX(t, 17f, 18f, 10.4f, 2.4f, AltoMuro, muroInt);
        MuroX(t, 18f, 23f, 10.4f, 0f, AltoMuro, muroInt);
        MuroX(t, 23f, 24f, 10.4f, 2.4f, AltoMuro, muroInt);
        MuroX(t, 24f, X, 10.4f, 0f, AltoMuro, muroInt);
        MuroZ(t, 20.5f, 10.4f, Z, 0f, AltoMuro, muroInt);            // baño M | baño H

        // Cámaras en las esquinas del comedor
        var rojo = Mat("Camara", new Color(1f, 0.15f, 0.15f), emision: 2f);
        foreach (var pos in new[] { new Vector3(0.35f, 3.1f, Z - 0.35f), new Vector3(C - 0.35f, 3.1f, Z - 0.35f), new Vector3(0.35f, 3.1f, 0.35f), new Vector3(C - 0.35f, 3.1f, 0.35f) })
            Caja("Camara", pos, new Vector3(0.25f, 0.18f, 0.25f), rojo, t, false);
    }

    // ================= COMEDOR =================
    struct Fijos { public int[] mesas; public GameObject clienteBarra; }

    static Fijos Comedor(Transform raiz)
    {
        var t = Grupo("Comedor", raiz);
        var mantel = Mat("Mantel", Color.white, tex: Tex("mantel_cuadros"), repetir: new Vector2(2f, 2f));
        var platos = Mat("Plato", new Color(1f, 0.97f, 0.92f));
        var silla = Mat("Silla", new Color(0.62f, 0.16f, 0.18f));

        // Todas las mesas (sin gente: los clientes al azar los pone Gente en cada partida)
        for (int i = 0; i < Lugares.Mesas.Length; i++) Mesa(t, Lugares.Mesas[i], mantel, silla);

        // Personajes fijos de los chistes, en tres mesas
        // Mesa 2: la pareja que se pelea
        var a = Sentado(t, Lugares.Mesas[2], -1, Persona("enojado", Peinado.Calvo, Prenda.Saco, 0.3f, Accesorio.Bigote));
        Sentado(t, Lugares.Mesas[2], 1, Persona("nervioso", Peinado.Copete, Prenda.Playera, 0.1f, Accesorio.Lentes));
        GloboSobre(a, "karen", 3.5f, 4f);
        // Mesa 3: la influencer y su novio aburrido
        var sel = Sentado(t, Lugares.Mesas[3], -1, Persona("selfie", Peinado.Coletas, Prenda.Blusa, 0.55f, Accesorio.Mono));
        var abu = Sentado(t, Lugares.Mesas[3], 1, Persona("aburrido", Peinado.Gorra, Prenda.Sudadera, 0.8f));
        GloboSobre(sel, "blessed", 4f, 6f);
        GloboSobre(abu, "aburrido", 3f, 9f);
        var cel = Cubo("Celular", sel.raiz, new Vector3(0.3f, 1.85f, 0.32f), new Vector3(0.1f, 0.18f, 0.02f), Mat("Celular", new Color(0.1f, 0.1f, 0.12f)), new Vector3(-10, 180, 0));
        Cubo("Pantalla", cel, new Vector3(0, 0, 0.6f), new Vector3(0.8f, 0.85f, 0.2f), Mat("Pantalla", new Color(0.6f, 0.85f, 1f), emision: 2f, contorno: 0));
        sel.hombroDer.localRotation = Quaternion.Euler(-150, 0, -10);
        // Mesa 0: el señor dormido en su sopa y el chismoso que no deja de ver la cita
        var dor = Sentado(t, Lugares.Mesas[0], -1, Persona("dormido", Peinado.Calvo, Prenda.Chamarra, 0.65f, Accesorio.Barba));
        dor.cabeza.localRotation = Quaternion.Euler(45f, 0, 0);
        dor.cabeza.localPosition += new Vector3(0, -0.25f, 0.2f);
        dor.raiz.GetComponent<Bamboleo>().voltea = false;
        Cilindro("Sopa", Lugares.Mesas[0] + new Vector3(-0.42f, 0.79f, 0), 0.3f, 0.1f, Mat("Sopa", new Color(0.95f, 0.65f, 0.2f)), t, false);
        GloboSobre(dor, "zzz", 5f, 3f);
        var chi = Sentado(t, Lugares.Mesas[0], 1, Persona("chismoso", Peinado.Rizos, Prenda.Vestido, 0.95f, Accesorio.Lentes | Accesorio.Collar));
        chi.raiz.rotation = Quaternion.LookRotation(Lugares.SillaElla - chi.raiz.position);
        chi.raiz.GetComponent<Bamboleo>().voltea = false;
        GloboSobre(chi, "chisme", 4f, 7f);

        // Mesa de la cita
        var mantelRosa = Mat("Mantel cita", new Color(1f, 0.45f, 0.65f));
        var mc = Lugares.MesaCita;
        MesaRealista(t, mc, 1.3f, mantelRosa, null, null, false, false);
        Cilindro("Vela", mc + new Vector3(0, 0.82f, 0), 0.08f, 0.16f, Mat("Cera", new Color(1f, 0.95f, 0.85f), emision: 0.5f), t, false);
        Esfera("Flama", mc + new Vector3(0, 0.93f, 0), 0.05f, Mat("Flama", new Color(1f, 0.6f, 0.15f), emision: 6f, contorno: 0), t, false).transform.localScale = new Vector3(0.04f, 0.07f, 0.04f);
        var maderaSilla = Mat("Madera silla", new Color(0.42f, 0.22f, 0.12f));
        Silla(t, Lugares.SillaGalan + new Vector3(-0.05f, 0, 0), Vector3.left, maderaSilla, silla);
        Silla(t, Lugares.SillaElla, Vector3.right, maderaSilla, silla);
        Cilindro("Plato Galan", mc + new Vector3(0.45f, 0.75f, 0), 0.34f, 0.02f, platos, t, false);
        Cilindro("Plato Ella", mc + new Vector3(-0.45f, 0.75f, 0), 0.34f, 0.02f, platos, t, false);
        Cilindro("Copa Ella", mc + new Vector3(-0.4f, 0.84f, 0.35f), 0.07f, 0.18f, Mat("Vino", new Color(0.6f, 0.05f, 0.2f)), t, false);
        Cilindro("Copa Galan", mc + new Vector3(0.4f, 0.84f, -0.35f), 0.07f, 0.18f, Mat("Vino", new Color(0.6f, 0.05f, 0.2f)), t, false);

        // Barra con tira de neón (pegada al muro norte)
        var madera = Mat("Barra", new Color(0.45f, 0.24f, 0.16f));
        Caja("Barra", new Vector3(10.4f, 0.55f, 14.8f), new Vector3(6.8f, 1.1f, 0.8f), madera, t);
        Caja("Neon barra", new Vector3(10.4f, 0.95f, 14.38f), new Vector3(6.8f, 0.05f, 0.04f), Mat("Neon cian", new Color(0.2f, 0.95f, 1f), emision: 4f, contorno: 0), t, false);
        Caja("Repisa botellas", new Vector3(10.4f, 1.9f, 15.75f), new Vector3(6.4f, 0.08f, 0.25f), madera, t, false);
        var colores = new[] { new Color(0.2f, 0.7f, 0.35f), new Color(0.9f, 0.6f, 0.15f), new Color(0.5f, 0.2f, 0.6f) };
        int k = 0;
        for (float x = 7.6f; x < 13.2f; x += 0.45f, k++)
            Cilindro("Botella", new Vector3(x, 2.1f, 15.75f), 0.12f, 0.34f, Mat("Botella " + k % 3, colores[k % 3], emision: 0.5f), t, false);
        var cantinero = Munecos.Construir(t, "Cantinero", new Look
        {
            piel = Munecos.TonosPiel[3], ropa = Color.white, ropa2 = new Color(0.1f, 0.1f, 0.12f), pelo = new Color(0.1f, 0.08f, 0.07f),
            prenda = Prenda.Mesero, peinado = Peinado.Copete, accesorios = Accesorio.Bigote, cara = "presumido", ancho = 1.15f,
        });
        cantinero.raiz.SetPositionAndRotation(Lugares.Cantinero, Quaternion.LookRotation(Vector3.back));
        Vida(cantinero);
        Cubo("Trapo", cantinero.hombroDer, new Vector3(0, -0.5f, 0.12f), new Vector3(0.06f, 0.3f, 0.16f), Mat("Trapo", Color.white));

        // El cliente de la barra (NPC). Si alguien juega de Cliente, se esconde y el jugador toma su lugar.
        var don = Munecos.Construir(t, "Cliente de la barra (NPC)", new Look
        {
            piel = Munecos.TonosPiel[3], ropa = new Color(1f, 0.55f, 0.3f), ropa2 = new Color(0.25f, 0.3f, 0.45f), pelo = new Color(0.12f, 0.1f, 0.1f),
            prenda = Prenda.Playera, peinado = Peinado.Calvo, accesorios = Accesorio.Bigote, cara = "presumido", ancho = 1.3f,
        }, Pose.Sentado);
        var banco = Lugares.Bancos[Lugares.BancoCliente];
        don.raiz.SetPositionAndRotation(banco + new Vector3(0, 0.22f, 0), Quaternion.LookRotation(Lugares.MesaCita - banco));
        Vida(don);
        Cilindro("Tarro", banco + new Vector3(0.25f, 1.17f, 0.75f), 0.1f, 0.16f, Mat("Cerveza", new Color(1f, 0.7f, 0.15f), emision: 0.3f), don.raiz, false);

        // La rocola (se le pone canción con E)
        var rocola = Grupo("Rocola", t);
        var morado = Mat("Rocola", new Color(0.55f, 0.2f, 0.95f), emision: 1.2f);
        var rp = Lugares.Rocola;
        Munecos.Pieza("Cuerpo rocola", rocola, rp + new Vector3(0, 0.8f, 0), new Vector3(0.95f, 1.6f, 0.7f), Munecos.Toon(new Color(0.55f, 0.2f, 0.95f), 1.6f, 1.2f), null, 0.3f);
        Munecos.Pieza("Arco", rocola, rp + new Vector3(0, 1.55f, 0.05f), new Vector3(0.95f, 0.5f, 0.6f), Munecos.Toon(new Color(1f, 0.75f, 0.25f), 1.6f, 1.5f), null, 0.5f);
        Munecos.Pieza("Vidrio", rocola, rp + new Vector3(0, 1.05f, -0.34f), new Vector3(0.6f, 0.4f, 0.04f), Munecos.Toon(new Color(0.5f, 0.95f, 1f), 0, 2.5f), null, 0.3f);
        Caja("Colision rocola", rp + new Vector3(0, 0.8f, 0), new Vector3(0.95f, 1.6f, 0.7f), morado, rocola).GetComponent<Renderer>().enabled = false;

        // Recepción con la hostess
        Caja("Recepcion", new Vector3(14.35f, 0.55f, 1.0f), new Vector3(0.8f, 1.1f, 0.6f), madera, t);
        var hostess = Munecos.Construir(t, "Hostess", new Look
        {
            piel = Munecos.TonosPiel[1], ropa = new Color(0.12f, 0.1f, 0.14f), ropa2 = new Color(0.12f, 0.1f, 0.14f), pelo = new Color(0.1f, 0.07f, 0.06f),
            prenda = Prenda.Vestido, peinado = Peinado.Chongo, accesorios = Accesorio.Collar, cara = "feliz",
        });
        hostess.raiz.SetPositionAndRotation(new Vector3(14.45f, 0, 1.65f), Quaternion.LookRotation(new Vector3(-1, 0, -1)));
        Vida(hostess);
        GloboSobre(hostess, "hostess", 3f, 7f);

        return new Fijos { mesas = new[] { 0, 2, 3 }, clienteBarra = don.raiz.gameObject };
    }

    // Mesa con dos sillas a los lados (en x).
    static void Mesa(Transform t, Vector3 c, Material mantel, Material silla) =>
        MesaRealista(t, c, 1.1f, mantel, Mat("Madera silla", new Color(0.42f, 0.22f, 0.12f)), silla, true, true);

    // ================= BAÑOS Y PASILLO =================
    static void Banios(Transform raiz)
    {
        var t = Grupo("Banos", raiz);
        var azulejo = Mat("Azulejo", new Color(0.6f, 0.85f, 0.95f), contorno: 0);
        var blanco = Mat("Porcelana", new Color(0.97f, 0.97f, 1f));
        Caja("Piso baños", new Vector3(20.5f, 0.02f, 13.2f), new Vector3(11f, 0.04f, 5.6f), azulejo, t);
        Caja("Piso pasillo", new Vector3(20.5f, 0.02f, 9.2f), new Vector3(11f, 0.04f, 2.4f), Mat("Piso pasillo", new Color(0.5f, 0.35f, 0.6f), contorno: 0), t);

        foreach (var x in new[] { 16.2f, 17.6f, 19.0f })
        {
            Caja("Cubiculo", new Vector3(x + 0.7f, 1f, 15f), new Vector3(0.05f, 2f, 1.6f), Mat("Cubiculo", new Color(1f, 0.6f, 0.75f)), t);
        }
        Caja("Lavabo M", new Vector3(15.4f, 0.8f, 12.5f), new Vector3(0.4f, 0.15f, 1.4f), blanco, t);
        Caja("Espejo M", new Vector3(15.13f, 1.6f, 12.5f), new Vector3(0.03f, 0.8f, 1.2f), Mat("Espejo", new Color(0.75f, 0.9f, 1f), emision: 0.3f, contorno: 0), t, false);
        foreach (var x in new[] { 22f, 23.4f })
        {
            Caja("Cubiculo", new Vector3(x + 0.7f, 1f, 15f), new Vector3(0.05f, 2f, 1.6f), Mat("Cubiculo H", new Color(0.5f, 0.7f, 1f)), t);
        }
        foreach (var z in new[] { 12f, 13f, 14f })
            Caja("Mingitorio", new Vector3(25.75f, 0.7f, z), new Vector3(0.3f, 0.6f, 0.4f), blanco, t);

        // Fila del baño
        var fila = Munecos.Construir(t, "Cliente en la fila", new Look
        {
            piel = Munecos.TonosPiel[0], ropa = new Color(0.95f, 0.6f, 0.2f), ropa2 = new Color(0.3f, 0.3f, 0.4f), pelo = new Color(0.85f, 0.65f, 0.3f),
            prenda = Prenda.Playera, peinado = Peinado.Afro, cara = "desesperado",
        });
        fila.raiz.SetPositionAndRotation(new Vector3(17.5f, 0, 9.3f), Quaternion.LookRotation(Vector3.forward));
        Vida(fila);
        GloboSobre(fila, "fila", 3f, 5f);
        fila.caderaIzq.localRotation = Quaternion.Euler(0, 0, 8);
        fila.caderaDer.localRotation = Quaternion.Euler(0, 0, -8);   // piernas cruzadas de la desesperación
    }

    // ================= COCINA =================
    // Grande: estufas en la pared del fondo (los cocineros cocinan ahí), isla de preparación, refri,
    // lavaplatos, el pase hacia el comedor y el locker con los uniformes de mesero.
    static void Cocina(Transform raiz)
    {
        var t = Grupo("Cocina", raiz);
        var acero = Mat("Acero", new Color(0.72f, 0.78f, 0.82f));
        var oscuro = Mat("Estufa", new Color(0.22f, 0.2f, 0.26f));
        Caja("Piso cocina", new Vector3(20.5f, 0.02f, 4f), new Vector3(11f, 0.04f, 8f), Mat("Piso cocina", new Color(0.85f, 0.92f, 0.85f), contorno: 0), t);

        foreach (var e in Lugares.Estufas)
        {
            Caja("Estufa", new Vector3(25.45f, 0.5f, e.z), new Vector3(0.9f, 1f, 1.5f), oscuro, t);
            Cilindro("Hornilla", new Vector3(25.35f, 1.02f, e.z - 0.35f), 0.32f, 0.03f, Mat("Hornilla", new Color(1f, 0.35f, 0.1f), emision: 2f, contorno: 0), t, false);
            Cilindro("Sarten", new Vector3(25.35f, 1.07f, e.z + 0.3f), 0.42f, 0.07f, Mat("Sarten", new Color(0.12f, 0.12f, 0.14f)), t, false);
        }
        Caja("Isla", new Vector3(20.2f, 0.5f, 3.6f), new Vector3(3.2f, 1f, 1.2f), acero, t);
        Caja("Tabla de picar", new Vector3(19.6f, 1.03f, 3.6f), new Vector3(0.6f, 0.04f, 0.4f), Mat("Tabla", new Color(0.8f, 0.6f, 0.35f)), t, false);
        foreach (var (x, c) in new[] { (20.4f, new Color(0.9f, 0.15f, 0.15f)), (20.7f, new Color(0.3f, 0.75f, 0.3f)), (21.0f, new Color(1f, 0.85f, 0.2f)) })
            Esfera("Verdura", new Vector3(x, 1.1f, 3.5f), 0.16f, Mat("Verdura " + x, c), t, false);
        Caja("Refri", new Vector3(16.3f, 1.1f, 7.45f), new Vector3(1.2f, 2.2f, 0.8f), Mat("Refri", new Color(0.9f, 0.92f, 0.95f)), t);
        Caja("Lavaplatos", new Vector3(20.5f, 0.5f, 0.45f), new Vector3(2.4f, 1f, 0.7f), acero, t);
        Caja("Pila de platos", new Vector3(21.3f, 1.2f, 0.45f), new Vector3(0.36f, 0.4f, 0.36f), Mat("Plato", new Color(1f, 0.97f, 0.92f)), t, false);
        Caja("Repisa ollas", new Vector3(18.5f, 2.1f, 7.85f), new Vector3(3f, 0.06f, 0.3f), acero, t, false);
        for (int i = 0; i < 5; i++)
            Cilindro("Olla", new Vector3(17.4f + i * 0.55f, 2.3f, 7.85f), 0.35f, 0.3f, acero, t, false);

        // Locker con los uniformes de mesero
        var u = Lugares.Uniformes;
        Caja("Locker uniformes", new Vector3(15.45f, 1.1f, u.z - 0.6f), new Vector3(0.6f, 2.2f, 0.5f), Mat("Uniformes", new Color(0.12f, 0.12f, 0.16f)), t);
        Caja("Chaleco colgado", new Vector3(15.78f, 1.4f, u.z - 0.6f), new Vector3(0.04f, 0.6f, 0.4f), Mat("Chaleco", new Color(0.08f, 0.08f, 0.1f)), t, false);
        Caja("Moño colgado", new Vector3(15.8f, 1.72f, u.z - 0.6f), new Vector3(0.03f, 0.06f, 0.16f), Mat("Moño", new Color(0.85f, 0.1f, 0.2f), emision: 0.4f), t, false);
        Caja("Fusibles", new Vector3(25.85f, 1.6f, 7.3f), new Vector3(0.2f, 0.6f, 0.5f), Mat("Fusibles", new Color(1f, 0.85f, 0.3f), emision: 0.5f), t);
    }

    // ================= LA VAN =================
    // Una van grande en la que se puede entrar por la puerta trasera. Por dentro: ventana polarizada
    // hacia el restaurante, monitores con las cámaras ocultas, escritorio con laptop y radio, la silla
    // de la consola y la de la laptop, y el volante junto a la cabina. Todo cuelga de "carroceria", que
    // tiene su origen en el centro de la Van: así se puede manejar.
    // Medidas: de x=3 a x=8, z=-4.4 a z=-1.6, piso a 0.25 m y techo a 2.85 m (estacionada al inicio).
    struct PartesVan { public Renderer monitorMesa, monitorComedor; public Transform consola, inicio, inicioAyudante, laptop, volante, carroceria; }

    static PartesVan Van(Transform raiz)
    {
        var t = Grupo("Van", raiz);
        t.position = Lugares.VanInicio;   // los hijos se ponen en coordenadas del mundo; se mueven con ella
        var cuerpo = Mat("Van", new Color(0.62f, 0.08f, 0.18f));
        var forro = Mat("Interior van", new Color(0.24f, 0.2f, 0.3f), contorno: 0);
        var oscuro = Mat("Equipo van", new Color(0.1f, 0.1f, 0.13f));
        var llanta = Mat("Llanta", new Color(0.08f, 0.08f, 0.1f));
        var vidrio = Mat("Vidrio polarizado", new Color(0.1f, 0.12f, 0.2f, 0.45f), transparente: true);
        const float x0 = 3f, x1 = 8f, z0 = -4.4f, z1 = -1.6f, piso = 0.25f, techo = 2.85f, g = 0.08f;
        float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;

        Caja("Piso van", new Vector3(cx, piso - 0.11f, cz), new Vector3(x1 - x0, 0.22f, z1 - z0), Mat("Piso van", new Color(0.18f, 0.17f, 0.2f), contorno: 0), t);
        Pared(t, "Techo van", new Vector3(cx, techo + 0.05f, cz), new Vector3(x1 - x0, 0.1f, z1 - z0), Vector3.down, cuerpo, forro);

        // Lado norte (hacia el restaurante): panel abajo, ventana polarizada, panel arriba
        Pared(t, "Lado norte bajo", new Vector3(cx, (piso + 1.25f) / 2, z1), new Vector3(x1 - x0, 1.25f - piso, g), Vector3.back, cuerpo, forro);
        Pared(t, "Lado norte alto", new Vector3(cx, (2.05f + techo) / 2, z1), new Vector3(x1 - x0, techo - 2.05f, g), Vector3.back, cuerpo, forro);
        Pared(t, "Poste ventana", new Vector3(x0 + 0.15f, 1.65f, z1), new Vector3(0.3f, 0.8f, g), Vector3.back, cuerpo, forro);
        Pared(t, "Poste ventana", new Vector3(x1 - 0.15f, 1.65f, z1), new Vector3(0.3f, 0.8f, g), Vector3.back, cuerpo, forro);
        Caja("Ventana van", new Vector3(cx, 1.65f, z1), new Vector3(x1 - x0 - 0.6f, 0.8f, 0.03f), vidrio, t);

        // Lado sur y pared de la cabina
        Pared(t, "Lado sur", new Vector3(cx, (piso + techo) / 2, z0), new Vector3(x1 - x0, techo - piso, g), Vector3.forward, cuerpo, forro);
        Pared(t, "Pared cabina", new Vector3(x1, (piso + techo) / 2, cz), new Vector3(g, techo - piso, z1 - z0), Vector3.left, cuerpo, forro);

        // Atrás (oeste): puerta abierta de z=-3.45 a z=-2.55
        Pared(t, "Atras", new Vector3(x0, (piso + techo) / 2, (z0 - 3.45f) / 2), new Vector3(g, techo - piso, -3.45f - z0), Vector3.right, cuerpo, forro);
        Pared(t, "Atras", new Vector3(x0, (piso + techo) / 2, (-2.55f + z1) / 2), new Vector3(g, techo - piso, z1 + 2.55f), Vector3.right, cuerpo, forro);
        Pared(t, "Sobre la puerta", new Vector3(x0, (2.35f + techo) / 2, -3f), new Vector3(g, techo - 2.35f, 0.9f), Vector3.right, cuerpo, forro);
        Caja("Puerta abierta", new Vector3(x0 - 0.23f, 1.3f, -3.5f), new Vector3(0.45f, 2.1f, 0.05f), cuerpo, t);
        Caja("Puerta abierta", new Vector3(x0 - 0.23f, 1.3f, -2.5f), new Vector3(0.45f, 2.1f, 0.05f), cuerpo, t);
        Caja("Escalon", new Vector3(x0 - 0.25f, 0.06f, -3f), new Vector3(0.5f, 0.12f, 0.9f), Mat("Defensa", new Color(0.55f, 0.55f, 0.6f)), t);

        // Cabina y cofre
        Caja("Cabina", new Vector3(8.55f, 1.1f, cz), new Vector3(1.1f, 1.7f, z1 - z0), cuerpo, t);
        Caja("Cofre", new Vector3(9.35f, 0.72f, cz), new Vector3(0.5f, 0.9f, z1 - z0 - 0.1f), cuerpo, t);
        Caja("Parabrisas", new Vector3(9.11f, 1.55f, cz), new Vector3(0.03f, 0.6f, z1 - z0 - 0.3f), Mat("Parabrisas", new Color(0.3f, 0.75f, 0.95f), emision: 0.4f, contorno: 0), t, false);
        foreach (var lz in new[] { z0 + 0.25f, z1 - 0.25f })
            Esfera("Faro", new Vector3(9.62f, 0.75f, lz), 0.22f, Mat("Faro", new Color(1f, 0.95f, 0.7f), emision: 3f, contorno: 0), t, false);
        Caja("Antena", new Vector3(4.2f, techo + 0.4f, cz), new Vector3(0.04f, 0.7f, 0.04f), Mat("Metal", new Color(0.18f, 0.16f, 0.22f)), t, false);
        Esfera("Antena punta", new Vector3(4.2f, techo + 0.78f, cz), 0.1f, Mat("Camara", new Color(1f, 0.15f, 0.15f), emision: 2f), t, false);
        foreach (var x in new[] { 3.9f, 7.6f })
            foreach (var z in new[] { z1 + 0.05f, z0 - 0.05f })
            {
                var l = Cilindro("Llanta", new Vector3(x, 0.35f, z), 0.7f, 0.25f, llanta, t, false);
                l.transform.rotation = Quaternion.Euler(90, 0, 0);
            }

        // ---- Adentro ----
        var mueble = Mat("Mueble van", new Color(0.42f, 0.3f, 0.24f));
        Caja("Escritorio", new Vector3(5.6f, 1.0f, -4.0f), new Vector3(3.4f, 0.06f, 0.62f), mueble, t);
        Caja("Cajonera", new Vector3(5.6f, 0.62f, -4.15f), new Vector3(3.4f, 0.74f, 0.34f), mueble, t);

        var partes = new PartesVan
        {
            monitorMesa = Monitor(t, "Monitor mesa", new Vector3(5.0f, 1.78f, -4.3f), new Vector2(1.5f, 0.84f), oscuro),
            monitorComedor = Monitor(t, "Monitor comedor", new Vector3(6.75f, 1.7f, -4.3f), new Vector2(0.95f, 0.54f), oscuro),
        };
        Caja("Laptop", new Vector3(6.85f, 1.04f, -3.9f), new Vector3(0.44f, 0.02f, 0.3f), oscuro, t, false);
        Caja("Pantalla laptop", new Vector3(6.85f, 1.2f, -4.05f), new Vector3(0.44f, 0.3f, 0.02f), Mat("Pantalla laptop", new Color(0.45f, 0.75f, 1f), emision: 1.4f, contorno: 0), t, false);
        Caja("Radio", new Vector3(4.05f, 1.12f, -4.05f), new Vector3(0.55f, 0.18f, 0.3f), oscuro, t, false);
        Caja("Dial", new Vector3(4.05f, 1.14f, -3.89f), new Vector3(0.3f, 0.06f, 0.01f), Mat("Dial", new Color(0.4f, 1f, 0.5f), emision: 2f, contorno: 0), t, false);
        Cilindro("Microfono", new Vector3(4.45f, 1.2f, -3.9f), 0.04f, 0.3f, oscuro, t, false);
        Esfera("Cabeza microfono", new Vector3(4.45f, 1.37f, -3.9f), 0.09f, oscuro, t, false);

        // Sillas de la consola y de la laptop (sin colisión para poder sentarse)
        var silla = Mat("Silla gamer", new Color(0.9f, 0.2f, 0.45f));
        var silla2 = Mat("Silla laptop", new Color(0.3f, 0.6f, 1f));
        foreach (var (sx, m) in new[] { (5.2f, silla), (6.85f, silla2) })
        {
            Caja("Asiento", new Vector3(sx, 0.7f, -3.3f), new Vector3(0.52f, 0.08f, 0.5f), m, t, false);
            Caja("Respaldo", new Vector3(sx, 1.05f, -3.05f), new Vector3(0.52f, 0.65f, 0.07f), m, t, false);
            Cilindro("Pata silla", new Vector3(sx, 0.47f, -3.3f), 0.07f, 0.4f, oscuro, t, false);
        }

        // Volante: junto a la pared de la cabina, un asiento de copiloto improvisado
        Caja("Asiento chofer", new Vector3(7.65f, 0.6f, -2.3f), new Vector3(0.5f, 0.08f, 0.5f), Mat("Asiento chofer", new Color(0.3f, 0.3f, 0.35f)), t, false);
        var aro = Cilindro("Volante", new Vector3(7.85f, 1.25f, -2.3f), 0.42f, 0.04f, oscuro, t, false);
        aro.transform.rotation = Quaternion.Euler(0, 0, 70);
        Imagen("Letrero volante", t, new Vector3(7.95f, 1.9f, -2.3f) - Lugares.VanInicio, new Vector2(0.6f, 0.15f), MatImagen("letrero_nunca", Tex("letrero_nunca"), 1.2f, 1), 90f);

        // Hielera con café, cartel de "operación" y luces
        Caja("Hielera", new Vector3(7.5f, 0.47f, -3.7f), new Vector3(0.6f, 0.42f, 0.4f), Mat("Hielera", new Color(0.2f, 0.5f, 0.95f)), t);
        Caja("Tapa hielera", new Vector3(7.5f, 0.7f, -3.7f), new Vector3(0.62f, 0.05f, 0.42f), Mat("Tapa hielera", Color.white), t, false);
        Cilindro("Cafe", new Vector3(7.35f, 0.79f, -3.7f), 0.09f, 0.13f, Mat("Vaso cafe", new Color(0.95f, 0.9f, 0.8f)), t, false);
        Cilindro("Lata", new Vector3(7.6f, 0.79f, -3.65f), 0.07f, 0.13f, Mat("Lata energetica", new Color(0.3f, 1f, 0.3f), emision: 0.5f), t, false);
        Imagen("Plan en la pared", t, new Vector3(x1 - 0.05f, 1.75f, -3.4f) - Lugares.VanInicio, new Vector2(0.8f, 1.0f), MatImagen("pizarron", Tex("pizarron"), 0.8f), 90f);
        Luz("Luz van", new Vector3(5.5f, 2.45f, cz), new Color(0.85f, 0.5f, 1f), 0.75f, 4.5f, t);
        Luz("Brillo monitores", new Vector3(5.6f, 1.7f, -3.8f), new Color(0.5f, 0.75f, 1f), 0.9f, 2.6f, t);

        Transform Punto(string nombre, Vector3 pos, Vector3 mira)
        {
            var p = new GameObject(nombre).transform;
            p.SetParent(t, false);
            p.position = pos;
            p.rotation = Quaternion.LookRotation(mira);
            return p;
        }
        partes.consola = Punto("Consola", new Vector3(5.2f, piso, -3.3f), Vector3.back);
        partes.laptop = Punto("Asiento laptop", new Vector3(6.85f, piso, -3.3f), Vector3.back);
        partes.inicio = Punto("Inicio Wingman", new Vector3(3.8f, piso + 0.05f, -2.4f), new Vector3(1f, 0, -0.8f));
        partes.inicioAyudante = Punto("Inicio Ayudante", new Vector3(4.4f, piso + 0.05f, -2.3f), new Vector3(1f, 0, -1f));
        partes.volante = Punto("Volante (subirse)", new Vector3(7.3f, piso + 0.05f, -2.3f), Vector3.right);
        partes.carroceria = t;
        return partes;
    }

    // Pared con el color de afuera y un forro delgado del lado de adentro (normalAdentro apunta hacia dentro).
    static void Pared(Transform t, string nombre, Vector3 centro, Vector3 tam, Vector3 normalAdentro, Material fuera, Material dentro)
    {
        Caja(nombre, centro, tam, fuera, t);
        var grosor = Vector3.Scale(tam, new Vector3(Mathf.Abs(normalAdentro.x), Mathf.Abs(normalAdentro.y), Mathf.Abs(normalAdentro.z))).magnitude;
        var delgado = tam - new Vector3(Mathf.Abs(normalAdentro.x), Mathf.Abs(normalAdentro.y), Mathf.Abs(normalAdentro.z)) * (grosor - 0.01f);
        Caja(nombre + " forro", centro + normalAdentro * (grosor / 2 + 0.006f), delgado, dentro, t, false);
    }

    // Pantalla con material sin luz: la Van le pone la imagen de la cámara oculta en el juego.
    static Renderer Monitor(Transform t, string nombre, Vector3 centro, Vector2 tam, Material marco)
    {
        Caja(nombre + " marco", centro + new Vector3(0, 0, -0.03f), new Vector3(tam.x + 0.08f, tam.y + 0.08f, 0.05f), marco, t, false);
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = nombre };
        m.SetColor("_BaseColor", new Color(0.25f, 0.35f, 0.55f));
        AssetDatabase.CreateAsset(m, $"{RutaMateriales}/{nombre}.mat");
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = nombre;
        q.transform.SetParent(t, false);
        q.transform.position = centro + new Vector3(0, 0, 0.002f);
        q.transform.rotation = Quaternion.Euler(0, 180f, 0);   // mira hacia adentro de la Van (+z)
        q.transform.localScale = new Vector3(tam.x, tam.y, 1);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = m;
        return r;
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

    static Camera CamaraOculta(string nombre, Vector3 pos, Vector3 mirarA, float fov)
    {
        var go = new GameObject(nombre);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(mirarA - pos);
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.06f, 0.16f);
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cam.enabled = false; // la Van la prende solo en la pantalla del Wingman
        return cam;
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
    static Material Mat(string nombre, Color c, bool transparente = false, float emision = 0f, float contorno = ContornoNormal,
                        Texture2D tex = null, Vector2? repetir = null)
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
            if (tex)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", repetir ?? Vector2.one);
            }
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
