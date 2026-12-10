// Cuerpos de los jugadores en red. Cada jugador manda su posición unas 15 veces por segundo al Galán (host),
// y el host se las reparte a todos. Cada quien dibuja a los demás con un muñeco de su rol (Galán, Wingman,
// Ayudante o Cliente de la barra) que camina, se sienta, maneja y se pone el uniforme de mesero.
// El host también revisa si Ella alcanza a ver a alguien del equipo haciendo cosas raras: eso sube la sospecha.
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public enum EstadoCuerpo : byte { Caminando, Consola, Cita, Barra, Manejando, Laptop }
public enum RolJugador : byte { Galan, Wingman, Ayudante, Cliente, Chef, Mesero, DJ }

public struct Cuerpo
{
    public RolJugador rol;
    public Vector3 pos;
    public float yaw, pitch;
    public EstadoCuerpo estado;
    public bool uniforme;
    public ushort estilo; public byte acc;   // tu personaje (MiEstilo)
}

public class Cuerpos : MonoBehaviour
{
    public static Cuerpos I;

    const float Intervalo = 1f / 15f;

    readonly Dictionary<ulong, Cuerpo> estados = new Dictionary<ulong, Cuerpo>();   // solo el host
    readonly Dictionary<ulong, AvatarJugador> avatares = new Dictionary<ulong, AvatarJugador>();
    readonly Dictionary<ulong, float> sospechaPorJugador = new Dictionary<ulong, float>();
    NetworkManager registrado;
    float siguienteEnvio;
    bool yaLoVio;

    void Awake() { I = this; }

    public static string NombreRol(RolJugador r) =>
        r == RolJugador.Galan ? "Galán" : r == RolJugador.Wingman ? "Wingman" : r == RolJugador.Ayudante ? "Ayudante"
        : r == RolJugador.Chef ? "Chef" : r == RolJugador.Mesero ? "Mesero" : r == RolJugador.DJ ? "DJ" : "Cliente de la barra";

    public bool HayRol(RolJugador rol)
    {
        foreach (var a in avatares.Values) if (a && a.Rol == rol) return true;
        return false;
    }

    // Para el recuadro del Galán: qué está haciendo cada quien.
    public IEnumerable<(RolJugador rol, EstadoCuerpo estado, bool enComedor, bool uniforme)> Equipo()
    {
        foreach (var a in avatares.Values)
            if (a) yield return (a.Rol, a.Estado, Lugares.Comedor.Contains(Lugares.Plano(a.transform.position)), a.Uniforme);
    }

    // Posición de un jugador según el host (para revisar que esté cerca del pase o de la mesa).
    // El muñeco de otro jugador (en todas las máquinas): para la voz por cercanía.
    public AvatarJugador Avatar(ulong id) => avatares.TryGetValue(id, out var a) ? a : null;

    public bool Posicion(ulong id, out Vector3 pos)
    {
        if (estados.TryGetValue(id, out var c)) { pos = c.pos; return true; }
        pos = Vector3.zero; return false;
    }

