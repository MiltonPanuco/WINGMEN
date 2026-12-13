// Los terrenos que se veían vacíos desde la calle, cada uno con algo propio del barrio (y de una cita):
//  · Junto al restaurante: "Jardín de los Enamorados" (corazón de neón para la foto, candados del amor, foquitos y bancas).
//  · Callejón del noroeste: mural "Amor de barrio" con foquitos y un gato dormido.
//  · Esquina suroeste: puesto de "Tacos El Flechazo" con su taquero.
//  · Esquina sureste: "Maquinitas": garra de peluches, medidor del amor y cabina de fotos.
using UnityEngine;

public static partial class ConstructorEscena
{
    static void Lotes(Transform raiz)
    {
        var t = Grupo("Lotes", raiz);
        var choques = Grupo("Choques lotes", t);
        JardinEnamorados(t, choques);
        CallejonMural(t);
        PuestoTacos(t);
        Maquinitas(t);
        Fijar(t);
    }

    // Pieza chiquita (foco, flor, neón): un cubo girado de 12 triángulos en vez de una esfera de 768
    static GameObject Bolita(string nombre, Vector3 centro, float tam, Material m, Transform padre, bool colision = false)
    {
        var go = Caja(nombre, centro, Vector3.one * tam * 0.8f, m, padre, colision);
        go.transform.rotation = Quaternion.Euler(45, 35 + (centro.x * 37 + centro.z * 53) % 40, 45);
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // Foquitos colgados entre dos puntos (con su comba)
    static void Foquitos(Transform t, Vector3 a, Vector3 b, int n, float comba, Material foco, Material cable)
    {
        Vector3 Punto(float k) => Vector3.Lerp(a, b, k) - Vector3.up * comba * 4f * k * (1f - k);
        for (int i = 0; i < n; i++)
        {
            float k0 = i / (float)n, k1 = (i + 1) / (float)n;
            Vector3 p0 = Punto(k0), p1 = Punto(k1), d = p1 - p0;
            var c = Cilindro("Cable", (p0 + p1) / 2, 0.015f, d.magnitude, cable, t, false);
            c.transform.rotation = Quaternion.FromToRotation(Vector3.up, d);
            if (i > 0) Bolita("Foquito", p0 - Vector3.up * 0.06f, 0.09f, foco, t, false).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // ---------------- Jardín de los Enamorados (x 30.9..40, z 0.2..18) ----------------
    static void JardinEnamorados(Transform raiz, Transform choques)
    {
        var t = Grupo("Jardin de los Enamorados", raiz);
        var c = new Vector3(35.45f, 0, 9.1f);
        Caja("Piso jardin", c + new Vector3(0, 0.03f, 0), new Vector3(9.1f, 0.06f, 17.8f), Mat("Piso barro", new Color(0.62f, 0.36f, 0.3f), contorno: 0), t, false);
        Cilindro("Circulo jardin", new Vector3(35.45f, 0.065f, 11.6f), 5.4f, 0.01f, Mat("Piso barro claro", new Color(0.85f, 0.6f, 0.5f), contorno: 0), t, false);

        // Arco de la entrada con su letrero
        var metal = Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f));
        var rosa = Mat("Neon rosa", new Color(1f, 0.25f, 0.6f), emision: 2.2f, contorno: 0);
        foreach (var x in new[] { 32.4f, 38.5f }) Caja("Poste arco", new Vector3(x, 1.6f, 0.5f), new Vector3(0.18f, 3.2f, 0.18f), metal, t);
        Caja("Arco", new Vector3(35.45f, 3.2f, 0.5f), new Vector3(6.3f, 0.5f, 0.12f), Mat("Letrero fondo", new Color(0.12f, 0.05f, 0.12f)), t, false);
        Caja("Neon arco", new Vector3(35.45f, 2.93f, 0.43f), new Vector3(6.1f, 0.04f, 0.03f), rosa, t, false);
        Rotulo(t, "JARDÍN DE LOS ENAMORADOS", new Vector3(35.45f, 3.22f, 0.43f), Vector3.back, 0.022f, new Color(1f, 0.8f, 0.9f));

        // El corazón de neón para la foto (se prende y se apaga con E)
        Cilindro("Tarima corazon", new Vector3(35.45f, 0.1f, 14.2f), 3.4f, 0.2f, Mat("Tarima corazon", new Color(0.3f, 0.12f, 0.2f)), t);
        var neon = Mat("Neon corazon", new Color(1f, 0.2f, 0.5f), emision: 3f, contorno: 0);
        Renderer primero = null; var resto = new System.Collections.Generic.List<Renderer>();
        for (int i = 0; i < 34; i++)
        {
            float a = i / 34f * Mathf.PI * 2f;
            float hx = 16f * Mathf.Pow(Mathf.Sin(a), 3), hy = 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2 * a) - 2f * Mathf.Cos(3 * a) - Mathf.Cos(4 * a);
            var r = Bolita("Neon", new Vector3(35.45f + hx * 0.085f, 2.05f + hy * 0.085f, 14.2f), 0.16f, neon, t, false).GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!primero) primero = r; else resto.Add(r);
        }
        foreach (var x in new[] { 34.1f, 36.8f }) Caja("Poste corazon", new Vector3(x, 0.95f, 14.3f), new Vector3(0.08f, 1.5f, 0.08f), metal, t, false);
        Rotulo(t, "SELFIE DEL AMOR", new Vector3(35.45f, 3.6f, 14.2f), Vector3.back, 0.018f, Color.white);
        var cc = NuevaCosa(primero.gameObject, Cosa.Tipo.Luz, "Prender el corazón", "Apagar el corazón", 2.2f, new Vector3(35.45f, 0, 11.8f));
        cc.foco = primero; cc.focosExtra = resto.ToArray(); cc.prendidaAlInicio = true;
        cc.luz = Luz("Luz corazon", new Vector3(35.45f, 2.2f, 13.2f), new Color(1f, 0.35f, 0.6f), 2.2f, 9f, t);

