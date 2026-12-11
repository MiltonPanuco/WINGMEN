// El personal del restaurante: 3 cocineros y 2 meseros de verdad (NPCs).
// Lo que pide el Galán (y lo que piden los clientes) se cocina en las estufas, el cocinero lo deja en el pase
// y un mesero lo lleva a la mesa. Un jugador con uniforme de mesero puede ganarles el platillo en el pase
// y servirlo él mismo (más rápido y le cae bien a la cita).
// El host simula todo; los demás solo dibujan lo que les llega en el estado del mundo.
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct PersonalRed
{
    public Vector3 pos;
    public float yaw;
    public int plato;
    public byte animo;
}

public class Personal : MonoBehaviour
{
    public static Personal I;

    class Trabajador
    {
        public Caminante c;
        public bool cocinero;
        public int lugar;                       // su estufa o su lugar de espera
        public readonly Queue<Vector3> ruta = new Queue<Vector3>();
        public Vector3 pos; public float yaw;
        public int plato = -1;
        public Animo animo;
        public Pedido tarea;
        public float tiempo;                    // cocinando o esperando
        public float siguienteVapor;
        public int quehacer = -1;
        public int rondaMesa = -1; public float ronda;   // mesero sin pendientes: va de mesa en mesa
        public System.Action carta;             // va a llevar la carta a la mesa de la cita
        public bool violinista; public int fase; public System.Action alTocar;
        public bool retirado;                   // un jugador hace su trabajo (Chef o Mesero): se va a descansar
    }

    class Pedido
    {
        public int item, mesa;                  // mesa -1 = la mesa de la cita
        public int estado;                      // 0 en cola, 1 cocinando, 2 en el pase, 3 lo llevan, 4 servido
        public float creado;
        public Trabajador quien;
        public ulong jugador;                   // si lo lleva un jugador
        public bool reclamado;                  // un mesero ya va por él
        public float enPase;                    // cuándo llegó al pase
        public int calidad;                     // lo cocinó el Chef: 1 perfecto, 0 bien, -1 crudo, -2 quemado
    }

    // ================= EL CHEF (jugador) =================
    // La comida de la cita la cocina el Chef en 4 pasos: sacar ingredientes del refri, picar en la isla,
    // cocinar en la estufa (sacarlo en su punto) y dejarlo en el pase. Los NPC solo hacen lo de las otras mesas.
    Pedido chefPedido; int chefPaso, chefPicadas; float chefInicio; ulong chefId;
    public const int PicadasNecesarias = 8;
    public const int LavadasNecesarias = 4, AdornosNecesarios = 3;
    public int ChefPaso { get; private set; }            // 0 nada, 5 lavar, 1 picar, 2 a la estufa, 3 cocinando, 6 emplatar, 4 al pase
    public int ChefItem { get; private set; } = -1;
    public int ChefMesa { get; private set; } = -1;      // -1 la cita; si no, la mesa de la comanda
    public int ChefPicadas { get; private set; }
    public float ChefCoccion { get; private set; }
    public int ComandasCita { get; private set; }
    public static Vector2 Punto(int item) => Datos.Menu[item].tipo == "postre" ? new Vector2(5f, 8f) : new Vector2(9f, 13f);
    // Hay quien cocine: el Chef, o cualquiera del equipo que se metió a la cocina hace poco
    static bool HayChef => (Red.I && Red.I.HayJugador(RolJugador.Chef)) || Time.time - cocinoJugador < 90f;
    static float cocinoJugador = -999f;
    static bool HayMesero => Red.I && Red.I.HayJugador(RolJugador.Mesero);
    // Todo lo que se cocina (la cita y las otras mesas) es del Chef si hay uno; las bebidas no.
    // Antes solo cocinaba lo de la cita, y si el Galán no pedía nada el Chef no tenía qué hacer.
    static bool ParaElChef(Pedido p) => Datos.Menu[p.item].tipo != "bebida";
    static readonly Vector3 Descanso = new Vector3(25.6f, 0, 0.6f);

    public string ChefComanda(ulong quien)
    {
        if (chefPedido != null) return null;
        cocinoJugador = Time.time;
        Pedido mejor = null;
        // Primero lo de la cita; luego la comanda más vieja de las otras mesas
        foreach (var p in pedidos)
        {
            if (p.estado != 0 || !ParaElChef(p)) continue;
            bool gana = mejor == null || ((p.mesa < 0) != (mejor.mesa < 0) ? p.mesa < 0 : p.creado < mejor.creado);
            if (gana) mejor = p;
        }
        bool libre = false;
        if (mejor == null)
        {
            // Sin comandas también se puede cocinar: un platillo de cortesía para una mesa cualquiera
            var platos = new System.Collections.Generic.List<int>();
            for (int i = 0; i < Datos.Menu.Count; i++) if (Datos.Menu[i].tipo == "plato" || Datos.Menu[i].tipo == "postre") platos.Add(i);
            if (platos.Count == 0 || Lugares.Mesas.Length == 0) return "No hay comandas por ahora. Ya vendrán.";
            mejor = new Pedido { item = platos[Random.Range(0, platos.Count)], mesa = Random.Range(0, Lugares.Mesas.Length), creado = Time.time };
            pedidos.Add(mejor);
            libre = true;
        }
        mejor.estado = 1; mejor.quien = null;
        chefPedido = mejor; chefPaso = 5; chefPicadas = 0; chefId = quien;
        Sonidos.I?.Pop();
        string sig = Recetas.De(mejor.item).lavar.ToLower();
        if (libre) return $"No hay comandas: cocinas por tu cuenta {Datos.Menu[mejor.item].nombre} de cortesía para la mesa {mejor.mesa + 1}. Primero: {sig}, en la tarja.";
        return $"Comanda{(mejor.mesa < 0 ? " DE LA CITA" : $" de la mesa {mejor.mesa + 1}")}: {Datos.Menu[mejor.item].nombre}. Primero: {sig}, en la tarja.";
    }

