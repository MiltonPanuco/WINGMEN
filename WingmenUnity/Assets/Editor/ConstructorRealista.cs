// Muebles y acabados con más detalle: sillas de madera con respaldo, mesas con mantel que cae y pedestal,
// bancos de barra, plantas con hojas, cortinas y marcos en la ventana, vigas en el techo, apliques en las
// paredes, la cabina del DJ, la caja de fusibles y campanas de cocina de verdad.
using UnityEngine;

public static partial class ConstructorEscena
{
    // ---- Silla de madera con cojín y respaldo de barrotes. 'frente' = hacia donde mira quien se sienta.
    static void Silla(Transform t, Vector3 pos, Vector3 frente, Material madera, Material cojin, float altoAsiento = 0.48f)
    {
        var g = Grupo("Silla", t);
        g.position = pos;
        g.rotation = Quaternion.LookRotation(frente);
        // Colisión simple (invisible)
        var col = Caja("Colision silla", pos + Vector3.up * 0.25f, new Vector3(0.46f, 0.5f, 0.46f), madera, g);
        col.GetComponent<Renderer>().enabled = false;

        Vector3 L(float x, float y, float z) => g.TransformPoint(new Vector3(x, y, z));
        foreach (var (x, z) in new[] { (-0.19f, -0.19f), (0.19f, -0.19f), (-0.19f, 0.19f), (0.19f, 0.19f) })
            Cilindro("Pata", L(x, altoAsiento / 2, z), 0.045f, altoAsiento, madera, g, false);
        var asiento = Caja("Asiento", L(0, altoAsiento, 0), new Vector3(0.46f, 0.05f, 0.46f), madera, g, false);
        asiento.transform.rotation = g.rotation;
        var c = Caja("Cojin", L(0, altoAsiento + 0.04f, 0.01f), new Vector3(0.41f, 0.05f, 0.4f), cojin, g, false);
        c.transform.rotation = g.rotation;
        // Respaldo atrás (en -z local)
        foreach (var x in new[] { -0.19f, 0.19f })
            Cilindro("Poste respaldo", L(x, altoAsiento + 0.27f, -0.2f), 0.05f, 0.54f, madera, g, false);
        var barra = Caja("Barra respaldo", L(0, altoAsiento + 0.5f, -0.2f), new Vector3(0.44f, 0.09f, 0.04f), madera, g, false);
        barra.transform.rotation = g.rotation;
        for (int i = -1; i <= 1; i++)
            Cilindro("Barrote", L(i * 0.1f, altoAsiento + 0.26f, -0.2f), 0.025f, 0.44f, madera, g, false);
    }

    // ---- Mesa redonda: pedestal, base, cubierta y mantel que cae; el cubierto de cada lado.
    static void MesaRealista(Transform t, Vector3 c, float diametro, Material mantel, Material madera, Material cojin, bool sillas, bool cubiertos)
    {
        var g = Grupo("Mesa", t);
        var col = Cilindro("Colision mesa", c + new Vector3(0, 0.37f, 0), diametro, 0.74f, mantel, g);
        col.GetComponent<Renderer>().enabled = false;
        var hierro = Mat("Hierro mesa", new Color(0.13f, 0.12f, 0.14f));
        Cilindro("Base mesa", c + new Vector3(0, 0.03f, 0), diametro * 0.5f, 0.05f, hierro, g, false);
        Cilindro("Pedestal", c + new Vector3(0, 0.36f, 0), 0.1f, 0.7f, hierro, g, false);
        Cilindro("Cubierta", c + new Vector3(0, 0.735f, 0), diametro, 0.03f, mantel, g, false);
        Cilindro("Caida mantel", c + new Vector3(0, 0.6f, 0), diametro + 0.03f, 0.28f, mantel, g, false);
        if (sillas)
            foreach (var lado in new[] { -1f, 1f })
                Silla(g, c + new Vector3(lado * Lugares.SeparacionSillas, 0, 0), new Vector3(-lado, 0, 0), madera, cojin);
        if (!cubiertos) return;
        var plato = Mat("Plato", new Color(1f, 0.97f, 0.92f));
        var cubierto = Mat("Cubierto", new Color(0.82f, 0.84f, 0.88f), emision: 0.15f);
        var copa = Mat("Copa vidrio", new Color(0.8f, 0.93f, 1f, 0.45f), transparente: true);
        foreach (var lado in new[] { -1f, 1f })
        {
            var p = c + new Vector3(lado * diametro * 0.3f, 0.755f, 0);
            Cilindro("Plato base", p, 0.3f, 0.015f, plato, g, false);
            Caja("Tenedor", p + new Vector3(0, 0.005f, -0.2f), new Vector3(0.18f, 0.006f, 0.02f), cubierto, g, false);
            Caja("Cuchillo", p + new Vector3(0, 0.005f, 0.2f), new Vector3(0.2f, 0.006f, 0.02f), cubierto, g, false);
            Cilindro("Copa", p + new Vector3(-lado * 0.05f, 0.09f, 0.3f), 0.07f, 0.12f, copa, g, false);
            Cilindro("Tallo copa", p + new Vector3(-lado * 0.05f, 0.03f, 0.3f), 0.015f, 0.06f, cubierto, g, false);
        }
    }

