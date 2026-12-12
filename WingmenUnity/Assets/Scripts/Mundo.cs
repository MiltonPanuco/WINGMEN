// Lo que comparten todos los jugadores además de la cita: dónde está la Van, qué datos del expediente ya
// están descifrados, qué suena en la rocola, la cocina y los meseros, y los avisos para el equipo.
// El host (Galán) es el dueño de todo: los demás le piden cosas con mensajes "accion" y él manda el
// "mundo" 10 veces por segundo.
//
// También aquí viven dos cosas que pasan solas:
//  · El ayudante NPC: si nadie juega de Ayudante, un bot descifra un dato del expediente cada rato.
//  · Ella voltea a la ventana: de vez en cuando avisa que va a ver hacia la calle; si la Van sigue
//    enfrente cuando voltea, sube la sospecha. Hay que moverla a tiempo.
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

[System.Serializable]
public class EstadoMundo
{
    public int semilla;
    public Vector3 vanPos; public float vanYaw; public long conductor = -1;
    public string abiertos = "";
    public int rocola = -1, rocolaVez;
    public string aviso = ""; public int avisoId;
    public float alcance = 1f; public string ropaGalan = "";   // mejoras del Galán (progreso guardado en su compu)
    public bool ventana; public float ventanaQueda;
    public bool galanFuera;     // el Galán se levantó (al baño): Ella se queda viendo su celular
    public PersonalRed[] personal;
    public int[] pase, platosMesa;
    public int platoCita = -1;
    public long[] cargaIds; public int[] cargaItems;
    public int chefPaso, chefItem = -1, chefPicadas, comandasCita; public float chefCoccion;
    public int chefMesa = -1;
    public int luces;           // 0 normales, 1 románticas, 2 fiesta, 3 apagón
    public ExtraRed[] extras;
    public int rayones;
    public int antojo = -1; public float antojoQueda;      // lo que se le antojó a ella y cuánto le queda
    public long[] antojoIds; public int[] antojoItems;      // quién trae qué de la tienda
    // El impostor (impostorId solo lo "ve" el propio impostor; -1 si es de la computadora)
    public string[] sospechosos; public long impostorId = -1; public float sabotajeListo;
    public bool votando, atrapado; public float votoQueda; public int revelado = -1;
    public int[] cosas;         // cuántas veces se ha usado cada Cosa del escenario (puertas, lámparas, columpios...)
    public long[] votosIds; public int[] votosA;         // cada vez que el DJ raya el disco (todos lo oyen y ven el disco ir y venir)   // muñecos de evento (el ex) que todos tienen que ver
}

public class Mundo : MonoBehaviour
{
    public static Mundo I;

    public static readonly Dictionary<string, string> Etiquetas = new Dictionary<string, string>
    {
        ["comida"] = "Comida favorita", ["bebida"] = "Bebida", ["odia"] = "Odia comer", ["musica"] = "Música",
        ["mascota"] = "Mascota", ["hobby"] = "Hobby", ["series"] = "Series", ["familia"] = "Familia",
        ["sueno"] = "Su sueño", ["ex"] = "Su ex era", ["porque"] = "Terminaron porque", ["molestia"] = "Le choca",
    };
    public static readonly string[] Generos = { "rock de los 2000", "reguetón viejito", "jazz", "regional mexicano", "k-pop", "bossa de la casa" };

    public EstadoMundo Estado { get; private set; } = new EstadoMundo();
    readonly HashSet<string> abiertos = new HashSet<string>();
    Van van;
    Transform carroceria;
    NetworkManager registrado;
    readonly Dictionary<int, float> cosaLista = new Dictionary<int, float>();
    float siguienteEnvio, siguienteBot, siguienteVentana, ventanaHasta, rocolaLista;
    string ultimoJson = ""; float reenviar;
    float siguienteMedida; int enviados, enviadosBytes;
    bool ventanaActiva;
    Transform miraVentana, miraCelular;

