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
                Cilindro("Cable lampara", new Vector3(x, 3.22f, z), 0.015f, 0.56f, metal, t, false);
                Cilindro("Florón", new Vector3(x, 3.48f, z), 0.12f, 0.03f, metal, t, false);
                var campana = Esfera("Campana lampara", new Vector3(x, 2.88f, z), 1f, Mat("Campana lampara", new Color(0.12f, 0.32f, 0.26f)), t, false);
                campana.transform.localScale = new Vector3(0.46f, 0.26f, 0.46f);
                Esfera("Foco lampara", new Vector3(x, 2.77f, z), 0.15f, pantalla, t, false);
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
        // (los cuadros ahora son modelos: ver CuadrosComedor en ConstructorZonas)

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
            Cilindro("Grifo", new Vector3(8.4f + i * 0.3f, 1.3f, 14.3f), 0.05f, 0.4f, cromo, t, false);
            Esfera("Palanca", new Vector3(8.4f + i * 0.3f, 1.55f, 14.3f), 0.08f, Mat("Palanca " + i, colores[i]), t, false);
        }
        Caja("Caja registradora", new Vector3(12.9f, 1.25f, 14.25f), new Vector3(0.45f, 0.3f, 0.4f), Mat("Registradora", new Color(0.3f, 0.3f, 0.35f)), t, false);
        Caja("Pantallita", new Vector3(12.9f, 1.47f, 14.15f), new Vector3(0.3f, 0.12f, 0.03f), Mat("Pantallita", new Color(0.3f, 1f, 0.5f), emision: 1.5f), t, false);
        for (int i = 0; i < 6; i++)
            Cilindro("Vaso", new Vector3(10.6f + i * 0.17f, 1.17f, 14.4f), 0.08f, 0.13f, Mat("Vaso", new Color(0.8f, 0.95f, 1f), emision: 0.2f), t, false);
    }

    // ================= COCINA =================
    static void DetallesCocina(Transform t)
    {
        var acero = Mat("Acero", new Color(0.72f, 0.78f, 0.82f));
        var oscuro = Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f));
        // Comandas colgadas en el pase
        Caja("Riel comandas", new Vector3(15.35f, 1.95f, 6.05f), new Vector3(0.04f, 0.03f, 1.4f), acero, t, false);
        for (int i = 0; i < 4; i++)
            Caja("Comanda", new Vector3(15.37f, 1.82f, 5.55f + i * 0.33f), new Vector3(0.01f, 0.22f, 0.12f), Mat("Comanda", new Color(1f, 1f, 0.92f), emision: 0.2f), t, false);
        // Bote de basura, trapeador y cubeta
        Cilindro("Bote basura", new Vector3(25.5f, 0.4f, 7.55f), 0.5f, 0.8f, Mat("Bote", new Color(0.2f, 0.45f, 0.3f)), t);
        LimpiezaCocina(t, new Vector3(24.3f, 0, 0.5f));
        // Pizarrón con los pedidos y un reloj
        Caja("Pizarron cocina", new Vector3(21.6f, 2.35f, 7.95f), new Vector3(1.2f, 0.8f, 0.04f), Mat("Pizarron", new Color(0.12f, 0.2f, 0.15f)), t, false);
        Cilindro("Reloj cocina", new Vector3(19f, 2.8f, 7.97f), 0.45f, 0.03f, Mat("Reloj", Color.white), t, false).transform.rotation = Quaternion.Euler(90, 0, 0);
    }

    // Cubeta de trapeador con ruedas y exprimidor, trapeador con mechones y una escoba recargada en la pared
    static void LimpiezaCocina(Transform padre, Vector3 p)
    {
        var t = Grupo("Limpieza", padre);
        var amarillo = Mat("Cubeta", new Color(1f, 0.82f, 0.1f));
        var gris = Mat("Exprimidor", new Color(0.45f, 0.47f, 0.52f));
        var negro = Mat("Llanta", new Color(0.12f, 0.12f, 0.14f));
        var madera = Mat("Madera repisa", new Color(0.55f, 0.35f, 0.2f));
        var mecha = Mat("Mechas", new Color(0.88f, 0.86f, 0.8f));
        var paja = Mat("Paja escoba", new Color(0.86f, 0.68f, 0.32f));
        var rojo = Mat("Base escoba", new Color(0.8f, 0.15f, 0.2f));
        // Cubeta: cuerpo, borde y cuatro ruedas
        Caja("Cubeta", p + new Vector3(0, 0.22f, 0), new Vector3(0.52f, 0.32f, 0.36f), amarillo, t, true);
        Caja("Borde cubeta", p + new Vector3(0, 0.39f, 0), new Vector3(0.56f, 0.04f, 0.4f), amarillo, t, false);
        Caja("Agua cubeta", p + new Vector3(0.08f, 0.36f, 0), new Vector3(0.3f, 0.01f, 0.3f), Mat("Agua sucia", new Color(0.45f, 0.55f, 0.5f), contorno: 0), t, false);
        foreach (var dx in new[] { -0.22f, 0.22f })
            foreach (var dz in new[] { -0.14f, 0.14f })
                Esfera("Rueda", p + new Vector3(dx, 0.04f, dz), 0.08f, negro, t, false);
        // Exprimidor en un lado
        Caja("Exprimidor", p + new Vector3(-0.17f, 0.5f, 0), new Vector3(0.18f, 0.2f, 0.34f), gris, t, false);
        Caja("Palanca exprimidor", p + new Vector3(-0.12f, 0.75f, 0.15f), new Vector3(0.03f, 0.5f, 0.03f), gris, t, false).transform.rotation = Quaternion.Euler(0, 0, -20);
        // Trapeador: palo inclinado y mechones que caen dentro de la cubeta
        var baseMecha = p + new Vector3(0.1f, 0.38f, 0);
        var palo = Cilindro("Palo trapeador", baseMecha + new Vector3(0.13f, 0.7f, 0), 0.035f, 1.42f, madera, t, false);
        palo.transform.rotation = Quaternion.Euler(0, 0, 10.5f);
        for (int i = 0; i < 14; i++)
        {
            float a = i * Mathf.PI * 2f / 14f;
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var m = Cilindro("Mechon", baseMecha + dir * 0.05f - Vector3.up * 0.05f, 0.03f, 0.2f, mecha, t, false);
            m.transform.rotation = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 2f + dir).normalized);
        }
        // Escoba recargada en la pared de atrás (z = 0.1)
        var e = p + new Vector3(-0.6f, 0, -0.25f);
        var palo2 = Cilindro("Palo escoba", e + new Vector3(0, 0.82f, 0.045f), 0.03f, 1.3f, madera, t, false);
        palo2.transform.rotation = Quaternion.Euler(-15f, 0, 0);
        Caja("Base escoba", e + new Vector3(0, 0.2f, 0.21f), new Vector3(0.32f, 0.06f, 0.06f), rojo, t, false);
        var cerdas = Caja("Cerdas escoba", e + new Vector3(0, 0.09f, 0.22f), new Vector3(0.36f, 0.16f, 0.05f), paja, t, false);
        // Las cerdas se abren un poco hacia abajo
        foreach (var lado in new[] { -1f, 1f })
        {
            var c = Caja("Cerdas orilla", e + new Vector3(lado * 0.17f, 0.08f, 0.22f), new Vector3(0.05f, 0.15f, 0.05f), paja, t, false);
            c.transform.rotation = Quaternion.Euler(0, 0, lado * 12f);
        }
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
            // Letrero: solo la figurita, en una placa redonda justo arriba de la puerta
            Cilindro("Placa letrero", new Vector3(x, 2.86f, 10.28f), 0.62f, 0.03f, placa, t, false).transform.rotation = Quaternion.Euler(90, 0, 0);
            Cilindro("Aro letrero", new Vector3(x, 2.86f, 10.29f), 0.68f, 0.01f, m, t, false).transform.rotation = Quaternion.Euler(90, 0, 0);
            Monito(t, new Vector3(x, 2.84f, 10.255f), Vector3.back, dama, m);
            // Marco de la puerta de color
            Caja("Marco puerta", new Vector3(x - 0.53f, 1.2f, 10.27f), new Vector3(0.06f, 2.4f, 0.08f), m, t, false);
            Caja("Marco puerta", new Vector3(x + 0.53f, 1.2f, 10.27f), new Vector3(0.06f, 2.4f, 0.08f), m, t, false);
            Caja("Marco puerta", new Vector3(x, 2.43f, 10.27f), new Vector3(1.12f, 0.06f, 0.08f), m, t, false);
            // Adentro, un letrero igual (por si entras y dudas)
            Monito(t, new Vector3(dama ? 15.115f : 25.885f, 2.2f, 14.6f), dama ? Vector3.right : Vector3.left, dama, m);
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
            // Puerta del cubículo (abierta hacia afuera) y la pared del primer cubículo
            var colorCub = Mat(i < 3 ? "Cubiculo" : "Cubiculo H", i < 3 ? new Color(1f, 0.6f, 0.75f) : new Color(0.5f, 0.7f, 1f));
            if (i == 0 || i == 3) Caja("Cubiculo", new Vector3(w.x - 0.7f, 1f, 15f), new Vector3(0.05f, 2f, 1.6f), colorCub, t);
        }
        // Luz sobre cada espejo, toallas de papel, plantas y una banca en el pasillo para esperar
        var luzEspejo = Mat("Luz espejo", new Color(1f, 0.95f, 0.85f), emision: 2.2f, contorno: 0);
        Caja("Luz espejo M", new Vector3(15.12f, 2.08f, 12.5f), new Vector3(0.05f, 0.06f, 1.2f), luzEspejo, t, false);
        Caja("Luz espejo H", new Vector3(21.6f, 2.08f, 10.46f), new Vector3(1.2f, 0.06f, 0.05f), luzEspejo, t, false);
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
        Caja("Grafiti", new Vector3(18.25f + 0.67f, 1.5f, 15f), new Vector3(0.01f, 0.25f, 0.3f), Mat("Grafiti", new Color(0.9f, 0.1f, 0.3f), emision: 0.4f), t, false);
        Caja("Base aromatizante", new Vector3(20.385f, 2.2f, 12f), new Vector3(0.03f, 0.26f, 0.16f), Mat("Placa baño", Color.black), t, false);
        Cilindro("Aromatizante", new Vector3(20.315f, 2.2f, 12f), 0.11f, 0.2f, Mat("Aromatizante", new Color(0.6f, 1f, 0.7f)), t, false);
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
        // Carrito de elotes con su vendedor
        var carro = c + new Vector3(4.5f, 0, 7.8f);
        var metal = Mat("Metal", new Color(0.18f, 0.16f, 0.22f));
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
    }

    // ================= BARRIO =================
    static void DetallesBarrio(Transform t)
    {
        // Buzón y botes de basura en las banquetas
        Caja("Buzon", new Vector3(17f, 0.55f, -0.3f), new Vector3(0.5f, 1.1f, 0.4f), Mat("Buzon", new Color(0.2f, 0.4f, 0.85f)), t);
        // Parada de camión
        var parada = new Vector3(-7f, 0, -10.65f);   // del lado de los edificios (antes quedaba sobre la calle)
        var vidrio = Mat("Vidrio parada", new Color(0.6f, 0.85f, 1f, 0.3f), transparente: true);
        Caja("Techo parada", parada + new Vector3(0, 2.4f, -0.2f), new Vector3(3f, 0.1f, 1.2f), Mat("Techo parada", new Color(0.3f, 0.6f, 0.4f)), t, false);
        Caja("Vidrio parada", parada + new Vector3(0, 1.3f, -0.75f), new Vector3(3f, 2f, 0.04f), vidrio, t, false);
        Caja("Banca parada", parada + new Vector3(0, 0.45f, -0.5f), new Vector3(2.4f, 0.08f, 0.4f), Mat("Banca", new Color(0.55f, 0.32f, 0.18f)), t);
        Caja("Anuncio parada", parada + new Vector3(1.45f, 1.3f, -0.3f), new Vector3(0.05f, 1.6f, 0.9f), Mat("Anuncio", new Color(1f, 0.6f, 0.8f), emision: 1.2f), t, false);
        var espera = Munecos.Construir(t, "Esperando el camion", Persona("aburrido", Peinado.Bob, Prenda.Chamarra, 0.7f), Pose.Sentado);
        espera.raiz.SetPositionAndRotation(parada + new Vector3(-0.5f, 0.1f, -0.45f), Quaternion.LookRotation(Vector3.forward));
        Vida(espera);
        // Coches en las cocheras de las casas
        CocheModelo(t, new Vector3(-8f, 0, -17.6f), 0f, 0);
        CocheModelo(t, new Vector3(-8f, 0, -24f), 180f, 2);
        // (los dos conos naranjas que estaban a media calle se quitaron)
        EsquinasLlenas(t);
    }
}