    // ---- Banco de barra: poste, aro para los pies y asiento acojinado
    static void BancoBarra(Transform t, Vector3 b, Material cojin)
    {
        var g = Grupo("Banco", t);
        var cromo = Mat("Cromo", new Color(0.85f, 0.85f, 0.9f), emision: 0.2f);
        var col = Cilindro("Colision banco", b + new Vector3(0, 0.35f, 0), 0.4f, 0.7f, cromo, g);
        col.GetComponent<Renderer>().enabled = false;
        Cilindro("Base banco", b + new Vector3(0, 0.02f, 0), 0.42f, 0.04f, cromo, g, false);
        Cilindro("Poste banco", b + new Vector3(0, 0.35f, 0), 0.07f, 0.66f, cromo, g, false);
        Cilindro("Aro pies", b + new Vector3(0, 0.3f, 0), 0.36f, 0.025f, cromo, g, false);
        Cilindro("Asiento banco", b + new Vector3(0, 0.69f, 0), 0.44f, 0.08f, cojin, g, false);
    }

    // ---- Planta en maceta con hojas (no una bola)
    static void Planta(Transform t, Vector3 p, float tam, Material maceta, Material hoja, Material hoja2)
    {
        var g = Grupo("Planta", t);
        Cilindro("Maceta", p + Vector3.up * 0.25f * tam, 0.42f * tam, 0.5f * tam, maceta, g);
        Cilindro("Borde maceta", p + Vector3.up * 0.5f * tam, 0.47f * tam, 0.06f * tam, maceta, g, false);
        Cilindro("Tierra", p + Vector3.up * 0.52f * tam, 0.38f * tam, 0.02f, Mat("Tierra", new Color(0.25f, 0.16f, 0.1f), contorno: 0), g, false);
        var r = new System.Random((int)(p.x * 100 + p.z * 7));
        for (int i = 0; i < 9; i++)
        {
            float ang = i * 40f + (float)r.NextDouble() * 20f;
            float alto = (0.75f + (float)r.NextDouble() * 0.6f) * tam;
            var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
            var h = Esfera("Hoja", p + Vector3.up * alto + dir * 0.18f * tam, 1f, i % 2 == 0 ? hoja : hoja2, g, false);
            h.transform.localScale = new Vector3(0.14f, 0.5f, 0.05f) * tam;
            h.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(35f + (float)r.NextDouble() * 20f, 0, 0);
            Cilindro("Tallo", p + Vector3.up * (0.5f * tam + (alto - 0.5f * tam) / 2), 0.02f, alto - 0.5f * tam, hoja2, g, false);
        }
    }

