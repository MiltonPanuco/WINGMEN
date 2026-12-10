// Mueve un muñeco hacia donde le digan (con suavidad), le mueve piernas y brazos al caminar,
// lo sienta, lo pone a cocinar y le pone en las manos el platillo que lleve.
// Lo usan los meseros, los cocineros y los demás jugadores.
using UnityEngine;

public enum Animo : byte { Parado, Caminando, Cocinando, SentadoConsola, SentadoBarra, Oculto, Picando, Lavando, SentadoMesa, Comiendo, Saludando, Sacando, Violin }

public class Caminante : MonoBehaviour
{
    public PartesMuneco partes;
    public Vector3 objetivo;
    public float yaw, pitch;
    public Animo animo;
    public int plato = -1;            // índice de Datos.Menu que lleva en las manos
    public bool suave = true;         // false: se mueve exacto (lo simula esta computadora)

    GameObject platoVis;
    int platoPuesto = -1;
    float fase, rapidez, cabeceo;
    bool visible = true;
    Renderer[] renders;
    float atoradoT;
    public static int Esquives, Pasadas;   // para las pruebas

    public static readonly System.Collections.Generic.List<Caminante> Todos = new System.Collections.Generic.List<Caminante>();
    void OnEnable() { Todos.Add(this); }
    void OnDisable() { Todos.Remove(this); }
    public bool Visible => visible;

    // No atravesar las cosas: si enfrente hay algo sólido (poste, auto, pared, árbol, el jugador),
    // se resbala por un lado. Se revisa a la altura del pecho para no trabarse con sillas, bancas ni botes.
    // Si se queda atorado más de un segundo, pasa (para que nunca se congele un mesero).
    Vector3 Esquivar(Vector3 a, Vector3 b)
    {
        var d = b - a; d.y = 0;
        float dist = d.magnitude;
        if (dist < 1e-4f) return b;
        if (atoradoT > 1f) { if (atoradoT < 1.05f) Pasadas++; atoradoT = Mathf.Max(0, atoradoT - Time.deltaTime * 0.5f); return b; }
        var dir = d / dist;
        if (!Golpe(a, dir, dist, out var n)) { atoradoT = 0; return b; }
        Esquives++;
        var lado = Vector3.ProjectOnPlane(d, n); lado.y = 0;
        if (lado.sqrMagnitude > 1e-6f && !Golpe(a, lado.normalized, lado.magnitude, out _)) { atoradoT = 0; return a + lado + Vector3.up * (b.y - a.y); }
        atoradoT += Time.deltaTime;
        return new Vector3(a.x, b.y, a.z);
    }

