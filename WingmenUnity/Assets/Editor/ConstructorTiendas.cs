// Las tres tiendas de la calle, cada una con su personalidad (antes eran la misma caja con un letrero negro):
//  · Abarrotes Don Chuy: letrero pintado a mano, cortinas metálicas, tiras de botanas colgando y anaqueles llenos.
//  · Flores Doña Lupe: letrero blanco con flores, ventanas de herrería, jardineras, macetas colgantes y enredadera.
//  · Tiendita 24 horas: franja luminosa con su "24 HRS", carteles en los vidrios y hielera afuera.
// Los anaqueles de enfrente quedan detrás de los aparadores para que la mercancía se vea desde la calle.
using UnityEngine;

public static partial class ConstructorEscena
{
    static void QuitarHijo(Transform g, string nombre)
    {
        for (int i = g.childCount - 1; i >= 0; i--)
            if (g.GetChild(i).name == nombre) Object.DestroyImmediate(g.GetChild(i).gameObject);
    }

    // Anaquel con mercancía de colores. local = en el piso, en coordenadas del local; mira = giro local (0 = hacia la calle).
    static void Anaquel(Transform g, Vector3 local, float mira, float ancho, float alto, int semilla, Color colorMueble)
    {
        var rot = g.rotation * Quaternion.Euler(0, mira, 0);
        Vector3 P(float x, float y, float z) => g.TransformPoint(local) + rot * new Vector3(x, y, z);
        var mueble = Mat("Anaquel " + ColorUtility.ToHtmlStringRGB(colorMueble), colorMueble);
        const float fondo = 0.4f;
        var atras = Caja("Anaquel fondo", P(0, alto / 2, -fondo / 2), new Vector3(ancho, alto, 0.04f), mueble, g);
        atras.transform.rotation = rot;
        foreach (var s in new[] { -1f, 1f })
            Caja("Anaquel lado", P(s * ancho / 2, alto / 2, 0), new Vector3(0.04f, alto, fondo), mueble, g, false).transform.rotation = rot;
        var colores = new[] { new Color(0.95f, 0.25f, 0.2f), new Color(1f, 0.8f, 0.2f), new Color(0.2f, 0.55f, 0.95f), new Color(0.3f, 0.75f, 0.35f),
                              new Color(1f, 0.5f, 0.15f), new Color(0.85f, 0.35f, 0.75f), new Color(0.95f, 0.95f, 0.9f), new Color(0.55f, 0.3f, 0.15f) };
        var rnd = new System.Random(semilla);
        int niveles = 4;
        for (int n = 0; n < niveles; n++)
        {
            float y = 0.12f + n * (alto - 0.2f) / niveles;
            Caja("Entrepaño", P(0, y, 0), new Vector3(ancho - 0.04f, 0.03f, fondo), mueble, g, false).transform.rotation = rot;
            float x = -ancho / 2 + 0.1f;
            while (x < ancho / 2 - 0.1f)
            {
                var col = colores[rnd.Next(colores.Length)];
                var m = Mat("Producto " + ColorUtility.ToHtmlStringRGB(col), col, emision: 0.12f, contorno: 0.8f);
                int tipo = rnd.Next(3);
                float w;
                if (tipo == 0) { w = 0.16f; float h = 0.18f + (float)rnd.NextDouble() * 0.1f; Caja("Caja producto", P(x + w / 2, y + h / 2 + 0.015f, 0.02f), new Vector3(w - 0.02f, h, 0.22f), m, g, false).transform.rotation = rot; }
                else if (tipo == 1) { w = 0.1f; for (int k = 0; k < 2; k++) Cilindro("Lata", P(x + w / 2, y + 0.075f + k * 0.15f, 0.05f), 0.085f, 0.14f, m, g, false); }
                else { w = 0.1f; Cilindro("Botella", P(x + w / 2, y + 0.14f, 0.05f), 0.08f, 0.26f, m, g, false); }
                x += w + 0.02f;
            }
        }
    }