    public void ChefLavar()
    {
        if (chefPaso != 5) return;
        chefPicadas++;
        Sonidos.I?.Blip(0.9f + chefPicadas * 0.04f);
        if (chefPicadas >= LavadasNecesarias) { chefPaso = 1; chefPicadas = 0; }
    }

    public void ChefEmplatar()
    {
        if (chefPaso != 6) return;
        chefPicadas++;
        Sonidos.I?.Pop();
        if (chefPicadas >= AdornosNecesarios) { chefPaso = 4; chefPicadas = 0; Sonidos.I?.Ding(); }
    }

    public void ChefPicar()
    {
        if (chefPaso != 1) return;
        chefPicadas++;
        Sonidos.I?.Blip(1.6f + chefPicadas * 0.05f);
        if (chefPicadas >= PicadasNecesarias) chefPaso = 2;
    }

    public string ChefEstufa()
    {
        if (chefPaso == 2) { chefPaso = 3; chefInicio = Time.time; Sonidos.I?.Pop(); return null; }
        if (chefPaso != 3) return null;
        float t = Time.time - chefInicio; var v = Punto(chefPedido.item);
        chefPedido.calidad = t < v.x ? -1 : t <= v.y ? 1 : t <= v.y + 3f ? 0 : -2;
        chefPaso = 6; chefPicadas = 0;
        Sonidos.I?.Pop();
        string sig = " Ahora a emplatar en la isla.";
        return (chefPedido.calidad == 1 ? "¡En su punto!" : chefPedido.calidad == -1 ? "Uy... quedó medio crudo."
             : chefPedido.calidad == -2 ? "¡Se quemó! Ni modo." : "Quedó bien.") + sig;
    }

    public void ChefPase()
    {
        if (chefPaso != 4) return;
        for (int i = 0; i < pase.Length; i++)
            if (pase[i] == null)
            {
                pase[i] = chefPedido; chefPedido.estado = 2; chefPedido.enPase = Time.time;
                chefPedido = null; chefPaso = 0;
                Sonidos.I?.Ding();
                return;
            }
    }

    public void SoltarChef(ulong quien)
    {
        if (chefPedido == null || chefId != quien) return;
        chefPedido.estado = 0; chefPedido = null; chefPaso = 0;
    }

    void SimularChef()
    {
        if (chefPedido != null && chefPedido.estado == 4) { chefPedido = null; chefPaso = 0; }
        if (chefPaso == 3 && Time.time - chefInicio > Punto(chefPedido.item).y + 9f)
        {
            chefPedido.calidad = -2; chefPaso = 6; chefPicadas = 0;
            Mundo.I?.AvisoEquipo(chefPedido.mesa < 0 ? "¡Se quemó la comida de la cita! Chef, emplátala y al pase" : "¡Se quemó una comanda! Chef, emplátala y al pase");
        }
        ChefPaso = chefPaso; ChefItem = chefPedido != null ? chefPedido.item : -1; ChefPicadas = chefPicadas;
        ChefMesa = chefPedido != null ? chefPedido.mesa : -1;
        ChefCoccion = chefPaso == 3 ? Time.time - chefInicio : 0;
        int n = 0; foreach (var p in pedidos) if (p.estado == 0 && ParaElChef(p)) n++;
        ComandasCita = n;
    }

    // Un jugador hace el trabajo de este NPC: se va a descansar a la puerta de atrás (y suelta lo que traía)
    bool Retirar(Trabajador g)
    {
        bool debe = !g.violinista && g.lugar == 0 && (g.cocinero ? HayChef : HayMesero);
        if (debe && !g.retirado)
        {
            g.retirado = true;
            if (g.tarea != null && g.tarea.estado != 2) { g.tarea.estado = 0; g.tarea.quien = null; g.tarea.reclamado = false; }
            else if (g.tarea != null) { g.tarea.reclamado = false; g.tarea.quien = null; }
            g.tarea = null; g.plato = -1; g.carta = null; g.ruta.Clear(); Soltar(g);
        }
        else if (!debe && g.retirado) { g.retirado = false; g.animo = Animo.Parado; g.tiempo = 0; g.pos = g.cocinero ? Lugares.Estufas[0] : Lugares.EsperaMeseros[0]; }
        if (g.retirado) { g.pos = Descanso; g.animo = Animo.Oculto; }
        return g.retirado;
    }

    readonly List<Trabajador> gente = new List<Trabajador>();
    readonly List<Pedido> pedidos = new List<Pedido>();
    readonly Pedido[] pase = new Pedido[Lugares.LugaresPase];