        // Bancas mirando al corazón
        BancaParque(t, choques, new Vector3(33.3f, 0, 9.3f), 0);
        BancaParque(t, choques, new Vector3(37.6f, 0, 9.3f), 0);

        // Muro de los candados del amor (del lado de la barda)
        Caja("Reja candados", new Vector3(39.55f, 0.75f, 8.5f), new Vector3(0.05f, 1.5f, 11f), Mat("Reja candados", new Color(0.35f, 0.35f, 0.4f)), t);
        for (float z = 3.2f; z < 14f; z += 1.1f) Caja("Poste reja", new Vector3(39.55f, 0.8f, z), new Vector3(0.08f, 1.6f, 0.08f), metal, t, false);
        var colores = new[] { new Color(1f, 0.25f, 0.4f), new Color(1f, 0.8f, 0.2f), new Color(0.3f, 0.7f, 1f), new Color(0.6f, 0.9f, 0.4f), new Color(0.85f, 0.5f, 1f), new Color(0.95f, 0.95f, 0.95f) };
        var rnd = new System.Random(14);
        for (int i = 0; i < 110; i++)
        {
            var p = new Vector3(39.5f, 0.15f + (float)rnd.NextDouble() * 1.25f, 3.2f + (float)rnd.NextDouble() * 10.6f);
            var m = Mat("Candado " + (i % colores.Length), colores[i % colores.Length], emision: 0.15f, contorno: 0);
            Caja("Candado", p, new Vector3(0.03f, 0.08f, 0.06f), m, t, false);
        }
        Rotulo(t, "MURO DE LOS CANDADOS", new Vector3(39.95f, 2.3f, 8.5f), Vector3.left, 0.02f, new Color(1f, 0.85f, 0.9f));

        // Jardineras del lado del edificio
        var madera = Mat("Madera puesto", new Color(0.55f, 0.35f, 0.2f));
        for (int k = 0; k < 3; k++)
        {
            var p = new Vector3(31.4f, 0, 3.5f + k * 4.5f);
            Caja("Jardinera", p + new Vector3(0, 0.3f, 0), new Vector3(0.8f, 0.6f, 2.6f), madera, t);
            for (int f = 0; f < 9; f++)
                Bolita("Flor", p + new Vector3(-0.2f + (f % 3) * 0.2f, 0.7f + (f % 2) * 0.05f, -1f + f * 0.25f), 0.16f, Mat("Flor " + (f % colores.Length), colores[f % colores.Length], emision: 0.3f), t, false);
            ModeloAlto("Ciudad/bush", p + new Vector3(0, 0.6f, 0.9f), k * 40, 0.6f, t);
        }