    public bool Abierto(string clave) => abiertos.Contains(clave);
    public long Conductor => Estado.conductor;

    void Awake() { I = this; gameObject.AddComponent<Luces>();
        /* Sin tráfico: estorbaba para manejar la Van */ }

    void Start()
    {
        van = Red.I.van;
        carroceria = van.carroceria;
        Estado.vanPos = carroceria.position;
        Estado.vanYaw = carroceria.eulerAngles.y;
        Estado.cosas = new int[Cosa.Cuantas];
        miraVentana = new GameObject("Ella mira la ventana").transform;
        miraVentana.position = new Vector3(Lugares.MesaCita.x, 1.4f, -3f);
        miraCelular = new GameObject("Ella mira su celular").transform;
        miraCelular.position = Lugares.SillaElla + new Vector3(0.45f, 0.75f, 0.1f);
    }

    static bool EsHost => Red.I.Modo != ModoJuego.Wingman;
    static ulong MiId => NetworkManager.Singleton ? NetworkManager.Singleton.LocalClientId : 0;

    // ================= ACCIONES (cualquiera las pide; el host las hace) =================
    public void Accion(string texto)
    {
        if (EsHost) Hacer(MiId, texto);
        else Red.I.EnviarAlHost("accion", texto);
    }

    void Hacer(ulong quien, string texto)
    {
        var p = texto.Split(' ');
        var cita = Red.I.cita;
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        switch (p[0])
        {
            case "van":
                if (Estado.conductor >= 0 && Estado.conductor != (long)quien) return;
                Estado.conductor = (long)quien;
                Estado.vanPos = new Vector3(float.Parse(p[1], ci), 0, float.Parse(p[2], ci));
                Estado.vanYaw = float.Parse(p[3], ci);
                break;
            case "bajar":
                if (Estado.conductor == (long)quien) Estado.conductor = -1;
                break;
            case "abrir":
                if (cita.Expediente == null || !cita.Expediente.ContainsKey(p[1]) || !abiertos.Add(p[1])) return;
                ActualizarAbiertos();
                cita.DatoAbierto();
                AvisoEquipo($"¡El ayudante descifró un dato! {Etiquetas[p[1]]}: {cita.Expediente[p[1]]}");
                break;
            case "rocola":
            {
                int g = int.Parse(p[1]);
                if (Time.time < rocolaLista || g < 0 || g >= Generos.Length) return;
                rocolaLista = Time.time + (Red.I.RolDe(quien) == RolJugador.DJ ? 5f : 12f);
                Estado.rocola = g; Estado.rocolaVez++;
                cita.Rocola(Generos[g]);
                break;
            }
            case "tomar":
                if (Cerca(quien, Lugares.PaseComedor, 2.2f)) Personal.I.Tomar(quien);
                break;
            case "servir":
                if (Cuerpos.I.Posicion(quien, out var pos) || quien == MiId)
                {
                    if (quien == MiId) pos = Red.I.jugador.transform.position;
                    Personal.I.ServirJugador(quien, pos);
                }
                break;
            case "soltar":
                Personal.I.SoltarCarga(quien);
                break;
            case "chef_comanda":
                if (Cerca(quien, Lugares.Refri, 2f)) { var m = Personal.I.ChefComanda(quien); if (m != null) AvisoA(quien, m); }
                break;
            case "chef_lavar":
                if (Cerca(quien, Lugares.Tarja, 2f)) Personal.I.ChefLavar();
                break;
            case "chef_emplatar":
                if (Cerca(quien, Lugares.TablaPicar, 2f)) Personal.I.ChefEmplatar();
                break;
            case "chef_picar":
                if (Cerca(quien, Lugares.TablaPicar, 2f)) Personal.I.ChefPicar();
                break;
            case "chef_estufa":
                if (Cerca(quien, Lugares.Estufas[0], 2f)) { var m = Personal.I.ChefEstufa(); if (m != null) AvisoA(quien, m); }
                break;
            case "chef_pase":
                if (Cerca(quien, Lugares.PaseCocina, 2f)) Personal.I.ChefPase();
                break;
            case "luces":
            {
                int n = int.Parse(p[1]);
                if (Estado.luces == 3 || n < 0 || n > 2 || n == Estado.luces) return;
                Estado.luces = n;
                cita.Luces(n);
                break;
            }
            case "rayar":
                if (!Cerca(quien, Lugares.CabinaDJ, 2.5f)) return;
                Estado.rayones++;
                cita.Rayar();
                break;
            case "comprar":
            {
                int t = -1;
                for (int k = 0; k < Antojos.Mostrador.Length; k++) if (Cerca(quien, Antojos.Mostrador[k], 2.2f)) { t = k; break; }
                if (t < 0) return;
                string r = cita.Comprar(quien, t, int.Parse(p[1]));
                if (r != "" && t >= 1) AvisoTienda(t, r);   // lo dice el tendero, en un globo sobre su cabeza
                else if (r != "") AvisoA(quien, r);
                break;
            }
            case "votar":
                cita.Votar(quien, int.Parse(p[1]));
                break;
            case "sabotaje":
            {
                string t = p[1];
                bool ok = t == "consejo" ||
                          (t == "chile" && (Cerca(quien, Lugares.PaseCocina, 2.2f) || Cerca(quien, Lugares.PaseComedor, 2.2f) || Cerca(quien, Lugares.Estufas[0], 2.4f))) ||
                          (t == "musica" && (Cerca(quien, Lugares.Rocola, 2f) || Cerca(quien, Lugares.CabinaDJ, 2.2f))) ||
                          (t == "luz" && Cerca(quien, Lugares.Fusibles, 2.2f));
                if (ok) cita.SabotajeDe(quien, t);
                break;
            }
            case "entregar":
                if (Cerca(quien, Lugares.MesaCita, 2.6f)) cita.Entregar(quien);
                break;
            case "cosa":
            {
                int id = int.Parse(p[1]);
                if (Estado.cosas == null || id < 0 || id >= Estado.cosas.Length) return;
                var cosa = Cosa.Todas.Find(c => c.id == id);
                if (!cosa || !Cerca(quien, cosa.Punto, cosa.alcance + 1.5f)) return;
                if (Time.time < cosaLista.GetValueOrDefault(id)) return;
                cosaLista[id] = Time.time + 0.35f;
                Estado.cosas[id]++;
                break;
            }
            case "fusibles":
                if (Estado.luces == 3 && Cerca(quien, Lugares.Fusibles, 2.2f)) { Estado.luces = 0; cita.FinApagon(true); }
                break;
            case "rellenar":
                if (Cerca(quien, Lugares.MesaCita, 2.4f) && Personal.I.Rellenar()) cita.Rellenar();
                break;
        }
    }