    // Lo que se dibuja (en el host sale de la simulación, en los demás llega por la red)
    int[] paseVisto = new int[Lugares.LugaresPase];
    int platoCita = -1;
    int[] platosMesa;
    readonly Dictionary<ulong, int> cargas = new Dictionary<ulong, int>();
    readonly GameObject[] paseObjs = new GameObject[Lugares.LugaresPase];
    readonly int[] pasePuesto = new int[Lugares.LugaresPase];
    GameObject[] mesaObjs; int[] mesaPuesto;
    GameObject citaObj; int citaPuesto = -1;
    float[] mesaHasta;
    float siguientePedidoNpc, vaporChef;
    float rellenoListo;

    const float Velocidad = 2.1f;

    void Awake()
    {
        I = this;
        platosMesa = new int[Lugares.Mesas.Length];
        mesaObjs = new GameObject[Lugares.Mesas.Length];
        mesaPuesto = new int[Lugares.Mesas.Length];
        mesaHasta = new float[Lugares.Mesas.Length];
        for (int i = 0; i < platosMesa.Length; i++) { platosMesa[i] = -1; mesaPuesto[i] = -1; }
        for (int i = 0; i < Lugares.LugaresPase; i++) { paseVisto[i] = -1; pasePuesto[i] = -1; }
    }

    void Start()
    {
        for (int i = 0; i < Lugares.Estufas.Length; i++) Crear(true, i, Looks.Cocinero(i), Lugares.Estufas[i], 90f);
        for (int i = 0; i < Lugares.EsperaMeseros.Length; i++) Crear(false, i, Looks.Mesero(i), Lugares.EsperaMeseros[i], -90f);
        CrearViolinista();
        siguientePedidoNpc = Time.time + 8f;
    }

    void Crear(bool cocinero, int lugar, Look look, Vector3 pos, float yaw)
    {
        var p = Munecos.Construir(transform, cocinero ? "Cocinero " + lugar : "Mesero " + lugar, look);
        var c = p.raiz.gameObject.AddComponent<Caminante>();
        c.Iniciar(p, pos, yaw);
        gente.Add(new Trabajador { c = c, cocinero = cocinero, lugar = lugar, pos = pos, yaw = yaw });
    }

    // ================= EL VIOLINISTA =================
    // Llega por la puerta, camina hasta la mesa de la cita, toca una canción y se va.
    static readonly Vector3 PuertaAdentro = new Vector3(13.4f, 0, 0.9f), PuertaAfuera = new Vector3(13.4f, 0, -1.2f);
    static readonly Vector3 LugarViolin = new Vector3(5.6f, 0, 3.7f);   // junto a Ella (el Galán ve hacia -X), para que lo veas tocar
    const float YawViolin = 138f;
    public bool ViolinistaOcupado { get { var v = gente.Find(x => x.violinista); return v != null && v.fase != 0; } }

    void CrearViolinista()
    {
        var look = new Look
        {
            piel = Munecos.TonosPiel[2], pelo = new Color(0.08f, 0.07f, 0.07f), prenda = Prenda.Saco,
            ropa = new Color(0.08f, 0.08f, 0.1f), ropa2 = new Color(0.1f, 0.1f, 0.12f), peinado = Peinado.Copete,
            cara = "feliz", accesorios = Accesorio.Bigote | Accesorio.Mono, ancho = 0.95f, alto = 1.05f,
        };
        var p = Munecos.Construir(transform, "Violinista", look);
        // El violín (bajo la barbilla, en la mano izquierda) y el arco (en la derecha)
        var madera = Munecos.Toon(new Color(0.6f, 0.28f, 0.1f), 1.4f);
        // Bajo la barbilla, del lado izquierdo, con el mástil hacia la mano izquierda (estirada al frente)
        var violin = new GameObject("Violin").transform;
        violin.SetParent(p.raiz, false);
        var cuerpoViolin = new Vector3(-0.13f, 1.25f, 0.27f) * 1.0f;
        var mano = new Vector3(-0.3f, 1.2f, 0.56f);
        violin.localPosition = new Vector3(cuerpoViolin.x, cuerpoViolin.y * look.alto, cuerpoViolin.z);
        violin.localRotation = Quaternion.LookRotation(mano - cuerpoViolin, Vector3.up) * Quaternion.Euler(0, 0, -28f);
        Munecos.Pieza("Caja violin", violin, Vector3.zero, new Vector3(0.2f, 0.07f, 0.34f), madera, null, 0.45f);
        Munecos.Pieza("Cintura violin", violin, Vector3.zero, new Vector3(0.14f, 0.075f, 0.1f), Munecos.Toon(new Color(0.45f, 0.18f, 0.06f), 1f), null, 0.4f);
        var negroV = Munecos.Toon(new Color(0.1f, 0.08f, 0.06f), 1f);
        Munecos.Pieza("Mastil", violin, new Vector3(0, 0.03f, 0.27f), new Vector3(0.04f, 0.03f, 0.24f), negroV, null, 0.3f);
        Munecos.Pieza("Voluta", violin, new Vector3(0, 0.03f, 0.41f), new Vector3(0.05f, 0.06f, 0.05f), madera, null, 0.5f);
        Munecos.Pieza("Barbada", violin, new Vector3(0.03f, 0.045f, -0.12f), new Vector3(0.09f, 0.02f, 0.07f), negroV, null, 0.4f);
        Munecos.Pieza("Cuerdas", violin, new Vector3(0, 0.04f, 0.08f), new Vector3(0.035f, 0.005f, 0.5f), Munecos.Toon(new Color(0.95f, 0.9f, 0.7f), 0f), null, 0.2f);
        if (p.hombroDer)
        {
            // El arco en la mano derecha, cruzado hacia el violín
            var arco = new GameObject("Arco").transform;
            arco.SetParent(p.hombroDer, false);
            arco.localPosition = new Vector3(0, -0.52f, 0.04f);
            Munecos.Pieza("Vara", arco, new Vector3(-0.24f, 0, 0), new Vector3(0.66f, 0.016f, 0.016f), Munecos.Toon(new Color(0.35f, 0.18f, 0.08f), 0.6f), null, 0.3f);
            Munecos.Pieza("Cerdas", arco, new Vector3(-0.24f, -0.025f, 0), new Vector3(0.6f, 0.008f, 0.03f), Munecos.Toon(new Color(0.97f, 0.95f, 0.88f), 0f), null, 0.2f);
        }
        var c = p.raiz.gameObject.AddComponent<Caminante>();
        c.Iniciar(p, PuertaAfuera, 0);
        c.animo = Animo.Oculto;
        p.raiz.gameObject.AddComponent<MusicaViolin>().caminante = c;
        gente.Add(new Trabajador { c = c, violinista = true, lugar = -1, pos = PuertaAfuera, animo = Animo.Oculto });
    }