    // ---------------- Abarrotes Don Chuy ----------------
    static void FachadaChuy(Transform g)
    {
        Vector3 L(float x, float y, float z) => g.TransformPoint(new Vector3(x, y, z));
        var rot = g.rotation;
        Caja("Letrero pintado", L(0, 3.05f, 0.12f), new Vector3(5.6f, 0.56f, 0.04f), Mat("Letrero amarillo", new Color(1f, 0.84f, 0.22f)), g, false).transform.rotation = rot;
        foreach (var y in new[] { 2.78f, 3.32f })
            Caja("Orilla letrero", L(0, y, 0.13f), new Vector3(5.6f, 0.05f, 0.05f), Mat("Puesto rojo", new Color(0.85f, 0.12f, 0.18f)), g, false).transform.rotation = rot;
        Rotulo(g, "ABARROTES", L(0, 3.12f, 0.15f), g.forward, 0.034f, new Color(0.78f, 0.08f, 0.14f));
        Rotulo(g, "« DON CHUY »", L(0, 2.9f, 0.15f), g.forward, 0.016f, new Color(0.1f, 0.25f, 0.6f));
        // Zoclo amarillo con franja roja
        foreach (var s in new[] { -1f, 1f })
        {
            float cx = s * 2.15f;
            Caja("Zoclo chuy", L(cx, 0.45f, 0.01f), new Vector3(2.7f, 0.9f, 0.02f), Mat("Zoclo amarillo", new Color(1f, 0.84f, 0.3f), contorno: 0), g, false).transform.rotation = rot;
            Caja("Franja chuy", L(cx, 0.86f, 0.02f), new Vector3(2.7f, 0.08f, 0.02f), Mat("Puesto rojo", new Color(0.85f, 0.12f, 0.18f)), g, false).transform.rotation = rot;
            // Cortina metálica enrollada arriba del aparador
            var rollo = Cilindro("Cortina enrollada", L(cx, 2.52f, 0.1f), 0.16f, 2.7f, Mat("Cortina metal", new Color(0.6f, 0.62f, 0.66f)), g, false);
            rollo.transform.rotation = rot * Quaternion.Euler(0, 0, 90);
            // Tiras de botanas colgando junto a la puerta
            float xt = s * 1.0f;
            Cilindro("Cordon botanas", L(xt, 1.95f, 0.18f), 0.01f, 0.95f, Mat("Hilo", Color.white), g, false);
            for (int i = 0; i < 5; i++)
            {
                var col = new[] { new Color(1f, 0.3f, 0.2f), new Color(1f, 0.8f, 0.15f), new Color(0.2f, 0.6f, 1f), new Color(0.3f, 0.8f, 0.3f), new Color(1f, 0.5f, 0.1f) }[(i + (s > 0 ? 2 : 0)) % 5];
                Caja("Botana", L(xt, 2.3f - i * 0.18f, 0.2f), new Vector3(0.18f, 0.16f, 0.05f), Mat("Botana " + ColorUtility.ToHtmlStringRGB(col), col, emision: 0.15f), g, false).transform.rotation = rot * Quaternion.Euler(0, 0, (i % 2 == 0 ? 6 : -6));
            }
        }
        // Letrerito "ABIERTO" en el aparador
        Caja("Abierto", L(-2.15f, 2.1f, -0.06f), new Vector3(0.7f, 0.22f, 0.02f), Mat("Letrero fondo", new Color(0.12f, 0.05f, 0.12f)), g, false).transform.rotation = rot;
        Rotulo(g, "ABIERTO", L(-2.15f, 2.1f, -0.04f), g.forward, 0.008f, new Color(0.3f, 1f, 0.5f));
        Rotulo(g, "HAY HIELO · RECARGAS", L(2.15f, 2.15f, -0.04f), g.forward, 0.006f, new Color(1f, 0.95f, 0.7f));
        // Anaqueles detrás de los aparadores (se ven desde la calle)
        Anaquel(g, new Vector3(-2.15f, 0.06f, -0.65f), 0, 2.4f, 1.9f, 1, new Color(0.85f, 0.8f, 0.7f));
        Anaquel(g, new Vector3(2.15f, 0.06f, -0.65f), 0, 2.4f, 1.9f, 2, new Color(0.85f, 0.8f, 0.7f));
        Luz("Luz aparador chuy", L(0, 2.6f, -1.3f), new Color(1f, 0.92f, 0.8f), 1.2f, 5f, g);
    }

