// Autos con forma de auto: carrocería baja, cabina con vidrios, defensas, faros y calaveras, llantas con rin.
// Los usa el constructor de la escena (autos estacionados) y el tráfico que da vueltas a la manzana.
using System.Collections.Generic;
using UnityEngine;

public static class Autos
{
    // El frente apunta a +X local. Largo ~4.2 m.
    public static Transform Construir(Transform padre, string nombre, Color color, int estilo = 0)
    {
        var g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        var pintura = Munecos.Toon(color, 1.6f);
        var vidrio = Munecos.Toon(new Color(0.12f, 0.16f, 0.26f), 1.2f, 0.25f);
        var gris = Munecos.Toon(new Color(0.55f, 0.56f, 0.6f), 1.2f);
        var negro = Munecos.Toon(new Color(0.07f, 0.07f, 0.08f), 1.2f);
        var faro = Munecos.Toon(new Color(1f, 0.95f, 0.75f), 0.8f, 2.5f);
        var calavera = Munecos.Toon(new Color(1f, 0.12f, 0.12f), 0.8f, 2f);
        bool camioneta = estilo == 1, compacto = estilo == 2;
        float largo = compacto ? 3.6f : 4.2f, alto = camioneta ? 0.85f : 0.7f;

        Munecos.Pieza("Carroceria", g, new Vector3(0, 0.25f + alto / 2, 0), new Vector3(largo, alto, 1.8f), pintura, radio: 0.22f);
        float cabX = camioneta ? 0.55f : -0.2f, cabL = camioneta ? 1.7f : compacto ? 2f : 2.3f;
        Munecos.Pieza("Vidrios", g, new Vector3(cabX, 0.25f + alto + 0.24f, 0), new Vector3(cabL, 0.46f, 1.6f), vidrio, radio: 0.3f, arriba: 0.7f);
        Munecos.Pieza("Techo", g, new Vector3(cabX - 0.05f, 0.25f + alto + 0.5f, 0), new Vector3(cabL - 0.3f, 0.1f, 1.5f), pintura, radio: 0.2f);
        foreach (var lado in new[] { -1f, 1f })
            Munecos.Pieza("Poste", g, new Vector3(cabX + lado * (cabL / 2 - 0.1f), 0.25f + alto + 0.24f, 0), new Vector3(0.12f, 0.46f, 1.62f), pintura, radio: 0.05f);
        if (camioneta) Munecos.Pieza("Caja pickup", g, new Vector3(-1.15f, 0.25f + alto + 0.12f, 0), new Vector3(1.8f, 0.25f, 1.75f), pintura, radio: 0.08f);
        // Defensas, faros, calaveras, placa y espejos
        float x = largo / 2;
        Munecos.Pieza("Defensa", g, new Vector3(x + 0.04f, 0.42f, 0), new Vector3(0.16f, 0.22f, 1.78f), gris, radio: 0.08f);
        Munecos.Pieza("Defensa", g, new Vector3(-x - 0.04f, 0.42f, 0), new Vector3(0.16f, 0.22f, 1.78f), gris, radio: 0.08f);
        Munecos.Pieza("Parrilla", g, new Vector3(x + 0.01f, 0.25f + alto * 0.65f, 0), new Vector3(0.04f, 0.2f, 0.7f), negro, radio: 0.03f);
        foreach (var z in new[] { -0.62f, 0.62f })
        {
            Munecos.Pieza("Faro", g, new Vector3(x + 0.01f, 0.25f + alto * 0.65f, z), new Vector3(0.05f, 0.16f, 0.36f), faro, radio: 0.05f);
            Munecos.Pieza("Calavera", g, new Vector3(-x - 0.01f, 0.25f + alto * 0.65f, z), new Vector3(0.05f, 0.14f, 0.3f), calavera, radio: 0.05f);
            Munecos.Pieza("Espejo", g, new Vector3(cabX + cabL / 2 - 0.1f, 0.25f + alto + 0.12f, z * 1.55f), new Vector3(0.12f, 0.1f, 0.14f), pintura, radio: 0.04f);
        }
        Munecos.Pieza("Placa", g, new Vector3(-x - 0.13f, 0.45f, 0), new Vector3(0.02f, 0.14f, 0.34f), Munecos.Toon(Color.white, 0.6f), radio: 0.01f);
        // Llantas con rin (las llantas se llaman "Llanta" para poder girarlas)
        float ex = x - 0.8f;
        foreach (var lx in new[] { -ex, ex })
            foreach (var z in new[] { -0.86f, 0.86f })
            {
                var l = Cilindro("Llanta", g, new Vector3(lx, 0.34f, z), new Vector3(0.68f, 0.12f, 0.68f), negro);
                Cilindro("Rin", l, new Vector3(0, 0.75f * Mathf.Sign(z), 0), new Vector3(0.55f, 0.35f, 0.55f), gris, true);
            }
        return g;
    }

    static Transform Cilindro(string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m, bool local = false)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(c.GetComponent<Collider>());
        c.name = nombre;
        c.transform.SetParent(padre, false);
        c.transform.localPosition = pos;
        if (!local) c.transform.localRotation = Quaternion.Euler(90, 0, 0);
        c.transform.localScale = escala;
        c.GetComponent<Renderer>().sharedMaterial = m;
        return c.transform;
    }

    // Gira las llantas según lo que avanzó (y dobla las delanteras)
    public static void GirarLlantas(List<Transform> llantas, List<Quaternion> base_, float avance, float volante, ref float giro)
    {
        giro += avance / 0.34f * Mathf.Rad2Deg;
        for (int i = 0; i < llantas.Count; i++)
        {
            if (!llantas[i]) continue;
            bool delantera = llantas[i].localPosition.x > 0;
            llantas[i].localRotation = Quaternion.AngleAxis(delantera ? volante : 0, Vector3.up) * base_[i] * Quaternion.Euler(0, -giro, 0);
        }
    }

    public static void BuscarLlantas(Transform auto, List<Transform> llantas, List<Quaternion> base_)
    {
        llantas.Clear(); base_.Clear();
        foreach (var t in auto.GetComponentsInChildren<Transform>(true))
            if (t.name == "Llanta" && t.parent == auto) { llantas.Add(t); base_.Add(t.localRotation); }
    }
}