    public void LlamarViolinista(System.Action alTocar)
    {
        if (!EsHost) { alTocar?.Invoke(); return; }
        var v = gente.Find(x => x.violinista);
        if (v == null || v.fase != 0) { alTocar?.Invoke(); return; }
        v.alTocar = alTocar; v.fase = 1;
        v.pos = PuertaAfuera;
        IrA(v, new[] { PuertaAdentro, new Vector3(Lugares.PasilloX, 0, 4.5f), new Vector3(LugarViolin.x, 0, 4.5f), LugarViolin });
    }

    void Violinista(Trabajador g, float dt)
    {
        if (g.fase == 0) { g.animo = Animo.Oculto; return; }
        if (g.ruta.Count > 0) return;
        if (g.fase == 1)
        {
            // Llegó: a tocar
            g.fase = 2; g.tiempo = 16f;
            Debug.Log($"WINGMEN-VIOLIN: tocando en {g.c.transform.position} · cámara {(Camara.Activa ? Camara.Activa.position.ToString() : "-")}");
            g.yaw = YawViolin; g.animo = Animo.Violin;
            var a = g.alTocar; g.alTocar = null; a?.Invoke();
            return;
        }
        if (g.fase == 2)
        {
            g.animo = Animo.Violin; g.yaw = YawViolin;
            g.tiempo -= dt;
            if (g.tiempo > 0) return;
            g.fase = 3;
            IrA(g, new[] { new Vector3(LugarViolin.x, 0, 4.5f), new Vector3(Lugares.PasilloX, 0, 4.5f), PuertaAdentro, PuertaAfuera });
            return;
        }
        if (g.fase == 3) { g.fase = 0; g.animo = Animo.Oculto; }
    }

    static bool EsHost => Red.I == null || Red.I.Modo != ModoJuego.Wingman;

    // ================= PEDIDOS (solo el host) =================
    public static bool VaACocina(ItemMenu it) => it.tipo != "violinista";

    public void Pedir(int item, int mesa = -1)
    {
        pedidos.Add(new Pedido { item = item, mesa = mesa, creado = Time.time });
    }

    // Reinicia todo para una cita nueva
    public void Limpiar()
    {
        pedidos.Clear();
        for (int i = 0; i < pase.Length; i++) pase[i] = null;
        foreach (var g in gente) { g.tarea = null; g.plato = -1; g.ruta.Clear(); g.animo = Animo.Parado; g.carta = null; Soltar(g); }
        cartasPendientes.Clear();
        foreach (var g in gente) if (g.violinista) { g.fase = 0; g.alTocar = null; g.pos = PuertaAfuera; g.animo = Animo.Oculto; }
        cargas.Clear();
        platoCita = -1;
    }

    void Update()
    {
        if (EsHost) Simular();
        Dibujar();
    }

    void Simular()
    {
        float dt = Time.deltaTime;
        // Los clientes de las mesas también piden de vez en cuando (así la cocina nunca está quieta)
        if (Time.time > siguientePedidoNpc)
        {
            siguientePedidoNpc = Time.time + Random.Range(14f, 26f);
            var libres = new List<int>();
            for (int i = 0; i < Lugares.Mesas.Length; i++)
                if (Gente.I && Gente.I.MesaOcupada(i) && platosMesa[i] < 0 && !pedidos.Exists(x => x.mesa == i)) libres.Add(i);
            if (libres.Count > 0 && pedidos.Count < 6) Pedir(Random.Range(0, 10), libres[Random.Range(0, libres.Count)]);
        }
        for (int i = 0; i < platosMesa.Length; i++)
            if (platosMesa[i] >= 0 && (Time.time > mesaHasta[i] || (Gente.I && !Gente.I.MesaOcupada(i)))) platosMesa[i] = -1;

        SimularChef();
        foreach (var g in gente)
        {
            if (Retirar(g)) { g.c.objetivo = g.pos; g.c.animo = g.animo; g.c.plato = -1; continue; }
            if (g.cocinero) Cocinero(g, dt); else if (g.violinista) Violinista(g, dt); else Mesero(g, dt);
            Caminar(g, dt);
            g.c.objetivo = g.pos; g.c.yaw = g.yaw; g.c.animo = g.animo; g.c.plato = g.plato;
        }

        // Los pedidos que llevan jugadores: si el jugador se fue, se pierde el platillo
        foreach (var p in pedidos)
            if (p.estado == 3 && p.jugador != 0 && !cargas.ContainsKey(p.jugador)) p.estado = 4;
        pedidos.RemoveAll(p => p.estado == 4);
        for (int i = 0; i < pase.Length; i++) paseVisto[i] = pase[i] != null ? pase[i].item : -1;
    }

