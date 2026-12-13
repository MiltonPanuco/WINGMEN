// La calle rehecha: locales a los que se entra (con su tendero), gasolinera con bombas de verdad,
// fachada del restaurante, semáforos solo en los cruces peatonales, bardas y patios entre edificios,
// y autos de KayKit (CC0) que le dan vuelta a la manzana.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class ConstructorEscena
{
    static readonly Vector3 VanBase = new Vector3(5.5f, 0, -3.0f);   // donde se dibujó la Van (luego se recorre a Lugares.VanInicio)

    // ================= LOCALES (se entra y se compra con el tendero) =================
    // origen: centro del frente, en el piso. frente: hacia la calle. El local mide 'ancho' a lo largo del frente y 'fondo' hacia adentro.
    // Devuelve el grupo; adentro, el mostrador queda a lo largo, a 'zMostrador' del frente (negativo = hacia adentro).
    static Transform Local(Transform raiz, string nombre, Vector3 origen, Vector3 frente, float ancho, float fondo,
                           Color muroColor, Color toldo1, Color toldo2, string rotulo, Color colorRotulo, float xMostrador, float zMostrador,
                           Look tendero, out Transform g)
    {
        g = Grupo(nombre, raiz);
        g.SetPositionAndRotation(origen, Quaternion.LookRotation(frente));
        var gg = g;
        Vector3 L(float x, float y, float z) => gg.TransformPoint(new Vector3(x, y, z));
        const float H = 3.4f, gr = 0.2f, puerta = 1.6f;
        var muro = Mat("Local " + nombre, muroColor, contorno: 0);
        var dentro = Mat("Local adentro", new Color(0.96f, 0.93f, 0.86f), contorno: 0);
        var piso = Mat("Piso local", new Color(0.82f, 0.8f, 0.76f), contorno: 0);
        var vidrio = Mat("Vidrio", new Color(0.6f, 0.85f, 1f, 0.18f), transparente: true);
        var marco = Mat("Marco local", new Color(0.2f, 0.18f, 0.2f));
        float a2 = ancho / 2;

        Caja("Piso", L(0, 0.03f, -fondo / 2), new Vector3(ancho, 0.06f, fondo), piso, g);
        Caja("Techo", L(0, H + 0.1f, -fondo / 2), new Vector3(ancho + 0.3f, 0.2f, fondo + 0.3f), muro, g);
        Caja("Plafon", L(0, H - 0.01f, -fondo / 2), new Vector3(ancho - 0.4f, 0.02f, fondo - 0.4f), dentro, g, false);
        // Paredes laterales y del fondo (con su forro claro por dentro)
        foreach (var lado in new[] { -1f, 1f })
        {
            Caja("Pared lado", L(lado * (a2 - gr / 2), H / 2, -fondo / 2), new Vector3(gr, H, fondo), muro, g);
            Caja("Forro lado", L(lado * (a2 - gr - 0.01f), H / 2, -fondo / 2), new Vector3(0.02f, H, fondo - 0.4f), dentro, g, false);
        }
        Caja("Pared fondo", L(0, H / 2, -fondo + gr / 2), new Vector3(ancho, H, gr), muro, g);
        Caja("Forro fondo", L(0, H / 2, -fondo + gr + 0.01f), new Vector3(ancho - 0.4f, H, 0.02f), dentro, g, false);
        // Frente: aparadores de vidrio a los lados de la puerta
        float lado0 = puerta / 2, ancA = a2 - lado0;
        foreach (var s in new[] { -1f, 1f })
        {
            float cx = s * (lado0 + ancA / 2);
            Caja("Murete", L(cx, 0.45f, -gr / 2), new Vector3(ancA, 0.9f, gr), muro, g);
            Caja("Aparador", L(cx, 1.65f, -gr / 2), new Vector3(ancA - 0.1f, 1.5f, 0.04f), vidrio, g);
            Caja("Marco aparador", L(cx, 2.42f, -gr / 2), new Vector3(ancA, 0.06f, gr + 0.02f), marco, g, false);
            Caja("Poste puerta", L(s * (lado0 + 0.04f), 1.2f, -gr / 2), new Vector3(0.08f, 2.4f, gr + 0.02f), marco, g, false);
        }
        Caja("Sobre puerta", L(0, (2.45f + H) / 2, -gr / 2), new Vector3(ancho, H - 2.45f, gr), muro, g);
        // Toldo a rayas y letrero
        int rayas = Mathf.RoundToInt(ancho / 0.5f);
        for (int i = 0; i < rayas; i++)
        {
            var r = Caja("Toldo", L(-a2 + (i + 0.5f) * ancho / rayas, 2.62f, 0.45f), new Vector3(ancho / rayas, 0.05f, 1.0f), Mat("Toldo " + (i % 2 == 0 ? toldo1 : toldo2), i % 2 == 0 ? toldo1 : toldo2), g, false);
            r.transform.localRotation = Quaternion.Euler(18, 0, 0);
        }
        Caja("Letrero local", L(0, 3.0f, 0.13f), new Vector3(Mathf.Min(ancho - 0.6f, 5.2f), 0.55f, 0.06f), Mat("Letrero " + nombre, new Color(0.14f, 0.1f, 0.14f)), g, false);
        Rotulo(g, rotulo, L(0, 3.0f, 0.17f), frente, 0.03f, colorRotulo);
        // Tapete y luz adentro
        Caja("Tapete", L(0, 0.065f, -0.7f), new Vector3(1.3f, 0.01f, 0.8f), Mat("Tapete", new Color(0.45f, 0.15f, 0.2f), contorno: 0), g, false);
        Caja("Lampara local", L(0, H - 0.05f, -fondo / 2), new Vector3(1.6f, 0.05f, 0.3f), Mat("Luz espejo", new Color(1f, 0.95f, 0.85f), emision: 2.2f, contorno: 0), g, false);
        Luz("Luz " + nombre, L(0, H - 0.4f, -fondo / 2), new Color(1f, 0.92f, 0.8f), 1.4f, 7f, g);

        // Mostrador con caja registradora y el tendero detrás
        var madera = Mat("Madera puesto", new Color(0.55f, 0.35f, 0.2f));
        float largo = ancho - 2.8f;
        Caja("Mostrador", L(xMostrador, 0.5f, zMostrador), new Vector3(largo, 1.0f, 0.6f), madera, g);
        Caja("Cubierta mostrador", L(xMostrador, 1.02f, zMostrador), new Vector3(largo + 0.08f, 0.04f, 0.68f), Mat("Cubierta", new Color(0.92f, 0.9f, 0.86f)), g, false);
        Caja("Registradora", L(xMostrador + largo / 2 - 0.4f, 1.2f, zMostrador - 0.05f), new Vector3(0.42f, 0.3f, 0.36f), Mat("Registradora", new Color(0.3f, 0.3f, 0.35f)), g, false);
        var pant = Caja("Pantallita", L(xMostrador + largo / 2 - 0.4f, 1.4f, zMostrador + 0.12f), new Vector3(0.28f, 0.1f, 0.02f), Mat("Pantallita", new Color(0.3f, 1f, 0.5f), emision: 1.5f), g, false);
        var t = Munecos.Construir(g, "Tendero " + nombre, tendero);
        t.raiz.SetPositionAndRotation(L(xMostrador, 0.06f, zMostrador - 0.75f), Quaternion.LookRotation(frente));
        Vida(t);
        return g;
    }

    static void Repisa(Transform g, Vector3 localPos, float localYaw, float alto)
    {
        var w = g.TransformPoint(localPos);
        ModeloAlto("Muebles/shelf_B_large_decorated", w, g.eulerAngles.y + localYaw, alto, g);
    }

    static void LocalesDeAfuera(Transform raiz)
    {
        var t = Grupo("Locales", raiz);

        // ---- Abarrotes Don Chuy: del otro lado de la calle de atrás ----
        Local(t, "Abarrotes Don Chuy", new Vector3(8f, 0, -44.0f), Vector3.forward, 7f, 5.8f,
              new Color(0.3f, 0.55f, 0.9f), new Color(1f, 0.85f, 0.25f), Color.white, "ABARROTES DON CHUY", new Color(1f, 0.9f, 0.4f), -0.3f, -3.6f,
              new Look { piel = Munecos.TonosPiel[3], ropa = new Color(0.9f, 0.9f, 0.85f), ropa2 = new Color(0.3f, 0.25f, 0.2f), pelo = new Color(0.6f, 0.6f, 0.62f),
                         prenda = Prenda.Playera, peinado = Peinado.Calvo, accesorios = Accesorio.Bigote | Accesorio.Mandil, cara = "feliz", ancho = 1.3f }, out var chuy);
        Repisa(chuy, new Vector3(-3.1f, 0.06f, -2.6f), 90, 1.9f);
        Repisa(chuy, new Vector3(3.1f, 0.06f, -2.6f), -90, 1.9f);
        Repisa(chuy, new Vector3(-1.2f, 0.06f, -5.3f), 0, 1.9f);
        Repisa(chuy, new Vector3(1.2f, 0.06f, -5.3f), 0, 1.9f);
        // Fachada propia (letrero pintado, cortinas, botanas) y anaqueles que se ven desde la calle
        QuitarHijo(chuy, "Letrero local"); QuitarHijo(chuy, "Rotulo ABARROTES DON CHUY");
        FachadaChuy(chuy);
        ModeloAlto("Cocina/fridge_B", chuy.TransformPoint(new Vector3(2.5f, 0.06f, -4.6f)), chuy.eulerAngles.y, 1.9f, chuy);
        foreach (var (n, x) in new[] { ("jar_A_large", -1.6f), ("jar_B_large", -1.2f), ("jar_D_large", -0.8f), ("ketchup", 0.3f), ("mustard", 0.45f) })
            ModeloAlto("Cocina/" + n, chuy.TransformPoint(new Vector3(x, 1.04f, -3.6f)), chuy.eulerAngles.y, n.StartsWith("jar") ? 0.28f : 0.2f, chuy);
        Pinata(chuy, chuy.TransformPoint(new Vector3(1.6f, 2.7f, -1.6f)));

        // ---- Flores Doña Lupe: del otro lado de la calle oeste ----
        Local(t, "Flores Doña Lupe", new Vector3(-25.0f, 0, -16f), Vector3.right, 6.5f, 5f,
              new Color(1f, 0.72f, 0.8f), new Color(0.95f, 0.35f, 0.5f), new Color(1f, 0.95f, 0.9f), "FLORES DOÑA LUPE", new Color(1f, 0.95f, 0.6f), 0.3f, -3.0f,
              new Look { piel = Munecos.TonosPiel[2], ropa = new Color(0.25f, 0.55f, 0.85f), ropa2 = new Color(0.3f, 0.2f, 0.3f), pelo = new Color(0.75f, 0.75f, 0.78f),
                         prenda = Prenda.Playera, peinado = Peinado.Chongo, cara = "feliz", ancho = 1.1f }, out var lupe);
        var colores = new[] { new Color(1f, 0.2f, 0.35f), new Color(1f, 0.85f, 0.2f), new Color(0.95f, 0.5f, 0.9f), Color.white, new Color(1f, 0.5f, 0.2f), new Color(0.6f, 0.4f, 1f) };
        // Cubetas de flores en escalones a los lados y en el aparador
        for (int i = 0; i < 12; i++)
        {
            bool izq = i < 6; int k = i % 6;
            var lp = new Vector3(izq ? -2.75f : 2.75f, 0.06f + (k % 2) * 0.35f, -0.9f - (k / 2) * 0.75f - (k % 2) * 0.3f);
            if (k % 2 == 1) Caja("Escalon flores", lupe.TransformPoint(new Vector3(lp.x, 0.2f, lp.z)), new Vector3(0.5f, 0.35f, 0.5f), Mat("Madera puesto", new Color(0.55f, 0.35f, 0.2f)), lupe, false);
            Cubeta(lupe, lupe.TransformPoint(lp), colores[i % colores.Length]);
        }
        // (las cubetas de afuera estorbaban en la banqueta: se quitaron)
        QuitarHijo(lupe, "Letrero local"); QuitarHijo(lupe, "Rotulo FLORES DOÑA LUPE");
        FachadaLupe(lupe);
        // Globos de corazón amarrados al mostrador
        foreach (var (dx, col) in new[] { (-0.2f, new Color(1f, 0.15f, 0.3f)), (0.05f, new Color(1f, 0.4f, 0.6f)), (0.25f, new Color(0.95f, 0.15f, 0.25f)) })
        {
            var pos = lupe.TransformPoint(new Vector3(-1.2f + dx, 2.0f + dx, -3.0f));
            var gl = Esfera("Globo", pos, 0.32f, Mat("Globo " + col, col, emision: 0.4f), lupe, false);
            gl.transform.localScale = new Vector3(0.32f, 0.36f, 0.22f);
            Cilindro("Hilo", pos - Vector3.up * 0.5f, 0.008f, 0.9f, Mat("Hilo", Color.white), lupe, false);
        }

        // ---- Tiendita de la gasolinera ----
        Local(t, "Tiendita 24 horas", new Vector3(24.5f, 0, -26.6f), Vector3.forward, 7f, 5.6f,
              new Color(0.93f, 0.93f, 0.95f), new Color(0.15f, 0.65f, 0.35f), new Color(0.95f, 0.95f, 0.95f), "TIENDITA 24 HORAS", Color.white, 1.0f, -3.4f,
              new Look { piel = Munecos.TonosPiel[1], ropa = new Color(0.15f, 0.6f, 0.35f), ropa2 = new Color(0.15f, 0.15f, 0.2f), pelo = new Color(0.2f, 0.12f, 0.08f),
                         prenda = Prenda.Playera, peinado = Peinado.MediaCola, cara = "aburrido", ancho = 1.0f }, out var oxo);
        for (int i = 0; i < 3; i++)
            ModeloAlto("Cocina/fridge_B", oxo.TransformPoint(new Vector3(-3.0f, 0.06f, -1.2f - i * 1.1f)), oxo.eulerAngles.y + 90, 1.9f, oxo);
        Repisa(oxo, new Vector3(-0.4f, 0.06f, -5.3f), 0, 1.9f);
        QuitarHijo(oxo, "Letrero local"); QuitarHijo(oxo, "Rotulo TIENDITA 24 HORAS");
        FachadaTiendita(oxo);
    }

    static void Cubeta(Transform g, Vector3 p, Color col)
    {
        var tallo = Mat("Tallo flor", new Color(0.2f, 0.55f, 0.25f));
        Cilindro("Cubeta", p + Vector3.up * 0.14f, 0.3f, 0.28f, Mat("Cubeta flores", new Color(0.35f, 0.5f, 0.7f)), g, false);
        var flor = Mat("Flor " + ColorUtility.ToHtmlStringRGB(col), col, emision: 0.3f);
        for (int k = 0; k < 7; k++)
        {
            var off = new Vector3(Mathf.Cos(k * 0.9f) * 0.08f, 0, Mathf.Sin(k * 0.9f) * 0.08f);
            Cilindro("Tallo", p + off + Vector3.up * 0.42f, 0.015f, 0.5f, tallo, g, false);
            Esfera("Flor", p + off * 1.3f + Vector3.up * (0.68f + (k % 3) * 0.04f), 0.11f, flor, g, false);
        }
    }

    static void Pinata(Transform g, Vector3 p)
    {
        Cilindro("Cuerda piñata", p + Vector3.up * 0.35f, 0.01f, 0.7f, Mat("Hilo", Color.white), g, false);
        Esfera("Piñata", p, 0.4f, Mat("Piñata", new Color(1f, 0.55f, 0.2f), emision: 0.2f), g, false);
        var picos = new[] { Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back, Vector3.down };
        var cols = new[] { new Color(1f, 0.25f, 0.5f), new Color(0.3f, 0.7f, 1f), new Color(1f, 0.9f, 0.2f), new Color(0.4f, 0.9f, 0.4f), new Color(0.7f, 0.3f, 1f), new Color(1f, 0.25f, 0.5f) };
        for (int i = 0; i < picos.Length; i++)
        {
            var c = Cilindro("Pico", p + picos[i] * 0.3f, 0.12f, 0.28f, Mat("Pico piñata " + i, cols[i], emision: 0.2f), g, false);
            c.transform.rotation = Quaternion.FromToRotation(Vector3.up, picos[i]);
        }
    }

    // ================= GASOLINERA =================
    static void GasolineraNueva(Transform t)
    {
        var g = Grupo("Gasolinera", t);
        var c = new Vector3(24.5f, 0, -20.5f);
        var blanco = Mat("Gasolinera", new Color(0.94f, 0.94f, 0.96f));
        var verde = Mat("Gasolinera verde", new Color(0.12f, 0.62f, 0.34f), emision: 0.6f);
        var rojo = Mat("Gasolinera rojo", new Color(0.85f, 0.15f, 0.2f), emision: 0.3f);
        var concreto = Mat("Concreto", new Color(0.62f, 0.62f, 0.64f), contorno: 0);
        var gris = Mat("Gris bomba", new Color(0.25f, 0.27f, 0.3f));
        var luzTecho = Mat("Luz techo gasolinera", new Color(1f, 1f, 0.95f), emision: 2.4f, contorno: 0);
        Caja("Piso gasolinera", c + new Vector3(0, 0.03f, -1.5f), new Vector3(9f, 0.06f, 9.5f), concreto, g, false);
        // Techo con franja verde y paneles de luz por abajo
        Caja("Techo gasolinera", c + new Vector3(0, 4.1f, 0), new Vector3(8.4f, 0.35f, 6f), blanco, g, false);
        Caja("Franja gasolinera", c + new Vector3(0, 4.1f, 0), new Vector3(8.46f, 0.22f, 6.06f), verde, g, false);
        foreach (var x in new[] { -2.8f, 0f, 2.8f })
            foreach (var z in new[] { -1.6f, 1.6f })
                Caja("Panel luz", c + new Vector3(x, 3.91f, z), new Vector3(1.4f, 0.02f, 0.6f), luzTecho, g, false);
        // Faldón más alto con franjas y una línea de luz por abajo (antes era una tabla blanca lisa)
        Caja("Faldon gasolinera", c + new Vector3(0, 4.45f, 0), new Vector3(8.5f, 0.45f, 6.1f), blanco, g, false);
        Caja("Franja roja techo", c + new Vector3(0, 4.62f, 0), new Vector3(8.54f, 0.08f, 6.14f), rojo, g, false);
        Caja("Linea luz techo", c + new Vector3(0, 3.9f, 0), new Vector3(8.5f, 0.05f, 6.1f), Mat("Neon verde", new Color(0.4f, 1f, 0.6f), emision: 2.2f, contorno: 0), g, false);
        Rotulo(g, "GAS  ·  SERVICIO CUPIDO", c + new Vector3(0, 4.3f, 3.1f), Vector3.forward, 0.032f, Color.white);
        Rotulo(g, "SERVICIO CUPIDO", c + new Vector3(4.3f, 4.3f, 0), Vector3.right, 0.032f, Color.white);
        Rotulo(g, "♥", c + new Vector3(-3.6f, 4.42f, 3.1f), Vector3.forward, 0.05f, new Color(1f, 0.35f, 0.55f));
        // Rayas en el piso: carriles y flechas
        var pintura = Mat("Pintura piso", new Color(0.95f, 0.95f, 0.85f), emision: 0.15f, contorno: 0);
        foreach (var x in new[] { -4.2f, 0f, 4.2f })
            Caja("Raya carril", c + new Vector3(x, 0.065f, -0.5f), new Vector3(0.12f, 0.01f, 6.5f), pintura, g, false);
        foreach (var x in new[] { -1.1f, 1.1f })
        {
            Caja("Flecha", c + new Vector3(x, 0.065f, -0.8f), new Vector3(0.14f, 0.01f, 1.2f), pintura, g, false);
            foreach (var s in new[] { -1f, 1f })
                Caja("Punta flecha", c + new Vector3(x + s * 0.17f, 0.065f, -0.12f), new Vector3(0.12f, 0.01f, 0.55f), pintura, g, false).transform.rotation = Quaternion.Euler(0, s * -35f, 0);
        }
        var amarillo = Mat("Amarillo seguridad", new Color(1f, 0.8f, 0.1f));
        var negroP = Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f));
        int numero = 1;
        // Dos islas con dos bombas cada una
        foreach (var x in new[] { -2.2f, 2.2f })
        {
            Caja("Isla", c + new Vector3(x, 0.1f, 0), new Vector3(1.1f, 0.2f, 4.4f), Mat("Isla", new Color(0.85f, 0.85f, 0.8f)), g);
            Cilindro("Columna", c + new Vector3(x, 2.05f, 0), 0.32f, 3.9f, blanco, g);
            foreach (var z in new[] { -1.3f, 1.3f })
            {
                var b = c + new Vector3(x, 0.2f, z);
                Caja("Bomba", b + new Vector3(0, 0.8f, 0), new Vector3(0.6f, 1.6f, 0.75f), blanco, g);
                Caja("Bomba franja", b + new Vector3(0, 1.45f, 0), new Vector3(0.62f, 0.3f, 0.77f), verde, g, false);
                Caja("Bomba base", b + new Vector3(0, 0.1f, 0), new Vector3(0.64f, 0.2f, 0.79f), gris, g, false);
                // Número de la bomba arriba
                Caja("Numero bomba", b + new Vector3(0, 1.82f, 0), new Vector3(0.3f, 0.3f, 0.3f), rojo, g, false);
                foreach (var lado in new[] { -1f, 1f })
                    Rotulo(g, (numero).ToString(), b + new Vector3(lado * 0.16f, 1.83f, 0), lado > 0 ? Vector3.right : Vector3.left, 0.02f, Color.white);
                numero++;
                foreach (var lado in new[] { -1f, 1f })
                {
                    Caja("Pantalla bomba", b + new Vector3(lado * 0.31f, 1.1f, 0), new Vector3(0.02f, 0.22f, 0.42f), Mat("Pantalla bomba", new Color(0.3f, 0.95f, 0.6f), emision: 1.4f, contorno: 0), g, false);
                    Caja("Botones", b + new Vector3(lado * 0.31f, 0.82f, 0.1f), new Vector3(0.02f, 0.18f, 0.16f), gris, g, false);
                    // Manguera y pistola colgada
                    var m = Cilindro("Manguera", b + new Vector3(lado * 0.36f, 0.75f, -0.25f), 0.04f, 0.9f, gris, g, false);
                    m.transform.rotation = Quaternion.Euler(0, 0, lado * 8f);
                    Caja("Pistola", b + new Vector3(lado * 0.36f, 1.05f, -0.25f), new Vector3(0.08f, 0.18f, 0.1f), rojo, g, false);
                }
            }
        }
        // Postes amarillos en las puntas de las islas, bote de basura y cubeta con jalador
        foreach (var x in new[] { -2.2f, 2.2f })
        {
            foreach (var z in new[] { -2.45f, 2.45f })
            {
                Cilindro("Poste isla", c + new Vector3(x, 0.55f, z), 0.18f, 0.9f, amarillo, g);
                Cilindro("Franja poste", c + new Vector3(x, 0.75f, z), 0.19f, 0.12f, negroP, g, false);
            }
            Cilindro("Bote basura", c + new Vector3(x + 0.35f, 0.55f, 0), 0.38f, 0.7f, Mat("Bote verde", new Color(0.15f, 0.45f, 0.3f)), g);
            Cilindro("Cubeta", c + new Vector3(x - 0.38f, 0.38f, 0), 0.3f, 0.36f, Mat("Cubeta azul", new Color(0.2f, 0.45f, 0.85f)), g, false);
            var jal = Cilindro("Jalador", c + new Vector3(x - 0.38f, 0.75f, 0.05f), 0.03f, 0.8f, negroP, g, false);
            jal.transform.rotation = Quaternion.Euler(12, 0, 0);
        }
        // Exhibidor de aceites junto a la tienda
        var ex = c + new Vector3(-3.6f, 0, -4.3f);
        Caja("Exhibidor aceite", ex + new Vector3(0, 0.6f, 0), new Vector3(1.2f, 1.2f, 0.4f), rojo, g);
        for (int n = 0; n < 2; n++)
            for (int k = 0; k < 6; k++)
                Caja("Aceite", ex + new Vector3(-0.5f + k * 0.2f, 0.95f - n * 0.4f, 0.24f), new Vector3(0.14f, 0.26f, 0.1f), Mat(k % 2 == 0 ? "Aceite amarillo" : "Aceite azul", k % 2 == 0 ? new Color(1f, 0.8f, 0.15f) : new Color(0.15f, 0.35f, 0.8f)), g, false);
        Rotulo(g, "ACEITES", ex + new Vector3(0, 1.32f, 0.21f), Vector3.forward, 0.01f, Color.white);
        // Llantas apiladas junto al aire
        for (int k = 0; k < 3; k++)
            Cilindro("Llanta", c + new Vector3(3.3f, 0.14f + k * 0.26f, -3.9f), 0.7f, 0.25f, Mat("Llanta", new Color(0.08f, 0.08f, 0.09f)), g, k == 0);

        // Poste de precios junto a la banqueta
        var poste = new Vector3(29.2f, 0, -17.2f);
        Caja("Poste precios", poste + new Vector3(0, 2.2f, 0), new Vector3(0.25f, 4.4f, 0.25f), gris, g);
        Caja("Anuncio precios", poste + new Vector3(0, 4.6f, 0), new Vector3(0.2f, 1.9f, 1.5f), blanco, g, false);
        Caja("Anuncio franja", poste + new Vector3(0, 5.35f, 0), new Vector3(0.22f, 0.4f, 1.52f), verde, g, false);
        foreach (var (y, txt, col) in new[] { (4.9f, "REGULAR  23.99", new Color(0.1f, 0.6f, 0.3f)), (4.45f, "PREMIUM  25.49", new Color(0.85f, 0.15f, 0.2f)), (4.0f, "DIESEL  25.10", new Color(0.15f, 0.15f, 0.2f)) })
        {
            Rotulo(g, txt, poste + new Vector3(0.12f, y, 0), Vector3.right, 0.014f, col);
            Rotulo(g, txt, poste + new Vector3(-0.12f, y, 0), Vector3.left, 0.014f, col);
        }
        Rotulo(g, "GAS", poste + new Vector3(0.12f, 5.35f, 0), Vector3.right, 0.03f, Color.white);
        Rotulo(g, "GAS", poste + new Vector3(-0.12f, 5.35f, 0), Vector3.left, 0.03f, Color.white);
        // Aire y agua, y una cubeta con jalador
        Caja("Aire y agua", c + new Vector3(4.0f, 0.6f, -3.8f), new Vector3(0.4f, 1.2f, 0.35f), rojo, g);
        Caja("Letrero aire", c + new Vector3(4.0f, 1.35f, -3.8f), new Vector3(0.45f, 0.3f, 0.4f), blanco, g, false);
        Rotulo(g, "AIRE", c + new Vector3(4.0f, 1.37f, -3.58f), Vector3.forward, 0.008f, new Color(0.85f, 0.15f, 0.2f));
        var mang = Cilindro("Manguera aire", c + new Vector3(4.0f, 0.55f, -3.55f), 0.04f, 0.8f, negroP, g, false);
        mang.transform.rotation = Quaternion.Euler(70, 0, 0);
        Luz("Luz gasolinera", c + new Vector3(0, 3.6f, 0), new Color(0.9f, 1f, 0.95f), 2.2f, 10f, g);
    }

    // ================= FACHADA DEL RESTAURANTE =================
    static void Fachada(Transform raiz)
    {
        var g = Grupo("Fachada", raiz);
        var vino = Mat("Zoclo fachada", new Color(0.42f, 0.08f, 0.14f));
        var crema = Mat("Cornisa", new Color(0.98f, 0.9f, 0.78f));
        var laton = Mat("Laton", new Color(0.85f, 0.65f, 0.25f), emision: 0.2f);
        var negro = Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f));
        // Zoclo de azulejo vino, cornisa crema arriba y pilastras en las orillas del comedor
        // Zoclo de la fachada, cortado en la puerta (antes pasaba por enfrente de la entrada como una tabla)
        Caja("Zoclo", new Vector3(6.35f, 0.3f, -0.13f), new Vector3(12.7f, 0.6f, 0.06f), vino, g, false);
        Caja("Zoclo", new Vector3(14.55f, 0.3f, -0.13f), new Vector3(0.9f, 0.6f, 0.06f), vino, g, false);
        Caja("Cornisa", new Vector3(13f, 3.42f, -0.16f), new Vector3(26.2f, 0.18f, 0.12f), crema, g, false);
        Caja("Cornisa 2", new Vector3(13f, 3.28f, -0.12f), new Vector3(26.1f, 0.08f, 0.06f), crema, g, false);
        foreach (var x in new[] { 0.15f, 11.95f, 14.85f })
            Caja("Pilastra", new Vector3(x, 1.7f, -0.13f), new Vector3(0.3f, 3.4f, 0.08f), crema, g, false);
        // Repisa de la ventana y jardineras con flores
        Caja("Repisa ventana", new Vector3(6.2f, 0.97f, -0.12f), new Vector3(10.6f, 0.06f, 0.24f), crema, g, false);
        var cols = new[] { new Color(1f, 0.3f, 0.45f), new Color(1f, 0.85f, 0.3f), Color.white, new Color(0.9f, 0.45f, 0.9f) };
        for (float x = 1.6f; x < 11f; x += 2.4f)
        {
            Caja("Jardinera", new Vector3(x + 0.6f, 0.35f, -0.32f), new Vector3(1.6f, 0.5f, 0.4f), Mat("Jardinera", new Color(0.35f, 0.22f, 0.16f)), g);
            Caja("Tierra", new Vector3(x + 0.6f, 0.61f, -0.32f), new Vector3(1.5f, 0.03f, 0.32f), Mat("Tierra", new Color(0.22f, 0.15f, 0.1f), contorno: 0), g, false);
            for (int k = 0; k < 7; k++)
            {
                var p = new Vector3(x + 0.05f + k * 0.18f, 0.72f + (k % 2) * 0.06f, -0.32f + ((k % 3) - 1) * 0.08f);
                Esfera("Hojas", p - Vector3.up * 0.04f, 0.16f, Mat("Hoja", new Color(0.25f, 0.55f, 0.3f)), g, false);
                Esfera("Flor jardinera", p + Vector3.up * 0.05f, 0.1f, Mat("Flor " + ColorUtility.ToHtmlStringRGB(cols[k % 4]), cols[k % 4], emision: 0.3f), g, false);
            }
        }
        // Toldo a rayas sobre la ventana y otro sobre la puerta (debajo del letrero de Cupido)
        for (int i = 0; i < 22; i++)
        {
            var r = Caja("Toldo fachada", new Vector3(0.95f + (i + 0.5f) * 0.48f, 2.72f, -0.55f), new Vector3(0.48f, 0.05f, 1.1f), Mat(i % 2 == 0 ? "Toldo" : "Toldo crema", i % 2 == 0 ? new Color(0.85f, 0.15f, 0.3f) : new Color(0.98f, 0.92f, 0.82f)), g, false);
            r.transform.rotation = Quaternion.Euler(-20, 0, 0);
        }
        Caja("Faldon toldo", new Vector3(6.23f, 2.5f, -1.06f), new Vector3(10.56f, 0.2f, 0.03f), Mat("Toldo", new Color(0.85f, 0.15f, 0.3f)), g, false);
        // Farolitos a los lados de la puerta
        foreach (var x in new[] { 12.45f, 14.35f })
        {
            Caja("Placa farolito", new Vector3(x, 2.1f, -0.12f), new Vector3(0.14f, 0.24f, 0.04f), negro, g, false);
            Caja("Farolito", new Vector3(x, 2.05f, -0.28f), new Vector3(0.2f, 0.32f, 0.2f), negro, g, false);
            Caja("Vidrio farolito", new Vector3(x, 2.05f, -0.28f), new Vector3(0.16f, 0.24f, 0.21f), Mat("Tulipa", new Color(1f, 0.82f, 0.55f), emision: 2.2f), g, false);
        }
        Caja("Marco puerta", new Vector3(12.75f, 1.25f, -0.13f), new Vector3(0.12f, 2.5f, 0.08f), laton, g, false);
        Caja("Marco puerta", new Vector3(14.05f, 1.25f, -0.13f), new Vector3(0.12f, 2.5f, 0.08f), laton, g, false);
        Caja("Tapete entrada", new Vector3(13.4f, 0.09f, -0.6f), new Vector3(1.2f, 0.02f, 0.7f), Mat("Tapete", new Color(0.45f, 0.15f, 0.2f), contorno: 0), g, false);
        // Muro de la cocina: ventanitas altas con su rejilla
        foreach (var x in new[] { 17.5f, 21f, 24.5f })
        {
            Caja("Ventanita cocina", new Vector3(x, 2.4f, -0.12f), new Vector3(1.2f, 0.6f, 0.04f), Mat("Ventana encendida", new Color(1f, 0.8f, 0.45f), emision: 1.6f, contorno: 0), g, false);
            for (int k = 0; k < 4; k++) Caja("Rejilla", new Vector3(x - 0.45f + k * 0.3f, 2.4f, -0.15f), new Vector3(0.03f, 0.62f, 0.03f), negro, g, false);
        }
    }

    // ================= SEMÁFOROS Y CRUCES =================
    // Solo donde la gente cruza: enfrente del restaurante (hacia el parque) y en la calle de atrás (hacia Don Chuy).
    static void SemaforosYCruces(Transform t, Transform choques)
    {
        var blanco = Mat("Cebra", new Color(0.95f, 0.95f, 0.95f), emision: 0.2f, contorno: 0);
        // (centro del cruce, ¿la calle corre en x?, ancho de la calle)
        foreach (var (c, enX, ancho) in new[] { (new Vector3(13.4f, 0, -6.1f), true, 6.6f), (new Vector3(8f, 0, -38f), true, 8f), (new Vector3(-19f, 0, -16f), false, 8f), (new Vector3(-14.3f, 0, -6.1f), true, 6.6f), (new Vector3(30.3f, 0, -6.1f), true, 6.6f) })
        {
            for (float k = -ancho / 2 + 0.4f; k < ancho / 2 - 0.2f; k += 0.8f)
                Caja("Cebra", c + (enX ? new Vector3(0, 0.035f, k) : new Vector3(k, 0.035f, 0)), enX ? new Vector3(2.2f, 0.01f, 0.45f) : new Vector3(0.45f, 0.01f, 2.2f), blanco, t, false);
        }
        // Semáforo antes del cruce del restaurante, viendo a los autos que vienen (van hacia +x)
        // y otro en la calle de atrás (ahí los autos van hacia -x)
        foreach (var (p, haciaAutos) in new[] { (new Vector3(11.8f, 0, -2.5f), Vector3.left), (new Vector3(9.6f, 0, -33.6f), Vector3.right) })
            Choque(ModeloAlto("Ciudad/trafficlight_A", p, Quaternion.LookRotation(haciaAutos).eulerAngles.y, 3.3f, t), choques);
    }

    // ================= HUECOS ENTRE EDIFICIOS =================
    // Entre dos edificios vecinos: barda con reja y un patiecito (pasto, arbusto, árbol), para que no parezca hueco.
    static void TaparHuecos(Transform t, List<Bounds> fila, Vector3 frente, Transform choques)
    {
        bool enX = Mathf.Abs(frente.z) > 0.5f;   // la fila corre a lo largo de x
        fila.Sort((a, b) => enX ? a.center.x.CompareTo(b.center.x) : a.center.z.CompareTo(b.center.z));
        var ladrillo = Mat("Barda patio", new Color(0.72f, 0.42f, 0.36f));
        var reja = Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f));
        var pasto = Mat("Pasto parque", new Color(0.25f, 0.45f, 0.3f), contorno: 0);
        for (int i = 0; i + 1 < fila.Count; i++)
        {
            var a = fila[i]; var b = fila[i + 1];
            float ini = enX ? a.max.x : a.max.z, fin = enX ? b.min.x : b.min.z;
            float hueco = fin - ini;
            if (hueco < 0.3f || hueco > 14f) continue;
            float medio = (ini + fin) / 2;
            // La línea del frente: la cara de los edificios hacia la calle
            float lineaFrente = enX ? (frente.z > 0 ? Mathf.Max(a.max.z, b.max.z) : Mathf.Min(a.min.z, b.min.z))
                                    : (frente.x > 0 ? Mathf.Max(a.max.x, b.max.x) : Mathf.Min(a.min.x, b.min.x));
            float lineaFondo = enX ? (frente.z > 0 ? Mathf.Min(a.min.z, b.min.z) : Mathf.Max(a.max.z, b.max.z))
                                   : (frente.x > 0 ? Mathf.Min(a.min.x, b.min.x) : Mathf.Max(a.max.x, b.max.x));
            Vector3 P(float along, float across, float y) => enX ? new Vector3(along, y, across) : new Vector3(across, y, along);
            Vector3 S(float along, float across, float y) => enX ? new Vector3(along, y, across) : new Vector3(across, y, along);
            float prof = Mathf.Abs(lineaFrente - lineaFondo);
            float fondoMedio = (lineaFrente + lineaFondo) / 2;
            // Pasto del patio y barda del fondo (alta) para que no se vea el vacío
            Caja("Patio", P(medio, fondoMedio, 0.03f), S(hueco, prof, 0.06f), pasto, t, false);
            Caja("Barda fondo patio", P(medio, lineaFondo, 1.5f), S(hueco + 0.2f, 0.25f, 3f), ladrillo, t);
            // Frente: murete con reja y una puertita
            float frenteZ = lineaFrente - Mathf.Sign(lineaFrente - lineaFondo) * 0.12f;
            Caja("Murete patio", P(medio, frenteZ, 0.3f), S(hueco, 0.25f, 0.6f), ladrillo, t);
            Caja("Reja patio", P(medio, frenteZ, 1.2f), S(hueco, 0.05f, 1.2f), reja, t);
            for (float k = ini + 0.2f; k < fin - 0.1f; k += 0.25f)
                Caja("Barrote", P(k, frenteZ, 1.2f), S(0.04f, 0.06f, 1.2f), reja, t, false);
            // Árbol y arbustos adentro
            if (hueco > 2.2f) Arbol(t, P(medio, fondoMedio, 0), Mathf.Clamp(hueco / 5f, 0.6f, 1.1f));
            ModeloAlto("Ciudad/bush", P(ini + 0.6f, frenteZ - Mathf.Sign(lineaFrente - lineaFondo) * 0.6f, 0), 30, 0.8f, t);
            ModeloAlto("Ciudad/bush", P(fin - 0.6f, frenteZ - Mathf.Sign(lineaFrente - lineaFondo) * 0.6f, 0), 120, 0.8f, t);
        }
    }

    // ================= AUTOS (KayKit, CC0) =================
    static readonly string[] autos = { "car_sedan", "car_taxi", "car_stationwagon", "car_hatchback", "car_police" };

    // Un auto de modelo, envuelto para que su frente apunte a +x (como los de Autos.cs)
    static GameObject AutoModelo(Transform padre, string nombre, float largo = 4.2f)
    {
        var env = new GameObject(nombre);
        env.transform.SetParent(padre, false);
        var m = Modelo("Ciudad/" + nombre, Vector3.zero, 90f, Vector3.one, env.transform);
        foreach (var mc in m.GetComponentsInChildren<MeshCollider>()) Object.DestroyImmediate(mc);
        var b = Limites(m);
        float k = largo / Mathf.Max(b.size.x, b.size.z);
        m.transform.localScale *= k;
        b = Limites(m);
        m.transform.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);
        return env;
    }

    static void CocheModelo(Transform t, Vector3 p, float yaw, int cual)
    {
        var a = AutoModelo(t, autos[cual % autos.Length]);
        a.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
        var col = a.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.8f, 0); col.size = new Vector3(4.2f, 1.6f, 1.8f);
    }

    static void TraficoModelos(Transform raiz)
    {
        var tr = new GameObject("Trafico").AddComponent<Trafico>();
        var plantillas = new List<GameObject>();
        foreach (var n in new[] { "car_sedan", "car_taxi", "car_hatchback", "car_stationwagon" })
        {
            var a = AutoModelo(tr.transform, n);
            a.SetActive(false);
            plantillas.Add(a);
        }
        tr.modelos = plantillas.ToArray();
    }

    // ================= LA VAN POR FUERA =================
    // Solo adornos (sin choques) pegados a la carrocería: franja de dos tonos, defensas cromadas, parrilla, calaveras,
    // espejos, ventanas de la cabina, salpicaderas, rines, canastilla en el techo y placa. Así deja de parecer una caja.
    static void VanPorFuera(Transform t, float x0, float x1, float z0, float z1, float piso, float techo, Material cuerpo)
    {
        var crema = Mat("Van crema", new Color(0.97f, 0.93f, 0.85f));
        var cromo = Mat("Cromo van", new Color(0.82f, 0.84f, 0.88f), emision: 0.15f);
        var negro = Mat("Hule van", new Color(0.09f, 0.09f, 0.11f));
        var vidrio = Mat("Vidrio cabina", new Color(0.15f, 0.2f, 0.32f), emision: 0.25f, contorno: 0);
        var rojo = Mat("Calavera", new Color(1f, 0.1f, 0.12f), emision: 1.6f, contorno: 0);
        var ambar = Mat("Direccional", new Color(1f, 0.6f, 0.1f), emision: 1.4f, contorno: 0);
        float cz = (z0 + z1) / 2, ancho = z1 - z0;
        const float e = 0.03f;   // cuánto sobresalen los adornos de la lámina

        // Franja crema de dos tonos a lo largo de los dos lados, y un filete más delgado arriba
        foreach (var (z, s) in new[] { (z1, 1f), (z0, -1f) })
        {
            Caja("Franja van", new Vector3((x0 + 9.6f) / 2, 0.95f, z + s * e), new Vector3(9.6f - x0, 0.32f, 0.02f), crema, t, false);
            Caja("Filete van", new Vector3((x0 + 9.6f) / 2, 1.18f, z + s * e), new Vector3(9.6f - x0, 0.05f, 0.02f), Mat("Filete", new Color(1f, 0.75f, 0.3f), emision: 0.3f), t, false);
            // Salpicaderas oscuras sobre las llantas y rines cromados
            foreach (var x in new[] { 3.9f, 7.6f })
            {
                Caja("Salpicadera", new Vector3(x, 0.78f, z + s * e), new Vector3(0.95f, 0.14f, 0.03f), negro, t, false);
                var rin = Cilindro("Rin", new Vector3(x, 0.35f, z + s * 0.2f), 0.36f, 0.04f, cromo, t, false);
                rin.transform.rotation = Quaternion.Euler(90, 0, 0);
                var tapon = Cilindro("Tapon", new Vector3(x, 0.35f, z + s * 0.22f), 0.12f, 0.03f, negro, t, false);
                tapon.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
            // Ventana lateral de la cabina, manija y espejo
            Caja("Ventana cabina", new Vector3(8.55f, 1.55f, z + s * e), new Vector3(0.8f, 0.5f, 0.02f), vidrio, t, false);
            Caja("Manija", new Vector3(8.25f, 1.12f, z + s * (e + 0.01f)), new Vector3(0.16f, 0.04f, 0.03f), cromo, t, false);
            Caja("Brazo espejo", new Vector3(8.95f, 1.45f, z + s * 0.12f), new Vector3(0.05f, 0.05f, 0.22f), negro, t, false);
            Caja("Espejo", new Vector3(8.95f, 1.45f, z + s * 0.27f), new Vector3(0.08f, 0.26f, 0.14f), negro, t, false);
            Caja("Raya puerta", new Vector3(8.02f, 0.9f, z + s * e), new Vector3(0.02f, 1.3f, 0.025f), negro, t, false);
            // Direccional en la esquina del cofre
            Caja("Direccional lado", new Vector3(9.45f, 0.95f, z + s * e), new Vector3(0.14f, 0.08f, 0.02f), ambar, t, false);
        }
        // Frente: parabrisas inclinado, parrilla, defensa, placa
        var para = Caja("Parabrisas inclinado", new Vector3(9.12f, 1.6f, cz), new Vector3(0.04f, 0.72f, ancho - 0.25f), vidrio, t, false);
        para.transform.rotation = Quaternion.Euler(0, 0, 18);
        Caja("Moldura parabrisas", new Vector3(9.0f, 1.98f, cz), new Vector3(0.1f, 0.05f, ancho - 0.2f), negro, t, false);
        Caja("Parrilla", new Vector3(9.61f, 0.82f, cz), new Vector3(0.03f, 0.36f, ancho - 0.9f), negro, t, false);
        for (int i = 0; i < 4; i++)
            Caja("Barra parrilla", new Vector3(9.63f, 0.7f + i * 0.08f, cz), new Vector3(0.02f, 0.025f, ancho - 0.95f), cromo, t, false);
        Caja("Defensa del", new Vector3(9.66f, 0.42f, cz), new Vector3(0.14f, 0.18f, ancho + 0.08f), cromo, t, false);
        Caja("Placa del", new Vector3(9.74f, 0.42f, cz), new Vector3(0.02f, 0.14f, 0.42f), Mat("Placa", new Color(0.95f, 0.95f, 0.85f)), t, false);
        Rotulo(t, "CUP-1D0", new Vector3(9.755f, 0.42f, cz), Vector3.right, 0.006f, new Color(0.1f, 0.2f, 0.5f));
        // Atrás: calaveras, defensa y placa (las puertas de atrás están abiertas)
        foreach (var z in new[] { z0 + 0.12f, z1 - 0.12f })
        {
            Caja("Calavera", new Vector3(x0 - e, 1.05f, z), new Vector3(0.03f, 0.45f, 0.14f), rojo, t, false);
            Caja("Direccional atras", new Vector3(x0 - e, 0.75f, z), new Vector3(0.03f, 0.12f, 0.14f), ambar, t, false);
        }
        Caja("Defensa atras", new Vector3(x0 - 0.08f, 0.38f, cz), new Vector3(0.14f, 0.16f, ancho + 0.08f), cromo, t, false);
        Cilindro("Escape", new Vector3(x0 + 0.1f, 0.22f, z0 + 0.4f), 0.07f, 0.4f, negro, t, false).transform.rotation = Quaternion.Euler(0, 0, 90);
        // Canastilla en el techo (y la antena de espía ya estaba)
        foreach (var z in new[] { z0 + 0.3f, z1 - 0.3f })
            Caja("Riel techo", new Vector3((x0 + x1) / 2 + 0.4f, techo + 0.17f, z), new Vector3(3.6f, 0.05f, 0.05f), negro, t, false);
        for (int i = 0; i < 5; i++)
            Caja("Travesaño", new Vector3(x0 + 1.0f + i * 0.85f, techo + 0.17f, cz), new Vector3(0.05f, 0.05f, ancho - 0.6f), negro, t, false);
        foreach (var x in new[] { x0 + 1.0f, x0 + 4.4f })
            foreach (var z in new[] { z0 + 0.3f, z1 - 0.3f })
                Caja("Pata riel", new Vector3(x, techo + 0.1f, z), new Vector3(0.05f, 0.14f, 0.05f), negro, t, false);
        Caja("Escalera trasera", new Vector3(x0 - 0.04f, 1.9f, z1 - 0.2f), new Vector3(0.04f, 1.9f, 0.04f), cromo, t, false);
        for (int i = 0; i < 5; i++)
            Caja("Peldaño", new Vector3(x0 - 0.06f, 1.2f + i * 0.35f, z1 - 0.2f), new Vector3(0.04f, 0.03f, 0.2f), cromo, t, false);
    }

    // ================= ESQUINAS =================
    // Las esquinas de las banquetas que se veían vacías: basureros, hidrantes, bancas, cajas de periódico, arbustos
    static void EsquinasLlenas(Transform raiz)
    {
        var t = Grupo("Esquinas", raiz);
        var cosas = new (string modelo, Vector3 p, float yaw, float alto, bool choca)[]
        {
            // Siempre en la esquina de adentro (del lado de los edificios), para no estorbar a la gente
            ("trash_A", new Vector3(-13.95f, 0.08f, -11.05f), 0, 0.95f, true),
            ("box_A", new Vector3(29.95f, 0.08f, -11.05f), 180, 0.95f, true),
            ("bush", new Vector3(-13.85f, 0.08f, -32.85f), 0, 0.8f, false),
            ("trash_B", new Vector3(29.95f, 0.08f, -32.85f), 0, 0.95f, true),
            ("bench", new Vector3(35.6f, 0.08f, -0.35f), 180, 0.85f, true),
            ("trash_B", new Vector3(-24.65f, 0.08f, -43.65f), 0, 0.95f, true),
            ("firehydrant", new Vector3(-24.65f, 0.08f, -3.4f), 0, 0.75f, true),
            ("box_B", new Vector3(40.65f, 0.08f, -43.65f), 180, 0.95f, true),
            ("trash_A", new Vector3(12.2f, 0.08f, -43.65f), 180, 0.95f, true),
        };
        foreach (var c in cosas)
        {
            var m = ModeloAlto("Ciudad/" + c.modelo, c.p, c.yaw, c.alto, t);
            if (c.choca) Choque(m, t);
        }
        Fijar(t);
    }
}