    void Update()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsListening)
        {
            if (avatares.Count > 0) Limpiar();
            registrado = null;
            return;
        }
        if (nm != registrado) Registrar(nm);

        if (Time.unscaledTime >= siguienteEnvio)
        {
            siguienteEnvio = Time.unscaledTime + Intervalo;
            var yo = Local();
            if (nm.IsServer)
            {
                estados[nm.LocalClientId] = yo;
                foreach (var id in new List<ulong>(estados.Keys))
                    if (!System.Linq.Enumerable.Contains(nm.ConnectedClientsIds, id)) estados.Remove(id);
                Difundir(nm);
                Aplicar(estados, nm.LocalClientId);
            }
            else if (nm.IsConnectedClient && Red.I.RolAsignado) Enviar(nm, yo);
        }

        if (nm.IsServer) RevisarSospecha();
    }

    void Registrar(NetworkManager nm)
    {
        registrado = nm;
        estados.Clear();
        if (nm.IsServer) nm.CustomMessagingManager.RegisterNamedMessageHandler("cuerpo", AlRecibirCuerpo);
        else nm.CustomMessagingManager.RegisterNamedMessageHandler("cuerpos", AlRecibirCuerpos);
    }

    Cuerpo Local()
    {
        var red = Red.I;
        var j = red.jugador;
        var c = new Cuerpo
        {
            rol = red.MiRol,
            pos = j.transform.position,
            yaw = j.camara.eulerAngles.y,
            pitch = j.Pitch,
            estado = EstadoCuerpo.Caminando,
            uniforme = Interaccion.I && Interaccion.I.Uniformado,
            estilo = MiEstilo.Empacado, acc = MiEstilo.AccesorioEmpacado,
        };
        if (c.rol == RolJugador.Galan)
        {
            if (j.Sentado && red.cita && red.cita.Fuera) { c.estado = EstadoCuerpo.Barra; c.yaw = j.transform.eulerAngles.y; }
            else if (j.Sentado) c.estado = EstadoCuerpo.Cita;
        }
        else if (Manejo.I && Manejo.I.Manejando) c.estado = EstadoCuerpo.Manejando;
        else if (red.van.EnConsola) c.estado = EstadoCuerpo.Consola;
        else if (Laptop.I && Laptop.I.Sentado) c.estado = EstadoCuerpo.Laptop;
        else if (j.Sentado) { c.estado = EstadoCuerpo.Barra; c.yaw = j.transform.eulerAngles.y; }
        return c;
    }

    // ================= MENSAJES =================
    static void Escribir(FastBufferWriter w, in Cuerpo c)
    {
        w.WriteValueSafe((byte)c.rol);
        w.WriteValueSafe(c.pos);
        w.WriteValueSafe(c.yaw);
        w.WriteValueSafe(c.pitch);
        w.WriteValueSafe((byte)c.estado);
        w.WriteValueSafe(c.uniforme);
        w.WriteValueSafe(c.estilo);
        w.WriteValueSafe(c.acc);
    }

    static Cuerpo Leer(FastBufferReader r)
    {
        r.ReadValueSafe(out byte rol);
        r.ReadValueSafe(out Vector3 pos);
        r.ReadValueSafe(out float yaw);
        r.ReadValueSafe(out float pitch);
        r.ReadValueSafe(out byte estado);
        r.ReadValueSafe(out bool uniforme);
        r.ReadValueSafe(out ushort estilo);
        r.ReadValueSafe(out byte acc);
        return new Cuerpo { rol = (RolJugador)rol, pos = pos, yaw = yaw, pitch = pitch, estado = (EstadoCuerpo)estado, uniforme = uniforme, estilo = estilo, acc = acc };
    }

    void Enviar(NetworkManager nm, Cuerpo yo)
    {
        using (var w = new FastBufferWriter(64, Allocator.Temp))
        {
            Escribir(w, yo);
            nm.CustomMessagingManager.SendNamedMessage("cuerpo", NetworkManager.ServerClientId, w, NetworkDelivery.UnreliableSequenced);
        }
    }

    void Difundir(NetworkManager nm)
    {
        var otros = new List<ulong>();
        foreach (var id in nm.ConnectedClientsIds) if (id != nm.LocalClientId) otros.Add(id);
        if (otros.Count == 0) return;
        using (var w = new FastBufferWriter(64 + estados.Count * 48, Allocator.Temp))
        {
            w.WriteValueSafe(estados.Count);
            foreach (var kv in estados)
            {
                w.WriteValueSafe(kv.Key);
                Escribir(w, kv.Value);
            }
            nm.CustomMessagingManager.SendNamedMessage("cuerpos", otros, w, NetworkDelivery.UnreliableSequenced);
        }
    }

    void AlRecibirCuerpo(ulong quien, FastBufferReader r) => estados[quien] = Leer(r);

    void AlRecibirCuerpos(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out int n);
        var lista = new Dictionary<ulong, Cuerpo>();
        for (int i = 0; i < n; i++)
        {
            r.ReadValueSafe(out ulong id);
            lista[id] = Leer(r);
        }
        Aplicar(lista, NetworkManager.Singleton.LocalClientId);
    }

    // ================= MUÑECOS =================
    void Aplicar(Dictionary<ulong, Cuerpo> lista, ulong yo)
    {
        foreach (var kv in lista)
        {
            if (kv.Key == yo) continue;
            if (!avatares.TryGetValue(kv.Key, out var a) || !a || a.Rol != kv.Value.rol || a.Estilo != kv.Value.estilo || a.Acc != kv.Value.acc)
            {
                if (a) Destroy(a.gameObject);
                a = AvatarJugador.Crear(transform, kv.Key, kv.Value);
                avatares[kv.Key] = a;
                Debug.Log($"WINGMEN-CUERPOS: aparece {kv.Value.rol} ({kv.Key})");
            }
            a.Objetivo(kv.Value);
        }
        var sobran = new List<ulong>();
        foreach (var id in avatares.Keys) if (!lista.ContainsKey(id)) sobran.Add(id);
        foreach (var id in sobran) { if (avatares[id]) Destroy(avatares[id].gameObject); avatares.Remove(id); }
    }

    void Limpiar()
    {
        foreach (var a in avatares.Values) if (a) Destroy(a.gameObject);
        avatares.Clear();
        estados.Clear();
    }

    // ================= ¿ELLA VIO ALGO RARO? =================
    // Wingman o Ayudante sin uniforme rondando en el comedor a la vista de Ella: muy sospechoso.
    // El cliente de la barra y los que traen uniforme son normales... a menos que se queden pegados a la mesa.
    void RevisarSospecha()
    {
        var cita = Red.I.cita;
        if (!cita.EnCita) { sospechaPorJugador.Clear(); return; }
        var ella = Red.I.ella.transform;
        foreach (var kv in estados)
        {
            var c = kv.Value;
            if (c.rol == RolJugador.Galan || c.estado != EstadoCuerpo.Caminando) { Bajar(kv.Key); continue; }
            if (!Lugares.Comedor.Contains(Lugares.Plano(c.pos))) { Bajar(kv.Key); continue; }
            var d = c.pos - ella.position; d.y = 0;
            var frente = ella.forward; frente.y = 0;
            bool loVe = d.magnitude < 12f && Vector3.Angle(frente, d) < 75f;
            bool pegado = Lugares.DistPlano(c.pos, Lugares.MesaCita) < 2.3f;
            bool normal = c.uniforme || c.rol == RolJugador.Cliente || c.rol == RolJugador.Chef || c.rol == RolJugador.Mesero || c.rol == RolJugador.DJ;

            float limite; int cuanto; string motivo;
            if (!normal && loVe) { limite = 2.5f; cuanto = 5; motivo = yaLoVio ? "Ella sigue viendo a alguien raro rondando" : "¡Ella vio a alguien sospechoso en el comedor!"; }
            else if (normal && pegado) { limite = c.uniforme ? 9f : 4f; cuanto = 4; motivo = c.uniforme ? "\"Ese mesero no se va de nuestra mesa...\"" : "\"¿Ese señor nos está escuchando?\""; }
            else { Bajar(kv.Key); continue; }

            sospechaPorJugador.TryGetValue(kv.Key, out float t);
            t += Time.deltaTime;
            if (t >= limite)
            {
                t = 0;
                cita.Sospecha(cuanto, motivo);
                yaLoVio = true;
            }
            sospechaPorJugador[kv.Key] = t;
        }
    }

    void Bajar(ulong id)
    {
        if (sospechaPorJugador.TryGetValue(id, out float t)) sospechaPorJugador[id] = Mathf.Max(0, t - Time.deltaTime);
    }
}