    // ---------------- Flores Doña Lupe ----------------
    static void FachadaLupe(Transform g)
    {
        Vector3 L(float x, float y, float z) => g.TransformPoint(new Vector3(x, y, z));
        var rot = g.rotation;
        var blanco = Mat("Herreria blanca", new Color(0.97f, 0.96f, 0.93f));
        Caja("Letrero flores", L(0, 3.05f, 0.12f), new Vector3(4.8f, 0.58f, 0.04f), blanco, g, false).transform.rotation = rot;
        foreach (var y in new[] { 2.76f, 3.34f })
            Caja("Orilla letrero", L(0, y, 0.13f), new Vector3(4.8f, 0.04f, 0.05f), Mat("Rosa fuerte", new Color(0.92f, 0.25f, 0.5f)), g, false).transform.rotation = rot;
        Rotulo(g, "Florería", L(0, 3.13f, 0.15f), g.forward, 0.03f, new Color(0.9f, 0.2f, 0.45f));
        Rotulo(g, "DOÑA LUPE", L(0, 2.9f, 0.15f), g.forward, 0.014f, new Color(0.2f, 0.5f, 0.3f));
        var colores = new[] { new Color(1f, 0.2f, 0.35f), new Color(1f, 0.85f, 0.2f), new Color(0.95f, 0.5f, 0.9f), Color.white, new Color(1f, 0.5f, 0.2f), new Color(0.6f, 0.4f, 1f) };
        var hoja = Mat("Hoja enredadera", new Color(0.25f, 0.55f, 0.3f));
        // Ramos de flores en las puntas del letrero
        foreach (var s in new[] { -1f, 1f })
            for (int i = 0; i < 7; i++)
                Bolita("Flor letrero", L(s * (2.4f - (i % 3) * 0.12f), 3.0f + (i / 3) * 0.14f, 0.2f), 0.16f, Mat("Flor " + ColorUtility.ToHtmlStringRGB(colores[i % 6]), colores[i % 6], emision: 0.3f), g, false);
        foreach (var s in new[] { -1f, 1f })
        {
            float cx = s * 1.95f, anc = 2.3f;
            // Herrería de la ventana (cruz) y jardinera abajo
            Caja("Parteluz", L(cx, 1.65f, 0.0f), new Vector3(0.05f, 1.5f, 0.05f), blanco, g, false).transform.rotation = rot;
            Caja("Travesaño", L(cx, 1.75f, 0.0f), new Vector3(anc, 0.05f, 0.05f), blanco, g, false).transform.rotation = rot;
            Caja("Jardinera", L(cx, 0.98f, 0.2f), new Vector3(anc - 0.1f, 0.2f, 0.28f), Mat("Jardinera verde", new Color(0.2f, 0.45f, 0.3f)), g, false).transform.rotation = rot;
            for (int i = 0; i < 11; i++)
                Bolita("Flor jardinera", L(cx - anc / 2 + 0.15f + i * 0.2f, 1.15f + (i % 2) * 0.05f, 0.2f + (i % 3 - 1) * 0.06f), 0.15f, Mat("Flor " + ColorUtility.ToHtmlStringRGB(colores[(i + (s > 0 ? 3 : 0)) % 6]), colores[(i + (s > 0 ? 3 : 0)) % 6], emision: 0.3f), g, false);
            // Maceta colgante junto a la puerta
            var mc = L(s * 1.05f, 2.15f, 0.35f);
            Cilindro("Cadena maceta", mc + Vector3.up * 0.28f, 0.01f, 0.5f, Mat("Metal oscuro", new Color(0.15f, 0.13f, 0.17f)), g, false);
            Esfera("Maceta colgante", mc, 0.34f, hoja, g, false);
            for (int i = 0; i < 6; i++)
                Bolita("Flor colgante", mc + new Vector3(Mathf.Cos(i) * 0.15f, -0.05f + (i % 2) * 0.1f, Mathf.Sin(i) * 0.15f), 0.11f, Mat("Flor " + ColorUtility.ToHtmlStringRGB(colores[i % 6]), colores[i % 6], emision: 0.3f), g, false);
            // Enredadera que sube por la orilla
            for (int i = 0; i < 14; i++)
                Esfera("Enredadera", L(s * (3.12f - (i % 2) * 0.1f), 0.3f + i * 0.2f, 0.06f), 0.2f + (i % 3) * 0.04f, hoja, g, false);
        }
        Luz("Luz aparador lupe", L(0, 2.6f, -1.2f), new Color(1f, 0.85f, 0.9f), 1.1f, 5f, g);
    }

