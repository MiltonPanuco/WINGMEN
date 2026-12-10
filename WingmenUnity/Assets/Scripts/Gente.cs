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
        public Caminante c; public Vector3[] ruta; public float[] esperas; public float velocidad, desfase, vuelta;
        public float[] tramos; public Transform perro;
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
            float t = r.NextDouble() < 0.78 ? -(float)(r.NextDouble() * 150) : (float)(r.NextDouble() * 40);
            while (t < 6 * 3600f)
            {
                var turno = new Turno { personas = r.NextDouble() < 0.8 ? 2 : 1, semilla = r.Next() };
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
    void CrearPaseantes(System.Random r)
    {
        // Rutas cerradas por las banquetas del barrio (con paradas: la taquería, el parque, la tienda)
        var rutas = new List<(Vector3[] puntos, float[] esperas)>
        {
            (new[] { new Vector3(-19f, 0, -0.9f), new Vector3(36f, 0, -0.9f), new Vector3(36f, 0, -1.2f), new Vector3(-19f, 0, -1.2f) }, new[] { 2f, 0f, 3f, 0f }),
            (new[] { new Vector3(-14.3f, 0, -10.3f), new Vector3(30.3f, 0, -10.3f), new Vector3(30.3f, 0, -33.3f), new Vector3(-14.3f, 0, -33.3f) }, new[] { 0f, 0f, 0f, 0f }),
            (new[] { new Vector3(30.3f, 0, -33.3f), new Vector3(30.3f, 0, -10.3f), new Vector3(22.5f, 0, -10.6f), new Vector3(-14.3f, 0, -10.3f), new Vector3(-14.3f, 0, -33.3f) }, new[] { 0f, 0f, 12f, 0f, 0f }),
            (Circulo(new Vector3(10f, 0, -21f), 5.2f, 10), null),
            (Circulo(new Vector3(10f, 0, -21f), 6.8f, 12), null),
            (new[] { new Vector3(-14.3f, 0, -10.3f), new Vector3(22.5f, 0, -10.6f), new Vector3(30.3f, 0, -10.3f), new Vector3(30.3f, 0, -22f), new Vector3(24.5f, 0, -22f), new Vector3(30.3f, 0, -22f), new Vector3(30.3f, 0, -10.3f) }, new[] { 0f, 9f, 0f, 0f, 6f, 0f, 0f }),
        };
        int n = 14;
        for (int i = 0; i < n; i++)
        {
            var (puntos, esperas) = rutas[i % rutas.Count];
            if (r.NextDouble() < 0.5) { puntos = (Vector3[])puntos.Clone(); System.Array.Reverse(puntos); if (esperas != null) { esperas = (float[])esperas.Clone(); System.Array.Reverse(esperas); } }
            var p = Munecos.Construir(transform, "Transeunte", Munecos.Azar(r));
            var c = p.raiz.gameObject.AddComponent<Caminante>();
            c.suave = false;
            c.Iniciar(p, puntos[0], 0);
            var ps = new Paseante { c = c, ruta = puntos, esperas = esperas ?? new float[puntos.Length], velocidad = 1.0f + (float)r.NextDouble() * 0.5f };
            ps.tramos = new float[puntos.Length];
            ps.vuelta = 0;
            for (int k = 0; k < puntos.Length; k++)
            {
                ps.tramos[k] = Vector3.Distance(puntos[k], puntos[(k + 1) % puntos.Length]) / ps.velocidad + ps.esperas[k];
                ps.vuelta += ps.tramos[k];
            }
            ps.desfase = (float)r.NextDouble() * ps.vuelta;
            if (i % 5 == 2) ps.perro = Perro(p.raiz, r);
            paseantes.Add(ps);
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
        foreach (var p in paseantes)
        {
            float t = Mathf.Repeat(ahora + p.desfase, p.vuelta);
            int k = 0;
            while (k < p.tramos.Length - 1 && t > p.tramos[k]) { t -= p.tramos[k]; k++; }
            var a = p.ruta[k]; var b = p.ruta[(k + 1) % p.ruta.Length];
            float camina = p.tramos[k] - p.esperas[k];
            Vector3 dir = (b - a).normalized;
            if (t < p.esperas[k])
            {
                p.c.objetivo = a;
                p.c.animo = Animo.Parado;
                // Parado en la taquería (o donde sea) mira hacia el puesto
                if (Mathf.Abs(a.x - 22.5f) < 0.5f) dir = Vector3.back;
            }
            else
            {
                p.c.objetivo = Vector3.Lerp(a, b, camina > 0 ? (t - p.esperas[k]) / camina : 1);
                p.c.animo = Animo.Caminando;
            }
            if (dir.sqrMagnitude > 0.01f) p.c.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (p.perro)
            {
                var atras = p.c.objetivo - Quaternion.Euler(0, p.c.yaw, 0) * new Vector3(-0.6f, 0, 0.3f);
                p.perro.position = Vector3.Lerp(p.perro.position, atras + Vector3.up * Mathf.Abs(Mathf.Sin(ahora * 9f)) * 0.04f, Time.deltaTime * 6f);
                p.perro.rotation = Quaternion.Slerp(p.perro.rotation, Quaternion.Euler(0, p.c.yaw, 0), Time.deltaTime * 5f);
            }
        }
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
        var cam = Camera.main;
        if (!cam) return;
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
            var p = cam.WorldToScreenPoint(cercano.transform.position + Vector3.up * 1.9f);
            if (p.z > 0)
            {
                var r = new Rect(p.x - 70 * esc, Screen.height - p.y - 30 * esc, 140 * esc, 26 * esc);
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0, 0, 0, 0.7f), 0, 8 * esc);
                var s = new GUIStyle(estilo); s.normal.textColor = Color.white; s.fontSize = Mathf.RoundToInt(13 * esc);
                GUI.Label(r, "E  saludar", s);
            }
        }
    }
}