    // ================= ACABADOS DEL COMEDOR =================
    static void ComedorRealista(Transform raiz)
    {
        var t = Grupo("Acabados comedor", raiz);
        float C = Lugares.AnchoComedor, Z = Lugares.FondoEdificio;
        var madera = Mat("Madera oscura", new Color(0.32f, 0.17f, 0.1f));
        var moldura = Mat("Moldura", new Color(0.95f, 0.9f, 0.8f));

        // Vigas de madera en el techo y moldura donde la pared toca el techo
        foreach (var z in new[] { 1.6f, 5.75f, 10.25f, 14.3f })
            Caja("Viga", new Vector3(C / 2, AltoMuro - 0.08f, z), new Vector3(C - 0.3f, 0.16f, 0.22f), madera, t, false);
        Caja("Moldura techo oeste", new Vector3(0.18f, AltoMuro - 0.06f, Z / 2), new Vector3(0.1f, 0.12f, Z - 0.3f), moldura, t, false);
        Caja("Moldura techo norte", new Vector3(C / 2, AltoMuro - 0.06f, Z - 0.18f), new Vector3(C - 0.3f, 0.12f, 0.1f), moldura, t, false);
        // Remate de madera sobre el lambrín
        Caja("Remate lambrin oeste", new Vector3(0.18f, 1.02f, Z / 2), new Vector3(0.08f, 0.05f, Z - 0.2f), madera, t, false);
        Caja("Remate lambrin norte", new Vector3(C / 2, 1.02f, Z - 0.18f), new Vector3(C - 0.2f, 0.05f, 0.08f), madera, t, false);
        Caja("Remate lambrin sur", new Vector3(6.2f, 1.02f, 0.16f), new Vector3(10.4f, 0.05f, 0.08f), madera, t, false);

        // La ventana a la calle: marco, parteluces, alféizar y cortinas recogidas
        var marco = Mat("Marco ventana", new Color(0.2f, 0.12f, 0.1f));
        Caja("Alfeizar", new Vector3(6.2f, 1.0f, 0.2f), new Vector3(10.6f, 0.06f, 0.3f), madera, t, false);
        Caja("Dintel", new Vector3(6.2f, 2.42f, 0.14f), new Vector3(10.6f, 0.08f, 0.12f), marco, t, false);
        for (float x = 1f; x <= 11.41f; x += 10.4f / 4f)
            Caja("Parteluz", new Vector3(x, 1.7f, 0.06f), new Vector3(0.07f, 1.4f, 0.1f), marco, t, false);
        var tela = Mat("Cortina", new Color(0.62f, 0.1f, 0.2f));
        var tela2 = Mat("Cortina sombra", new Color(0.5f, 0.07f, 0.16f));
        foreach (var x0 in new[] { 0.9f, 11.0f })
            for (int i = 0; i < 4; i++)
                Cilindro("Pliegue cortina", new Vector3(x0 + i * 0.13f, 1.75f, 0.28f), 0.14f, 2.9f, i % 2 == 0 ? tela : tela2, t, false);
        Caja("Cenefa", new Vector3(6.2f, 3.15f, 0.3f), new Vector3(10.9f, 0.32f, 0.08f), tela, t, false);
        Cilindro("Cortinero", new Vector3(6.2f, 3.0f, 0.3f), 0.04f, 11f, Mat("Laton", new Color(0.85f, 0.65f, 0.25f), emision: 0.2f), t, false)
            .transform.rotation = Quaternion.Euler(0, 0, 90);

        // Apliques de pared (solo brillan; las luces de verdad cuestan)
        var laton = Mat("Laton", new Color(0.85f, 0.65f, 0.25f), emision: 0.2f);
        var tulipa = Mat("Tulipa", new Color(1f, 0.82f, 0.55f), emision: 2.2f);
        foreach (var z in new[] { 3.3f, 6.6f, 11.0f })
        {
            Caja("Placa aplique", new Vector3(0.17f, 1.95f, z), new Vector3(0.04f, 0.22f, 0.12f), laton, t, false);
            Cilindro("Brazo aplique", new Vector3(0.27f, 2.0f, z), 0.03f, 0.2f, laton, t, false).transform.rotation = Quaternion.Euler(0, 0, 90);
            Cilindro("Tulipa", new Vector3(0.36f, 2.1f, z), 0.16f, 0.2f, tulipa, t, false);
        }

        // Barra: frente de madera con paneles y zócalo, y bancos de verdad
        var barra = Mat("Barra", new Color(0.45f, 0.24f, 0.16f));
        Caja("Cubierta barra", new Vector3(10.4f, 1.12f, 14.15f), new Vector3(7f, 0.06f, 0.95f), madera, t, false);
        for (float x = 7.5f; x < 13.4f; x += 0.97f)
            Caja("Panel barra", new Vector3(x + 0.45f, 0.55f, 13.79f), new Vector3(0.8f, 0.7f, 0.03f), Mat("Panel barra", new Color(0.52f, 0.3f, 0.2f)), t, false);
        Caja("Zoclo barra", new Vector3(10.4f, 0.06f, 13.78f), new Vector3(6.8f, 0.12f, 0.05f), madera, t, false);
        var cojin = Mat("Cojin banco", new Color(0.9f, 0.25f, 0.35f));
        foreach (var b in Lugares.Bancos) BancoBarra(t, b, cojin);

        CabinaDJ(t);
        CajaFusibles(t);
    }