        // Foquitos en zigzag de pared a pared
        var foco = Mat("Foquito", new Color(1f, 0.85f, 0.55f), emision: 2.5f, contorno: 0);
        var cable = Mat("Cable", new Color(0.1f, 0.08f, 0.1f), contorno: 0);
        for (int k = 0; k < 5; k++)
        {
            float z0 = 1.5f + k * 3f, z1 = z0 + 3f;
            bool izq = k % 2 == 0;
            Foquitos(t, new Vector3(izq ? 31f : 39.8f, 3.4f, z0), new Vector3(izq ? 39.8f : 31f, 3.4f, z1), 16, 0.45f, foco, cable);
        }
        Luz("Luz jardin", new Vector3(35.45f, 3.3f, 6.5f), new Color(1f, 0.8f, 0.6f), 1.8f, 11f, t);
    }

    // ---------------- Callejón del mural (x -23.5..-19.3, z 0.2..6) ----------------
    static void CallejonMural(Transform raiz)
    {
        var t = Grupo("Callejon del mural", raiz);
        float cx = -21.4f;
        Caja("Piso callejon", new Vector3(cx, 0.03f, 3.1f), new Vector3(4.2f, 0.06f, 5.8f), Mat("Piso callejon", new Color(0.36f, 0.34f, 0.38f), contorno: 0), t, false);
        Caja("Muro mural", new Vector3(cx, 2f, 6.15f), new Vector3(4.2f, 4f, 0.3f), Mat("Muro mural", new Color(0.95f, 0.9f, 0.85f)), t);
        // Cielo de atardecer en franjas
        var franjas = new[] { new Color(0.35f, 0.2f, 0.55f), new Color(0.85f, 0.3f, 0.55f), new Color(1f, 0.55f, 0.35f), new Color(1f, 0.8f, 0.4f) };
        for (int i = 0; i < franjas.Length; i++)
            Caja("Franja mural", new Vector3(cx, 3.6f - i * 0.75f, 5.99f), new Vector3(4.1f, 0.76f, 0.02f), Mat("Mural " + i, franjas[i], contorno: 0), t, false);
        Caja("Banqueta mural", new Vector3(cx, 0.55f, 5.99f), new Vector3(4.1f, 1.1f, 0.02f), Mat("Mural piso", new Color(0.25f, 0.55f, 0.5f), contorno: 0), t, false);
        // Corazón grande (dos círculos y un rombo, planos sobre el muro)
        var rojo = Mat("Mural corazon", new Color(0.92f, 0.12f, 0.25f), emision: 0.25f, contorno: 0);
        foreach (var dx in new[] { -0.38f, 0.38f })
        {
            var e = Esfera("Corazon mural", new Vector3(cx + dx, 2.36f, 5.97f), 1f, rojo, t, false);
            e.transform.localScale = new Vector3(1.0f, 1.0f, 0.04f);
        }
        var rombo = Caja("Corazon mural", new Vector3(cx, 1.92f, 5.97f), new Vector3(1.25f, 1.25f, 0.04f), rojo, t, false);
        rombo.transform.rotation = Quaternion.Euler(0, 0, 45);
        Rotulo(t, "AMOR DE BARRIO", new Vector3(cx, 3.55f, 5.95f), Vector3.back, 0.02f, Color.white);
        var estrella = Mat("Estrellita", new Color(1f, 0.95f, 0.6f), emision: 1.5f, contorno: 0);
        foreach (var (x, y) in new[] { (-1.6f, 3.8f), (1.5f, 3.6f), (-1.2f, 3.2f), (1.7f, 3.95f), (0.9f, 3.85f) })
            Bolita("Estrellita", new Vector3(cx + x, y, 5.96f), 0.08f, estrella, t, false);
        // Huacales con un gato dormido encima
        var madera = Mat("Huacal", new Color(0.62f, 0.45f, 0.28f));
        Caja("Huacal", new Vector3(-22.9f, 0.25f, 4.8f), new Vector3(0.6f, 0.5f, 0.5f), madera, t);
        Caja("Huacal", new Vector3(-22.85f, 0.75f, 4.85f), new Vector3(0.5f, 0.5f, 0.45f), madera, t);
        var gato = Mat("Gato", new Color(0.95f, 0.55f, 0.2f));
        var cuerpo = Esfera("Gato", new Vector3(-22.85f, 1.1f, 4.85f), 0.32f, gato, t, false); cuerpo.transform.localScale = new Vector3(0.42f, 0.2f, 0.28f);
        Esfera("Gato cabeza", new Vector3(-22.63f, 1.12f, 4.8f), 0.16f, gato, t, false);
        foreach (var dz in new[] { -0.05f, 0.05f })
        {
            var o = Caja("Gato oreja", new Vector3(-22.6f, 1.22f, 4.8f + dz), new Vector3(0.05f, 0.07f, 0.04f), gato, t, false);
            o.transform.rotation = Quaternion.Euler(0, 0, 45);
        }
        ModeloAlto("Bano/plant", new Vector3(-19.8f, 0, 5.4f), 0, 0.9f, t);
        var foco = Mat("Foquito", new Color(1f, 0.85f, 0.55f), emision: 2.5f, contorno: 0);
        var cable = Mat("Cable", new Color(0.1f, 0.08f, 0.1f), contorno: 0);
        for (int k = 0; k < 3; k++)
            Foquitos(t, new Vector3(-23.45f, 3.2f, 1.2f + k * 1.5f), new Vector3(-19.35f, 3.2f, 1.9f + k * 1.5f), 8, 0.3f, foco, cable);
        Luz("Luz callejon", new Vector3(cx, 3f, 3f), new Color(1f, 0.6f, 0.7f), 1.4f, 7f, t);
    }

    // ---------------- Tacos El Flechazo (x -23..-14.5, z -49.5..-44.1) ----------------
    static void PuestoTacos(Transform raiz)
    {
        var t = Grupo("Tacos El Flechazo", raiz);
        var c = new Vector3(-18.75f, 0, -46.8f);
        Caja("Piso tacos", c + new Vector3(0, 0.03f, 0), new Vector3(8.5f, 0.06f, 5.4f), Mat("Concreto", new Color(0.62f, 0.62f, 0.64f), contorno: 0), t, false);
        // Letrero pintado en la barda de atrás
        Caja("Letrero tacos", new Vector3(c.x, 3.1f, -49.45f), new Vector3(6.4f, 0.9f, 0.05f), Mat("Letrero tacos", new Color(1f, 0.82f, 0.2f)), t, false);
        Rotulo(t, "TACOS EL FLECHAZO", new Vector3(c.x, 3.12f, -49.4f), Vector3.forward, 0.032f, new Color(0.75f, 0.08f, 0.12f));
        // Puesto: barra, toldo a rayas, trompo y comal
        var blanco = Mat("Puesto blanco", new Color(0.95f, 0.93f, 0.9f));
        var rojo = Mat("Puesto rojo", new Color(0.85f, 0.12f, 0.18f));
        Caja("Barra tacos", new Vector3(c.x, 0.5f, -46.3f), new Vector3(3.2f, 1.0f, 0.7f), rojo, t);
        Caja("Cubierta tacos", new Vector3(c.x, 1.02f, -46.3f), new Vector3(3.3f, 0.04f, 0.8f), Mat("Acero", new Color(0.75f, 0.76f, 0.8f)), t, false);
        Caja("Franja barra", new Vector3(c.x, 0.75f, -45.94f), new Vector3(3.2f, 0.12f, 0.02f), blanco, t, false);
        foreach (var x in new[] { -1.75f, 1.75f })
            foreach (var z in new[] { -45.8f, -47.9f })
                Caja("Poste toldo", new Vector3(c.x + x, 1.25f, z), new Vector3(0.07f, 2.5f, 0.07f), Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f)), t, false);
        for (int i = 0; i < 8; i++)
        {
            var r = Caja("Toldo tacos", new Vector3(c.x - 1.75f + (i + 0.5f) * 0.4375f, 2.55f, -46.85f), new Vector3(0.4375f, 0.05f, 2.4f), i % 2 == 0 ? rojo : Mat("Toldo amarillo", new Color(1f, 0.85f, 0.25f)), t, false);
            r.transform.rotation = Quaternion.Euler(-8, 0, 0);
        }
        var carne = Mat("Trompo", new Color(0.85f, 0.35f, 0.12f), emision: 0.5f);
        Cilindro("Varilla trompo", new Vector3(c.x + 1.0f, 1.5f, -46.5f), 0.03f, 1.0f, Mat("Acero", new Color(0.75f, 0.76f, 0.8f)), t, false);
        Cilindro("Trompo", new Vector3(c.x + 1.0f, 1.42f, -46.5f), 0.3f, 0.6f, carne, t, false);
        Esfera("Piña", new Vector3(c.x + 1.0f, 1.83f, -46.5f), 0.18f, Mat("Piña trompo", new Color(1f, 0.8f, 0.2f), emision: 0.3f), t, false);
        Cilindro("Comal", new Vector3(c.x - 0.8f, 1.06f, -46.35f), 0.75f, 0.04f, Mat("Comal", new Color(0.12f, 0.1f, 0.1f)), t, false);
        foreach (var (x, col) in new[] { (-0.1f, new Color(0.8f, 0.1f, 0.1f)), (0.15f, new Color(0.2f, 0.6f, 0.2f)), (0.4f, new Color(1f, 0.6f, 0.2f)) })
            Cilindro("Salsa", new Vector3(c.x + x, 1.09f, -46.05f), 0.13f, 0.08f, Mat("Salsa " + x, col), t, false);
        var foco = Mat("Foquito", new Color(1f, 0.85f, 0.55f), emision: 2.5f, contorno: 0);
        foreach (var x in new[] { -1.1f, 0f, 1.1f })
        {
            Cilindro("Cable foco", new Vector3(c.x + x, 2.3f, -46.6f), 0.01f, 0.3f, Mat("Cable", new Color(0.1f, 0.08f, 0.1f), contorno: 0), t, false);
            Bolita("Foco tacos", new Vector3(c.x + x, 2.12f, -46.6f), 0.12f, foco, t, false);
        }
        // Menú en el poste
        Caja("Menu tacos", new Vector3(c.x + 1.75f, 1.6f, -45.75f), new Vector3(0.6f, 0.7f, 0.03f), Mat("Pizarron tacos", new Color(0.12f, 0.16f, 0.14f)), t, false);
        Rotulo(t, "PASTOR $15", new Vector3(c.x + 1.75f, 1.78f, -45.73f), Vector3.forward, 0.006f, Color.white);
        Rotulo(t, "SUADERO $17", new Vector3(c.x + 1.75f, 1.6f, -45.73f), Vector3.forward, 0.006f, Color.white);
        Rotulo(t, "GRINGA $35", new Vector3(c.x + 1.75f, 1.42f, -45.73f), Vector3.forward, 0.006f, new Color(1f, 0.85f, 0.3f));
        // Bancos enfrente de la barra
        var banco = Mat("Banco tacos", new Color(0.2f, 0.45f, 0.8f));
        foreach (var x in new[] { -1.2f, -0.4f, 0.4f, 1.2f })
        {
            Cilindro("Banco", new Vector3(c.x + x, 0.65f, -45.4f), 0.36f, 0.06f, banco, t, false);
            Cilindro("Pata banco", new Vector3(c.x + x, 0.32f, -45.4f), 0.06f, 0.64f, banco, t);
        }
        // Mesita de plástico con sillas
        var plastico = Mat("Plastico rojo", new Color(0.85f, 0.15f, 0.15f));
        Cilindro("Mesa tacos", new Vector3(-21.8f, 0.72f, -46.6f), 0.9f, 0.04f, plastico, t, false);
        Cilindro("Pata mesa", new Vector3(-21.8f, 0.36f, -46.6f), 0.12f, 0.72f, plastico, t);
        foreach (var dz in new[] { -0.75f, 0.75f })
        {
            Caja("Silla plastico", new Vector3(-21.8f, 0.42f, -46.6f + dz), new Vector3(0.45f, 0.06f, 0.45f), plastico, t);
            Caja("Respaldo", new Vector3(-21.8f, 0.7f, -46.6f + dz * 1.28f), new Vector3(0.45f, 0.5f, 0.05f), plastico, t, false);
        }
        // El taquero
        var taquero = Munecos.Construir(t, "Taquero", Persona("feliz", Peinado.Gorra, Prenda.Playera, 0.45f, Accesorio.Bigote | Accesorio.Mandil));
        taquero.raiz.SetPositionAndRotation(new Vector3(c.x - 0.3f, 0.06f, -47.05f), Quaternion.LookRotation(Vector3.forward));
        Vida(taquero);
        Luz("Luz tacos", new Vector3(c.x, 2.1f, -46.2f), new Color(1f, 0.78f, 0.5f), 2.0f, 8f, t);
    }

    // ---------------- Maquinitas (x 32.2..39, z -49.5..-44.1) ----------------
    static void Maquinitas(Transform raiz)
    {
        var t = Grupo("Maquinitas", raiz);
        var c = new Vector3(35.6f, 0, -46.8f);
        Caja("Piso maquinitas", c + new Vector3(0, 0.03f, 0), new Vector3(6.8f, 0.06f, 5.4f), Mat("Piso maquinitas", new Color(0.3f, 0.2f, 0.4f), contorno: 0), t, false);
        Caja("Techo maquinitas", new Vector3(c.x, 2.9f, -47.3f), new Vector3(6.8f, 0.12f, 4.4f), Mat("Techo maquinitas", new Color(0.15f, 0.1f, 0.2f)), t, false);
        Caja("Faldon maquinitas", new Vector3(c.x, 2.68f, -45.1f), new Vector3(6.8f, 0.4f, 0.08f), Mat("Letrero fondo", new Color(0.12f, 0.05f, 0.12f)), t, false);
        Caja("Neon maquinitas", new Vector3(c.x, 2.47f, -45.04f), new Vector3(6.6f, 0.03f, 0.03f), Mat("Neon azul", new Color(0.3f, 0.8f, 1f), emision: 2.5f, contorno: 0), t, false);
        Rotulo(t, "MAQUINITAS", new Vector3(c.x, 2.7f, -45.04f), Vector3.forward, 0.025f, new Color(1f, 0.45f, 0.75f));
        foreach (var x in new[] { -3.3f, 3.3f })
            Caja("Poste maquinitas", new Vector3(c.x + x, 1.45f, -45.2f), new Vector3(0.1f, 2.9f, 0.1f), Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f)), t, false);

        // Garra de peluches
        var rosa = Mat("Maquina rosa", new Color(1f, 0.45f, 0.7f));
        var g = new Vector3(33.4f, 0, -47.6f);
        Caja("Garra base", g + new Vector3(0, 0.45f, 0), new Vector3(0.95f, 0.9f, 0.95f), rosa, t);
        Caja("Garra vidrio", g + new Vector3(0, 1.4f, 0), new Vector3(0.95f, 1.0f, 0.95f), Mat("Vidrio", new Color(0.6f, 0.85f, 1f, 0.18f), transparente: true), t, false);
        Caja("Garra techo", g + new Vector3(0, 2.0f, 0), new Vector3(1.0f, 0.22f, 1.0f), Mat("Maquina rosa luz", new Color(1f, 0.5f, 0.75f), emision: 1.2f), t, false);
        var colores = new[] { new Color(1f, 0.85f, 0.3f), new Color(0.5f, 0.8f, 1f), new Color(1f, 0.5f, 0.6f), new Color(0.6f, 0.95f, 0.5f), new Color(0.85f, 0.6f, 1f) };
        for (int i = 0; i < 12; i++)
            Bolita("Peluche", g + new Vector3(-0.3f + (i % 4) * 0.2f, 0.98f + (i / 4) * 0.12f, -0.25f + (i % 3) * 0.22f), 0.2f, Mat("Peluche " + (i % 5), colores[i % 5]), t, false);
        var garra = new GameObject("Garra");
        garra.transform.SetParent(t, false);
        garra.transform.position = g + new Vector3(0.1f, 1.75f, 0.1f);
        Cilindro("Cable garra", garra.transform.position + Vector3.up * 0.1f, 0.02f, 0.2f, Mat("Acero", new Color(0.75f, 0.76f, 0.8f)), garra.transform, false);
        Caja("Pinza", garra.transform.position - Vector3.up * 0.04f, new Vector3(0.14f, 0.08f, 0.14f), Mat("Acero", new Color(0.75f, 0.76f, 0.8f)), garra.transform, false);
        var cg = NuevaCosa(garra, Cosa.Tipo.Chillido, "Jugar a la garra", "", 1.6f, g + new Vector3(0, 0, 0.9f));
        cg.pieza = garra.transform;

        // Medidor del amor: se prenden los corazones con E
        var m = new Vector3(35.6f, 0, -48.6f);
        Caja("Medidor", m + new Vector3(0, 1.1f, 0), new Vector3(0.8f, 2.2f, 0.5f), Mat("Medidor rojo", new Color(0.8f, 0.1f, 0.2f)), t);
        Caja("Medidor frente", m + new Vector3(0, 1.45f, 0.26f), new Vector3(0.5f, 1.3f, 0.02f), Mat("Letrero fondo", new Color(0.12f, 0.05f, 0.12f)), t, false);
        Rotulo(t, "MEDIDOR DEL AMOR", m + new Vector3(0, 2.3f, 0.27f), Vector3.forward, 0.008f, new Color(1f, 0.9f, 0.5f));
        Cilindro("Manija", m + new Vector3(0, 0.9f, 0.32f), 0.1f, 0.12f, Mat("Laton", new Color(0.85f, 0.65f, 0.25f), emision: 0.2f), t, false).transform.rotation = Quaternion.Euler(90, 0, 0);
        var corazones = Mat("Medidor corazones", new Color(1f, 0.3f, 0.5f), emision: 2.5f, contorno: 0);
        Renderer foco = null; var extra = new System.Collections.Generic.List<Renderer>();
        for (int i = 0; i < 8; i++)
        {
            var r = Bolita("Corazon medidor", m + new Vector3(0, 0.92f + i * 0.15f, 0.28f), 0.11f, corazones, t, false).GetComponent<Renderer>();
            if (!foco) foco = r; else extra.Add(r);
        }
        var cm = NuevaCosa(foco.gameObject, Cosa.Tipo.Luz, "Medir tu amor", "¡Enamoradísimo! (apagar)", 1.6f, m + new Vector3(0, 0, 0.9f));
        cm.foco = foco; cm.focosExtra = extra.ToArray();

        // Cabina de fotos
        var f = new Vector3(37.8f, 0, -47.4f);
        Caja("Cabina fotos", f + new Vector3(0, 1.1f, 0), new Vector3(1.3f, 2.2f, 1.3f), Mat("Cabina fotos", new Color(0.95f, 0.93f, 0.97f)), t);
        Caja("Cortina fotos", f + new Vector3(-0.15f, 1.0f, 0.66f), new Vector3(0.8f, 1.6f, 0.03f), Mat("Cortina fotos", new Color(0.8f, 0.1f, 0.25f)), t, false);
        Caja("Letrero fotos", f + new Vector3(0, 2.05f, 0.66f), new Vector3(1.2f, 0.25f, 0.03f), Mat("Neon rosa", new Color(1f, 0.25f, 0.6f), emision: 2.2f, contorno: 0), t, false);
        Rotulo(t, "FOTOS $20", f + new Vector3(0, 2.05f, 0.69f), Vector3.forward, 0.01f, Color.white);
        Caja("Tira de fotos", f + new Vector3(0.48f, 1.2f, 0.66f), new Vector3(0.12f, 0.45f, 0.02f), Mat("Tira fotos", new Color(1f, 1f, 1f), emision: 0.3f), t, false);
        Luz("Luz maquinitas", new Vector3(c.x, 2.5f, -46.6f), new Color(1f, 0.45f, 0.8f), 1.8f, 7f, t);
    }
}