    bool Golpe(Vector3 a, Vector3 dir, float dist, out Vector3 normal)
    {
        normal = Vector3.zero;
        var hits = Physics.CapsuleCastAll(a + Vector3.up * 1.05f, a + Vector3.up * 1.5f, 0.22f, dir, dist + 0.08f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h.distance <= 0f || h.collider.transform.IsChildOf(transform)) continue;
            normal = h.normal; normal.y = 0;
            if (normal.sqrMagnitude < 1e-4f) continue;
            normal.Normalize();
            return true;
        }
        return false;
    }

    public void Iniciar(PartesMuneco p, Vector3 pos, float yawInicial)
    {
        partes = p;
        objetivo = pos; yaw = yawInicial;
        transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yawInicial, 0));
        Renovar();
    }

    // Después de cambiarle la ropa hay que volver a buscar sus piezas.
    public void Renovar()
    {
        renders = GetComponentsInChildren<Renderer>(true);
        if (platoVis) { Destroy(platoVis); platoVis = null; platoPuesto = -1; }
    }

    void Update()
    {
        bool ver = animo != Animo.Oculto;
        if (ver != visible) { visible = ver; foreach (var r in renders) if (r) r.enabled = ver; }

        var antes = transform.position;
        var destino = objetivo + (animo == Animo.SentadoConsola ? Vector3.down * 0.12f : Vector3.zero);
        bool camina = visible && (animo == Animo.Caminando || animo == Animo.Parado || animo == Animo.Saludando || animo == Animo.Violin);
        if ((destino - antes).sqrMagnitude > 25f) transform.position = destino;
        else
        {
            var nueva = suave ? Vector3.Lerp(antes, destino, Time.deltaTime * 10f) : destino;
            transform.position = camina ? Esquivar(antes, nueva) : nueva;
        }
        var rot = Quaternion.Euler(0, yaw, 0);
        transform.rotation = suave ? Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 9f) : rot;
        cabeceo = Mathf.Lerp(cabeceo, pitch, Time.deltaTime * 10f);

        var v = transform.position - antes; v.y = 0;
        rapidez = Mathf.Lerp(rapidez, v.magnitude / Mathf.Max(Time.deltaTime, 0.0001f), Time.deltaTime * 8f);
        fase += Time.deltaTime * Mathf.Lerp(4f, 11f, Mathf.Clamp01(rapidez / 5f));
        float paso = Mathf.Sin(fase) * 35f * Mathf.Clamp01(rapidez / 2.2f);
        if (partes == null) return;

        bool cargando = plato >= 0;
        switch (animo)
        {
            case Animo.SentadoConsola:
            case Animo.SentadoBarra:
                Girar(partes.caderaIzq, -90f); Girar(partes.caderaDer, -90f);
                Girar(partes.hombroIzq, animo == Animo.SentadoConsola ? -55f : -20f);
                Girar(partes.hombroDer, animo == Animo.SentadoConsola ? -55f : -20f);
                break;
            case Animo.SentadoMesa:
            case Animo.Comiendo:
                Girar(partes.caderaIzq, -90f); Girar(partes.caderaDer, -90f);
                float bocado = animo == Animo.Comiendo ? Mathf.Max(0, Mathf.Sin(Time.time * 2.2f + fase)) * 55f : Mathf.Sin(Time.time * 0.7f + fase) * 5f;
                Girar(partes.hombroIzq, -62f); Girar(partes.hombroDer, -62f - bocado);
                break;
            case Animo.Picando:   // con el cuchillo: la mano derecha sube y baja rápido
                Girar(partes.caderaIzq, 0); Girar(partes.caderaDer, 0);
                Girar(partes.hombroIzq, -60f); Girar(partes.hombroDer, -75f + Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 30f);
                break;
            case Animo.Lavando:   // tallando platos: las dos manos en círculos
                Girar(partes.caderaIzq, 0); Girar(partes.caderaDer, 0);
                Girar(partes.hombroIzq, -65f + Mathf.Sin(Time.time * 7f) * 12f); Girar(partes.hombroDer, -65f + Mathf.Cos(Time.time * 7f) * 12f);
                break;
            case Animo.Sacando:   // buscando en el refri o en la repisa
                Girar(partes.caderaIzq, 0); Girar(partes.caderaDer, 0);
                Girar(partes.hombroIzq, -20f); Girar(partes.hombroDer, -100f + Mathf.Sin(Time.time * 3f) * 25f);
                break;
            case Animo.Violin:    // el violín bajo la barbilla, la mano izquierda en el mástil y el arco que va y viene
            {
                float arcada = Mathf.Sin(Time.time * 3.4f);
                Girar(partes.caderaIzq, Mathf.Sin(Time.time * 1.5f) * 4f); Girar(partes.caderaDer, -Mathf.Sin(Time.time * 1.5f) * 4f);
                Girar3(partes.hombroIzq, new Vector3(-92f, 18f, 0));
                Girar3(partes.hombroDer, new Vector3(-82f + arcada * 6f, -33f + arcada * 20f, 0), 20f);
                if (partes.cuerpo) partes.cuerpo.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.8f) * 3f, 0, Mathf.Sin(Time.time * 1.6f) * 5f);
                break;
            }
            case Animo.Saludando:
                Girar(partes.caderaIzq, 0); Girar(partes.caderaDer, 0);
                Girar(partes.hombroIzq, 0); Girar(partes.hombroDer, -150f + Mathf.Sin(Time.time * 12f) * 20f);
                break;
            case Animo.Cocinando:
                float mueve = Mathf.Sin(Time.time * 9f) * 18f;
                Girar(partes.caderaIzq, 0); Girar(partes.caderaDer, 0);
                Girar(partes.hombroIzq, -70f + mueve); Girar(partes.hombroDer, -50f - mueve);
                break;
            default:
                Girar(partes.caderaIzq, paso); Girar(partes.caderaDer, -paso);
                if (cargando) { Girar(partes.hombroIzq, -80f); Girar(partes.hombroDer, -80f); }
                else
                {
                    // Brazos sueltos: se balancean contrarios a las piernas y un poco hacia afuera
                    float k = Mathf.Clamp01(rapidez / 2.2f);
                    Girar3(partes.hombroIzq, new Vector3(-paso * 0.9f, 0, -6f * k - 2f));
                    Girar3(partes.hombroDer, new Vector3(paso * 0.9f, 0, 6f * k + 2f));
                }
                break;
        }
        if (partes.cabeza) partes.cabeza.localRotation = animo == Animo.Violin
            ? Quaternion.Euler(8f + Mathf.Sin(Time.time * 0.8f) * 4f, -12f, 18f)   // recargado en el violín, sintiendo la música
            : Quaternion.Euler(Mathf.Clamp(cabeceo, -40f, 40f), 0, 0);
        // Al caminar: rebota en cada paso, se inclina un poquito hacia adelante y la cadera se mece
        if (partes.cuerpo && animo != Animo.Violin)
        {
            if (!baseCuerpoLista) { baseCuerpo = partes.cuerpo.localPosition; baseCuerpoLista = true; }
            float k = Mathf.Clamp01(rapidez / 2.2f);
            bool caminando = animo == Animo.Parado || animo == Animo.Caminando;
            if (!caminando) k = 0;
            partes.cuerpo.localPosition = baseCuerpo + Vector3.up * Mathf.Abs(Mathf.Sin(fase)) * 0.05f * k;
            partes.cuerpo.localRotation = Quaternion.Slerp(partes.cuerpo.localRotation,
                Quaternion.Euler(5f * k, Mathf.Sin(fase) * 5f * k, Mathf.Sin(fase) * 3f * k), Time.deltaTime * 12f);
        }

        // El platillo en las manos
        if (plato != platoPuesto)
        {
            if (platoVis) Destroy(platoVis);
            platoVis = plato == Carta.Indice ? Carta.Crear(transform) : plato >= 0 ? Platillos.Crear(plato, transform) : null;
            if (platoVis) platoVis.transform.localPosition = new Vector3(0, 1.0f, 0.55f);
            platoPuesto = plato;
        }
        if (platoVis) platoVis.SetActive(visible);
    }

    Vector3 baseCuerpo; bool baseCuerpoLista;

    void Girar3(Transform t, Vector3 e, float vel = 14f)
    {
        if (t) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(e), Time.deltaTime * vel);
    }

    void Girar(Transform t, float x)
    {
        if (t) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(x, 0, 0), Time.deltaTime * 14f);
    }
}