    // ---------------- Tiendita 24 horas ----------------
    static void FachadaTiendita(Transform g)
    {
        Vector3 L(float x, float y, float z) => g.TransformPoint(new Vector3(x, y, z));
        var rot = g.rotation;
        Caja("Franja luminosa", L(0, 3.02f, 0.13f), new Vector3(7.1f, 0.64f, 0.06f), Mat("Franja tiendita", new Color(0.12f, 0.6f, 0.34f), emision: 0.9f, contorno: 0), g, false).transform.rotation = rot;
        Caja("Orilla franja", L(0, 2.72f, 0.15f), new Vector3(7.1f, 0.05f, 0.05f), Mat("Franja amarilla", new Color(1f, 0.85f, 0.2f), emision: 1f, contorno: 0), g, false).transform.rotation = rot;
        Rotulo(g, "TIENDITA", L(-0.6f, 3.03f, 0.18f), g.forward, 0.03f, Color.white);
        var circulo = Cilindro("Sello 24", L(2.6f, 3.02f, 0.2f), 0.78f, 0.06f, Mat("Sello amarillo", new Color(1f, 0.85f, 0.2f), emision: 1.2f, contorno: 0), g, false);
        circulo.transform.rotation = rot * Quaternion.Euler(90, 0, 0);
        Rotulo(g, "24", L(2.6f, 3.1f, 0.25f), g.forward, 0.03f, new Color(0.8f, 0.1f, 0.15f));
        Rotulo(g, "HRS", L(2.6f, 2.84f, 0.25f), g.forward, 0.013f, new Color(0.8f, 0.1f, 0.15f));
        // Carteles pegados en los vidrios
        foreach (var (x, y, txt, fondo, letra) in new[] {
                     (-2.7f, 1.95f, "CAFÉ $15", new Color(0.45f, 0.28f, 0.15f), new Color(1f, 0.92f, 0.8f)),
                     (-1.55f, 1.45f, "2 x 1", new Color(0.9f, 0.15f, 0.2f), new Color(1f, 0.9f, 0.3f)),
                     (2.2f, 1.6f, "HOT DOG $25", new Color(1f, 0.85f, 0.2f), new Color(0.8f, 0.1f, 0.15f)) })
        {
            Caja("Cartel", L(x, y, -0.07f), new Vector3(0.95f, 0.45f, 0.01f), Mat("Cartel " + txt, fondo, emision: 0.25f, contorno: 0), g, false).transform.rotation = rot;
            Rotulo(g, txt, L(x, y, -0.05f), g.forward, 0.013f, letra);
        }
        // Hielera afuera, contra el murete
        var hielera = L(-2.3f, 0.5f, 0.45f);
        Caja("Hielera", hielera, new Vector3(1.2f, 1.0f, 0.6f), Mat("Hielera blanca", new Color(0.95f, 0.97f, 1f)), g).transform.rotation = rot;
        Caja("Franja hielera", hielera + g.forward * 0.31f + Vector3.up * 0.15f, new Vector3(1.2f, 0.28f, 0.01f), Mat("Hielera azul", new Color(0.2f, 0.5f, 0.95f), emision: 0.3f, contorno: 0), g, false).transform.rotation = rot;
        Rotulo(g, "HIELO", hielera + g.forward * 0.33f + Vector3.up * 0.15f, g.forward, 0.012f, Color.white);
        Anaquel(g, new Vector3(2.15f, 0.06f, -0.65f), 0, 2.4f, 1.9f, 3, new Color(0.8f, 0.82f, 0.86f));
        Luz("Luz aparador tiendita", L(0, 2.7f, -1.3f), new Color(0.95f, 1f, 1f), 1.6f, 6f, g);
    }
}