    // Lugares de trabajo en la cocina (alrededor de la isla) y hacia dónde mira el cocinero ahí
    static readonly (Vector3 pos, float yaw, Animo animo, string que)[] Quehaceres =
    {
        (new Vector3(19.5f, 0, 2.45f), 0f, Animo.Picando, "picar"), (new Vector3(20.9f, 0, 2.45f), 0f, Animo.Picando, "picar"),
        (new Vector3(20.2f, 0, 4.75f), 180f, Animo.Picando, "picar"),
        (new Vector3(20.5f, 0, 1.2f), 180f, Animo.Lavando, "lavar"), (new Vector3(22.9f, 0, 1.2f), 180f, Animo.Lavando, "lavar"),
        (new Vector3(16.3f, 0, 6.6f), 0f, Animo.Sacando, "refri"), (new Vector3(17.6f, 0, 6.6f), 0f, Animo.Sacando, "refri"),
        (new Vector3(20.5f, 0, 6.95f), 0f, Animo.Sacando, "repisa"),
    };
    readonly HashSet<int> quehacerOcupado = new HashSet<int>();

    int Quehacer(Trabajador g, string que)
    {
        var lista = new List<int>();
        for (int i = 0; i < Quehaceres.Length; i++)
            if (!quehacerOcupado.Contains(i) && (que == null || Quehaceres[i].que == que)) lista.Add(i);
        return lista.Count == 0 ? -1 : lista[Random.Range(0, lista.Count)];
    }

    // Los cocineros nunca están quietos: entre pedido y pedido pican verdura, lavan trastes,
    // sacan cosas del refri o revuelven su sartén. Al cocinar, primero pican en la isla y luego van a la estufa.
    void Cocinero(Trabajador g, float dt)
    {
        if (g.ruta.Count > 0) return;
        var estufa = Lugares.Estufas[g.lugar];
        if (g.tarea == null)
        {
            // ¿Hay un pedido? Lo agarra (aunque esté a medio quehacer)
            var p = pedidos.Find(x => x.estado == 0 && (!HayChef || !ParaElChef(x) || Time.time - x.creado > 75f));
            if (p != null)
            {
                Soltar(g);
                p.estado = 1; p.quien = g; g.tarea = p;
                var it = Datos.Menu[p.item];
                g.tiempo = it.tipo == "plato" ? Random.Range(11f, 16f) : it.tipo == "postre" ? 8f : 4.5f;
                int q = it.tipo == "bebida" ? -1 : Quehacer(g, "picar");
                if (q >= 0) { g.quehacer = q; quehacerOcupado.Add(q); IrA(g, CaminoCocina(g.pos, Quehaceres[q].pos)); }
                else IrA(g, CaminoCocina(g.pos, estufa));
                return;
            }
            g.tiempo -= dt;
            if (g.tiempo > 0)
            {
                if (g.quehacer >= 0) { g.yaw = Quehaceres[g.quehacer].yaw; g.animo = Quehaceres[g.quehacer].animo; }
                else if (Lugares.DistPlano(g.pos, estufa) < 0.3f) { g.yaw = 90f; g.animo = Random.value < 0.002f ? Animo.Parado : Animo.Cocinando; }
                return;
            }
            // Siguiente quehacer
            Soltar(g);
            g.tiempo = Random.Range(5f, 11f);
            if (Random.value < 0.3f) { IrA(g, CaminoCocina(g.pos, estufa)); return; }
            int nq = Quehacer(g, null);
            if (nq < 0) { IrA(g, CaminoCocina(g.pos, estufa)); return; }
            g.quehacer = nq; quehacerOcupado.Add(nq);
            IrA(g, CaminoCocina(g.pos, Quehaceres[nq].pos));
            return;
        }
        if (g.tarea.estado == 1)
        {
            g.tiempo -= dt;
            if (g.quehacer >= 0)
            {
                // Picando en la isla; a la mitad se va a la estufa
                g.yaw = Quehaceres[g.quehacer].yaw; g.animo = Animo.Picando;
                if (g.tiempo < 6f)
                {
                    Soltar(g);
                    IrA(g, CaminoCocina(g.pos, estufa));
                }
                return;
            }
            if (Lugares.DistPlano(g.pos, estufa) > 0.3f) { IrA(g, CaminoCocina(g.pos, estufa)); return; }
            g.yaw = 90f; g.animo = Animo.Cocinando;
            if (g.tiempo > 0) return;
            g.plato = g.tarea.item; g.animo = Animo.Caminando;
            g.tarea.estado = 5;   // va al pase
            IrA(g, CaminoCocina(g.pos, Lugares.PaseCocina));
            return;
        }
        if (g.tarea.estado == 5)
        {
            // Ya llegó al pase: lo deja en un lugar libre (si no hay, espera)
            for (int i = 0; i < pase.Length; i++)
                if (pase[i] == null)
                {
                    pase[i] = g.tarea; g.tarea.estado = 2; g.tarea.quien = null; g.tarea.enPase = Time.time;
                    g.tarea = null; g.plato = -1;
                    g.tiempo = Random.Range(1f, 3f);
                    Sonidos.I?.Ding();
                    return;
                }
            g.yaw = -90f; g.animo = Animo.Parado;
        }
    }