    bool Cerca(ulong quien, Vector3 lugar, float dist)
    {
        if (quien == MiId) return Lugares.DistPlano(Red.I.jugador.transform.position, lugar) < dist;
        return Cuerpos.I.Posicion(quien, out var pos) && Lugares.DistPlano(pos, lugar) < dist;
    }

    void ActualizarAbiertos() => Estado.abiertos = string.Join(",", abiertos);

    // Un aviso para el equipo (por ahora todos lo ven; lo que importa es que le llegue a quien lo pidió)
    void AvisoA(ulong quien, string texto) => AvisoEquipo(texto);

    // Lo que dice un tendero: viaja como aviso que empieza con "@tienda|" y cada quien lo ve en el globo
    void AvisoTienda(int tienda, string texto)
    {
        Estado.aviso = $"@{tienda}|{texto}"; Estado.avisoId++;
        Antojos.Hablar(tienda, texto);
    }

    // Si el aviso es de un tendero, lo pone en su globo y regresa true
    public static bool AvisoDeTienda(string aviso)
    {
        if (string.IsNullOrEmpty(aviso) || aviso[0] != '@') return false;
        int bar = aviso.IndexOf('|');
        if (bar > 1 && int.TryParse(aviso.Substring(1, bar - 1), out int t)) Antojos.Hablar(t, aviso.Substring(bar + 1));
        return true;
    }

