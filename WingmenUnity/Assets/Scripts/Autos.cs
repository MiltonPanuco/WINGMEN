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

// Tráfico: unos autos que le dan la vuelta a la manzana por su carril. Se paran si la Van o alguien
// les estorba (y pitan). Cada computadora lo simula por su cuenta: es decoración.
public class Trafico : MonoBehaviour
{
    public static Trafico I;

    static readonly Vector3[] Ruta =
    {
        new Vector3(-17f, 0, -5.6f), new Vector3(32.6f, 0, -5.6f), new Vector3(32.6f, 0, -36.4f), new Vector3(-17f, 0, -36.4f),
    };
    static readonly Color[] Colores = { new Color(0.2f, 0.45f, 0.9f), new Color(0.95f, 0.85f, 0.25f), new Color(0.92f, 0.92f, 0.95f), new Color(0.3f, 0.75f, 0.45f) };

    class Carro { public Transform t; public float s, vel, giro, bocina; public List<Transform> llantas = new List<Transform>(); public List<Quaternion> bases = new List<Quaternion>(); }
    readonly List<Carro> carros = new List<Carro>();
    float perimetro;
    const float Rapidez = 6.5f;

    void Awake() { I = this; }

    void Start()
    {
        for (int i = 0; i < Ruta.Length; i++) perimetro += Vector3.Distance(Ruta[i], Ruta[(i + 1) % Ruta.Length]);
        for (int i = 0; i < 3; i++)
        {
            var c = new Carro { t = Autos.Construir(transform, "Auto en la calle", Colores[i], i % 3), s = perimetro * i / 3f + 8f };
            var col = c.t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.8f, 0); col.size = new Vector3(4.2f, 1.5f, 1.8f);
            Autos.BuscarLlantas(c.t, c.llantas, c.bases);
            carros.Add(c);
            Colocar(c, 0);
        }
    }

    Vector3 Punto(float s, out Vector3 dir)
    {
        s = Mathf.Repeat(s, perimetro);
        for (int i = 0; i < Ruta.Length; i++)
        {
            var a = Ruta[i]; var b = Ruta[(i + 1) % Ruta.Length];
            float l = Vector3.Distance(a, b);
            if (s <= l) { dir = (b - a).normalized; return a + dir * s; }
            s -= l;
        }
        dir = Vector3.right; return Ruta[0];
    }

    void Update()
    {
        foreach (var c in carros)
        {
            var pos = c.t.position; var adelante = c.t.right;
            bool estorbo = Estorba(pos, adelante);
            c.vel = Mathf.MoveTowards(c.vel, estorbo ? 0 : Rapidez, (estorbo ? 14f : 3f) * Time.deltaTime);
            if (estorbo && c.vel < 0.5f && Time.time > c.bocina) { c.bocina = Time.time + 4f; Bocina(pos); }
            c.s += c.vel * Time.deltaTime;
            Colocar(c, c.vel * Time.deltaTime);
        }
    }

    void Colocar(Carro c, float avance)
    {
        var p = Punto(c.s, out var dir);
        // Suaviza la esquina: mira hacia un punto un poco más adelante
        Punto(c.s + 3.5f, out var dir2);
        var mira = (dir + dir2).normalized;
        c.t.SetPositionAndRotation(p, Quaternion.LookRotation(mira) * Quaternion.Euler(0, -90f, 0));
        float volante = Vector3.SignedAngle(dir, dir2, Vector3.up) * 0.8f;
        Autos.GirarLlantas(c.llantas, c.bases, avance, volante, ref c.giro);
    }

    // ¿Hay algo enfrente? (la Van, el jugador u otro auto)
    bool Estorba(Vector3 pos, Vector3 adelante)
    {
        if (Manejo.I && Manejo.I.carroceria && Delante(pos, adelante, Manejo.I.carroceria.position, 3.5f)) return true;
        if (Red.I && Red.I.jugador && Delante(pos, adelante, Red.I.jugador.transform.position, 1.6f)) return true;
        foreach (var o in carros) if (o.t.position != pos && Delante(pos, adelante, o.t.position, 2f)) return true;
        // Y por los peatones que cruzan (antes se los llevaba de corbata)
        foreach (var w in Caminante.Todos) if (w && w.Visible && Delante(pos, adelante, w.transform.position, 1.4f)) return true;
        return false;
    }

    static bool Delante(Vector3 pos, Vector3 adelante, Vector3 otro, float ancho)
    {
        var d = otro - pos; d.y = 0;
        float frente = Vector3.Dot(d, adelante);
        float lado = Vector3.Cross(adelante, d).magnitude;
        return frente > 0 && frente < 7.5f && lado < ancho;
    }

    // ¿La Van chocaría con algún auto en esta posición?
    public bool Choca(Vector3 p, float radio)
    {
        foreach (var c in carros)
        {
            var l = Quaternion.Inverse(c.t.rotation) * (p - c.t.position);
            if (Mathf.Abs(l.x) < 2.1f + radio && Mathf.Abs(l.z) < 0.9f + radio) return true;
        }
        return false;
    }

    AudioSource fuente; AudioClip pito;
    void Bocina(Vector3 donde)
    {
        if (!pito)
        {
            int n = 22050 / 3; var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / 22050f; d[i] = (Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * 415f)) * 0.5f + Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * 330f)) * 0.5f) * 0.25f * Mathf.Clamp01((n - i) / 800f); }
            pito = AudioClip.Create("bocina", n, 1, 22050, false); pito.SetData(d, 0);
        }
        if (!fuente) { fuente = new GameObject("Bocina").AddComponent<AudioSource>(); fuente.transform.SetParent(transform, false); fuente.spatialBlend = 1f; fuente.maxDistance = 40f; fuente.rolloffMode = AudioRolloffMode.Linear; }
        fuente.transform.position = donde;
        fuente.volume = 0.5f * Config.Efectos;
        fuente.PlayOneShot(pito);
    }
}