    void Soltar(Trabajador g)
    {
        if (g.quehacer >= 0) quehacerOcupado.Remove(g.quehacer);
        g.quehacer = -1;
    }

    // El Galán pide la carta: un mesero libre se la lleva a la mesa (si no hay ninguno libre, el que termine primero)
    readonly Queue<System.Action> cartasPendientes = new Queue<System.Action>();
    public void TraerCarta(System.Action listo)
    {
        if (!EsHost) { listo?.Invoke(); return; }
        cartasPendientes.Enqueue(listo);
    }

    void Mesero(Trabajador g, float dt)
    {
        if (g.ruta.Count > 0) return;
        if (g.carta != null)
        {
            // Llegó a la mesa con la carta
            var listo = g.carta; g.carta = null; g.plato = -1;
            g.yaw = 180f; g.animo = Animo.Saludando; g.tiempo = 1.2f;
            listo();
            return;
        }
        if (g.tarea == null && cartasPendientes.Count > 0)
        {
            g.carta = cartasPendientes.Dequeue();
            g.plato = Carta.Indice;
            IrA(g, CaminoComedor(g.pos, Lugares.ServirCita));
            return;
        }
        if (g.tiempo > 0 && g.animo == Animo.Saludando) { g.tiempo -= dt; return; }
        var p = g.tarea;
        if (p == null)
        {
            var espera = Lugares.EsperaMeseros[g.lugar];
            g.animo = Animo.Parado;
            // ¿Hay algo en el pase que nadie haya reclamado?
            Pedido listo = null;
            for (int i = 0; i < pase.Length; i++)
                if (pase[i] != null && !pase[i].reclamado && (!HayMesero || pase[i].mesa >= 0 || Time.time - pase[i].enPase > 40f)
                    && (listo == null || pase[i].creado < listo.creado)) listo = pase[i];
            if (listo != null)
            {
                listo.reclamado = true; listo.quien = g; g.tarea = listo; g.rondaMesa = -1;
                IrA(g, new[] { Lugares.PaseComedor });
                return;
            }
            // Llegó a una mesa de su ronda: pregunta si falta algo
            if (g.rondaMesa >= 0)
            {
                var m = Lugares.Mesas[g.rondaMesa];
                var d = m - g.pos;
                g.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                g.animo = Animo.Saludando; g.tiempo = 2.4f;
                if (Gente.I) Gente.I.Decir(g.c.transform, FrasesRonda[Random.Range(0, FrasesRonda.Length)], 3f);
                g.rondaMesa = -1;
                g.ronda = Time.time + Random.Range(3f, 7f);
                return;
            }
            // Sin pendientes no se queda parado: da su vuelta por las mesas con gente (y a veces regresa a su lugar)
            if (Time.time > g.ronda)
            {
                var ocupadas = new List<int>();
                for (int i = 0; i < Lugares.Mesas.Length; i++) if (Gente.I && Gente.I.MesaOcupada(i)) ocupadas.Add(i);
                if (ocupadas.Count > 0 && Random.value < 0.8f)
                {
                    g.rondaMesa = ocupadas[Random.Range(0, ocupadas.Count)];
                    IrA(g, CaminoComedor(g.pos, Lugares.ServirMesa(g.rondaMesa, out _)));
                    return;
                }
                g.ronda = Time.time + Random.Range(5f, 9f);
            }
            if (Lugares.DistPlano(g.pos, espera) > 0.2f) IrA(g, CaminoComedor(g.pos, espera));
            else g.yaw = -90f;
            return;
        }
        if (p.estado == 2)
        {
            // Está en el pase: lo toma
            int i = System.Array.IndexOf(pase, p);
            if (i < 0) { g.tarea = null; return; }   // se lo ganó un jugador
            pase[i] = null; p.estado = 3; g.plato = p.item;
            IrA(g, CaminoComedor(g.pos, Destino(p)));
            return;
        }
        if (p.estado == 3)
        {
            Servir(p, false);
            g.plato = -1; g.tarea = null;
            g.yaw = p.mesa < 0 ? 180f : g.yaw;
            g.tiempo = 1.2f;
        }
    }

    static readonly string[] FrasesRonda =
    {
        "¿Todo bien por aquí? ¿Les falta algo?", "¿Les traigo algo más de tomar?", "¿Qué tal la comida?",
        "¿Les recojo los platos?", "Cualquier cosa, aquí ando.", "¿Ya vieron los postres? El pastel está buenísimo.",
    };

    static Vector3 Destino(Pedido p) => p.mesa < 0 ? Lugares.ServirCita : Lugares.ServirMesa(p.mesa, out _);

    void Servir(Pedido p, bool porJugador)
    {
        p.estado = 4;
        if (p.mesa < 0)
        {
            platoCita = p.item;
            Red.I?.cita.Servido(Datos.Menu[p.item], porJugador, Time.time - p.creado, p.calidad);
        }
        else
        {
            platosMesa[p.mesa] = p.item;
            mesaHasta[p.mesa] = Time.time + 50f;
        }
    }