    // ================= LA CABINA DEL DJ =================
    static void CabinaDJ(Transform t)
    {
        // Tarima en la esquina del fondo; el DJ se para atrás de la consola viendo al público (-z)
        var g = Grupo("Cabina DJ", t);
        var dj = Lugares.CabinaDJ;                       // donde se para el DJ (sobre la tarima)
        var negro = Mat("Negro mate", new Color(0.08f, 0.08f, 0.1f));
        var morado = Mat("Neon morado", new Color(0.65f, 0.25f, 1f), emision: 3f, contorno: 0);
        var rosa = Mat("Letrero DJ", new Color(1f, 0.3f, 0.7f), emision: 2.2f, contorno: 0);
        var gris = Mat("Gris tornamesa", new Color(0.3f, 0.3f, 0.34f));
        var cromo = Mat("Cromo", new Color(0.85f, 0.85f, 0.9f), emision: 0.2f);
        float x0 = dj.x, h = 0.2f;
        // Tarima con orilla de neón
        Caja("Tarima DJ", new Vector3(x0, h / 2, 14.9f), new Vector3(3.0f, h, 2.0f), Mat("Tarima", new Color(0.18f, 0.12f, 0.2f)), g);
        Caja("Neon tarima", new Vector3(x0, h - 0.02f, 13.89f), new Vector3(3.0f, 0.04f, 0.03f), morado, g, false);
        Caja("Escalon", new Vector3(x0 + 1.1f, h / 4, 13.75f), new Vector3(0.6f, h / 2, 0.3f), Mat("Tarima", Color.black), g);
        // Consola (de frente al público) con su letrero
        var cz = 14.45f;
        Caja("Mueble DJ", new Vector3(x0, h + 0.5f, cz), new Vector3(1.7f, 1f, 0.6f), negro, g);
        Caja("Tira neon DJ", new Vector3(x0, h + 0.88f, cz - 0.31f), new Vector3(1.7f, 0.04f, 0.03f), morado, g, false);
        Caja("Letrero DJ", new Vector3(x0, h + 0.45f, cz - 0.31f), new Vector3(0.9f, 0.4f, 0.02f), rosa, g, false);
        Rotulo(g, "DJ", new Vector3(x0, h + 0.45f, cz - 0.325f), Vector3.back, 0.04f, Color.white);
        var disco = Mat("Disco", new Color(0.05f, 0.05f, 0.06f));
        var etiqueta = Mat("Etiqueta disco", new Color(1f, 0.85f, 0.2f), emision: 0.5f);
        float arriba = h + 1.03f;
        foreach (var dx in new[] { -0.52f, 0.52f })
        {
            Caja("Tornamesa", new Vector3(x0 + dx, arriba, cz), new Vector3(0.5f, 0.06f, 0.42f), gris, g, false);
            var d = Cilindro("Disco", new Vector3(x0 + dx, arriba + 0.04f, cz), 0.38f, 0.01f, disco, g, false);
            d.AddComponent<Girador>().gradosPorSegundo = 200f;
            Cilindro("Etiqueta", new Vector3(x0 + dx, arriba + 0.046f, cz), 0.12f, 0.004f, etiqueta, g, false);
            // El brazo queda del lado del DJ (+z)
            Caja("Brazo tornamesa", new Vector3(x0 + dx + 0.17f, arriba + 0.06f, cz + 0.06f), new Vector3(0.03f, 0.02f, 0.26f), cromo, g, false);
        }
        Caja("Mezcladora", new Vector3(x0, arriba + 0.01f, cz), new Vector3(0.34f, 0.08f, 0.4f), negro, g, false);
        for (int i = 0; i < 6; i++)
            Esfera("Perilla", new Vector3(x0 - 0.1f + (i % 3) * 0.1f, arriba + 0.06f, cz + 0.1f - (i / 3) * 0.14f), 0.035f, Mat("Perilla " + i % 3, new[] { Estilo3(0), Estilo3(1), Estilo3(2) }[i % 3], emision: 1.5f), g, false);
        // Laptop de cara al DJ
        var laptop = Caja("Laptop DJ", new Vector3(x0 + 0.95f, arriba + 0.15f, cz + 0.05f), new Vector3(0.34f, 0.22f, 0.02f), Mat("Pantalla DJ", new Color(0.3f, 0.9f, 1f), emision: 1.5f), g, false);
        laptop.transform.rotation = Quaternion.Euler(15, 180, 0);
        // Bocinas grandes en las esquinas de la tarima, viendo al público
        foreach (var dx in new[] { -1.25f, 1.25f })
        {
            Caja("Bocina", new Vector3(x0 + dx, h + 0.65f, 14.25f), new Vector3(0.45f, 1.3f, 0.45f), negro, g);
            foreach (var (y, d) in new[] { (0.45f, 0.32f), (0.95f, 0.14f) })
            {
                Cilindro("Cono", new Vector3(x0 + dx, h + y, 14.02f), d, 0.02f, gris, g, false).transform.rotation = Quaternion.Euler(90, 0, 0);
                Cilindro("Centro cono", new Vector3(x0 + dx, h + y, 14.01f), d * 0.35f, 0.02f, negro, g, false).transform.rotation = Quaternion.Euler(90, 0, 0);
            }
        }
        // Pared de luces atrás del DJ y truss con reflectores
        var led = Mat("Pared LED", new Color(0.12f, 0.06f, 0.2f), emision: 0.6f, contorno: 0);
        Caja("Pared LED", new Vector3(x0, 1.75f, 15.88f), new Vector3(2.9f, 2.1f, 0.04f), led, g, false);
        var colores = new[] { new Color(1f, 0.25f, 0.6f), new Color(0.3f, 0.8f, 1f), new Color(0.7f, 0.3f, 1f), new Color(1f, 0.8f, 0.25f) };
        for (int fila = 0; fila < 5; fila++)
            for (int col = 0; col < 9; col++)
                if ((fila + col) % 2 == 0)
                    Esfera("Foco LED", new Vector3(x0 - 1.3f + col * 0.325f, 0.9f + fila * 0.42f, 15.85f), 0.12f, Mat("Foco LED " + (fila + col) % 4, colores[(fila + col) % 4], emision: 2.5f, contorno: 0), g, false);
        Cilindro("Truss", new Vector3(x0, 3.05f, 14.3f), 0.08f, 3f, gris, g, false).transform.rotation = Quaternion.Euler(0, 0, 90);
        for (int i = 0; i < 4; i++)
        {
            var px = x0 - 1.1f + i * 0.73f;
            var r = Cilindro("Reflector", new Vector3(px, 2.88f, 14.25f), 0.16f, 0.22f, negro, g, false);
            r.transform.rotation = Quaternion.Euler(-35, 0, 0);
            var lente = Cilindro("Lente", new Vector3(px, 2.81f, 14.16f), 0.13f, 0.02f, Mat("Foco LED " + i, colores[i], emision: 2.5f, contorno: 0), g, false);
            lente.transform.rotation = Quaternion.Euler(-35, 0, 0);
        }
        // Bola disco que gira sobre la pista
        Cilindro("Cadena bola", new Vector3(x0, 3.25f, 12.9f), 0.01f, 0.5f, cromo, g, false);
        var bola = Esfera("Bola disco", new Vector3(x0, 2.85f, 12.9f), 0.38f, Mat("Bola disco", new Color(0.9f, 0.92f, 1f), emision: 0.9f), g, false);
        bola.AddComponent<Girador>().gradosPorSegundo = 40f;
        // Luz de colores de la cabina (hacia el público)
        Luz("Luz DJ", new Vector3(x0, 2.6f, 13.6f), new Color(0.7f, 0.3f, 1f), 1.6f, 4.5f, g);
    }

