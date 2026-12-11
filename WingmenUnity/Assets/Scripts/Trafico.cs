using System.Collections.Generic;
using UnityEngine;

// Tráfico: unos autos que le dan la vuelta a la manzana por su carril. Se paran si la Van o alguien
// les estorba (sin pitar). Cada computadora lo simula por su cuenta: es decoración.
public class Trafico : MonoBehaviour
{
    public static Trafico I;

    static readonly Vector3[] Ruta =
    {
        new Vector3(-17f, 0, -7.6f), new Vector3(32.6f, 0, -7.6f), new Vector3(32.6f, 0, -36.4f), new Vector3(-17f, 0, -36.4f),
    };
    static readonly Color[] Colores = { new Color(0.2f, 0.45f, 0.9f), new Color(0.95f, 0.85f, 0.25f), new Color(0.92f, 0.92f, 0.95f), new Color(0.3f, 0.75f, 0.45f) };

    class Carro { public Transform t; public float s, vel, giro, bocina; public List<Transform> llantas = new List<Transform>(); public List<Quaternion> bases = new List<Quaternion>(); }
    readonly List<Carro> carros = new List<Carro>();
    float perimetro;
    const float Rapidez = 6.5f;
    public GameObject[] modelos;    // autos de KayKit (CC0) ya armados por el constructor; viendo hacia +x

    void Awake() { I = this; }

    void Start()
    {
        for (int i = 0; i < Ruta.Length; i++) perimetro += Vector3.Distance(Ruta[i], Ruta[(i + 1) % Ruta.Length]);
        int n = modelos != null && modelos.Length > 0 ? 4 : 3;
        for (int i = 0; i < n; i++)
        {
            Transform t;
            if (modelos != null && modelos.Length > 0)
            {
                var m = Instantiate(modelos[i % modelos.Length], transform);
                m.name = "Auto en la calle"; m.SetActive(true); t = m.transform;
            }
            else t = Autos.Construir(transform, "Auto en la calle", Colores[i], i % 3);
            var c = new Carro { t = t, s = perimetro * i / n + 8f };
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
        if (Manejo.I && Manejo.I.carroceria && Delante(pos, adelante, Manejo.I.carroceria.position, 2.5f)) return true;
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

    // ¿Viene un auto hacia este punto (o ya está encima)? Para que la gente no se baje a la calle enfrente de uno
    public bool Viene(Vector3 p)
    {
        foreach (var c in carros)
        {
            var l = Quaternion.Inverse(c.t.rotation) * (p - c.t.position);
            if (Mathf.Abs(l.z) < 2.2f && l.x > -2.8f && l.x < 11f) return true;
        }
        return false;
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
