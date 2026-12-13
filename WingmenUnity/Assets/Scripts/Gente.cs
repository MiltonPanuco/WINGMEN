// La gente del restaurante y del barrio.
//   · Clientes: llegan por la puerta, se sientan, cenan y al rato se van; luego llegan otros.
//   · Transeúntes: caminan por las banquetas, le dan la vuelta al parque, se paran en la taquería.
// Todo sale de la semilla (que manda el host) y del reloj compartido de la partida, así que todas las
// computadoras ven a la misma gente en el mismo lugar sin mandar nada más por la red.
// Con E puedes saludar a cualquiera (te contesta algo).
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class Gente : MonoBehaviour
{
    public static Gente I;

    public Texture2D[] caras;            // npc_feliz, npc_aburrido...: para dibujar las caras en el juego
    public int[] mesasFijas;             // mesas con personajes puestos desde el editor
    public GameObject clienteBarra;      // el señor de la barra (NPC); se esconde si lo juega alguien

    public int Semilla { get; private set; }

    // Reloj compartido: el tiempo del servidor en línea, el normal si juegas solo
    public static float Reloj
    {
        get
        {
            var nm = NetworkManager.Singleton;
            return nm && nm.IsListening ? (float)nm.ServerTime.Time : Time.time;
        }
    }

    const float Velocidad = 1.25f;
    static readonly Vector3 PuertaFuera = new Vector3(13.4f, 0, -1.3f), PuertaDentro = new Vector3(13.4f, 0, 0.9f);

    // ================= CLIENTES =================
    class Turno { public float llega, sienta, levanta, sale; public int personas; public int semilla; }

    class Mesa
    {
        public int indice;
        public readonly List<Turno> turnos = new List<Turno>();
        public int turnoVisto = -1;
        public readonly List<Caminante> personas = new List<Caminante>();
        public readonly List<Vector3[]> caminos = new List<Vector3[]>();
        public GameObject plato;
        public bool ocupada;
    }
    readonly List<Mesa> mesas = new List<Mesa>();

    // ================= TRANSEÚNTES =================
    class Paseante
    {
        public Caminante c; public Transform perro;
        public int desde, hacia, antes = -1; public float avance, largo, velocidad, esperaHasta;
        public Vector3 pos; public bool nino, corredor; public float siguientePulso;
        public Vector3 desvio;   // cada quien camina un poco a la izquierda o a la derecha de la línea
        public int vino = -1; public float vinoHasta;   // de qué tienda o lugar viene (para lo que platica al saludarlo)
    }
    readonly List<Paseante> paseantes = new List<Paseante>();
    readonly List<GameObject> creados = new List<GameObject>();

    // Globos de diálogo
    class Globo { public Transform quien; public string texto; public float hasta; }
    readonly List<Globo> globos = new List<Globo>();
    Caminante cercano;
    float saludoListo;

    void Awake()
    {
        I = this;
        var porNombre = new Dictionary<string, Texture2D>();
        if (caras != null) foreach (var c in caras) if (c) porNombre[c.name] = c;
        Munecos.BuscarCara = n => porNombre.TryGetValue(n, out var t) ? t : null;
    }

    void Start()
    {
        if (Semilla == 0) Poblar(Random.Range(1, 999999));
    }

    public bool MesaOcupada(int i)
    {
        foreach (var m in mesas) if (m.indice == i) return m.ocupada;
        return mesasFijas != null && System.Array.IndexOf(mesasFijas, i) >= 0;
    }

    public void Poblar(int semilla)
    {
        if (semilla == Semilla || semilla == 0) return;
        Semilla = semilla;
        foreach (var g in creados) if (g) Destroy(g);
        foreach (var m in mesas) { foreach (var p in m.personas) if (p) Destroy(p.gameObject); if (m.plato) Destroy(m.plato); }
        creados.Clear(); mesas.Clear(); paseantes.Clear();

        for (int i = 0; i < Lugares.Mesas.Length; i++)
        {
            if (mesasFijas != null && System.Array.IndexOf(mesasFijas, i) >= 0) continue;
            var m = new Mesa { indice = i };
            var r = new System.Random(semilla * 97 + i * 7919);
            // Al empezar, casi todas las mesas ya tienen gente (algunas a medio cenar)
            float t = r.NextDouble() < 0.6 ? -(float)(r.NextDouble() * 150) : (float)(r.NextDouble() * 40);
            while (t < 6 * 3600f)
            {
                var turno = new Turno { personas = r.NextDouble() < 0.6 ? 2 : 1, semilla = r.Next() };
                float camina = 14f;
                turno.llega = t; turno.sienta = t + camina;
                turno.levanta = turno.sienta + 80f + (float)r.NextDouble() * 160f;
                turno.sale = turno.levanta + camina;
                m.turnos.Add(turno);
                t = turno.sale + 12f + (float)r.NextDouble() * 50f;
            }
            mesas.Add(m);
        }

        CrearPaseantes(new System.Random(semilla * 13 + 5));
        Debug.Log($"WINGMEN-GENTE: {mesas.Count} mesas con clientes que van y vienen, {paseantes.Count} transeúntes (semilla {semilla})");
    }

    // ---------- Camino de la calle a una silla ----------
    static Vector3[] CaminoA(Vector3 silla, float desdeX)
    {
        float pasillo = silla.z < 4.5f ? 4.5f : silla.z < 7.9f ? 7.9f : silla.z < 11.2f ? 11.2f : 11.2f;
        if (silla.z > 4.5f && silla.z < 7.9f && Mathf.Abs(silla.z - 4.5f) < Mathf.Abs(silla.z - 7.9f)) pasillo = 4.5f;
        return new[]
        {
            new Vector3(desdeX, 0, -1.1f), PuertaFuera, PuertaDentro, new Vector3(Lugares.PasilloX, 0, pasillo),
            new Vector3(silla.x, 0, pasillo), silla,
        };
    }

    static float Largo(Vector3[] c)
    {
        float l = 0;
        for (int i = 1; i < c.Length; i++) l += Vector3.Distance(c[i - 1], c[i]);
        return l;
    }

    // Posición a 'd' metros sobre el camino; también regresa hacia dónde va
    static Vector3 Sobre(Vector3[] c, float d, out Vector3 dir)
    {
        dir = Vector3.forward;
        for (int i = 1; i < c.Length; i++)
        {
            float l = Vector3.Distance(c[i - 1], c[i]);
            dir = (c[i] - c[i - 1]).normalized;
            if (d <= l) return Vector3.Lerp(c[i - 1], c[i], l > 0 ? d / l : 1);
            d -= l;
        }
        return c[c.Length - 1];
    }

    void ArmarTurno(Mesa m, int k)
    {
        foreach (var p in m.personas) if (p) Destroy(p.gameObject);
        m.personas.Clear(); m.caminos.Clear();
        if (m.plato) { Destroy(m.plato); m.plato = null; }
        m.turnoVisto = k;
        if (k < 0) return;
        var turno = m.turnos[k];
        var r = new System.Random(turno.semilla);
        var mesa = Lugares.Mesas[m.indice];
        float desdeX = r.NextDouble() < 0.5 ? -12f : 32f;
        for (int j = 0; j < turno.personas; j++)
        {
            float lado = j == 0 ? -1f : 1f;
            var silla = mesa + new Vector3(lado * Lugares.SeparacionSillas, 0, 0);
            var p = Munecos.Construir(transform, "Cliente", Munecos.Azar(r));
            var c = p.raiz.gameObject.AddComponent<Caminante>();
            c.suave = false;
            c.Iniciar(p, silla, lado > 0 ? -90f : 90f);
            m.personas.Add(c);
            m.caminos.Add(CaminoA(silla, desdeX + j * 0.7f));
        }
    }

    void ActualizarMesas(float ahora)
    {
        foreach (var m in mesas)
        {
            // ¿Qué turno toca ahorita?
            int k = -1;
            for (int i = 0; i < m.turnos.Count; i++)
                if (ahora >= m.turnos[i].llega && ahora < m.turnos[i].sale) { k = i; break; }
            if (k != m.turnoVisto) ArmarTurno(m, k);
            m.ocupada = false;
            if (k < 0) continue;
            var t = m.turnos[k];
            m.ocupada = ahora >= t.sienta && ahora < t.levanta - 10f;

            for (int j = 0; j < m.personas.Count; j++)
            {
                var c = m.personas[j];
                var camino = m.caminos[j];
                float largo = Largo(camino);
                float atraso = j * 1.1f;
                if (ahora < t.sienta + atraso)
                {
                    float d = Mathf.Clamp01((ahora - t.llega - atraso) / (t.sienta - t.llega - 1f)) * largo;
                    c.objetivo = Sobre(camino, d, out var dir);
                    c.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    c.animo = d >= largo ? Animo.SentadoMesa : Animo.Caminando;
                    if (d >= largo) c.yaw = YawSilla(m, j);
                }
                else if (ahora < t.levanta + atraso)
                {
                    c.objetivo = camino[camino.Length - 1];
                    c.yaw = YawSilla(m, j);
                    float sentado = ahora - t.sienta;
                    c.animo = sentado > 25f && sentado < (t.levanta - t.sienta) - 15f && Mathf.Repeat(sentado + j * 7, 20f) < 13f ? Animo.Comiendo : Animo.SentadoMesa;
                }
                else
                {
                    float d = Mathf.Clamp01((ahora - t.levanta - atraso) / (t.sale - t.levanta - 1.5f)) * largo;
                    c.objetivo = Sobre(camino, largo - d, out var dir);
                    c.yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                    c.animo = Animo.Caminando;
                }
                if (Lugares.DistPlano(c.objetivo, camino[0]) < 0.3f && ahora > t.levanta) c.animo = Animo.Oculto;
            }
        }
    }

    static float YawSilla(Mesa m, int j) => j == 0 ? 90f : -90f;

    // ================= TRANSEÚNTES =================
    // Las banquetas del barrio son una red de puntos. En cada punto cada quien escoge al azar a dónde sigue
    // (nunca de regreso si puede evitarlo), a veces se para, entra a una tienda, se sienta a ver el celular...
    // Algunos corren. En el parque hay niños que van de juego en juego. Nadie se cruza por donde está la Van.
    static readonly Vector3[] Nodos =
    {
        /* 0*/ new Vector3(-20.5f, 0, -1.5f), /* 1*/ new Vector3(-14.3f, 0, -1.5f), /* 2*/ new Vector3(-2f, 0, -1.5f), /* 3*/ new Vector3(13.4f, 0, -1.5f),
        /* 4*/ new Vector3(22f, 0, -1.5f), /* 5*/ new Vector3(30.3f, 0, -1.5f), /* 6*/ new Vector3(36f, 0, -1.5f),
        /* 7*/ new Vector3(-14.3f, 0, -10.2f), /* 8*/ new Vector3(0f, 0, -10.2f), /* 9*/ new Vector3(13.4f, 0, -10.2f), /*10*/ new Vector3(22.5f, 0, -10.6f),
        /*11*/ new Vector3(30.3f, 0, -10.2f), /*12*/ new Vector3(30.3f, 0, -22f), /*13*/ new Vector3(30.3f, 0, -33.3f), /*14*/ new Vector3(8f, 0, -33.3f),
        /*15*/ new Vector3(-14.3f, 0, -33.3f), /*16*/ new Vector3(-14.3f, 0, -24f), /*17*/ new Vector3(-14.3f, 0, -16f),
        /*18*/ new Vector3(13f, 0, -12.6f), /*19*/ new Vector3(10f, 0, -15.6f), /*20*/ new Vector3(15.4f, 0, -21f), /*21*/ new Vector3(10f, 0, -26.4f), /*22*/ new Vector3(4.6f, 0, -21f),
        /*23*/ new Vector3(9f, 0, -31.4f),
        /*24*/ new Vector3(24.5f, 0, -22.4f), /*25*/ new Vector3(24.5f, 0, -25.9f), /*26*/ new Vector3(23.6f, 0, -28.2f),          // gasolinera y su tiendita
        /*27*/ new Vector3(8f, 0, -43.0f), /*28*/ new Vector3(7.2f, 0, -45.7f),                                            // abarrotes Don Chuy
        /*29*/ new Vector3(-24.0f, 0, -16f), /*30*/ new Vector3(-26.0f, 0, -15.0f),                                          // flores de Doña Lupe
        /*31*/ new Vector3(-20f, 0, -43.0f), /*32*/ new Vector3(33f, 0, -43.0f),                                             // banqueta del otro lado de la calle de atrás
    };
    static readonly int[,] Aristas =
    {
        {0,1},{1,2},{2,3},{3,4},{4,5},{5,6},
        {1,7},{3,9},{5,11},                                   // cruces de la avenida
        {7,8},{8,9},{9,10},{10,11},{11,12},{12,13},{13,14},{14,15},{15,16},{16,17},{17,7},
        {9,18},{18,19},{19,20},{20,21},{21,22},{22,19},{21,23},{23,14},   // el parque
        {12,24},{24,25},{25,26},                              // gasolinera
        {14,27},{27,28},{27,31},{27,32},                      // Don Chuy (cruzando la calle de atrás)
        {17,29},{29,30},                                      // Doña Lupe (cruzando la calle oeste)
    };
    // Puntos donde uno se queda un rato (tiendas, puestos, la fuente)
    static readonly int[] Paradas = { 10, 26, 28, 30, 19, 21, 24 };
    static List<int>[] vecinos;

    // Juegos del parque para los niños (alrededor de la fuente en (10, -21))
    static readonly Vector3[] Juegos =
    {
        new Vector3(16.5f, 0, -25.8f), new Vector3(15.2f, 0, -25.8f), new Vector3(4.9f, 0, -27.4f), new Vector3(5.2f, 0, -15.6f),
        new Vector3(17.5f, 0, -17.8f), new Vector3(20.1f, 0, -17.8f), new Vector3(17.7f, 0, -20.6f), new Vector3(2.6f, 0, -22.4f),
    };

    void CrearPaseantes(System.Random r)
    {
        if (vecinos == null)
        {
            vecinos = new List<int>[Nodos.Length];
            for (int k = 0; k < Nodos.Length; k++) vecinos[k] = new List<int>();
            for (int k = 0; k < Aristas.GetLength(0); k++) { vecinos[Aristas[k, 0]].Add(Aristas[k, 1]); vecinos[Aristas[k, 1]].Add(Aristas[k, 0]); }
        }
        int n = 9;   // antes 16: con menos gente el juego va más ligero
        for (int i = 0; i < n; i++)
        {
            var p = Munecos.Construir(transform, "Transeunte", Munecos.Azar(r));
            var c = p.raiz.gameObject.AddComponent<Caminante>();
            c.suave = false;
            int nodo = r.Next(Nodos.Length);
            c.Iniciar(p, Nodos[nodo], 0);
            var ps = new Paseante { c = c, desde = nodo, hacia = nodo, pos = Nodos[nodo], corredor = i % 6 == 3 };
            ps.corredor = i % 4 == 3;
            ps.velocidad = ps.corredor ? 2.6f + (float)r.NextDouble() * 0.8f : 0.9f + (float)r.NextDouble() * 0.6f;
            ps.desvio = new Vector3((float)r.NextDouble() - 0.5f, 0, (float)r.NextDouble() - 0.5f) * 0.7f;
            ps.esperaHasta = Time.time + (float)r.NextDouble() * 3f;
            if (i % 5 == 2 && !ps.corredor) ps.perro = Perro(p.raiz, r);
            paseantes.Add(ps);
            creados.Add(p.raiz.gameObject);
        }
        // Niños en los juegos del parque
        for (int i = 0; i < 3; i++)
        {
            var look = Munecos.Azar(r);
            var p = Munecos.Construir(transform, "Niño", look);
            p.raiz.localScale = Vector3.one * 0.62f;
            var c = p.raiz.gameObject.AddComponent<Caminante>();
            c.suave = false;
            var j = Juegos[i * 2 % Juegos.Length];
            c.Iniciar(p, j, 0);
            paseantes.Add(new Paseante { c = c, nino = true, pos = j, velocidad = 2.2f + (float)r.NextDouble() * 0.8f, esperaHasta = Time.time + 2f + i, hacia = -1 });
            creados.Add(p.raiz.gameObject);
        }
    }

    static Vector3[] Circulo(Vector3 c, float radio, int n)
    {
        var l = new Vector3[n];
        for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2; l[i] = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radio; }
        return l;
    }

    Transform Perro(Transform dueno, System.Random r)
    {
        var g = new GameObject("Perrito").transform;
        g.SetParent(transform, false);
        var color = new[] { new Color(0.85f, 0.6f, 0.3f), new Color(0.95f, 0.95f, 0.9f), new Color(0.2f, 0.18f, 0.16f) }[r.Next(3)];
        var m = Munecos.Toon(color, 1.6f);
        Munecos.Pieza("Cuerpo", g, new Vector3(0, 0.3f, 0), new Vector3(0.28f, 0.24f, 0.5f), m, null, 0.45f);
        Munecos.Pieza("Cabeza", g, new Vector3(0, 0.45f, 0.3f), new Vector3(0.24f, 0.22f, 0.24f), m, null, 0.45f);
        Munecos.Pieza("Nariz", g, new Vector3(0, 0.44f, 0.43f), new Vector3(0.07f, 0.06f, 0.06f), Munecos.Toon(Color.black, 1f), null, 0.5f);
        foreach (var x in new[] { -0.1f, 0.1f })
        {
            Munecos.Pieza("Oreja", g, new Vector3(x, 0.55f, 0.27f), new Vector3(0.06f, 0.12f, 0.08f), m, null, 0.45f);
            foreach (var z in new[] { -0.15f, 0.15f })
                Munecos.Pieza("Pata", g, new Vector3(x, 0.1f, z), new Vector3(0.07f, 0.2f, 0.07f), m, null, 0.45f);
        }
        Munecos.Pieza("Cola", g, new Vector3(0, 0.42f, -0.28f), new Vector3(0.05f, 0.2f, 0.05f), m, new Vector3(-40, 0, 0), 0.45f);
        creados.Add(g.gameObject);
        return g;
    }

    void ActualizarPaseantes(float ahora)
    {
        float dt = Time.deltaTime;
        Vector3? van = Red.I && Red.I.van && Red.I.van.carroceria ? Red.I.van.carroceria.position : (Vector3?)null;
        foreach (var p in paseantes)
        {
            if (p.nino) { MoverNino(p, ahora, dt); continue; }
            Vector3 dir;
            if (ahora < p.esperaHasta)
            {
                p.c.animo = Animo.Parado;
                dir = Quaternion.Euler(0, p.c.yaw, 0) * Vector3.forward;
            }
            else
            {
                if (p.hacia == p.desde || p.avance >= p.largo) Siguiente(p);
                var a = Nodos[p.desde] + p.desvio; var b = Nodos[p.hacia] + p.desvio;
                dir = (b - a).normalized;
                float vel = p.velocidad * (0.92f + 0.08f * Mathf.Sin(ahora * 0.7f + p.desvio.x * 9f));
                var nueva = Vector3.Lerp(a, b, p.largo > 0 ? Mathf.Clamp01((p.avance + vel * dt) / p.largo) : 1);
                // La Van (o lo que esté estacionado en la calle) no se atraviesa: se esperan a que se quite
                bool enCalle = Lugares.EnLaCalle(nueva, -0.6f);
                bool auto = Trafico.I && enCalle && (Trafico.I.Choca(nueva, 0.45f) || (!Lugares.EnLaCalle(p.pos, -0.6f) && Trafico.I.Viene(nueva)));
                if (auto) { p.c.animo = Animo.Parado; p.esperaHasta = ahora + 0.5f; }
                else if (van.HasValue && Lugares.DistPlano(nueva, van.Value) < 3.4f && enCalle)
                {
                    p.c.animo = Animo.Parado;
                    p.esperaHasta = ahora + 1.5f;
                }
                else
                {
                    p.avance += vel * dt;
                    p.pos = nueva;
                    p.c.animo = Animo.Caminando;
                }
                if (p.avance >= p.largo)
                {
                    // ¿Se queda un rato? En tiendas y puestos casi siempre; en la banqueta a veces (ver el celular, platicar)
                    bool parada = System.Array.IndexOf(Paradas, p.hacia) >= 0;
                    if (!p.corredor && (parada ? Random.value < 0.8f : Random.value < 0.12f))
                    {
                        p.esperaHasta = ahora + (parada ? Random.Range(4f, 12f) : Random.Range(1.5f, 4f));
                        if (parada) { p.vino = p.hacia; p.vinoHasta = p.esperaHasta + 45f; }
                    }
                }
            }
            p.c.objetivo = p.pos;
            if (dir.sqrMagnitude > 0.01f && p.c.animo == Animo.Caminando) p.c.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (p.perro)
            {
                var atras = p.c.objetivo - Quaternion.Euler(0, p.c.yaw, 0) * new Vector3(-0.6f, 0, 0.3f);
                p.perro.position = Vector3.Lerp(p.perro.position, atras + Vector3.up * Mathf.Abs(Mathf.Sin(ahora * 9f)) * 0.04f, dt * 6f);
                p.perro.rotation = Quaternion.Slerp(p.perro.rotation, Quaternion.Euler(0, p.c.yaw, 0), dt * 5f);
            }
        }
    }

    // Escoge al azar el siguiente tramo; casi nunca se regresa por donde vino
    void Siguiente(Paseante p)
    {
        int llego = p.hacia;
        var v = vecinos[llego];
        int sig = v[Random.Range(0, v.Count)];
        if (v.Count > 1 && sig == p.desde && Random.value < 0.85f)
            for (int k = 0; k < 4 && sig == p.desde; k++) sig = v[Random.Range(0, v.Count)];
        p.desde = llego; p.hacia = sig; p.avance = 0;
        p.largo = Vector3.Distance(Nodos[p.desde], Nodos[p.hacia]);
        // Cambia un poquito de carril en cada tramo
        p.desvio = Vector3.ClampMagnitude(p.desvio + new Vector3(Random.Range(-0.2f, 0.2f), 0, Random.Range(-0.2f, 0.2f)), 0.45f);
    }

    // Niños: corren de un juego a otro y, ya ahí, lo usan (el columpio, el sube y baja, el carrusel, los caballitos)
    void MoverNino(Paseante p, float ahora, float dt)
    {
        p.c.objetivo = p.pos;
        if (ahora < p.esperaHasta)
        {
            // Jugando (o esperando su turno): de vez en cuando le da otro empujón al juego
            p.c.animo = Animo.Parado;
            if (p.antes == 1 && ahora > p.siguientePulso) { p.siguientePulso = ahora + Random.Range(1.2f, 2.4f); Cosa.PulsoCerca(p.pos, 2.2f); }
            return;
        }
        if (p.antes == 1 || p.hacia < 0)
        {
            int otro = Random.Range(0, Juegos.Length);
            if (otro == p.hacia) otro = (otro + 1) % Juegos.Length;
            p.hacia = otro; p.antes = 0;
        }
        var d = Juegos[p.hacia] - p.pos; d.y = 0;
        if (d.magnitude < 0.15f)
        {
            p.antes = 1;
            p.esperaHasta = ahora + Random.Range(4f, 10f);
            p.siguientePulso = ahora + 0.4f;
            p.c.animo = Animo.Parado;
            return;
        }
        p.pos += Vector3.ClampMagnitude(d, p.velocidad * dt);
        p.c.objetivo = p.pos;
        p.c.animo = Animo.Caminando;
        p.c.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    // ================= SALUDAR =================
    static readonly string[] FrasesMesa =
    {
        "¡Buenas! Aquí, cenando tranquilos.", "¿Usted es el mesero? Nos falta la salsa.", "Shhh, estoy espiando a la pareja de la vela.",
        "Le recomiendo la pasta, está buenísima.", "Es nuestro aniversario. Bueno, el de ella con su ex.", "¿Nos tomas una foto?",
        "Oiga, ¿esa camioneta roja de afuera es suya?", "¿Ya viste a la de la vela? Pobre muchacho.", "Aquí la cuenta siempre tarda.",
        "No me hables, estoy a dieta y esto es un pastel.", "¿Usted también vino a una cita a ciegas?", "Mi señora no me deja hablar con extraños.",
    };
    static readonly string[] FrasesCalle =
    {
        "Buenas noches.", "¿Sabe dónde hay un cajero?", "Los tacos de aquí enfrente son los mejores.", "Con permiso, joven.",
        "¿No ha visto un perrito café? Ah no, aquí está.", "Qué frío hace, ¿no?", "Esa camioneta lleva horas ahí estacionada, ¿eh?",
        "¿Viene del restaurante? Dicen que ahí se aparece una tarotista.", "Voy tarde, voy tarde.", "¡Qué onda, compa!",
    };

    // Lo que dicen según de dónde vienen (los números son los puntos de Nodos)
    static readonly Dictionary<int, string[]> FrasesLugar = new Dictionary<int, string[]>
    {
        [10] = new[] { "Los tacos de aquí están de lujo, pruebe los de pastor.", "Ya me llené de tacos, ahora sí a dormir.", "Le pusieron harta salsa verde, ¡pica sabroso!" },
        [24] = new[] { "Ya cargué gasolina. Está carísima, ¿eh?", "Le pedí que me revisara las llantas y ni caso.", "Lleno, por favor... bueno, 200 pesos." },
        [26] = new[] { "En la tiendita ya no había hielo.", "Fui por unas papitas y salí con medio súper.", "La muchacha de la tiendita anda bien dormida." },
        [28] = new[] { "Don Chuy me fió otra vez, qué buena gente.", "En los abarrotes ya llegaron los chocolates rellenos.", "Fui por tortillas y Don Chuy me contó toda su vida." },
        [30] = new[] { "Le llevo unas rosas a mi señora, a ver si se le pasa el coraje.", "Doña Lupe arma unos ramos preciosos.", "¿Verdad que estos girasoles están bonitos?" },
        [19] = new[] { "Vine a echar una moneda a la fuente. Pedí un deseo.", "Qué bonito se ve el parque de noche.", "Aquí en la fuente me declaré, hace años." },
        [21] = new[] { "Los niños no se quieren ir de los columpios.", "Vine a pasear al perro, pero él me pasea a mí.", "Ya no hay bancas libres en el parque." },
    };
    static readonly string[] FrasesNino = { "¡Empújame en el columpio!", "¡Te echo carreras a la resbaladilla!", "Mi mamá dice que no hable con extraños.", "¡Ya gané, ya gané!" };

    bool PuedoSaludar(out Transform cam)
    {
        cam = Camera.main ? Camera.main.transform : null;
        var r = Red.I;
        if (!cam || !r || !r.jugador || !r.jugador.enabled || r.jugador.Sentado) return false;
        if (PanelConfig.Abierto || CitaManager.GalanEscribiendo) return false;
        if (r.van && (r.van.EnConsola || r.van.Escribiendo)) return false;
        if (Manejo.I && Manejo.I.Manejando) return false;
        if (Interaccion.I && Interaccion.I.HayOpcion) return false;
        if (r.cita && r.cita.Fuera && Lugares.DistPlano(r.jugador.transform.position, Lugares.SillaGalan) < 1.6f) return false;
        return true;
    }

    void Saludos()
    {
        cercano = null;
        if (!PuedoSaludar(out var cam)) return;
        float mejor = 2.2f;
        void Ver(Caminante c)
        {
            if (!c || c.animo == Animo.Oculto) return;
            var cabeza = c.transform.position + Vector3.up * 1.4f;
            var d = cabeza - cam.position;
            float dist = d.magnitude;
            if (dist < mejor && Vector3.Dot(cam.forward, d.normalized) > 0.8f) { mejor = dist; cercano = c; }
        }
        foreach (var m in mesas) foreach (var c in m.personas) Ver(c);
        foreach (var p in paseantes) Ver(p.c);
        if (cercano && Teclas.Abajo(KeyCode.E) && Time.time > saludoListo)
        {
            saludoListo = Time.time + 0.6f;
            bool mesa = cercano.animo == Animo.SentadoMesa || cercano.animo == Animo.Comiendo;
            var lista = mesa ? FrasesMesa : FrasesCalle;
            // ¿Viene de una tienda? Entonces platica de eso
            foreach (var p in paseantes)
                if (p.c == cercano && p.vino >= 0 && Time.time < p.vinoHasta && FrasesLugar.TryGetValue(p.vino, out var deAhi)) { lista = deAhi; break; }
            if (!mesa && paseantes.Exists(p => p.c == cercano && p.nino)) lista = FrasesNino;
            Decir(cercano.transform, lista[Random.Range(0, lista.Length)], 3.5f);
            Sonidos.I?.Ding();
        }
    }

    public void Decir(Transform quien, string texto, float dur)
    {
        globos.RemoveAll(g => g.quien == quien);
        globos.Add(new Globo { quien = quien, texto = texto, hasta = Time.time + dur });
    }

    // ================= CADA CUADRO =================
    // Mientras se elige la cita no se ven los globos de la gente (esa pantalla tapa el juego)
    static bool EnPausa => Red.I && Red.I.cita && Red.I.cita.Eligiendo;

    void Update()
    {
        float ahora = Reloj;
        ActualizarMesas(ahora);
        ActualizarPaseantes(ahora);
        Saludos();
        globos.RemoveAll(g => !g.quien || Time.time > g.hasta);

        if (!clienteBarra) return;
        bool loJuegan = Red.I && (Red.I.MiRol == RolJugador.Cliente || (Cuerpos.I && Cuerpos.I.HayRol(RolJugador.Cliente)));
        if (clienteBarra.activeSelf == loJuegan) clienteBarra.SetActive(!loJuegan);
    }

    GUIStyle estilo;

    void OnGUI()
    {
        // La cámara del jugador (Camera.main puede ser otra cámara de la escena y los globos salían fuera de lugar)
        var ct = Camara.Activa;
        var cam = ct ? ct.GetComponent<Camera>() : Camera.main;
        if (!cam || EnPausa) return;
        float esc = Screen.height / 720f;
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
        estilo.fontSize = Mathf.RoundToInt(15 * esc);
        estilo.normal.textColor = new Color(0.1f, 0.08f, 0.12f);

        foreach (var g in globos)
        {
            var p = cam.WorldToScreenPoint(g.quien.position + Vector3.up * 2.05f);
            if (p.z <= 0 || p.z > 25f) continue;
            float w = 260 * esc, h = estilo.CalcHeight(new GUIContent(g.texto), w - 20 * esc) + 16 * esc;
            var r = new Rect(p.x - w / 2, Screen.height - p.y - h, w, h);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, 0.94f), 0, 10 * esc);
            GUI.Label(new Rect(r.x + 10 * esc, r.y, r.width - 20 * esc, r.height), g.texto, estilo);
        }
        if (cercano)
        {
            var p = cam.WorldToScreenPoint(cercano.transform.position + Vector3.up * 1.95f);
            if (p.z > 0)
            {
                var antes = GUI.matrix;
                GUI.matrix = Matrix4x4.Scale(new Vector3(esc, esc, 1));
                Estilo.Accion(p.x / esc, (Screen.height - p.y) / esc - 30, "Saludar", true);
                GUI.matrix = antes;
            }
        }
    }
}