// La carta del restaurante: una carpetita roja con una hoja de papel adentro.
public static class Carta
{
    public const int Indice = 999;   // lo que lleva en las manos el mesero cuando trae la carta

    public static GameObject Crear(Transform padre)
    {
        var go = new GameObject("Carta");
        if (padre) go.transform.SetParent(padre, false);
        var t = go.transform;
        Munecos.Pieza("Tapa", t, Vector3.zero, new Vector3(0.26f, 0.015f, 0.36f), Munecos.Toon(new Color(0.65f, 0.1f, 0.2f), 1.2f), null, 0.15f);
        Munecos.Pieza("Hoja", t, new Vector3(0, 0.01f, 0), new Vector3(0.22f, 0.01f, 0.32f), Munecos.Toon(new Color(0.98f, 0.94f, 0.84f), 0.8f), null, 0.1f);
        Munecos.Pieza("Titulo", t, new Vector3(0, 0.017f, 0.1f), new Vector3(0.14f, 0.004f, 0.03f), Munecos.Toon(new Color(0.7f, 0.15f, 0.25f), 0.5f), null, 0.3f);
        for (int i = 0; i < 6; i++)
            Munecos.Pieza("Renglon", t, new Vector3(-0.02f, 0.017f, 0.04f - i * 0.035f), new Vector3(0.13f, 0.003f, 0.008f), Munecos.Toon(new Color(0.3f, 0.2f, 0.15f), 0.3f), null, 0.3f);
        return go;
    }
}

// Los platillos del menú, hechos con piezas redonditas. El índice es el de Datos.Menu.
public static class Platillos
{
    static Color C(float r, float g, float b) => new Color(r, g, b);

    public static GameObject Crear(int item, Transform padre)
    {
        if (item < 0 || item >= Datos.Menu.Count) return null;
        var it = Datos.Menu[item];
        var go = new GameObject("Platillo " + it.nombre);
        var t = go.transform;
        t.SetParent(padre, false);
        var blanco = Munecos.Toon(C(0.98f, 0.97f, 0.94f), 1.2f);

        Transform P(string n, Vector3 pos, Vector3 esc, Color c, float r = 0.45f, Vector3? rot = null) =>
            Munecos.Pieza(n, t, pos, esc, Munecos.Toon(c, 1.2f), rot, r);

        if (it.tipo == "bebida")
        {
            Color liquido = it.nombre.StartsWith("vino") ? C(0.6f, 0.05f, 0.2f) : it.nombre.StartsWith("mezcal") ? C(0.95f, 0.9f, 0.7f)
                          : it.nombre.StartsWith("cerveza") ? C(1f, 0.7f, 0.15f) : C(0.75f, 1f, 0.45f);
            Munecos.Pieza("Charola", t, Vector3.zero, new Vector3(0.36f, 0.025f, 0.36f), blanco, null, 0.5f);
            P("Vaso", new Vector3(0, 0.1f, 0), new Vector3(0.11f, 0.18f, 0.11f), liquido, 0.45f);
            P("Espuma", new Vector3(0, 0.2f, 0), new Vector3(0.12f, 0.03f, 0.12f), it.nombre.StartsWith("cerveza") ? Color.white : liquido * 1.2f, 0.5f);
            return go;
        }
        if (it.tipo == "flores")
        {
            P("Papel", new Vector3(0, 0.12f, 0), new Vector3(0.14f, 0.26f, 0.14f), C(0.95f, 0.9f, 0.75f), 0.4f);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2;
                P("Flor", new Vector3(Mathf.Cos(a) * 0.07f, 0.3f, Mathf.Sin(a) * 0.07f), Vector3.one * 0.08f,
                  i % 2 == 0 ? C(1f, 0.25f, 0.45f) : C(1f, 0.8f, 0.3f), 0.5f);
            }
            return go;
        }