// Un jugador visto por los demás: un muñeco con el look de su rol que sigue su posición.
public class AvatarJugador : MonoBehaviour
{
    public RolJugador Rol { get; private set; }
    public EstadoCuerpo Estado { get; private set; }
    public bool Uniforme { get; private set; }
    public ulong Id { get; private set; }
    public ushort Estilo { get; private set; }
    public byte Acc { get; private set; }

    Caminante caminante;
    PartesMuneco partes;
    Look lookBase;

    public static Look LookDe(RolJugador r) =>
        r == RolJugador.Galan ? Progreso.AplicarRopa(Looks.Galan, Red.I == null || Red.I.Modo != ModoJuego.Wingman) : r == RolJugador.Wingman ? Looks.Wingman : r == RolJugador.Ayudante ? Looks.Ayudante
        : r == RolJugador.Chef ? Looks.Cocinero(3) : r == RolJugador.Mesero ? Looks.Mesero(2) : r == RolJugador.DJ ? Looks.DJ : Looks.Cliente;

    public static AvatarJugador Crear(Transform padre, ulong id, Cuerpo c)
    {
        var look = MiEstilo.Aplicar(LookDe(c.rol), c.estilo, c.acc);
        var p = Munecos.Construir(padre, "Jugador " + c.rol, look);
        var a = p.raiz.gameObject.AddComponent<AvatarJugador>();
        a.Id = id; a.Rol = c.rol; a.partes = p; a.lookBase = look; a.Estilo = c.estilo; a.Acc = c.acc;
        a.caminante = p.raiz.gameObject.AddComponent<Caminante>();
        a.caminante.Iniciar(p, c.pos, c.yaw);
        a.Objetivo(c);
        return a;
    }

    public void Objetivo(Cuerpo c)
    {
        Estado = c.estado;
        if (c.uniforme != Uniforme)
        {
            Uniforme = c.uniforme;
            Munecos.Vestir(partes, Uniforme ? Looks.Uniforme(lookBase) : lookBase, Pose.Parado);
            caminante.Renovar();
        }
        caminante.objetivo = c.pos;
        caminante.yaw = c.yaw;
        caminante.pitch = c.pitch;
        caminante.animo = c.estado == EstadoCuerpo.Cita || c.estado == EstadoCuerpo.Manejando ? Animo.Oculto
                        : c.estado == EstadoCuerpo.Consola || c.estado == EstadoCuerpo.Laptop ? Animo.SentadoConsola
                        : c.estado == EstadoCuerpo.Barra ? Animo.SentadoBarra : Animo.Caminando;
    }

    void Update()
    {
        caminante.plato = Personal.I ? Personal.I.Carga(Id) : -1;
    }
}