    public void AvisoEquipo(string texto)
    {
        Estado.aviso = texto; Estado.avisoId++;
        Red.I.cita.AvisoRed(texto);
    }

    // Una cita nueva: se cierran los datos difíciles del expediente (los fáciles quedan abiertos).
    public void NuevaCita(Dictionary<string, string> exp)
    {
        abiertos.Clear();
        foreach (var k in new[] { "comida", "odia", "bebida", "musica" }) abiertos.Add(k);
        var resto = exp.Keys.Where(k => !abiertos.Contains(k)).OrderBy(_ => Random.value).ToList();
        if (resto.Count > 0) abiertos.Add(resto[0]);
        ActualizarAbiertos();
        siguienteBot = Time.time + 35f;
        siguienteVentana = Time.time + Random.Range(55f, 80f);
        ventanaActiva = false;
        Personal.I?.Limpiar();
    }

    // ================= CADA CUADRO =================
    void Update()
    {
        var nm = NetworkManager.Singleton;
        if (nm != null && nm.IsListening && nm != registrado) Registrar(nm);

        if (EsHost) Host(nm);
        AplicarVan();
        if (Red.I.ella) Red.I.ella.mirarAlterno = Estado.ventana ? miraVentana : Estado.galanFuera ? miraCelular : null;
    }

    void Host(NetworkManager nm)
    {
        var cita = Red.I.cita;
        if (Gente.I) Estado.semilla = Gente.I.Semilla;
        Estado.galanFuera = cita.Fuera;
        if (Estado.conductor >= 0 && nm != null && !nm.ConnectedClientsIds.Contains((ulong)Estado.conductor)) Estado.conductor = -1;

        if (cita.EnCita || cita.Explorando)
        {
            // El ayudante NPC (si nadie juega de Ayudante y hay alguien en la Van que lo aproveche)
            bool hayAyudante = Red.I.HayJugador(RolJugador.Ayudante);
            if (!hayAyudante && Time.time > siguienteBot && cita.Expediente != null)
            {
                siguienteBot = Time.time + 32f;
                var cerrado = cita.Expediente.Keys.FirstOrDefault(k => !abiertos.Contains(k));
                if (cerrado != null)
                {
                    abiertos.Add(cerrado); ActualizarAbiertos();
                    if (Red.I.HayJugador(RolJugador.Wingman))
                        AvisoEquipo($"Tu ayudante (bot) descifró: {Etiquetas[cerrado]}");
                }
            }
        }

        // Ella voltea a la ventana
        if (cita.EnCita && Red.I.Modo == ModoJuego.Galan)
        {
            if (!ventanaActiva && Time.time > siguienteVentana)
            {
                ventanaActiva = true;
                ventanaHasta = Time.time + 10f;
                AvisoEquipo($"¡{cita.Pj.nombre} va a voltear hacia la calle! Quiten la Van de enfrente de la ventana (10 s)");
            }
            if (ventanaActiva)
            {
                Estado.ventanaQueda = Mathf.Max(0, ventanaHasta - Time.time);
                Estado.ventana = Estado.ventanaQueda < 3f;   // los últimos segundos voltea de verdad
                if (Time.time >= ventanaHasta)
                {
                    ventanaActiva = false; Estado.ventana = false;
                    siguienteVentana = Time.time + Random.Range(50f, 80f);
                    if (VanEnLaVentana(Estado.vanPos)) cita.Sospecha(12, $"¡{cita.Pj.nombre} vio la camioneta rara estacionada enfrente!");
                    else AvisoEquipo("Volteó a la calle... y no vio nada raro. ¡Bien!");
                }
            }
        }
        else { ventanaActiva = false; Estado.ventana = false; Estado.ventanaQueda = 0; }

        Personal.I?.Escribir(Estado);
        Extras.Escribir(Estado);
        Estado.alcance = Progreso.MultAlcance;
        var ropa = Progreso.RopaPuesta(); Estado.ropaGalan = ropa != null ? ropa.id : "";
        if (Red.I && Red.I.cita) { Red.I.cita.EscribirAntojos(Estado); Red.I.cita.EscribirImpostor(Estado); }

        if (nm == null || !nm.IsListening || !nm.IsServer || Time.time < siguienteEnvio) return;
        siguienteEnvio = Time.time + 0.1f;
        var json = JsonUtility.ToJson(Estado);
        if (json == ultimoJson && Time.time < reenviar) return;   // cada segundo se reenvía para los que van llegando
        ultimoJson = json; reenviar = Time.time + 1f;
        Red.I.EnviarATodos("mundo", json, true);
        enviadosBytes += json.Length; enviados++;
        if (Time.time > siguienteMedida) { Debug.Log($"WINGMEN-RED: estado del mundo {json.Length} bytes; {enviados} envíos, {enviadosBytes / 1024} KB en 15 s"); siguienteMedida = Time.time + 15f; enviados = enviadosBytes = 0; }
    }

