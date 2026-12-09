// Muñecos "de evento" que el Galán (host) pone en el mundo a media partida, como el ex.
// El host los mueve y los manda en el estado del mundo; los compañeros los crean igualitos
// (el look sale de tipo + semilla) y los siguen suavemente. Así todos ven al ex entrar.
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ExtraRed
{
    public int id, tipo, semilla;
    public Vector3 pos; public float yaw; public byte animo;
}

public static class Extras
{
    public const int Ex = 0, Mariachi = 1, Rosero = 2;

    class Vivo { public ExtraRed red; public Caminante c; }
    static readonly Dictionary<int, Vivo> vivos = new Dictionary<int, Vivo>();
    static int siguienteId = 1;
    static Transform raiz;

    static Transform Raiz => raiz ? raiz : raiz = new GameObject("Extras").transform;

    public static Look LookDe(int tipo, int semilla)
    {
        var r = new System.Random(semilla);
        switch (tipo)
        {
            case Mariachi:   // traje negro de charro, bigote y moño rojo
                return new Look
                {
                    piel = Munecos.TonosPiel[r.Next(Munecos.TonosPiel.Length)], pelo = new Color(0.08f, 0.06f, 0.05f), prenda = Prenda.Saco,
                    ropa = new Color(0.08f, 0.08f, 0.1f), ropa2 = new Color(0.08f, 0.08f, 0.1f), peinado = Peinado.Copete,
                    accesorios = Accesorio.Bigote | Accesorio.Corbata, cara = "feliz", ancho = 1.1f,
                };
            case Rosero:     // chamarra, gorra y su cubeta de rosas
                return new Look
                {
                    piel = Munecos.TonosPiel[r.Next(Munecos.TonosPiel.Length)], pelo = new Color(0.15f, 0.1f, 0.08f), prenda = Prenda.Chamarra,
                    ropa = new Color(0.25f, 0.45f, 0.3f), ropa2 = new Color(0.2f, 0.2f, 0.25f), peinado = Peinado.Gorra,
                    accesorios = Accesorio.Mandil, cara = "feliz", alto = 0.95f,
                };
            default:
                return new Look
                {
                    piel = Munecos.TonosPiel[r.Next(Munecos.TonosPiel.Length)], pelo = new Color(0.1f, 0.07f, 0.05f), prenda = Prenda.Saco,
                    ropa = new Color(0.75f, 0.2f, 0.25f), ropa2 = new Color(0.15f, 0.15f, 0.2f), peinado = Peinado.Copete,
                    accesorios = Accesorio.LentesSol, cara = "galan", ancho = 1.05f, alto = 1.05f,
                };
        }
    }

    static string Nombre(int tipo) => tipo == Ex ? "Su ex" : tipo == Mariachi ? "Mariachi" : tipo == Rosero ? "Vendedor de rosas" : "Extra";

    // ---- Host: crea uno y regresa su Caminante para moverlo (lo que haga se manda solo)
    public static Caminante Agregar(int tipo, Vector3 pos, float yaw)
    {
        var red = new ExtraRed { id = siguienteId++, tipo = tipo, semilla = Random.Range(1, 99999), pos = pos, yaw = yaw };
        var c = Crear(red);
        c.suave = false;
        vivos[red.id] = new Vivo { red = red, c = c };
        return c;
    }

    public static void Quitar(Caminante c)
    {
        foreach (var kv in vivos)
            if (kv.Value.c == c) { if (c) Object.Destroy(c.gameObject); vivos.Remove(kv.Key); return; }
    }

    public static void Limpiar()
    {
        foreach (var v in vivos.Values) if (v.c) Object.Destroy(v.c.gameObject);
        vivos.Clear();
    }

    static Caminante Crear(ExtraRed r)
    {
        Debug.Log($"WINGMEN-EXTRAS: aparece {Nombre(r.tipo)}");
        var p = Munecos.Construir(Raiz, Nombre(r.tipo), LookDe(r.tipo, r.semilla));
        var c = p.raiz.gameObject.AddComponent<Caminante>();
        c.Iniciar(p, r.pos, r.yaw);
        return c;
    }

    // ---- Host: copia la posición de cada uno al estado del mundo
    public static void Escribir(EstadoMundo e)
    {
        var lista = new List<ExtraRed>();
        foreach (var v in vivos.Values)
        {
            if (!v.c) continue;
            v.red.pos = v.c.objetivo; v.red.yaw = v.c.yaw; v.red.animo = (byte)v.c.animo;
            lista.Add(v.red);
        }
        e.extras = lista.ToArray();
    }

    // ---- Compañeros: crean, mueven y borran según lo que manda el host
    public static void Leer(EstadoMundo e)
    {
        var vistos = new HashSet<int>();
        if (e.extras != null)
            foreach (var r in e.extras)
            {
                vistos.Add(r.id);
                if (!vivos.TryGetValue(r.id, out var v) || !v.c)
                    vivos[r.id] = v = new Vivo { red = r, c = Crear(r) };
                v.c.objetivo = r.pos; v.c.yaw = r.yaw; v.c.animo = (Animo)r.animo;
            }
        var sobran = new List<int>();
        foreach (var id in vivos.Keys) if (!vistos.Contains(id)) sobran.Add(id);
        foreach (var id in sobran) { if (vivos[id].c) Object.Destroy(vivos[id].c.gameObject); vivos.Remove(id); }
    }
}