    static Color Estilo3(int i) => i == 0 ? new Color(1f, 0.3f, 0.4f) : i == 1 ? new Color(0.3f, 1f, 0.6f) : new Color(0.3f, 0.7f, 1f);

    // ================= EL PUESTO DE FLORES (para los antojos) =================
    static void PuestoFlores(Transform raiz)
    {
        var g = Grupo("Puesto de flores", raiz);
        var c = new Vector3(-3.6f, 0.08f, -0.45f);
        var madera = Mat("Madera puesto", new Color(0.55f, 0.35f, 0.2f));
        var lona = Mat("Lona puesto", new Color(0.95f, 0.35f, 0.5f));
        var lona2 = Mat("Lona puesto 2", new Color(1f, 0.95f, 0.9f));
        Caja("Mostrador flores", c + new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.9f, 0.6f), madera, g);
        foreach (var x in new[] { -0.75f, 0.75f })
            Cilindro("Poste toldo", c + new Vector3(x, 1.2f, 0.25f), 0.05f, 2.4f, madera, g, false);
        for (int i = 0; i < 6; i++)
            Caja("Toldo", c + new Vector3(-0.68f + i * 0.27f, 2.35f, -0.05f), new Vector3(0.27f, 0.05f, 0.9f), i % 2 == 0 ? lona : lona2, g, false).transform.rotation = Quaternion.Euler(-12, 0, 0);
        var colores = new[] { new Color(1f, 0.2f, 0.35f), new Color(1f, 0.85f, 0.2f), new Color(0.95f, 0.5f, 0.9f), new Color(1f, 1f, 1f), new Color(1f, 0.5f, 0.2f) };
        var tallo = Mat("Tallo flor", new Color(0.2f, 0.55f, 0.25f));
        for (int i = 0; i < 5; i++)
        {
            var cubeta = c + new Vector3(-0.6f + i * 0.3f, 0.9f, 0.05f);
            Cilindro("Cubeta", cubeta + Vector3.up * 0.12f, 0.24f, 0.24f, Mat("Cubeta", new Color(0.4f, 0.55f, 0.75f)), g, false);
            var flor = Mat("Flor " + i, colores[i], emision: 0.3f);
            for (int k = 0; k < 5; k++)
            {
                var off = new Vector3(Mathf.Cos(k * 1.3f) * 0.06f, 0, Mathf.Sin(k * 1.3f) * 0.06f);
                Cilindro("Tallo", cubeta + off + Vector3.up * 0.35f, 0.015f, 0.4f, tallo, g, false);
                Esfera("Flor", cubeta + off + Vector3.up * 0.57f, 0.09f, flor, g, false);
            }
        }
        // Globos de corazón amarrados al poste
        foreach (var (dx, col) in new[] { (-0.2f, new Color(1f, 0.15f, 0.3f)), (0.05f, new Color(1f, 0.4f, 0.6f)), (0.25f, new Color(0.95f, 0.15f, 0.25f)) })
        {
            var gl = Esfera("Globo", c + new Vector3(-0.75f + dx, 2.9f + dx, 0.25f), 0.32f, Mat("Globo " + col, col, emision: 0.4f), g, false);
            gl.transform.localScale = new Vector3(0.32f, 0.36f, 0.22f);
            Cilindro("Hilo", c + new Vector3(-0.75f + dx * 0.5f, 2.4f + dx * 0.5f, 0.25f), 0.008f, 0.9f, Mat("Hilo", Color.white), g, false);
        }
        Rotulo(g, "FLORES DOÑA LUPE", c + new Vector3(0, 2.05f, -0.52f), Vector3.back, 0.02f, new Color(1f, 0.95f, 0.6f));
        var lupe = Munecos.Construir(g, "Doña Lupe", new Look
        {
            piel = Munecos.TonosPiel[2], ropa = new Color(0.25f, 0.55f, 0.85f), ropa2 = new Color(0.3f, 0.2f, 0.3f), pelo = new Color(0.75f, 0.75f, 0.78f),
            prenda = Prenda.Playera, peinado = Peinado.Chongo, cara = "feliz", ancho = 1.1f,
        });
        lupe.raiz.SetPositionAndRotation(c + new Vector3(0.1f, -0.08f, 0.55f), Quaternion.LookRotation(Vector3.back));
        Vida(lupe);
    }

    // ================= LA CAJA DE FUSIBLES =================
    static void CajaFusibles(Transform t)
    {
        var g = Grupo("Caja de fusibles", t);
        var f = Lugares.Fusibles;
        float x = Lugares.AnchoComedor - 0.13f;
        Caja("Caja fusibles", new Vector3(x, 1.55f, f.z), new Vector3(0.12f, 0.7f, 0.5f), Mat("Gris fusibles", new Color(0.55f, 0.58f, 0.6f)), g, false);
        Caja("Puerta fusibles", new Vector3(x - 0.07f, 1.55f, f.z), new Vector3(0.02f, 0.62f, 0.42f), Mat("Gris claro", new Color(0.7f, 0.72f, 0.75f)), g, false);
        Caja("Palanca fusibles", new Vector3(x - 0.13f, 1.6f, f.z + 0.1f), new Vector3(0.12f, 0.05f, 0.05f), Mat("Palanca roja", new Color(0.9f, 0.15f, 0.15f), emision: 0.6f), g, false);
        Caja("Rayo", new Vector3(x - 0.085f, 1.75f, f.z - 0.08f), new Vector3(0.01f, 0.14f, 0.1f), Mat("Amarillo rayo", new Color(1f, 0.85f, 0.1f), emision: 0.8f), g, false);
        Rotulo(g, "FUSIBLES", new Vector3(x - 0.09f, 1.98f, f.z), Vector3.left, 0.016f, new Color(1f, 0.85f, 0.3f));
    }

    // ================= COCINA: CAMPANAS Y AZULEJO =================
    static void CocinaRealista(Transform raiz)
    {
        var t = Grupo("Acabados cocina", raiz);
        var acero = Mat("Acero", new Color(0.72f, 0.78f, 0.82f));
        var aceroOsc = Mat("Acero oscuro", new Color(0.5f, 0.55f, 0.6f));
        // Azulejo tipo metro en la pared del fondo y la de la isla (franja)
        var azul = Mat("Azulejo metro", new Color(0.9f, 0.94f, 0.96f), contorno: 0);
        var junta = Mat("Junta", new Color(0.7f, 0.74f, 0.78f), contorno: 0);
        Caja("Azulejo fondo", new Vector3(25.92f, 1.6f, 4.85f), new Vector3(0.02f, 1.3f, 6.2f), azul, t, false);
        for (float y = 1.0f; y <= 2.25f; y += 0.15f)
            Caja("Junta", new Vector3(25.9f, y, 4.85f), new Vector3(0.01f, 0.01f, 6.2f), junta, t, false);
        // Tapete antiderrapante frente a las estufas
        Caja("Tapete cocina", new Vector3(24.3f, 0.045f, 4.4f), new Vector3(0.9f, 0.01f, 5f), Mat("Tapete hule", new Color(0.15f, 0.15f, 0.17f), contorno: 0), t, false);
    }
}