    void IrA(Trabajador g, IEnumerable<Vector3> puntos)
    {
        g.ruta.Clear();
        foreach (var x in puntos) g.ruta.Enqueue(x);
        g.animo = Animo.Caminando;
    }

    void Caminar(Trabajador g, float dt)
    {
        if (g.ruta.Count == 0) return;
        var meta = g.ruta.Peek();
        var d = meta - g.pos; d.y = 0;
        float paso = Velocidad * dt;
        if (d.magnitude <= paso)
        {
            g.pos = new Vector3(meta.x, 0, meta.z);
            g.ruta.Dequeue();
            if (g.ruta.Count == 0 && g.animo == Animo.Caminando) g.animo = Animo.Parado;
        }
        else
        {
            g.pos += d.normalized * paso;
            g.yaw = Mathf.MoveTowardsAngle(g.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 540f * dt);
        }
    }

    // Caminos por los pasillos para no atravesar mesas ni la isla de la cocina.
    // En la cocina se camina por una vuelta alrededor de la isla (rectángulo x 17.3..23.3, z 1.8..6.6).
    static readonly Vector3[] VueltaCocina = { new Vector3(17.3f, 0, 1.8f), new Vector3(23.3f, 0, 1.8f), new Vector3(23.3f, 0, 6.6f), new Vector3(17.3f, 0, 6.6f) };
    static float PerimetroCocina => 2 * (6f + 4.8f);

    static float SobreVuelta(Vector3 p, out Vector3 punto)
    {
        float x = Mathf.Clamp(p.x, 17.3f, 23.3f), z = Mathf.Clamp(p.z, 1.8f, 6.6f);
        float dS = z - 1.8f, dE = 23.3f - x, dN = 6.6f - z, dO = x - 17.3f;
        float m = Mathf.Min(Mathf.Min(dS, dE), Mathf.Min(dN, dO));
        if (m == dS) { punto = new Vector3(x, 0, 1.8f); return x - 17.3f; }
        if (m == dE) { punto = new Vector3(23.3f, 0, z); return 6f + (z - 1.8f); }
        if (m == dN) { punto = new Vector3(x, 0, 6.6f); return 10.8f + (23.3f - x); }
        punto = new Vector3(17.3f, 0, z); return 16.8f + (6.6f - z);
    }

    static IEnumerable<Vector3> CaminoCocina(Vector3 desde, Vector3 hasta)
    {
        float a = SobreVuelta(desde, out var pa), b = SobreVuelta(hasta, out var pb);
        yield return pa;
        float[] esquinas = { 0f, 6f, 10.8f, 16.8f };
        float adelante = Mathf.Repeat(b - a, PerimetroCocina);
        bool horario = adelante <= PerimetroCocina / 2;
        float recorrido = horario ? adelante : PerimetroCocina - adelante;
        // Las esquinas que quedan entre a y b, en orden
        var lista = new List<(float d, Vector3 p)>();
        for (int i = 0; i < 4; i++)
        {
            float d = horario ? Mathf.Repeat(esquinas[i] - a, PerimetroCocina) : Mathf.Repeat(a - esquinas[i], PerimetroCocina);
            if (d > 0.01f && d < recorrido - 0.01f) lista.Add((d, VueltaCocina[i]));
        }
        lista.Sort((x, y) => x.d.CompareTo(y.d));
        foreach (var e in lista) yield return e.p;
        yield return pb;
        yield return hasta;
    }

    static IEnumerable<Vector3> CaminoComedor(Vector3 desde, Vector3 hasta)
    {
        float zDesde = Pasillo(desde.z), zHasta = Pasillo(hasta.z);
        if (desde.x < Lugares.PasilloX - 0.5f) { yield return new Vector3(desde.x, 0, zDesde); yield return new Vector3(Lugares.PasilloX, 0, zDesde); }
        else yield return new Vector3(Lugares.PasilloX, 0, desde.z);
        yield return new Vector3(Lugares.PasilloX, 0, zHasta);
        if (hasta.x < Lugares.PasilloX - 0.5f) yield return new Vector3(hasta.x, 0, zHasta);
        else yield return new Vector3(Lugares.PasilloX, 0, hasta.z);
        yield return hasta;
    }

    static float Pasillo(float z)
    {
        float mejor = Lugares.PasillosZ[0];
        foreach (var p in Lugares.PasillosZ) if (Mathf.Abs(p - z) < Mathf.Abs(mejor - z)) mejor = p;
        return mejor;
    }

    // ================= LO QUE HACEN LOS JUGADORES MESEROS (host) =================
    public bool HayEnPase()
    {
        if (EsHost) { foreach (var p in pase) if (p != null) return true; return false; }
        foreach (var x in paseVisto) if (x >= 0) return true;
        return false;
    }

    public int Carga(ulong jugador) => cargas.TryGetValue(jugador, out var c) ? c : -1;

    // ¿A qué mesa va lo que lleva este jugador? (-1 la cita, -2 no lleva nada)
    public int DestinoCarga(ulong jugador)
    {
        var p = pedidos.Find(x => x.estado == 3 && x.jugador == jugador);
        return p == null ? -2 : p.mesa;
    }

