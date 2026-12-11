// Fábrica de muñecos: arma cualquier personaje (citas, NPCs, jugadores, meseros, cocineros) con el
// estilo del juego: cabeza grande y redondeada con la cara dibujada, cuerpo de frijol, patitas cortas
// y manos de guante. Sirve en el editor (la escena fija) y durante el juego (gente al azar).
// Todos los muñecos tienen el mismo esqueleto: "Cadera izq/der" y "Hombro izq/der" para posar o caminar.
using System.Collections.Generic;
using UnityEngine;

public enum Peinado
{
    Plano, Chongo, Calvo, Gorra, Largo, Afro, Copete, Bob, ChongoLapiz, Coletas, Trenza, Rizos, Mohicano,
    MediaCola, ChonguitosDobles, Gorro, GorroChef, Ninguno,
}

public enum Prenda { Playera, Vestido, Saco, Filipina, Overol, Sudadera, Mesero, Chamarra, Blusa }

[System.Flags]
public enum Accesorio
{
    Ninguno = 0, Lentes = 1, LentesSol = 2, Arracadas = 4, OrejasGato = 8, Mono = 16, Audifonos = 32,
    Corbata = 64, Mandil = 128, Bigote = 256, Barba = 512, Collar = 1024, Flor = 2048, Diadema = 4096, Lentes3D = 8192,
}

public enum Pose { Parado, Sentado, SentadoMesa }

[System.Serializable]
public class Look
{
    public object MemberwiseCopy() => MemberwiseClone();
    public Color piel = new Color(0.98f, 0.8f, 0.66f);
    public Color ropa = new Color(0.3f, 0.5f, 0.9f);
    public Color ropa2 = new Color(0.18f, 0.16f, 0.24f);   // pantalón, falda o detalle
    public Color pelo = new Color(0.12f, 0.08f, 0.07f);
    public Color guante = Color.white;
    public Peinado peinado = Peinado.Plano;
    public Prenda prenda = Prenda.Playera;
    public Accesorio accesorios;
    public string cara = "feliz";      // npc_<cara>; vacío si la cara va en capas (Ella)
    public float alto = 1f, ancho = 1f;
}

public class PartesMuneco
{
    public Transform raiz, cuerpo, cabeza, caderaIzq, caderaDer, hombroIzq, hombroDer;
}

public static class Munecos
{
    public static readonly Vector3 TamCabeza = new Vector3(0.52f, 0.48f, 0.46f);
    const float AltoCadera = 0.5f, AltoHombro = 1.12f, AltoCabeza = 1.5f;

    // En el editor estas funciones guardan mallas y materiales como archivos; en el juego quedan en memoria.
    public static System.Action<Mesh> GuardarMalla;
    public static System.Action<Material> GuardarMaterial;
    public static System.Func<string, Texture2D> BuscarCara;   // npc_feliz -> textura

    static readonly Dictionary<string, Mesh> mallas = new Dictionary<string, Mesh>();
    static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();

    public static void Limpiar() { mallas.Clear(); materiales.Clear(); }