    public static bool VanEnLaVentana(Vector3 pos) => pos.x > Lugares.VentanaXMin && pos.x < Lugares.VentanaXMax && pos.z > -9f;
    public bool VanConSenal => Senal > 0;
    // 1 = señal perfecta; baja con la distancia (se oye más bajito y con estática) y 0 = sin conexión.
    public float Senal
    {
        get
        {
            float d = Lugares.DistPlano(carroceria.position, Lugares.MesaCita);
            float k = Estado != null && Estado.alcance > 0 ? Estado.alcance : 1f;   // audífono profesional
            float completa = Lugares.SenalCompleta * k, alcance = Lugares.AlcanceSenal * k;
            if (d <= completa) return 1f;
            if (d >= alcance) return 0f;
            return Mathf.Lerp(1f, 0.3f, (d - completa) / (alcance - completa));
        }
    }

    // La Van se mueve a donde diga el estado (menos para quien la va manejando).
    void AplicarVan()
    {
        if (Manejo.I && Manejo.I.Manejando) return;
        var objetivo = Estado.vanPos;
        var rot = Quaternion.Euler(0, Estado.vanYaw, 0);
        if ((carroceria.position - objetivo).sqrMagnitude > 0.0001f || Quaternion.Angle(carroceria.rotation, rot) > 0.05f)
            carroceria.SetPositionAndRotation(Vector3.Lerp(carroceria.position, objetivo, Time.deltaTime * 10f),
                                              Quaternion.Slerp(carroceria.rotation, rot, Time.deltaTime * 10f));
    }

    // ================= RED =================
    void Registrar(NetworkManager nm)
    {
        registrado = nm;
        if (nm.IsServer) nm.CustomMessagingManager.RegisterNamedMessageHandler("accion", AlRecibirAccion);
        else nm.CustomMessagingManager.RegisterNamedMessageHandler("mundo", AlRecibirMundo);
    }

    void AlRecibirAccion(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string texto);
        Hacer(quien, texto);
    }

    int avisoVisto;
    void AlRecibirMundo(ulong quien, FastBufferReader r)
    {
        r.ReadValueSafe(out string json);
        var e = JsonUtility.FromJson<EstadoMundo>(json);
        Estado = e;
        abiertos.Clear();
        if (!string.IsNullOrEmpty(e.abiertos)) foreach (var k in e.abiertos.Split(',')) abiertos.Add(k);
        if (Gente.I) Gente.I.Poblar(e.semilla);
        Personal.I?.Leer(e);
        Extras.Leer(e);
        Progreso.PuestaRemota = e.ropaGalan ?? "";
        if (e.avisoId != avisoVisto) { avisoVisto = e.avisoId; if (e.aviso != "" && !AvisoDeTienda(e.aviso)) van.Aviso(e.aviso); }
    }
}