    public void Tomar(ulong jugador)
    {
        if (cargas.ContainsKey(jugador)) return;
        Pedido listo = null; int idx = -1;
        for (int i = 0; i < pase.Length; i++)
            if (pase[i] != null && (listo == null || pase[i].creado < listo.creado)) { listo = pase[i]; idx = i; }
        if (listo == null) return;
        pase[idx] = null;
        if (listo.quien != null) { listo.quien.tarea = null; listo.quien = null; }
        listo.estado = 3; listo.jugador = jugador;
        cargas[jugador] = listo.item;
        Sonidos.I?.Pop();
    }

    public bool ServirJugador(ulong jugador, Vector3 dondeEsta)
    {
        var p = pedidos.Find(x => x.estado == 3 && x.jugador == jugador);
        if (p == null) return false;
        var mesa = p.mesa < 0 ? Lugares.MesaCita : Lugares.Mesas[p.mesa];
        if (Lugares.DistPlano(dondeEsta, mesa) > 2.2f) return false;
        cargas.Remove(jugador);
        Servir(p, true);
        return true;
    }

    public void SoltarCarga(ulong jugador)
    {
        var p = pedidos.Find(x => x.estado == 3 && x.jugador == jugador);
        if (p != null) { p.estado = 0; p.jugador = 0; p.reclamado = false; }   // se vuelve a cocinar
        cargas.Remove(jugador);
    }

    public bool Rellenar()
    {
        if (Time.time < rellenoListo) return false;
        rellenoListo = Time.time + 40f;
        return true;
    }

    // ================= RED =================
    public void Escribir(EstadoMundo e)
    {
        e.personal = new PersonalRed[gente.Count];
        for (int i = 0; i < gente.Count; i++)
            e.personal[i] = new PersonalRed { pos = gente[i].pos, yaw = gente[i].yaw, plato = gente[i].plato, animo = (byte)gente[i].animo };
        e.pase = (int[])paseVisto.Clone();
        e.platoCita = platoCita;
        e.platosMesa = (int[])platosMesa.Clone();
        e.chefPaso = ChefPaso; e.chefItem = ChefItem; e.chefMesa = ChefMesa; e.chefPicadas = ChefPicadas; e.chefCoccion = ChefCoccion; e.comandasCita = ComandasCita;
        e.cargaIds = new long[cargas.Count]; e.cargaItems = new int[cargas.Count];
        int k = 0;
        foreach (var kv in cargas) { e.cargaIds[k] = (long)kv.Key; e.cargaItems[k] = kv.Value; k++; }
    }

    public void Leer(EstadoMundo e)
    {
        if (e.personal != null)
            for (int i = 0; i < gente.Count && i < e.personal.Length; i++)
            {
                var g = gente[i]; var x = e.personal[i];
                g.c.objetivo = x.pos; g.c.yaw = x.yaw; g.c.plato = x.plato; g.c.animo = (Animo)x.animo;
                g.animo = (Animo)x.animo; g.pos = x.pos;
            }
        if (e.pase != null) paseVisto = e.pase;
        platoCita = e.platoCita;
        ChefPaso = e.chefPaso; ChefItem = e.chefItem; ChefMesa = e.chefMesa; ChefPicadas = e.chefPicadas; ChefCoccion = e.chefCoccion; ComandasCita = e.comandasCita;
        if (e.platosMesa != null && e.platosMesa.Length == platosMesa.Length) platosMesa = e.platosMesa;
        cargas.Clear();
        if (e.cargaIds != null) for (int i = 0; i < e.cargaIds.Length; i++) cargas[(ulong)e.cargaIds[i]] = e.cargaItems[i];
    }

    // ================= DIBUJO =================
    void Dibujar()
    {
        for (int i = 0; i < paseObjs.Length; i++)
            Poner(ref paseObjs[i], ref pasePuesto[i], paseVisto[i], Lugares.PuntoPase(i));
        for (int i = 0; i < mesaObjs.Length; i++)
            Poner(ref mesaObjs[i], ref mesaPuesto[i], platosMesa[i], Lugares.Mesas[i] + new Vector3(0, 0.76f, 0));
        Poner(ref citaObj, ref citaPuesto, platoCita, Lugares.MesaCita + new Vector3(-0.45f, 0.76f, 0));

        // La estufa del Chef: vapor mientras cocina, humo negro si ya se pasó
        if (ChefPaso == 3 && Time.time > vaporChef)
        {
            bool pasado = ChefItem >= 0 && ChefCoccion > Punto(ChefItem).y + 3f;
            vaporChef = Time.time + (pasado ? 0.35f : 1.1f);
            Efectos.Estallido(Lugares.Estufas[0] + new Vector3(0.8f, 1.2f, 0), TipoEfecto.Nube, pasado ? 4 : 2, false);
        }
        // Vapor de las estufas mientras cocinan (cada quien lo dibuja en su pantalla)
        foreach (var g in gente)
            if (g.cocinero && g.c.animo == Animo.Cocinando && Time.time > g.siguienteVapor)
            {
                g.siguienteVapor = Time.time + Random.Range(0.8f, 1.6f);
                var e = Lugares.Estufas[g.lugar] + new Vector3(0.8f, 1.2f, 0);
                Efectos.Estallido(e, TipoEfecto.Nube, 2, false);
            }
    }

    void Poner(ref GameObject obj, ref int puesto, int item, Vector3 pos)
    {
        if (item == puesto) return;
        if (obj) Destroy(obj);
        obj = item >= 0 ? Platillos.Crear(item, transform) : null;
        if (obj) obj.transform.position = pos;
        puesto = item;
    }
}
