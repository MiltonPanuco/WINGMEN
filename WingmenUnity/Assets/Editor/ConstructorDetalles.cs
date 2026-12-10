// Detalles que hacen que todo se sienta vivo: la decoración del comedor, una cocina completa,
// baños con excusados de verdad, un parque con juegos y un carrito de elotes, y cosas del barrio
// (parada de camión, hidrantes, buzón, botes de basura, coches en las cocheras).
// Casi todo es "decoración": sin colisión, salvo lo que estorba de verdad.
using UnityEngine;

public static partial class ConstructorEscena
{
    static void Detalles(Transform raiz)
    {
        var t = Grupo("Detalles", raiz);
        DetallesComedor(Grupo("Comedor detalles", t));
        DetallesCocina(Grupo("Cocina detalles", t));
        DetallesBanos(Grupo("Baños detalles", t));
        DetallesParque(Grupo("Parque detalles", t), new Vector3(10f, 0, -21f));
        DetallesBarrio(Grupo("Barrio detalles", t));
    }

    // ================= COMEDOR =================
    static void DetallesComedor(Transform t)
    {
        var metal = Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f));
        var pantalla = Mat("Pantalla lampara", new Color(1f, 0.78f, 0.45f), emision: 1.8f);
        // Lámparas colgantes (justo donde están las luces)
        foreach (var x in new[] { 3f, 8f, 12.5f })
            foreach (var z in new[] { 3.5f, 8f, 12.5f })
            {
                Cilindro("Cable lampara", new Vector3(x, 3.35f, z), 0.02f, 0.3f, metal, t, false);
                Cilindro("Pantalla lampara", new Vector3(x, 3.15f, z), 0.5f, 0.18f, pantalla, t, false);
            }
        // Ventiladores de techo que giran
        foreach (var x in new[] { 5.5f, 10.5f })
        {
            var f = Grupo("Ventilador", t);
            f.position = new Vector3(x, 3.25f, 10f);
            Cilindro("Motor ventilador", f.position, 0.3f, 0.15f, metal, t, false);
            var aspas = Grupo("Aspas", f);
            aspas.position = f.position + Vector3.down * 0.05f;
            for (int i = 0; i < 4; i++)
            {
                var a = Caja("Aspa", aspas.position, new Vector3(1.1f, 0.02f, 0.18f), Mat("Aspa", new Color(0.5f, 0.3f, 0.2f)), aspas, false);
                a.transform.RotateAround(aspas.position, Vector3.up, i * 90f);
                a.transform.position += a.transform.right * 0.55f;
            }
            aspas.gameObject.AddComponent<Girador>().gradosPorSegundo = 160f;
        }
        // Foquitos colgando en las paredes (sin luz real: solo brillan)
        var foquito = Mat("Foquito", new Color(1f, 0.85f, 0.5f), emision: 3f, contorno: 0);
        for (float z = 0.8f; z < 15.6f; z += 0.7f) Esfera("Foquito", new Vector3(0.25f, 3.1f + Mathf.Sin(z * 4.5f) * 0.08f, z), 0.08f, foquito, t, false);
        for (float x = 0.8f; x < 14.6f; x += 0.7f) Esfera("Foquito", new Vector3(x, 3.1f + Mathf.Sin(x * 4.5f) * 0.08f, 15.75f), 0.08f, foquito, t, false);

        // Cuadros en las paredes
        var marco = Mat("Marco", new Color(0.75f, 0.55f, 0.2f));
        var colores = new[] { new Color(0.3f, 0.6f, 0.9f), new Color(0.95f, 0.5f, 0.3f), new Color(0.4f, 0.8f, 0.5f), new Color(0.9f, 0.4f, 0.7f) };
        int k = 0;
        foreach (var z in new[] { 5f, 8.2f, 13.5f })
        {
            Caja("Marco cuadro", new Vector3(0.17f, 2.1f, z), new Vector3(0.04f, 0.9f, 1.2f), marco, t, false);
            Caja("Cuadro", new Vector3(0.2f, 2.1f, z), new Vector3(0.02f, 0.72f, 1.02f), Mat("Cuadro " + k, colores[k % 4], emision: 0.15f), t, false);
            Esfera("Sol del cuadro", new Vector3(0.22f, 2.25f, z + 0.25f), 0.2f, Mat("Sol cuadro", new Color(1f, 0.9f, 0.3f), emision: 0.5f), t, false);
            k++;
        }
        foreach (var x in new[] { 2.5f, 5.5f })
        {
            Caja("Marco cuadro", new Vector3(x, 2.1f, 15.83f), new Vector3(1.2f, 0.9f, 0.04f), marco, t, false);
            Caja("Cuadro", new Vector3(x, 2.1f, 15.8f), new Vector3(1.02f, 0.72f, 0.02f), Mat("Cuadro " + k, colores[k % 4], emision: 0.15f), t, false);
            k++;
        }

        // Cada mesa: florerito, velita, servilleteros y saleros
        var vidrio = Mat("Florero", new Color(0.6f, 0.9f, 1f));
        var flor = new[] { Mat("Flor roja", new Color(0.95f, 0.15f, 0.3f)), Mat("Flor amarilla", new Color(1f, 0.85f, 0.2f)), Mat("Flor lila", new Color(0.7f, 0.45f, 1f)) };
        var cera = Mat("Velita", new Color(1f, 0.95f, 0.85f), emision: 0.4f);
        var llama = Mat("Llamita", new Color(1f, 0.6f, 0.15f), emision: 5f, contorno: 0);
        var servilleta = Mat("Servilleta", new Color(0.95f, 0.3f, 0.4f));
        for (int i = 0; i < Lugares.Mesas.Length; i++)
        {
            var m = Lugares.Mesas[i] + Vector3.up * 0.74f;
            Cilindro("Florero", m + new Vector3(0, 0.08f, 0.25f), 0.08f, 0.16f, vidrio, t, false);
            Esfera("Flor", m + new Vector3(0, 0.22f, 0.25f), 0.1f, flor[i % 3], t, false);
            Cilindro("Velita", m + new Vector3(0.12f, 0.04f, -0.25f), 0.06f, 0.08f, cera, t, false);
            Esfera("Llamita", m + new Vector3(0.12f, 0.11f, -0.25f), 0.035f, llama, t, false);
            Cilindro("Salero", m + new Vector3(-0.15f, 0.05f, -0.28f), 0.04f, 0.1f, Mat("Salero", Color.white), t, false);
            Cilindro("Pimentero", m + new Vector3(-0.08f, 0.05f, -0.3f), 0.04f, 0.1f, Mat("Pimentero", new Color(0.2f, 0.2f, 0.2f)), t, false);
            foreach (var lado in new[] { -1f, 1f })
                Caja("Servilleta", m + new Vector3(lado * 0.35f, 0.01f, 0.1f), new Vector3(0.15f, 0.01f, 0.15f), servilleta, t, false);
        }
        // Tapete redondo bajo la mesa de la cita y tapete de bienvenida
        Cilindro("Tapete cita", Lugares.MesaCita + new Vector3(0, 0.045f, 0), 3.2f, 0.01f, Mat("Tapete cita", new Color(0.65f, 0.12f, 0.25f), contorno: 0), t, false);
        Caja("Tapete entrada", new Vector3(13.4f, 0.045f, 0.65f), new Vector3(1.1f, 0.01f, 0.7f), Mat("Tapete entrada", new Color(0.3f, 0.2f, 0.15f), contorno: 0), t, false);
        // Perchero junto a la entrada
        Cilindro("Perchero", new Vector3(11.8f, 0.9f, 0.45f), 0.07f, 1.8f, marco, t);
        Esfera("Abrigo", new Vector3(11.85f, 1.5f, 0.45f), 0.4f, Mat("Abrigo", new Color(0.4f, 0.3f, 0.5f)), t, false).transform.localScale = new Vector3(0.3f, 0.6f, 0.3f);
        Esfera("Sombrero", new Vector3(11.75f, 1.85f, 0.45f), 0.3f, Mat("Sombrero", new Color(0.2f, 0.15f, 0.1f)), t, false).transform.localScale = new Vector3(0.32f, 0.12f, 0.32f);

        // Barra: cojines en los bancos, grifos de cerveza, caja registradora, vasos
        var cojin = Mat("Cojin banco", new Color(0.9f, 0.25f, 0.35f));
        var cromo = Mat("Cromo", new Color(0.85f, 0.85f, 0.9f), emision: 0.2f);
        for (int i = 0; i < 4; i++)
        {
            Cilindro("Grifo", new Vector3(8.4f + i * 0.3f, 1.3f, 14.9f), 0.05f, 0.4f, cromo, t, false);
            Esfera("Palanca", new Vector3(8.4f + i * 0.3f, 1.55f, 14.9f), 0.08f, Mat("Palanca " + i, colores[i]), t, false);
        }
        Caja("Caja registradora", new Vector3(12.9f, 1.25f, 14.85f), new Vector3(0.45f, 0.3f, 0.4f), Mat("Registradora", new Color(0.3f, 0.3f, 0.35f)), t, false);
        Caja("Pantallita", new Vector3(12.9f, 1.47f, 14.75f), new Vector3(0.3f, 0.12f, 0.03f), Mat("Pantallita", new Color(0.3f, 1f, 0.5f), emision: 1.5f), t, false);
        for (int i = 0; i < 6; i++)
            Cilindro("Vaso", new Vector3(10.6f + i * 0.17f, 1.17f, 15.0f), 0.08f, 0.13f, Mat("Vaso", new Color(0.8f, 0.95f, 1f), emision: 0.2f), t, false);
    }

    // ================= COCINA =================
    static void DetallesCocina(Transform t)
    {
        var acero = Mat("Acero", new Color(0.72f, 0.78f, 0.82f));
        var oscuro = Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f));
        // Azulejo blanco detrás de las estufas
        // Ollas y sartenes encima de las estufas (con vapor que brilla tantito)
        var vapor = Mat("Vapor", new Color(1f, 1f, 1f, 0.25f), transparente: true, contorno: 0);
        foreach (var e in Lugares.Estufas)
        {
            Cilindro("Olla grande", new Vector3(25.4f, 1.25f, e.z - 0.35f), 0.42f, 0.4f, acero, t, false);
            Esfera("Vapor", new Vector3(25.4f, 1.65f, e.z - 0.35f), 0.35f, vapor, t, false);
            Cilindro("Mango sarten", new Vector3(25.0f, 1.08f, e.z + 0.3f), 0.04f, 0.04f, oscuro, t, false).transform.localScale = new Vector3(0.05f, 0.03f, 0.35f);
        }
        // Repisa con frascos de especias sobre el lavaplatos
        Caja("Repisa especias", new Vector3(20.5f, 1.75f, 0.15f), new Vector3(2.6f, 0.05f, 0.25f), Mat("Madera repisa", new Color(0.55f, 0.35f, 0.2f)), t, false);
        var especias = new[] { new Color(0.9f, 0.3f, 0.1f), new Color(0.95f, 0.8f, 0.2f), new Color(0.3f, 0.6f, 0.2f), new Color(0.5f, 0.25f, 0.15f), new Color(0.9f, 0.9f, 0.85f) };
        for (int i = 0; i < 9; i++)
            Cilindro("Frasco", new Vector3(19.4f + i * 0.27f, 1.87f, 0.15f), 0.12f, 0.2f, Mat("Especia " + i % 5, especias[i % 5]), t, false);
        // Segunda tarja y escurridor
        Caja("Tarja 2", new Vector3(22.9f, 0.5f, 0.45f), new Vector3(1.6f, 1f, 0.7f), acero, t);
        for (int i = 0; i < 5; i++)
            Cilindro("Plato escurriendo", new Vector3(22.4f + i * 0.12f, 1.15f, 0.45f), 0.3f, 0.02f, Mat("Plato", new Color(1f, 0.97f, 0.92f)), t, false).transform.rotation = Quaternion.Euler(0, 0, 80);
        Cilindro("Llave", new Vector3(20.5f, 1.2f, 0.2f), 0.05f, 0.35f, Mat("Cromo", new Color(0.85f, 0.85f, 0.9f), emision: 0.2f), t, false);
        // Congelador junto al refri y el microondas
        Caja("Congelador", new Vector3(17.6f, 0.95f, 7.45f), new Vector3(1.1f, 1.9f, 0.8f), Mat("Congelador", new Color(0.8f, 0.88f, 0.95f)), t);
        Caja("Manija refri", new Vector3(16.8f, 1.2f, 7.03f), new Vector3(0.04f, 0.7f, 0.04f), oscuro, t, false);
        Caja("Manija congelador", new Vector3(18.0f, 1.1f, 7.03f), new Vector3(0.04f, 0.6f, 0.04f), oscuro, t, false);
        Caja("Imanes", new Vector3(16.1f, 1.6f, 7.04f), new Vector3(0.12f, 0.12f, 0.01f), Mat("Iman", new Color(1f, 0.3f, 0.3f)), t, false);
        Caja("Repisa cajas", new Vector3(20.6f, 1.1f, 7.7f), new Vector3(2.2f, 0.05f, 0.5f), Mat("Madera repisa", new Color(0.55f, 0.35f, 0.2f)), t, false);
        Caja("Repisa cajas baja", new Vector3(20.6f, 0.4f, 7.7f), new Vector3(2.2f, 0.05f, 0.5f), Mat("Madera repisa", new Color(0.55f, 0.35f, 0.2f)), t, false);
        var carton = Mat("Carton", new Color(0.75f, 0.55f, 0.35f));
        for (int i = 0; i < 4; i++)
        {
            Caja("Caja", new Vector3(19.8f + i * 0.5f, 1.32f, 7.7f), new Vector3(0.42f, 0.38f, 0.4f), carton, t, false);
            Caja("Costal", new Vector3(19.8f + i * 0.5f, 0.62f, 7.7f), new Vector3(0.4f, 0.38f, 0.4f), Mat("Costal", new Color(0.85f, 0.8f, 0.65f)), t, false);
        }
        Caja("Microondas", new Vector3(22.9f, 1.18f, 0.45f), new Vector3(0.55f, 0.35f, 0.4f), oscuro, t, false).transform.position += Vector3.right * 0.5f;
        Caja("Radio cocina", new Vector3(21.9f, 1.82f, 0.18f), new Vector3(0.35f, 0.2f, 0.15f), Mat("Radio", new Color(0.9f, 0.4f, 0.2f)), t, false);
        // Utensilios colgando sobre la isla
        Caja("Barra utensilios", new Vector3(20.2f, 2.35f, 3.6f), new Vector3(2.6f, 0.04f, 0.04f), oscuro, t, false);
        for (int i = 0; i < 7; i++)
        {
            float x = 19.1f + i * 0.36f;
            Cilindro("Gancho", new Vector3(x, 2.2f, 3.6f), 0.02f, 0.25f, oscuro, t, false);
            if (i % 2 == 0) Cilindro("Sarten colgado", new Vector3(x, 1.95f, 3.6f), 0.3f, 0.04f, oscuro, t, false).transform.rotation = Quaternion.Euler(90, 0, 0);
            else Esfera("Cucharon", new Vector3(x, 1.95f, 3.6f), 0.12f, acero, t, false);
        }
        // Tablas, cuchillo y verduras picadas en la isla
        Caja("Cuchillo", new Vector3(19.6f, 1.06f, 3.45f), new Vector3(0.25f, 0.01f, 0.04f), acero, t, false);
        for (int i = 0; i < 6; i++)
            Caja("Rodaja", new Vector3(19.45f + i * 0.05f, 1.06f, 3.7f), new Vector3(0.04f, 0.015f, 0.06f), Mat("Zanahoria", new Color(1f, 0.55f, 0.15f)), t, false);
        Caja("Tabla 2", new Vector3(20.9f, 1.03f, 3.75f), new Vector3(0.5f, 0.04f, 0.35f), Mat("Tabla", new Color(0.8f, 0.6f, 0.35f)), t, false);
        // Comandas colgadas en el pase
        Caja("Riel comandas", new Vector3(15.35f, 1.95f, 6.05f), new Vector3(0.04f, 0.03f, 1.4f), acero, t, false);
        for (int i = 0; i < 4; i++)
            Caja("Comanda", new Vector3(15.37f, 1.82f, 5.55f + i * 0.33f), new Vector3(0.01f, 0.22f, 0.12f), Mat("Comanda", new Color(1f, 1f, 0.92f), emision: 0.2f), t, false);
        // Bote de basura, trapeador y cubeta
        Cilindro("Bote basura", new Vector3(25.5f, 0.4f, 7.55f), 0.5f, 0.8f, Mat("Bote", new Color(0.2f, 0.45f, 0.3f)), t);
        Cilindro("Cubeta", new Vector3(24.3f, 0.17f, 0.45f), 0.38f, 0.34f, Mat("Cubeta", new Color(1f, 0.85f, 0.1f)), t, false);
        Cilindro("Palo trapeador", new Vector3(24.4f, 0.8f, 0.45f), 0.04f, 1.5f, Mat("Madera repisa", new Color(0.55f, 0.35f, 0.2f)), t, false).transform.rotation = Quaternion.Euler(0, 0, 12);
        // Pizarrón con los pedidos y un reloj
        Caja("Pizarron cocina", new Vector3(21.6f, 2.35f, 7.95f), new Vector3(1.2f, 0.8f, 0.04f), Mat("Pizarron", new Color(0.12f, 0.2f, 0.15f)), t, false);
        Cilindro("Reloj cocina", new Vector3(19f, 2.8f, 7.97f), 0.45f, 0.03f, Mat("Reloj", Color.white), t, false).transform.rotation = Quaternion.Euler(90, 0, 0);
    }

    // Letrero de texto en 3D (se lee viendo hacia donde apunta 'frente')
    static void Rotulo(Transform t, string texto, Vector3 pos, Vector3 haciaElLector, float tam, Color c)
    {
        var go = new GameObject("Rotulo " + texto);
        go.transform.SetParent(t, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-haciaElLector));
        var tm = go.AddComponent<TextMesh>();
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.text = texto; tm.fontSize = 96; tm.characterSize = tam; tm.fontStyle = FontStyle.Bold;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
        go.GetComponent<MeshRenderer>().sharedMaterial = MaterialTexto(tm.font);
    }

    // El material de fuente de Unity se dibuja encima de todo (se veía a través de las paredes)
    static Material materialTexto;
    static Material MaterialTexto(Font f)
    {
        if (materialTexto) return materialTexto;
        const string ruta = RutaMateriales + "/Texto3D.mat";
        UnityEditor.AssetDatabase.DeleteAsset(ruta);
        materialTexto = new Material(Shader.Find("WINGMEN/Texto3D")) { name = "Texto3D", mainTexture = f.material.mainTexture };
        UnityEditor.AssetDatabase.CreateAsset(materialTexto, ruta);
        return materialTexto;
    }

    // Monito de letrero de baño: cabeza y cuerpo (con vestido o pantalón)
    static void Monito(Transform t, Vector3 centro, Vector3 haciaElLector, bool dama, Material m)
    {
        var der = Vector3.Cross(Vector3.up, haciaElLector).normalized;
        var g = Grupo(dama ? "Monito dama" : "Monito caballero", t);
        Esfera("Cabeza monito", centro + Vector3.up * 0.2f, 0.12f, m, g, false);
        if (dama)
        {
            var falda = Caja("Vestido monito", centro - Vector3.up * 0.02f, new Vector3(0.16f, 0.16f, 0.02f), m, g, false);
            falda.transform.rotation = Quaternion.LookRotation(haciaElLector) * Quaternion.Euler(0, 0, 45);
            Caja("Piernas monito", centro - Vector3.up * 0.16f, new Vector3(0.1f, 0.1f, 0.02f), m, g, false).transform.rotation = Quaternion.LookRotation(haciaElLector);
        }
        else
        {
            Caja("Cuerpo monito", centro, new Vector3(0.14f, 0.2f, 0.02f), m, g, false).transform.rotation = Quaternion.LookRotation(haciaElLector);
            foreach (var l in new[] { -1f, 1f })
                Caja("Pierna monito", centro + der * l * 0.035f - Vector3.up * 0.16f, new Vector3(0.05f, 0.14f, 0.02f), m, g, false).transform.rotation = Quaternion.LookRotation(haciaElLector);
        }
    }

    // ================= BAÑOS =================
    static void DetallesBanos(Transform t)
    {
        // Cuál es cuál: letreros grandes sobre cada puerta, marco y piso de su color, y un letrero en el comedor
        var rosa = Mat("Rosa baño", new Color(1f, 0.35f, 0.65f), emision: 1.4f);
        var azulB = Mat("Azul baño", new Color(0.25f, 0.55f, 1f), emision: 1.4f);
        var placa = Mat("Placa baño", new Color(0.12f, 0.08f, 0.14f));
        foreach (var (x, dama) in new[] { (17.5f, true), (23.5f, false) })
        {
            var m = dama ? rosa : azulB;
            var c = dama ? new Color(1f, 0.55f, 0.8f) : new Color(0.55f, 0.8f, 1f);
            Caja("Placa letrero", new Vector3(x, 2.85f, 10.27f), new Vector3(1.5f, 0.75f, 0.04f), placa, t, false);
            Monito(t, new Vector3(x - 0.5f, 2.87f, 10.235f), Vector3.back, dama, m);
            Rotulo(t, dama ? "DAMAS" : "CABALLEROS", new Vector3(x + 0.18f, 2.85f, 10.24f), Vector3.back, dama ? 0.032f : 0.022f, c);
            // Marco de la puerta de color
            Caja("Marco puerta", new Vector3(x - 0.53f, 1.2f, 10.27f), new Vector3(0.06f, 2.4f, 0.08f), m, t, false);
            Caja("Marco puerta", new Vector3(x + 0.53f, 1.2f, 10.27f), new Vector3(0.06f, 2.4f, 0.08f), m, t, false);
            Caja("Marco puerta", new Vector3(x, 2.43f, 10.27f), new Vector3(1.12f, 0.06f, 0.08f), m, t, false);
            // Adentro, un letrero igual (por si entras y dudas)
            Monito(t, new Vector3(dama ? 15.2f : 25.85f, 2.2f, 14.6f), dama ? Vector3.right : Vector3.left, dama, m);
        }
        Caja("Piso damas", new Vector3(17.75f, 0.045f, 13.2f), new Vector3(5.4f, 0.01f, 5.5f), Mat("Piso damas", new Color(1f, 0.75f, 0.85f), contorno: 0), t, false);
        Caja("Piso caballeros", new Vector3(23.25f, 0.045f, 13.2f), new Vector3(5.4f, 0.01f, 5.5f), Mat("Piso caballeros", new Color(0.65f, 0.8f, 1f), contorno: 0), t, false);
        // En el comedor: "BAÑOS" con flecha, junto a la entrada del pasillo
        Caja("Placa baños comedor", new Vector3(14.87f, 2.75f, 9.3f), new Vector3(0.04f, 0.5f, 1.6f), placa, t, false);
        Rotulo(t, "BAÑOS", new Vector3(14.84f, 2.75f, 9.3f), Vector3.left, 0.022f, new Color(1f, 0.85f, 0.4f));
        // (Las dos figuritas que colgaban aquí, en la entrada del pasillo, se quitaron: estorbaban y se veían flotando)

        var blanco = Mat("Porcelana", new Color(0.97f, 0.97f, 1f));
        var negro = Mat("Asiento WC", new Color(0.2f, 0.2f, 0.25f));
        var cromo = Mat("Cromo", new Color(0.85f, 0.85f, 0.9f), emision: 0.2f);
        for (int i = 0; i < Lugares.Inodoros.Length; i++)
        {
            var w = Lugares.Inodoros[i];
            Cilindro("Base WC", w + new Vector3(0, 0.18f, 0), 0.32f, 0.36f, blanco, t, true);
            Cilindro("Taza WC", w + new Vector3(0, 0.38f, -0.05f), 0.45f, 0.08f, blanco, t, false);
            Cilindro("Asiento WC", w + new Vector3(0, 0.43f, -0.05f), 0.44f, 0.03f, negro, t, false);
            Caja("Tanque WC", w + new Vector3(0, 0.65f, 0.27f), new Vector3(0.45f, 0.45f, 0.18f), blanco, t, false);
            Caja("Tapa WC", w + new Vector3(0, 0.66f, 0.15f), new Vector3(0.42f, 0.42f, 0.03f), negro, t, false);
            Cilindro("Palanca WC", w + new Vector3(-0.18f, 0.8f, 0.17f), 0.03f, 0.1f, cromo, t, false).transform.rotation = Quaternion.Euler(0, 0, 90);
            // Papel de baño
            Cilindro("Papel", w + new Vector3(0.5f, 0.6f, -0.1f), 0.13f, 0.11f, Mat("Papel baño", Color.white), t, false).transform.rotation = Quaternion.Euler(0, 0, 90);
            // Puerta del cubículo (abierta hacia afuera) y la pared del primer cubículo
            var colorCub = Mat(i < 3 ? "Cubiculo" : "Cubiculo H", i < 3 ? new Color(1f, 0.6f, 0.75f) : new Color(0.5f, 0.7f, 1f));
            Caja("Puerta cubiculo", new Vector3(w.x - 0.66f, 1.05f, 13.85f), new Vector3(0.03f, 1.6f, 0.7f), colorCub, t, false);
            Caja("Jaladera", new Vector3(w.x - 0.62f, 1.05f, 13.6f), new Vector3(0.04f, 0.15f, 0.04f), cromo, t, false);
            if (i == 0 || i == 3) Caja("Cubiculo", new Vector3(w.x - 0.7f, 1f, 15f), new Vector3(0.05f, 2f, 1.6f), colorCub, t);
        }
        // Lavabo del baño de hombres, espejo, secador, jabón y basura
        Caja("Lavabo H", new Vector3(21.6f, 0.8f, 10.75f), new Vector3(1.4f, 0.15f, 0.4f), blanco, t);
        Caja("Espejo H", new Vector3(21.6f, 1.6f, 10.47f), new Vector3(1.2f, 0.8f, 0.03f), Mat("Espejo", new Color(0.75f, 0.9f, 1f), emision: 0.3f, contorno: 0), t, false);
        Cilindro("Llave H", new Vector3(21.6f, 0.98f, 10.6f), 0.05f, 0.2f, cromo, t, false);
        Cilindro("Llave M", new Vector3(15.25f, 0.98f, 12.5f), 0.05f, 0.2f, cromo, t, false);
        foreach (var p in new[] { new Vector3(15.3f, 0.95f, 12.0f), new Vector3(21.1f, 0.95f, 10.7f) })
            Cilindro("Jabon", p, 0.07f, 0.15f, Mat("Jabon", new Color(1f, 0.6f, 0.8f)), t, false);
        Caja("Secador M", new Vector3(15.2f, 1.3f, 13.9f), new Vector3(0.15f, 0.3f, 0.35f), cromo, t, false);
        Caja("Secador H", new Vector3(25.85f, 1.3f, 11.2f), new Vector3(0.15f, 0.3f, 0.35f), cromo, t, false);
        foreach (var p in new[] { new Vector3(15.5f, 0.3f, 11.2f), new Vector3(20.9f, 0.3f, 11f) })
            Cilindro("Basurero baño", p, 0.35f, 0.6f, Mat("Basurero baño", new Color(0.7f, 0.7f, 0.75f)), t, false);
        // Que los lavabos parezcan lavabos: tarja hundida y un mueblecito abajo
        var tarja = Mat("Tarja", new Color(0.78f, 0.84f, 0.9f), contorno: 0);
        var mueble = Mat("Mueble lavabo", new Color(0.45f, 0.3f, 0.45f));
        foreach (var (c, ancho) in new[] { (new Vector3(15.4f, 0, 12.5f), false), (new Vector3(21.6f, 0, 10.75f), true) })
        {
            var tj = Cilindro("Tarja", c + new Vector3(0, 0.875f, 0), 0.34f, 0.03f, tarja, t, false);
            tj.transform.localScale = ancho ? new Vector3(0.5f, 0.015f, 0.3f) : new Vector3(0.3f, 0.015f, 0.5f);
            Caja("Mueble lavabo", c + new Vector3(0, 0.36f, 0), ancho ? new Vector3(1.3f, 0.72f, 0.36f) : new Vector3(0.36f, 0.72f, 1.3f), mueble, t);
            foreach (var d in new[] { -0.3f, 0.3f })
                Caja("Jaladera mueble", c + new Vector3(ancho ? d : 0.19f, 0.5f, ancho ? 0.19f : d), new Vector3(0.04f, 0.12f, 0.04f), cromo, t, false);
        }

        // Luz sobre cada espejo, toallas de papel, plantas y una banca en el pasillo para esperar
        var luzEspejo = Mat("Luz espejo", new Color(1f, 0.95f, 0.85f), emision: 2.2f, contorno: 0);
        Caja("Luz espejo M", new Vector3(15.12f, 2.08f, 12.5f), new Vector3(0.05f, 0.06f, 1.2f), luzEspejo, t, false);
        Caja("Luz espejo H", new Vector3(21.6f, 2.08f, 10.46f), new Vector3(1.2f, 0.06f, 0.05f), luzEspejo, t, false);
        var toallas = Mat("Toallas", new Color(0.92f, 0.92f, 0.95f));
        Caja("Toallas M", new Vector3(15.2f, 1.35f, 11.55f), new Vector3(0.14f, 0.35f, 0.3f), toallas, t, false);
        Caja("Toallas H", new Vector3(22.55f, 1.35f, 10.48f), new Vector3(0.3f, 0.35f, 0.14f), toallas, t, false);
        var maceta = Mat("Maceta baño", new Color(0.75f, 0.45f, 0.3f));
        var hojas = Mat("Hojas baño", new Color(0.3f, 0.65f, 0.35f));
        foreach (var p in Lugares.PlantasBano)
        {
            Cilindro("Maceta", p + Vector3.up * 0.22f, 0.38f, 0.44f, maceta, t);
            Esfera("Hojas", p + Vector3.up * 0.75f, 0.7f, hojas, t, false);
        }
        var b = Lugares.BancaPasillo;
        var madera = Mat("Banca", new Color(0.55f, 0.32f, 0.18f));
        Caja("Banca pasillo", b + new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.08f, 0.42f), madera, t);
        Caja("Respaldo banca", b + new Vector3(0, 0.75f, -0.19f), new Vector3(1.6f, 0.45f, 0.05f), madera, t, false);
        foreach (var lx in new[] { -0.7f, 0.7f })
            Caja("Pata banca", b + new Vector3(lx, 0.22f, 0), new Vector3(0.06f, 0.44f, 0.38f), Mat("Metal", new Color(0.18f, 0.16f, 0.22f)), t, false);

        // Señal de "piso mojado"
        var amarillo = Mat("Piso mojado", new Color(1f, 0.85f, 0.1f), emision: 0.3f);
        var senal = Caja("Piso mojado", new Vector3(19.5f, 0.35f, 11.4f), new Vector3(0.4f, 0.7f, 0.05f), amarillo, t, false);
        senal.transform.rotation = Quaternion.Euler(-12, 30, 0);
        // Corazón pintado en un cubículo y un aromatizante
        Caja("Grafiti", new Vector3(17.6f + 0.67f, 1.5f, 15f), new Vector3(0.01f, 0.25f, 0.3f), Mat("Grafiti", new Color(0.9f, 0.1f, 0.3f), emision: 0.4f), t, false);
        Cilindro("Aromatizante", new Vector3(20.3f, 2.2f, 12f), 0.12f, 0.2f, Mat("Aromatizante", new Color(0.6f, 1f, 0.7f)), t, false);
        // Lambrín de azulejo en las paredes
        var azul = Mat("Azulejo pared", new Color(0.75f, 0.9f, 1f), contorno: 0);
        Caja("Azulejo pared M", new Vector3(18f, 0.6f, 15.93f), new Vector3(5f, 1.2f, 0.03f), azul, t, false);
        Caja("Azulejo pared H", new Vector3(23.2f, 0.6f, 15.93f), new Vector3(5.2f, 1.2f, 0.03f), azul, t, false);
    }

    // ================= PARQUE =================
    static void DetallesParque(Transform t, Vector3 c)
    {
        // Camino de piedra en círculo (por ahí caminan los transeúntes) y pasto adentro
        Cilindro("Camino parque", c + new Vector3(0, 0.07f, 0), 15.5f, 0.02f, Mat("Camino piedra", new Color(0.72f, 0.66f, 0.6f), contorno: 0), t, false);
        Cilindro("Pasto centro", c + new Vector3(0, 0.08f, 0), 9.2f, 0.02f, Mat("Pasto centro", new Color(0.3f, 0.52f, 0.32f), contorno: 0), t, false);
        // Faroles del parque (solo brillan)
        var metal = Mat("Metal", new Color(0.18f, 0.16f, 0.22f));
        var foco = Mat("Foco", new Color(1f, 0.85f, 0.55f), emision: 3f, contorno: 0);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2 + 0.3f;
            var p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 8.1f;
            Cilindro("Farol parque", p + Vector3.up * 1.5f, 0.1f, 3f, metal, t);
            Esfera("Foco parque", p + Vector3.up * 3.1f, 0.35f, foco, t, false);
        }
        // Jardineras con flores
        var tierra = Mat("Tierra", new Color(0.35f, 0.22f, 0.15f));
        var flores = new[] { new Color(1f, 0.3f, 0.5f), new Color(1f, 0.85f, 0.2f), new Color(0.6f, 0.4f, 1f), new Color(1f, 1f, 1f) };
        foreach (var d in new[] { new Vector3(-8.5f, 0, -8.5f), new Vector3(8.5f, 0, 8.5f), new Vector3(8.5f, 0, -8.5f) })
        {
            Caja("Jardinera", c + d + Vector3.up * 0.2f, new Vector3(2f, 0.4f, 2f), tierra, t);
            for (int i = 0; i < 9; i++)
                Esfera("Flor jardinera", c + d + new Vector3((i % 3 - 1) * 0.55f, 0.5f, (i / 3 - 1) * 0.55f), 0.28f, Mat("Flor " + i % 4, flores[i % 4], emision: 0.2f), t, false);
        }
        // Columpios
        var rojo = Mat("Juegos rojo", new Color(0.9f, 0.2f, 0.2f));
        var azul = Mat("Juegos azul", new Color(0.2f, 0.5f, 0.95f));
        var col = c + new Vector3(6.5f, 0, -5.5f);
        foreach (var x in new[] { -1.4f, 1.4f })
        {
            Cilindro("Poste columpio", col + new Vector3(x, 1.1f, -0.5f), 0.1f, 2.3f, rojo, t).transform.rotation = Quaternion.Euler(-12, 0, 0);
            Cilindro("Poste columpio", col + new Vector3(x, 1.1f, 0.5f), 0.1f, 2.3f, rojo, t).transform.rotation = Quaternion.Euler(12, 0, 0);
        }
        Cilindro("Barra columpio", col + new Vector3(0, 2.2f, 0), 0.1f, 2.9f, rojo, t, false).transform.rotation = Quaternion.Euler(0, 0, 90);
        foreach (var x in new[] { -0.6f, 0.6f })
        {
            Cilindro("Cadena", col + new Vector3(x - 0.2f, 1.45f, 0), 0.02f, 1.5f, metal, t, false);
            Cilindro("Cadena", col + new Vector3(x + 0.2f, 1.45f, 0), 0.02f, 1.5f, metal, t, false);
            Caja("Asiento columpio", col + new Vector3(x, 0.7f, 0), new Vector3(0.5f, 0.05f, 0.25f), azul, t, false);
        }
        // Resbaladilla
        var res = c + new Vector3(-6.5f, 0, -5.5f);
        Caja("Torre resbaladilla", res + new Vector3(0, 0.75f, 0), new Vector3(1f, 1.5f, 1f), azul, t);
        var rampa = Caja("Resbaladilla", res + new Vector3(1.3f, 0.75f, 0), new Vector3(2.2f, 0.06f, 0.7f), Mat("Juegos amarillo", new Color(1f, 0.8f, 0.15f)), t, false);
        rampa.transform.rotation = Quaternion.Euler(0, 0, -35);
        // Carrito de elotes con su vendedor
        var carro = c + new Vector3(4.5f, 0, 7.8f);
        Caja("Carrito elotes", carro + new Vector3(0, 0.7f, 0), new Vector3(1.4f, 0.6f, 0.8f), Mat("Carrito", new Color(0.95f, 0.95f, 0.9f)), t);
        Cilindro("Sombrilla", carro + new Vector3(0, 2.1f, 0), 2f, 0.08f, Mat("Sombrilla", new Color(1f, 0.5f, 0.1f)), t, false);
        Cilindro("Palo sombrilla", carro + new Vector3(0, 1.4f, 0), 0.05f, 1.4f, metal, t, false);
        foreach (var x in new[] { -0.45f, 0.45f })
            Cilindro("Rueda carrito", carro + new Vector3(x, 0.25f, 0.42f), 0.45f, 0.06f, Mat("Llanta", new Color(0.08f, 0.08f, 0.1f)), t, false).transform.rotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < 3; i++)
            Cilindro("Elote", carro + new Vector3(-0.3f + i * 0.3f, 1.1f, 0), 0.1f, 0.25f, Mat("Elote", new Color(1f, 0.85f, 0.25f)), t, false);
        var elotero = Munecos.Construir(t, "Elotero", Persona("feliz", Peinado.Gorra, Prenda.Playera, 0.4f, Accesorio.Bigote));
        elotero.raiz.SetPositionAndRotation(carro + new Vector3(0, 0, 0.8f), Quaternion.LookRotation(Vector3.back));
        Vida(elotero);
        // Palomas
        var gris = Mat("Paloma", new Color(0.6f, 0.62f, 0.7f));
        for (int i = 0; i < 7; i++)
        {
            var p = c + new Vector3(-1.5f + (i % 4) * 0.5f, 0.15f, 3.6f + (i / 4) * 0.4f);
            Esfera("Paloma", p, 0.22f, gris, t, false).transform.localScale = new Vector3(0.16f, 0.14f, 0.24f);
            Esfera("Cabeza paloma", p + new Vector3(0, 0.1f, 0.1f), 0.1f, gris, t, false);
        }
        // Botes de basura
        foreach (var d in new[] { new Vector3(-4.2f, 0, 1.5f), new Vector3(4.2f, 0, -1.5f) })
            Cilindro("Bote parque", c + d + Vector3.up * 0.4f, 0.45f, 0.8f, Mat("Bote", new Color(0.2f, 0.45f, 0.3f)), t);
    }

    // ================= BARRIO =================
    static void DetallesBarrio(Transform t)
    {
        var rojo = Mat("Hidrante", new Color(0.9f, 0.15f, 0.15f));
        foreach (var p in new[] { new Vector3(4f, 0, -0.3f), new Vector3(-12f, 0, -8.8f), new Vector3(29.7f, 0, -27f) })
        {
            Cilindro("Hidrante", p + Vector3.up * 0.3f, 0.25f, 0.6f, rojo, t);
            Esfera("Tapa hidrante", p + Vector3.up * 0.62f, 0.25f, rojo, t, false);
        }
        // Buzón y botes de basura en las banquetas
        Caja("Buzon", new Vector3(17f, 0.55f, -0.3f), new Vector3(0.5f, 1.1f, 0.4f), Mat("Buzon", new Color(0.2f, 0.4f, 0.85f)), t);
        foreach (var p in new[] { new Vector3(-3f, 0, -0.3f), new Vector3(25f, 0, -0.3f), new Vector3(5f, 0, -8.9f), new Vector3(29.7f, 0, -12f) })
            Cilindro("Bote calle", p + Vector3.up * 0.4f, 0.45f, 0.8f, Mat("Bote", new Color(0.2f, 0.45f, 0.3f)), t);
        // Parada de camión
        var parada = new Vector3(-7f, 0, -9.0f);
        var vidrio = Mat("Vidrio parada", new Color(0.6f, 0.85f, 1f, 0.3f), transparente: true);
        Caja("Techo parada", parada + new Vector3(0, 2.4f, -0.2f), new Vector3(3f, 0.1f, 1.2f), Mat("Techo parada", new Color(0.3f, 0.6f, 0.4f)), t, false);
        Caja("Vidrio parada", parada + new Vector3(0, 1.3f, -0.75f), new Vector3(3f, 2f, 0.04f), vidrio, t, false);
        Caja("Banca parada", parada + new Vector3(0, 0.45f, -0.5f), new Vector3(2.4f, 0.08f, 0.4f), Mat("Banca", new Color(0.55f, 0.32f, 0.18f)), t);
        Caja("Anuncio parada", parada + new Vector3(1.45f, 1.3f, -0.3f), new Vector3(0.05f, 1.6f, 0.9f), Mat("Anuncio", new Color(1f, 0.6f, 0.8f), emision: 1.2f), t, false);
        var espera = Munecos.Construir(t, "Esperando el camion", Persona("aburrido", Peinado.Bob, Prenda.Chamarra, 0.7f), Pose.Sentado);
        espera.raiz.SetPositionAndRotation(parada + new Vector3(-0.5f, 0.1f, -0.45f), Quaternion.LookRotation(Vector3.forward));
        Vida(espera);
        // Coches en las cocheras de las casas
        Coche(t, new Vector3(-8f, 0, -17.6f), new Color(0.85f, 0.2f, 0.25f), 0f);
        Coche(t, new Vector3(-8f, 0, -24f), new Color(0.3f, 0.8f, 0.6f), 180f);
        // Conos y un bache con su cono
        var naranja = Mat("Cono", new Color(1f, 0.5f, 0.1f), emision: 0.3f);
        foreach (var p in new[] { new Vector3(33f, 0, -36.5f), new Vector3(33.8f, 0, -37.2f) })
            Cilindro("Cono", p + Vector3.up * 0.3f, 0.3f, 0.6f, naranja, t, false);
        Cilindro("Bache", new Vector3(34.5f, 0.035f, -37f), 1f, 0.01f, Mat("Bache", new Color(0.1f, 0.1f, 0.12f), contorno: 0), t, false);
        // Antenas y tinacos en los techos de las casas
        var tinaco = Mat("Tinaco", new Color(0.15f, 0.15f, 0.18f));
        foreach (var p in new[] { new Vector3(-10f, 0, -12.5f), new Vector3(-3f, 0, -28.5f), new Vector3(-9f, 0, 3.5f) })
            Cilindro("Tinaco", p + new Vector3(1.2f, 4.9f, 0), 0.8f, 0.9f, tinaco, t, false);
    }
}