        Munecos.Pieza("Plato", t, Vector3.zero, new Vector3(0.36f, 0.03f, 0.36f), blanco, null, 0.5f);
        switch (it.nombre)
        {
            case "sushi":
                for (int i = 0; i < 4; i++)
                {
                    var x = (i - 1.5f) * 0.075f;
                    P("Arroz", new Vector3(x, 0.04f, 0), new Vector3(0.06f, 0.05f, 0.1f), Color.white, 0.4f);
                    P("Salmon", new Vector3(x, 0.07f, 0), new Vector3(0.065f, 0.02f, 0.11f), C(1f, 0.5f, 0.3f), 0.4f);
                }
                break;
            case "tacos al pastor":
                for (int i = 0; i < 3; i++)
                {
                    var x = (i - 1f) * 0.09f;
                    P("Tortilla", new Vector3(x, 0.05f, 0), new Vector3(0.07f, 0.07f, 0.14f), C(1f, 0.85f, 0.5f), 0.45f, new Vector3(0, 0, 20));
                    P("Pastor", new Vector3(x, 0.08f, 0), new Vector3(0.05f, 0.03f, 0.11f), C(0.9f, 0.35f, 0.15f), 0.45f);
                }
                P("Piña", new Vector3(0.12f, 0.05f, 0.1f), Vector3.one * 0.04f, C(1f, 0.85f, 0.2f), 0.5f);
                break;
            case "pasta":
                P("Pasta", new Vector3(0, 0.05f, 0), new Vector3(0.22f, 0.08f, 0.22f), C(1f, 0.85f, 0.45f), 0.5f);
                P("Salsa", new Vector3(0, 0.09f, 0), new Vector3(0.12f, 0.03f, 0.12f), C(0.85f, 0.15f, 0.1f), 0.5f);
                P("Albahaca", new Vector3(0.03f, 0.11f, 0), new Vector3(0.04f, 0.01f, 0.03f), C(0.2f, 0.7f, 0.25f), 0.5f);
                break;
            case "comida tailandesa":
                P("Arroz", new Vector3(-0.06f, 0.05f, 0), new Vector3(0.12f, 0.07f, 0.12f), Color.white, 0.5f);
                P("Curry", new Vector3(0.07f, 0.04f, 0), new Vector3(0.14f, 0.05f, 0.18f), C(1f, 0.6f, 0.15f), 0.5f);
                P("Chile", new Vector3(0.08f, 0.07f, 0.03f), new Vector3(0.02f, 0.02f, 0.07f), C(0.9f, 0.1f, 0.1f), 0.5f);
                break;
            case "mariscos":
                for (int i = 0; i < 4; i++)
                {
                    float a = i / 4f * Mathf.PI * 2;
                    P("Camaron", new Vector3(Mathf.Cos(a) * 0.08f, 0.04f, Mathf.Sin(a) * 0.08f), new Vector3(0.07f, 0.04f, 0.04f), C(1f, 0.45f, 0.35f), 0.5f, new Vector3(0, a * Mathf.Rad2Deg, 0));
                }
                P("Limon", Vector3.up * 0.04f, new Vector3(0.05f, 0.04f, 0.05f), C(0.5f, 0.9f, 0.3f), 0.5f);
                break;
            case "postre":
                P("Pastel", new Vector3(0, 0.07f, 0), new Vector3(0.14f, 0.12f, 0.14f), C(1f, 0.75f, 0.85f), 0.35f);
                P("Betun", new Vector3(0, 0.14f, 0), new Vector3(0.15f, 0.03f, 0.15f), Color.white, 0.5f);
                P("Cereza", new Vector3(0, 0.17f, 0), Vector3.one * 0.04f, C(0.9f, 0.1f, 0.2f), 0.5f);
                break;
            default:
                P("Comida", new Vector3(0, 0.05f, 0), new Vector3(0.18f, 0.07f, 0.18f), C(0.8f, 0.6f, 0.3f), 0.5f);
                break;
        }
        return go;
    }
}