    // ================= MALLAS =================
    // Caja con esquinas redondas (radio relativo a 1) que se puede angostar hacia arriba (frijol).
    public static Mesh CajaRedonda(float radio = 0.25f, float arriba = 1f, int n = 6)
    {
        string clave = $"Redonda {radio:0.00} {arriba:0.00}";
        if (mallas.TryGetValue(clave, out var m) && m) return m;
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        Vector3[] normales = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        float h = 0.5f, r = Mathf.Clamp(radio, 0.01f, 0.5f);
        foreach (var nrm in normales)
        {
            Vector3 u = Mathf.Abs(nrm.y) > 0.5f ? Vector3.right : Vector3.up;
            Vector3 v = Vector3.Cross(nrm, u);
            int i0 = verts.Count;
            for (int y = 0; y <= n; y++)
                for (int x = 0; x <= n; x++)
                {
                    var p = nrm * h + u * (x / (float)n - 0.5f) + v * (y / (float)n - 0.5f);
                    var interior = new Vector3(Mathf.Clamp(p.x, -h + r, h - r), Mathf.Clamp(p.y, -h + r, h - r), Mathf.Clamp(p.z, -h + r, h - r));
                    var d = p - interior;
                    var normal = d.sqrMagnitude > 1e-6f ? d.normalized : nrm;
                    var pos = interior + normal * r;
                    float f = Mathf.Lerp(1f, arriba, pos.y + 0.5f);   // angostar hacia arriba
                    pos.x *= f; pos.z *= f;
                    verts.Add(pos); norms.Add(normal);
                    uvs.Add(new Vector2(x / (float)n, y / (float)n));
                }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int a = i0 + y * (n + 1) + x, b = a + 1, c = a + n + 1, d = c + 1;
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
        }
        // Que todos los triángulos miren hacia afuera
        for (int i = 0; i < tris.Count; i += 3)
        {
            var a = verts[tris[i]]; var b = verts[tris[i + 1]]; var c = verts[tris[i + 2]];
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), norms[tris[i]]) < 0) { int t = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = t; }
        }
        m = new Mesh { name = clave };
        m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        GuardarMalla?.Invoke(m);
        mallas[clave] = m;
        return m;
    }

    // ================= MATERIALES =================
    public static Material Toon(Color c, float contorno = 2.2f, float emision = 0f)
    {
        string clave = "Muneco " + ColorUtility.ToHtmlStringRGBA(c) + $" {contorno:0.0} {emision:0.0}";
        if (materiales.TryGetValue(clave, out var m) && m) return m;
        m = new Material(Shader.Find("WINGMEN/Toon")) { name = clave };
        m.SetColor("_BaseColor", c);
        m.SetColor("_EmissionColor", c * emision);
        m.SetFloat("_OutlineWidth", contorno);
        m.SetColor("_ShadowTint", Color.Lerp(new Color(0.45f, 0.35f, 0.75f), c, 0.25f));
        GuardarMaterial?.Invoke(m);
        materiales[clave] = m;
        return m;
    }

    public static Material Imagen(Texture2D tex, int capa = 1, float brillo = 0.92f)
    {
        string clave = "Muneco img " + (tex ? tex.name : "nada") + " " + capa;
        if (materiales.TryGetValue(clave, out var m) && m) return m;
        m = new Material(Shader.Find("WINGMEN/Transparente")) { name = clave };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(brillo, brillo, brillo, 1f));
        m.renderQueue = 3000 + capa;
        GuardarMaterial?.Invoke(m);
        materiales[clave] = m;
        return m;
    }

    // ================= ESTILO DE PAPEL =================
    // Los muñecos son recortes de cartulina: cada pieza es plana (poco fondo), con textura de papel y una orilla
    // blanca de recorte en lugar del contorno negro. (Los demás objetos que usan Pieza/Toon no cambian.)
    public const float Plano = 0.38f;
    static Texture2D grano;
    static Texture2D Grano => grano ? grano : (grano = Resources.Load<Texture2D>("Papel/grano"));
    public static readonly Color OrillaPapel = new Color(0.99f, 0.97f, 0.92f);

    public static Material ToonP(Color c, float contorno = 2.2f, float emision = 0f)
    {
        string clave = "Papel " + ColorUtility.ToHtmlStringRGBA(c) + $" {contorno:0.0} {emision:0.0}";
        if (materiales.TryGetValue(clave, out var m) && m) return m;
        m = new Material(Shader.Find("WINGMEN/Toon")) { name = clave };
        m.SetColor("_BaseColor", c);
        if (Grano) m.SetTexture("_BaseMap", Grano);
        m.SetColor("_EmissionColor", c * emision);
        m.SetColor("_OutlineColor", OrillaPapel);
        m.SetFloat("_OutlineWidth", contorno > 0 ? Mathf.Max(1.8f, contorno * 1.1f) : 0f);
        m.SetColor("_ShadowTint", Color.Lerp(c * 0.68f, new Color(0.35f, 0.3f, 0.45f), 0.25f));
        m.SetFloat("_ShadowEdge", 0.3f);
        m.SetFloat("_RimStrength", 0.04f);
        GuardarMaterial?.Invoke(m);
        materiales[clave] = m;
        return m;
    }

    // Pieza de muñeco: si cuelga de un pivote (no de otra pieza), se aplana hacia el frente
    static Transform PiezaP(string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat,
                            Vector3? rot = null, float radio = 0.3f, float arriba = 1f)
    {
        if (!padre.GetComponent<MeshFilter>()) { pos.z *= Plano; escala.z *= Plano; }
        return Pieza(nombre, padre, pos, escala, mat, rot, radio, arriba);
    }

    // ================= PIEZAS =================
    public static Transform Pieza(string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat,
                                  Vector3? rot = null, float radio = 0.3f, float arriba = 1f)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        if (rot.HasValue) go.transform.localRotation = Quaternion.Euler(rot.Value);
        go.AddComponent<MeshFilter>().sharedMesh = CajaRedonda(radio, arriba);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Transform Pivote(string nombre, Transform padre, Vector3 pos)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        t.localPosition = pos;
        return t;
    }

    public static Renderer Calcomania(string nombre, Transform cabeza, Material mat, float adelante = 0.006f, float tam = 0.46f)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = nombre;
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(cabeza, false);
        q.transform.localPosition = new Vector3(0, -0.01f, TamCabeza.z * Plano / 2 + adelante);
        q.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        q.transform.localScale = new Vector3(tam, tam, 1);
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    // ================= EL MUÑECO =================
    public static PartesMuneco Construir(Transform padre, string nombre, Look look, Pose pose = Pose.Parado, bool conCara = true)
    {
        var p = new PartesMuneco();
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        p.raiz = go.transform;
        ConstruirCuerpo(p, look, pose);

        p.cabeza = Pivote("Cabeza", go.transform, new Vector3(0, AltoCabeza * look.alto, 0));
        PiezaP("Craneo", p.cabeza, Vector3.zero, TamCabeza, ToonP(look.piel), radio: 0.42f);
        Rasgos(p.cabeza, look);
        if (conCara && !string.IsNullOrEmpty(look.cara) && BuscarCara != null)
            Calcomania("Cara", p.cabeza, Imagen(BuscarCara("npc_" + look.cara)));
        PonerPeinado(p.cabeza, look);
        if (!go.GetComponent<Papel>()) go.AddComponent<Papel>();
        return p;
    }

    // Cambia la ropa, el peinado y el color de piel de un muñeco que ya existe (Ella, uniformes).
    public static void Vestir(PartesMuneco p, Look look, Pose pose)
    {
        ConstruirCuerpo(p, look, pose);
        if (p.cabeza)
        {
            p.cabeza.localPosition = new Vector3(0, AltoCabeza * look.alto, 0);
            var craneo = p.cabeza.Find("Craneo");
            if (craneo) craneo.GetComponent<Renderer>().sharedMaterial = ToonP(look.piel);
            Rasgos(p.cabeza, look);
            PonerPeinado(p.cabeza, look);
        }
    }

    // Nariz y orejas de verdad (en 3D): cada quien con su nariz, que es lo que más le da personalidad a una cara.
    public static void Rasgos(Transform cabeza, Look look)
    {
        foreach (var n in new[] { "Nariz", "Oreja izq", "Oreja der", "Ojos" })
        {
            var viejo = cabeza.Find(n);
            if (viejo) Object.DestroyImmediate(viejo.gameObject);
        }
        var piel = ToonP(look.piel * 0.93f + new Color(0.03f, 0, 0, 0), 1.4f);
        int tipo = Mathf.Abs((int)(look.pelo.r * 97 + look.ropa.g * 53 + look.piel.b * 31 + look.ancho * 11)) % 5;
        Vector3 tam; float y = -0.035f, z = 0.245f;
        switch (tipo)
        {
            case 0: tam = new Vector3(0.065f, 0.055f, 0.06f); break;                     // de botón
            case 1: tam = new Vector3(0.095f, 0.08f, 0.08f); z = 0.25f; break;            // de papa
            case 2: tam = new Vector3(0.055f, 0.1f, 0.075f); y = -0.02f; break;         // larga
            case 3: tam = new Vector3(0.08f, 0.06f, 0.1f); z = 0.255f; break;         // respingada
            default: tam = new Vector3(0.07f, 0.07f, 0.065f); break;
        }
        var nariz = PiezaP("Nariz", cabeza, new Vector3(0, y, z), tam, piel, tipo == 3 ? new Vector3(-18, 0, 0) : (Vector3?)null, 0.5f);
        nariz.name = "Nariz";
        foreach (var lado in new[] { -1f, 1f })
        {
            var o = PiezaP(lado < 0 ? "Oreja izq" : "Oreja der", cabeza, new Vector3(lado * 0.265f, 0.0f, 0.02f), new Vector3(0.055f, 0.12f, 0.09f), piel, null, 0.5f);
            o.name = lado < 0 ? "Oreja izq" : "Oreja der";
        }
        if (look.cara != "gato") Ojos(cabeza, look);
    }

    // Ojos de títere: blanco, pupila con brillo y párpados del color de la piel (los mueve Mirada)
    static void Ojos(Transform cabeza, Look look)
    {
        var g = Pivote("Ojos", cabeza, Vector3.zero);
        var m = cabeza.GetComponent<Mirada>();
        if (!m) m = cabeza.gameObject.AddComponent<Mirada>();
        float r = 0.056f;
        m.radio = r;
        var blanco = ToonP(new Color(0.98f, 0.97f, 0.94f), 1.6f);
        var negro = ToonP(new Color(0.1f, 0.07f, 0.08f), 0f);
        var brillo = ToonP(Color.white, 0f, 1.5f);
        var piel = ToonP(look.piel, 1.6f);
        float sep = 0.082f * Mathf.Lerp(0.95f, 1.08f, Mathf.Repeat(look.piel.g * 7.3f + look.ropa.b * 3.1f, 1f));
        for (int i = 0; i < 2; i++)
        {
            float lado = i == 0 ? -1 : 1;
            var c = new Vector3(lado * sep, 0.032f, TamCabeza.z / 2 - 0.004f);
            m.centros[i] = new Vector3(c.x, c.y, c.z * Plano);
            m.blancos[i] = PiezaP("Ojo", g, c, new Vector3(r * 2, r * 2, r * 1.3f), blanco, null, 0.5f);
            var pu = PiezaP("Pupila", g, c + new Vector3(0, 0, r * 0.62f), new Vector3(r, r, r * 0.35f), negro, null, 0.5f);
            PiezaP("Brillo", pu, new Vector3(0.28f, 0.3f, 0.6f), new Vector3(0.32f, 0.32f, 0.5f), brillo, null, 0.5f);
            m.pupilas[i] = pu;
            m.arriba[i] = PiezaP("Parpado", g, c, Vector3.one * 0.01f, piel, null, 0.48f);
            m.abajo[i] = PiezaP("Parpado abajo", g, c, Vector3.one * 0.01f, piel, null, 0.48f);
            foreach (var t in new[] { m.pupilas[i], m.arriba[i], m.abajo[i] })
                foreach (var rr in t.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        m.Preset(string.IsNullOrEmpty(look.cara) ? "neutral" : look.cara);
    }

    // Busca las piezas de un muñeco ya armado (por ejemplo, uno que viene en la escena).
    public static PartesMuneco Partes(Transform raiz)
    {
        return new PartesMuneco
        {
            raiz = raiz, cuerpo = raiz.Find("Cuerpo"), cabeza = raiz.Find("Cabeza"),
            caderaIzq = raiz.Find("Cadera izq"), caderaDer = raiz.Find("Cadera der"),
            hombroIzq = raiz.Find("Hombro izq"), hombroDer = raiz.Find("Hombro der"),
        };
    }

    // Cuerpo, piernas y brazos. Se puede volver a llamar para cambiar de ropa (uniforme de mesero).
    public static void ConstruirCuerpo(PartesMuneco p, Look look, Pose pose)
    {
        foreach (var n in new[] { "Cuerpo", "Cadera izq", "Cadera der", "Hombro izq", "Hombro der", "Ropa" })
        {
            var viejo = p.raiz.Find(n);
            if (viejo) Object.DestroyImmediate(viejo.gameObject);
        }
        float al = look.alto, an = look.ancho;
        var ropa = ToonP(look.ropa);
        var ropa2 = ToonP(look.ropa2);
        var piel = ToonP(look.piel);
        var guante = ToonP(look.guante, 1.6f);
        var zapato = ToonP(new Color(0.14f, 0.1f, 0.12f));
        var extra = Pivote("Ropa", p.raiz, Vector3.zero);

        // Cuerpo de frijol
        float altoCuerpo = (AltoHombro + 0.12f - AltoCadera) * al;
        var colorCuerpo = look.prenda == Prenda.Mesero ? ToonP(Color.white) : ropa;
        p.cuerpo = PiezaP("Cuerpo", p.raiz, new Vector3(0, AltoCadera * al + altoCuerpo / 2 - 0.04f, 0),
                         new Vector3(0.62f * an, altoCuerpo + 0.08f, 0.46f * an), colorCuerpo, radio: 0.38f, arriba: 0.82f);

        // Piernas con pivote en la cadera
        foreach (var lado in new[] { -1f, 1f })
        {
            var cadera = Pivote(lado < 0 ? "Cadera izq" : "Cadera der", p.raiz, new Vector3(0.14f * lado * an, AltoCadera * al, 0));
            var pierna = look.prenda == Prenda.Vestido ? piel : ropa2;
            PiezaP("Pierna", cadera, new Vector3(0, -0.22f * al, 0), new Vector3(0.2f, 0.46f * al, 0.22f), pierna, radio: 0.4f);
            PiezaP("Zapato", cadera, new Vector3(0, -0.46f * al, 0.05f), new Vector3(0.22f, 0.1f, 0.32f), zapato, radio: 0.4f);
            if (lado < 0) p.caderaIzq = cadera; else p.caderaDer = cadera;

            var hombro = Pivote(lado < 0 ? "Hombro izq" : "Hombro der", p.raiz, new Vector3(0.36f * lado * an, AltoHombro * al, 0));
            var manga = look.prenda == Prenda.Vestido || look.prenda == Prenda.Overol ? piel : look.prenda == Prenda.Mesero ? ToonP(Color.white) : ropa;
            PiezaP("Brazo", hombro, new Vector3(0, -0.22f * al, 0), new Vector3(0.16f, 0.48f * al, 0.17f), manga, radio: 0.45f);
            PiezaP("Mano", hombro, new Vector3(0, -0.5f * al, 0.01f), new Vector3(0.19f, 0.19f, 0.2f), guante, radio: 0.48f);
            if (lado < 0) p.hombroIzq = hombro; else p.hombroDer = hombro;
        }

        // Detalles de la ropa (en el pecho: +Z es el frente)
        float pecho = AltoCadera * al + altoCuerpo * 0.62f, frente = 0.215f * an;
        switch (look.prenda)
        {
            case Prenda.Vestido:
                PiezaP("Falda", extra, new Vector3(0, AltoCadera * al - 0.02f, 0), new Vector3(0.72f * an, 0.28f, 0.54f * an), ropa, radio: 0.35f, arriba: 0.85f);
                break;
            case Prenda.Saco:
                PiezaP("Camisa", extra, new Vector3(0, pecho, frente), new Vector3(0.16f, 0.32f, 0.03f), ToonP(Color.white, 0), radio: 0.2f);
                break;
            case Prenda.Filipina:
                for (int i = 0; i < 3; i++)
                    foreach (var x in new[] { -0.08f, 0.08f })
                        PiezaP("Boton", extra, new Vector3(x, pecho + 0.06f - i * 0.11f, frente + 0.01f), new Vector3(0.04f, 0.04f, 0.02f), ToonP(new Color(0.1f, 0.08f, 0.1f), 0), radio: 0.5f);
                break;
            case Prenda.Overol:
                PiezaP("Peto", extra, new Vector3(0, pecho - 0.05f, frente), new Vector3(0.34f, 0.3f, 0.03f), ropa2, radio: 0.2f);
                break;
            case Prenda.Sudadera:
                PiezaP("Gorro sudadera", extra, new Vector3(0, AltoHombro * al + 0.06f, -0.2f), new Vector3(0.44f, 0.2f, 0.16f), ropa, radio: 0.45f);
                PiezaP("Bolsa", extra, new Vector3(0, AltoCadera * al + 0.16f, frente - 0.01f), new Vector3(0.3f, 0.14f, 0.03f), ropa2, radio: 0.3f);
                break;
            case Prenda.Mesero:
                PiezaP("Chaleco", extra, new Vector3(0, pecho - 0.08f, 0.02f), new Vector3(0.6f * an, altoCuerpo * 0.7f, 0.44f * an), ToonP(new Color(0.08f, 0.08f, 0.1f)), radio: 0.38f, arriba: 0.85f);
                PiezaP("Camisa", extra, new Vector3(0, pecho + 0.02f, frente + 0.015f), new Vector3(0.14f, 0.26f, 0.03f), ToonP(Color.white, 0), radio: 0.2f);
                PiezaP("Moño mesero", extra, new Vector3(0, pecho + 0.15f, frente + 0.03f), new Vector3(0.16f, 0.06f, 0.03f), ToonP(new Color(0.85f, 0.1f, 0.2f), 0), radio: 0.4f);
                break;
            case Prenda.Chamarra:
                PiezaP("Cierre", extra, new Vector3(0, pecho - 0.05f, frente + 0.005f), new Vector3(0.025f, 0.38f, 0.02f), ToonP(new Color(0.8f, 0.8f, 0.85f), 0), radio: 0.4f);
                break;
            case Prenda.Blusa:
                PiezaP("Escote", extra, new Vector3(0, pecho + 0.1f, frente), new Vector3(0.18f, 0.1f, 0.02f), piel, radio: 0.4f);
                break;
        }
        if ((look.accesorios & Accesorio.Corbata) != 0)
            PiezaP("Corbata", extra, new Vector3(0, pecho - 0.02f, frente + 0.02f), new Vector3(0.06f, 0.3f, 0.02f), ToonP(new Color(0.9f, 0.1f, 0.2f), 0), radio: 0.3f);
        if ((look.accesorios & Accesorio.Mandil) != 0)
            PiezaP("Mandil", extra, new Vector3(0, AltoCadera * al + 0.1f, frente), new Vector3(0.5f, 0.5f, 0.03f), ToonP(new Color(0.95f, 0.95f, 0.97f)), radio: 0.2f);
        if ((look.accesorios & Accesorio.Collar) != 0)
            for (int i = 0; i < 7; i++)
            {
                float a = (i / 6f - 0.5f) * 2.2f;
                PiezaP("Perla", extra, new Vector3(Mathf.Sin(a) * 0.16f, pecho + 0.14f - Mathf.Cos(a) * 0.08f, frente + 0.02f), Vector3.one * 0.045f, ToonP(new Color(1f, 0.97f, 0.9f), 0, 0.3f), radio: 0.5f);
            }
        Posar(p, pose);
    }

    public static void Posar(PartesMuneco p, Pose pose)
    {
        float cadera = pose == Pose.Parado ? 0 : -90f;
        float hombro = pose == Pose.SentadoMesa ? -62f : pose == Pose.Sentado ? -8f : 0f;
        if (p.caderaIzq) p.caderaIzq.localRotation = Quaternion.Euler(cadera, 0, 0);
        if (p.caderaDer) p.caderaDer.localRotation = Quaternion.Euler(cadera, 0, 0);
        if (p.hombroIzq) p.hombroIzq.localRotation = Quaternion.Euler(hombro, 0, 6f);
        if (p.hombroDer) p.hombroDer.localRotation = Quaternion.Euler(hombro, 0, -6f);
    }

    // ================= PELO =================
    public static void PonerPeinado(Transform cabeza, Look look)
    {
        var viejo = cabeza.Find("Peinado");
        if (viejo) Object.DestroyImmediate(viejo.gameObject);
        var g = Pivote("Peinado", cabeza, Vector3.zero);
        var m = ToonP(look.pelo);
        float w = TamCabeza.x, h = TamCabeza.y, d = TamCabeza.z;
        Transform P(string n, Vector3 pos, Vector3 esc, Material mat = null, Vector3? rot = null, float r = 0.45f) =>
            PiezaP(n, g, pos, esc, mat ? mat : m, rot, r);

        switch (look.peinado)
        {
            case Peinado.Plano:
                P("Pelo", new Vector3(0, h * 0.45f, -0.02f), new Vector3(w + 0.04f, 0.14f, d + 0.04f));
                break;
            case Peinado.Chongo:
                P("Pelo", new Vector3(0, h * 0.45f, -0.02f), new Vector3(w + 0.04f, 0.12f, d + 0.04f));
                P("Chongo", new Vector3(0, h * 0.62f, -0.16f), new Vector3(0.24f, 0.22f, 0.24f), r: 0.5f);
                break;
            case Peinado.Calvo:
                P("Lado", new Vector3(-w / 2, 0.02f, -0.06f), new Vector3(0.06f, 0.16f, 0.28f));
                P("Lado", new Vector3(w / 2, 0.02f, -0.06f), new Vector3(0.06f, 0.16f, 0.28f));
                P("Nuca", new Vector3(0, 0, -d / 2), new Vector3(w - 0.02f, 0.16f, 0.06f));
                break;
            case Peinado.Gorra:
            {
                var gorra = ToonP(look.ropa2.grayscale > 0.5f ? look.ropa2 : new Color(0.95f, 0.3f, 0.25f));
                P("Gorra", new Vector3(0, h * 0.42f, -0.01f), new Vector3(w + 0.05f, 0.2f, d + 0.04f), gorra);
                P("Visera", new Vector3(0, h * 0.36f, d / 2 + 0.1f), new Vector3(w - 0.06f, 0.04f, 0.24f), gorra, r: 0.4f);
                break;
            }
            case Peinado.Largo:
                P("Pelo", new Vector3(0, h * 0.45f, -0.02f), new Vector3(w + 0.05f, 0.14f, d + 0.05f));
                P("Nuca", new Vector3(0, -0.1f, -d / 2 - 0.02f), new Vector3(w + 0.06f, 0.66f, 0.1f));
                P("Lado", new Vector3(-w / 2 - 0.02f, -0.06f, 0.0f), new Vector3(0.08f, 0.56f, d * 0.8f));
                P("Lado", new Vector3(w / 2 + 0.02f, -0.06f, 0.0f), new Vector3(0.08f, 0.56f, d * 0.8f));
                break;
            case Peinado.Afro:
                P("Afro", new Vector3(0, h * 0.35f, -0.06f), new Vector3(w + 0.24f, 0.5f, d + 0.2f), r: 0.5f);
                break;
            case Peinado.Copete:
                P("Pelo", new Vector3(0, h * 0.45f, -0.03f), new Vector3(w + 0.04f, 0.12f, d + 0.02f));
                P("Copete", new Vector3(0, h * 0.62f, 0.1f), new Vector3(w * 0.75f, 0.2f, d * 0.7f), rot: new Vector3(-22, 0, 0), r: 0.5f);
                break;
            case Peinado.Bob:
                P("Copete", new Vector3(0, h * 0.46f, -0.02f), new Vector3(w + 0.06f, 0.14f, d + 0.06f));
                P("Nuca", new Vector3(0, 0, -d / 2 - 0.02f), new Vector3(w + 0.06f, 0.5f, 0.12f));
                P("Lado", new Vector3(-w / 2 - 0.02f, -0.04f, 0.02f), new Vector3(0.09f, 0.5f, d * 0.85f), rot: new Vector3(-10, 0, 0));
                P("Lado", new Vector3(w / 2 + 0.02f, -0.04f, 0.02f), new Vector3(0.09f, 0.5f, d * 0.85f), rot: new Vector3(-10, 0, 0));
                P("Fleco", new Vector3(0, h * 0.36f, d / 2 + 0.01f), new Vector3(w, 0.1f, 0.06f));
                break;
            case Peinado.ChongoLapiz:
                P("Pelo", new Vector3(0, h * 0.45f, -0.02f), new Vector3(w + 0.04f, 0.12f, d + 0.04f));
                P("Chongo", new Vector3(0, h * 0.95f, -0.06f), new Vector3(0.26f, 0.42f, 0.26f), r: 0.5f);
                P("Lapiz", new Vector3(0.06f, h * 1.05f, -0.06f), new Vector3(0.03f, 0.4f, 0.03f), ToonP(new Color(1f, 0.82f, 0.2f), 1.2f), new Vector3(0, 0, -38), 0.3f);
                break;
            case Peinado.Coletas:
                P("Pelo", new Vector3(0, h * 0.45f, -0.02f), new Vector3(w + 0.05f, 0.14f, d + 0.05f));
                P("Fleco", new Vector3(0.05f, h * 0.36f, d / 2), new Vector3(w * 0.7f, 0.09f, 0.06f), rot: new Vector3(0, 0, -8));
                P("Coleta", new Vector3(-w / 2 - 0.1f, -0.06f, -0.08f), new Vector3(0.15f, 0.3f, 0.15f), rot: new Vector3(0, 0, -18), r: 0.5f);
                P("Coleta", new Vector3(w / 2 + 0.1f, -0.06f, -0.08f), new Vector3(0.15f, 0.3f, 0.15f), rot: new Vector3(0, 0, 18), r: 0.5f);
                break;
            case Peinado.Trenza:
                P("Pelo", new Vector3(0, h * 0.45f, -0.02f), new Vector3(w + 0.05f, 0.14f, d + 0.05f));
                for (int i = 0; i < 4; i++)
                    P("Trenza", new Vector3(0, -0.05f - i * 0.14f, -d / 2 - 0.06f), new Vector3(0.14f - i * 0.015f, 0.16f, 0.14f), r: 0.5f);
                break;
            case Peinado.Rizos:
                for (int i = 0; i < 14; i++)
                {
                    float a = i / 14f * Mathf.PI * 2f;
                    P("Rizo", new Vector3(Mathf.Cos(a) * w * 0.52f, h * 0.38f + Mathf.Sin(a * 3) * 0.04f, Mathf.Sin(a) * d * 0.52f - 0.03f), Vector3.one * 0.17f, r: 0.5f);
                }
                P("Rizos arriba", new Vector3(0, h * 0.5f, -0.02f), new Vector3(w * 0.9f, 0.16f, d * 0.9f), r: 0.5f);
                break;
            case Peinado.Mohicano:
                P("Cresta", new Vector3(0, h * 0.62f, -0.02f), new Vector3(0.1f, 0.24f, d + 0.04f), r: 0.4f);
                break;
            case Peinado.MediaCola:
                P("Pelo", new Vector3(0, h * 0.45f, -0.02f), new Vector3(w + 0.05f, 0.14f, d + 0.05f));
                P("Fleco", new Vector3(0, h * 0.34f, d / 2 + 0.01f), new Vector3(w, 0.12f, 0.06f));
                P("Cola", new Vector3(0, h * 0.2f, -d / 2 - 0.12f), new Vector3(0.14f, 0.36f, 0.14f), rot: new Vector3(30, 0, 0), r: 0.5f);
                break;
            case Peinado.ChonguitosDobles:
                P("Pelo", new Vector3(0, h * 0.45f, -0.02f), new Vector3(w + 0.04f, 0.12f, d + 0.04f));
                P("Chonguito", new Vector3(-w * 0.35f, h * 0.62f, -0.04f), new Vector3(0.18f, 0.18f, 0.18f), r: 0.5f);
                P("Chonguito", new Vector3(w * 0.35f, h * 0.62f, -0.04f), new Vector3(0.18f, 0.18f, 0.18f), r: 0.5f);
                break;
            case Peinado.Gorro:
            {
                var tejido = ToonP(look.ropa2);
                P("Gorro", new Vector3(0, h * 0.42f, -0.01f), new Vector3(w + 0.05f, 0.26f, d + 0.05f), tejido, r: 0.5f);
                P("Pompon", new Vector3(0, h * 0.75f, -0.01f), Vector3.one * 0.12f, ToonP(Color.white), r: 0.5f);
                break;
            }
            case Peinado.GorroChef:
            {
                var blanco = ToonP(Color.white);
                P("Banda", new Vector3(0, h * 0.45f, 0), new Vector3(w + 0.04f, 0.1f, d + 0.04f), blanco);
                P("Gorro chef", new Vector3(0, h * 0.78f, 0), new Vector3(w + 0.12f, 0.32f, d + 0.12f), blanco, r: 0.5f);
                break;
            }
        }
        PonerAccesoriosCabeza(g, look);
    }

    static void PonerAccesoriosCabeza(Transform g, Look look)
    {
        var a = look.accesorios;
        float w = TamCabeza.x, h = TamCabeza.y, d = TamCabeza.z;
        var negro = ToonP(new Color(0.06f, 0.06f, 0.08f), 1.2f);
        if ((a & Accesorio.Lentes) != 0)
        {
            PiezaP("Lente", g, new Vector3(-0.1f, 0.03f, d / 2 + 0.03f), new Vector3(0.15f, 0.12f, 0.02f), negro, radio: 0.5f);
            PiezaP("Lente", g, new Vector3(0.1f, 0.03f, d / 2 + 0.03f), new Vector3(0.15f, 0.12f, 0.02f), negro, radio: 0.5f);
            PiezaP("Vidrio", g, new Vector3(-0.1f, 0.03f, d / 2 + 0.042f), new Vector3(0.11f, 0.08f, 0.005f), ToonP(new Color(0.8f, 0.92f, 1f), 0), radio: 0.5f);
            PiezaP("Vidrio", g, new Vector3(0.1f, 0.03f, d / 2 + 0.042f), new Vector3(0.11f, 0.08f, 0.005f), ToonP(new Color(0.8f, 0.92f, 1f), 0), radio: 0.5f);
        }
        if ((a & Accesorio.LentesSol) != 0)
            PiezaP("Lentes de sol", g, new Vector3(0, 0.04f, d / 2 + 0.03f), new Vector3(0.42f, 0.1f, 0.03f), negro, radio: 0.4f);
        if ((a & Accesorio.Lentes3D) != 0)
        {
            PiezaP("Marco 3D", g, new Vector3(0, 0.04f, d / 2 + 0.03f), new Vector3(0.42f, 0.12f, 0.02f), ToonP(Color.white, 1.2f), radio: 0.3f);
            PiezaP("Rojo", g, new Vector3(-0.1f, 0.04f, d / 2 + 0.042f), new Vector3(0.14f, 0.08f, 0.005f), ToonP(new Color(1f, 0.2f, 0.2f), 0, 0.6f), radio: 0.4f);
            PiezaP("Azul", g, new Vector3(0.1f, 0.04f, d / 2 + 0.042f), new Vector3(0.14f, 0.08f, 0.005f), ToonP(new Color(0.2f, 0.6f, 1f), 0, 0.6f), radio: 0.4f);
        }
        if ((a & Accesorio.Arracadas) != 0)
        {
            var oro = ToonP(new Color(1f, 0.78f, 0.25f), 0, 0.4f);
            foreach (var lado in new[] { -1f, 1f })
                for (int i = 0; i < 10; i++)
                {
                    float t = i / 10f * Mathf.PI * 2;
                    PiezaP("Arracada", g, new Vector3((w / 2 + 0.01f) * lado, -0.18f + Mathf.Sin(t) * 0.06f, 0.02f + Mathf.Cos(t) * 0.06f), Vector3.one * 0.028f, oro, radio: 0.5f);
                }
        }
        if ((a & Accesorio.OrejasGato) != 0)
        {
            PiezaP("Diadema", g, new Vector3(0, h * 0.55f, 0.04f), new Vector3(w + 0.04f, 0.04f, 0.06f), negro, radio: 0.4f);
            foreach (var lado in new[] { -1f, 1f })
            {
                PiezaP("Oreja gato", g, new Vector3(0.15f * lado, h * 0.72f, 0.04f), new Vector3(0.15f, 0.17f, 0.06f), negro, new Vector3(0, 0, -12 * lado), 0.3f, 0.1f);
                PiezaP("Oreja dentro", g, new Vector3(0.15f * lado, h * 0.7f, 0.075f), new Vector3(0.08f, 0.1f, 0.01f), ToonP(new Color(1f, 0.55f, 0.7f), 0), new Vector3(0, 0, -12 * lado), 0.3f, 0.1f);
            }
        }
        if ((a & Accesorio.Mono) != 0)
        {
            var rosa = ToonP(new Color(1f, 0.35f, 0.6f));
            PiezaP("Moño", g, new Vector3(-0.08f, h * 0.6f, 0.05f), new Vector3(0.14f, 0.12f, 0.06f), rosa, new Vector3(0, 0, 20), 0.45f);
            PiezaP("Moño", g, new Vector3(0.08f, h * 0.6f, 0.05f), new Vector3(0.14f, 0.12f, 0.06f), rosa, new Vector3(0, 0, -20), 0.45f);
        }
        if ((a & Accesorio.Flor) != 0)
        {
            for (int i = 0; i < 5; i++)
            {
                float t = i / 5f * Mathf.PI * 2;
                PiezaP("Petalo", g, new Vector3(w / 2 - 0.02f + Mathf.Cos(t) * 0.06f, h * 0.4f + Mathf.Sin(t) * 0.06f, 0.1f), new Vector3(0.07f, 0.07f, 0.03f), ToonP(new Color(1f, 0.45f, 0.6f), 1f), radio: 0.5f);
            }
            PiezaP("Centro", g, new Vector3(w / 2 - 0.02f, h * 0.4f, 0.11f), Vector3.one * 0.05f, ToonP(new Color(1f, 0.85f, 0.3f), 0), radio: 0.5f);
        }
        if ((a & Accesorio.Diadema) != 0)
            PiezaP("Diadema", g, new Vector3(0, h * 0.52f, 0.06f), new Vector3(w + 0.05f, 0.05f, 0.08f), ToonP(look.ropa2), radio: 0.4f);
        if ((a & Accesorio.Audifonos) != 0)
        {
            var aud = ToonP(new Color(0.9f, 0.15f, 0.2f));
            PiezaP("Diadema audífonos", g, new Vector3(0, h * 0.56f, 0), new Vector3(w + 0.1f, 0.06f, 0.1f), negro, radio: 0.45f);
            PiezaP("Audífono", g, new Vector3(-w / 2 - 0.04f, 0.02f, 0), new Vector3(0.1f, 0.2f, 0.2f), aud, radio: 0.5f);
            PiezaP("Audífono", g, new Vector3(w / 2 + 0.04f, 0.02f, 0), new Vector3(0.1f, 0.2f, 0.2f), aud, radio: 0.5f);
            PiezaP("Micrófono", g, new Vector3(-0.2f, -0.14f, 0.16f), new Vector3(0.03f, 0.03f, 0.22f), negro, new Vector3(0, 20, 0), 0.5f);
        }
        if ((a & Accesorio.Bigote) != 0)
            PiezaP("Bigote", g, new Vector3(0, -0.07f, d / 2 + 0.02f), new Vector3(0.22f, 0.05f, 0.04f), ToonP(look.pelo, 1f), radio: 0.5f);
        if ((a & Accesorio.Barba) != 0)
            PiezaP("Barba", g, new Vector3(0, -0.17f, d / 2 - 0.02f), new Vector3(w * 0.8f, 0.16f, 0.1f), ToonP(look.pelo, 1.4f), radio: 0.5f);
    }

    // ================= AL AZAR =================
    public static readonly Color[] TonosPiel =
    {
        new Color(0.98f, 0.8f, 0.66f), new Color(0.87f, 0.64f, 0.48f), new Color(0.66f, 0.45f, 0.32f),
        new Color(0.47f, 0.31f, 0.22f), new Color(1f, 0.87f, 0.76f),
    };
    public static readonly Color[] ColoresPelo =
    {
        new Color(0.12f, 0.08f, 0.07f), new Color(0.35f, 0.18f, 0.08f), new Color(0.85f, 0.65f, 0.3f),
        new Color(0.55f, 0.25f, 0.12f), new Color(0.6f, 0.6f, 0.65f), new Color(0.95f, 0.35f, 0.55f), new Color(0.3f, 0.5f, 0.95f),
    };
    public static readonly Color[] ColoresRopa =
    {
        new Color(0.95f, 0.35f, 0.45f), new Color(0.3f, 0.55f, 0.95f), new Color(1f, 0.75f, 0.25f), new Color(0.45f, 0.8f, 0.45f),
        new Color(0.7f, 0.45f, 0.9f), new Color(0.2f, 0.75f, 0.8f), new Color(1f, 0.55f, 0.3f), new Color(0.9f, 0.9f, 0.92f),
        new Color(0.25f, 0.25f, 0.3f), new Color(0.95f, 0.5f, 0.75f),
    };
    public static readonly string[] CarasNpc = { "feliz", "aburrido", "chismoso", "nervioso", "presumido", "selfie", "desesperado", "enojado" };

    public static Look Azar(System.Random r)
    {
        T E<T>(T[] l) => l[r.Next(l.Length)];
        var prendas = new[] { Prenda.Playera, Prenda.Vestido, Prenda.Saco, Prenda.Sudadera, Prenda.Chamarra, Prenda.Blusa, Prenda.Overol };
        var peinados = new[] { Peinado.Plano, Peinado.Chongo, Peinado.Calvo, Peinado.Gorra, Peinado.Largo, Peinado.Afro, Peinado.Copete,
                               Peinado.Bob, Peinado.Coletas, Peinado.Trenza, Peinado.Rizos, Peinado.Mohicano, Peinado.MediaCola, Peinado.Gorro };
        var look = new Look
        {
            piel = E(TonosPiel), pelo = E(ColoresPelo), ropa = E(ColoresRopa), ropa2 = E(ColoresRopa) * 0.6f,
            prenda = E(prendas), peinado = E(peinados), cara = E(CarasNpc),
            alto = 0.88f + (float)r.NextDouble() * 0.24f, ancho = 0.9f + (float)r.NextDouble() * 0.3f,
        };
        look.ropa2.a = 1f;
        if (r.NextDouble() < 0.2) look.accesorios |= Accesorio.Lentes;
        if (r.NextDouble() < 0.12) look.accesorios |= Accesorio.Bigote;
        if (r.NextDouble() < 0.1) look.accesorios |= Accesorio.Barba;
        if (r.NextDouble() < 0.1) look.accesorios |= Accesorio.Collar;
        if (r.NextDouble() < 0.08) look.accesorios |= Accesorio.Mono;
        if (r.NextDouble() < 0.05) look.accesorios |= Accesorio.Lentes3D;
        return look;
    }
}

// Los looks fijos: jugadores, personal del restaurante y gente conocida.
public static class Looks
{
    static Color C(float r, float g, float b) => new Color(r, g, b);

    public static Look Galan => new Look
    {
        piel = Munecos.TonosPiel[0], ropa = C(0.22f, 0.32f, 0.78f), ropa2 = C(0.12f, 0.14f, 0.3f), pelo = C(0.1f, 0.07f, 0.06f),
        prenda = Prenda.Saco, peinado = Peinado.Copete, accesorios = Accesorio.Corbata, cara = "galan", ancho = 1.1f,
    };
    public static Look Wingman => new Look
    {
        piel = Munecos.TonosPiel[2], ropa = C(0.22f, 0.62f, 0.42f), ropa2 = C(0.18f, 0.16f, 0.24f), pelo = C(0.08f, 0.06f, 0.06f),
        prenda = Prenda.Sudadera, peinado = Peinado.Gorra, accesorios = Accesorio.LentesSol | Accesorio.Audifonos, cara = "chismoso",
    };
    public static Look Ayudante => new Look
    {
        piel = Munecos.TonosPiel[1], ropa = C(0.55f, 0.35f, 0.85f), ropa2 = C(0.2f, 0.2f, 0.28f), pelo = C(0.35f, 0.18f, 0.08f),
        prenda = Prenda.Chamarra, peinado = Peinado.Rizos, accesorios = Accesorio.Lentes, cara = "nervioso", alto = 0.94f,
    };
    public static Look Cliente => new Look
    {
        piel = Munecos.TonosPiel[3], ropa = C(1f, 0.55f, 0.3f), ropa2 = C(0.25f, 0.3f, 0.45f), pelo = C(0.12f, 0.1f, 0.1f),
        prenda = Prenda.Playera, peinado = Peinado.Calvo, accesorios = Accesorio.Bigote, cara = "presumido", ancho = 1.3f,
    };
    public static Look DJ => new Look
    {
        piel = Munecos.TonosPiel[4 % Munecos.TonosPiel.Length], ropa = C(0.1f, 0.1f, 0.12f), ropa2 = C(0.15f, 0.15f, 0.2f), pelo = C(0.9f, 0.3f, 0.6f),
        prenda = Prenda.Sudadera, peinado = Peinado.Rizos, accesorios = Accesorio.Audifonos | Accesorio.LentesSol, cara = "presumido",
    };
    // El mismo muñeco pero con chaleco, camisa y moño de mesero.
    public static Look Uniforme(Look l)
    {
        var u = Copiar(l);
        u.prenda = Prenda.Mesero; u.ropa2 = C(0.1f, 0.1f, 0.12f);
        u.accesorios &= ~(Accesorio.LentesSol | Accesorio.Audifonos | Accesorio.Corbata);
        if (u.peinado == Peinado.Gorra) u.peinado = Peinado.Plano;
        return u;
    }
    public static Look Mesero(int i)
    {
        var l = new Look
        {
            piel = Munecos.TonosPiel[(i * 2 + 1) % Munecos.TonosPiel.Length], pelo = Munecos.ColoresPelo[i % 3],
            prenda = Prenda.Mesero, ropa = Color.white, ropa2 = C(0.1f, 0.1f, 0.12f),
            peinado = i % 2 == 0 ? Peinado.Copete : Peinado.Chongo, cara = i % 2 == 0 ? "feliz" : "aburrido",
            accesorios = i % 2 == 0 ? Accesorio.Bigote : Accesorio.Ninguno,
        };
        return l;
    }
    public static Look Cocinero(int i) => new Look
    {
        piel = Munecos.TonosPiel[(i + 2) % Munecos.TonosPiel.Length], ropa = Color.white, ropa2 = C(0.25f, 0.25f, 0.3f),
        pelo = Munecos.ColoresPelo[i % 4], prenda = Prenda.Filipina, peinado = Peinado.GorroChef,
        accesorios = i == 0 ? Accesorio.Bigote | Accesorio.Mandil : Accesorio.Mandil,
        cara = i == 0 ? "enojado" : i == 1 ? "feliz" : "nervioso", ancho = i == 0 ? 1.3f : 1f, alto = i == 2 ? 0.9f : 1f,
    };

    public static Look Copiar(Look l) => (Look)l.MemberwiseCopy();
}
