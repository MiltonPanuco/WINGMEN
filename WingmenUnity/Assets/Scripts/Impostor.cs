// El impostor: en cada cita alguien sabotea a escondidas. Puede ser uno del equipo (le llega un aviso
// secreto) o alguien de la computadora (el mesero Toño, el cocinero Beto, Doña Lupe la de las flores...).
// Los sabotajes son sutiles y cualquiera podría haberlos hecho "sin querer":
//   · chile de más en el próximo platillo · la música que ella odia · bajar los fusibles
//   · susurrarle al Galán un mal consejo por el audífono, como si fuera el Wingman
// Al final, antes del periódico, todos votan quién fue. Si le atinan, puntos para el equipo.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class CitaManager
{
    static readonly string[] SospechososPc = { "Toño, el mesero", "Beto, el cocinero", "Doña Lupe, la de las flores", "El señor de la barra" };
    static readonly string[] MalosConsejos =
    {
        "Dile que su ex era más guapo que tú, para que vea que eres seguro.",
        "Pregúntale cuánto gana. A las mujeres les gusta la honestidad.",
        "Cuéntale de tu colección de uñas. Confía.",
        "Dile que se parece a tu mamá. Es un halago.",
        "Háblale de criptomonedas, eso enamora.",
        "Pídele que pague ella, para que vea que eres moderno.",
    };

    // ---- Estado (lo escribe EscribirImpostor en el mundo)
    readonly List<string> sospechosos = new List<string>();
    readonly List<long> sospechososId = new List<long>();   // -1 = de la computadora
    int impostor = -1;                                     // índice en sospechosos
    int sabotajes; float sabotajeListo, sabotajePc;
    bool chileEnPlato;
    // Votación
    bool votando; float votoHasta; int revelado = -1; bool atrapado;
    readonly Dictionary<long, int> votos = new Dictionary<long, int>();
    (string t, string f, bool g) pendiente;

    public bool Votando => votando;

    void ElegirImpostor()
    {
        sospechosos.Clear(); sospechososId.Clear(); votos.Clear();
        impostor = -1; sabotajes = 0; chileEnPlato = false; votando = false; revelado = -1; atrapado = false;
        if (!AjustesSala.Actual.impostor) { Debug.Log("WINGMEN-IMPOSTOR: apagado en los ajustes de la sala"); return; }
        var nm = Unity.Netcode.NetworkManager.Singleton;
        if (nm && nm.IsServer)
            foreach (var id in nm.ConnectedClientsIds)
                if (id != nm.LocalClientId) { sospechosos.Add(Cuerpos.NombreRol(Red.I.RolDe(id))); sospechososId.Add((long)id); }
        // Siempre hay sospechosos de la computadora, para que nunca sea obvio
        var pc = new List<string>(SospechososPc);
        for (int i = 0; i < 3 && pc.Count > 0; i++) { int k = rng.Next(pc.Count); sospechosos.Add(pc[k]); sospechososId.Add(-1); pc.RemoveAt(k); }
        // Mezclar
        for (int i = sospechosos.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (sospechosos[i], sospechosos[j]) = (sospechosos[j], sospechosos[i]);
            (sospechososId[i], sospechososId[j]) = (sospechososId[j], sospechososId[i]);
        }
        impostor = rng.Next(sospechosos.Count);
        sabotajeListo = Time.time + 35f;
        sabotajePc = Time.time + Random.Range(60f, 100f);
        Debug.Log("WINGMEN-IMPOSTOR: " + string.Join(", ", sospechosos) + " (es " + sospechosos[impostor] + ")");
    }

    bool ImpostorEsJugador => impostor >= 0 && sospechososId[impostor] >= 0;

    // El de la computadora sabotea solo, de vez en cuando
    void RevisarImpostor()
    {
        if (impostor < 0 || ImpostorEsJugador || estado != Estado.Cita || Time.time < sabotajePc || sabotajes >= 4) return;
        sabotajePc = Time.time + Random.Range(80f, 120f);
        var tipos = new List<string> { "chile", "musica", "consejo" };
        if (Mundo.I && Mundo.I.Estado.luces != 3 && !apagon) tipos.Add("luz");
        Sabotear(tipos[rng.Next(tipos.Count)]);
    }

    // Lo pide un jugador (llega por Mundo); solo cuenta si de verdad es el impostor
    public void SabotajeDe(ulong quien, string tipo)
    {
        if (!ImpostorEsJugador || sospechososId[impostor] != (long)quien || Time.time < sabotajeListo) return;
        Sabotear(tipo);
    }

    // Balance: con poca gente cuesta más vigilar, así que el impostor espera más entre sabotajes
    float EsperaSabotaje()
    {
        int compas = Unity.Netcode.NetworkManager.Singleton ? Unity.Netcode.NetworkManager.Singleton.ConnectedClientsIds.Count - 1 : 0;
        return compas <= 2 ? 70f : compas == 3 ? 60f : 50f;
    }

    void Sabotear(string tipo)
    {
        if (estado != Estado.Cita) return;
        sabotajeListo = Time.time + EsperaSabotaje();
        sabotajes++;
        switch (tipo)
        {
            case "chile":
                chileEnPlato = true;
                AvisoRed("Alguien anduvo cerca de los platillos de la cita...");
                break;
            case "musica":
            {
                var lista = new List<int>();
                for (int g = 0; g < Mundo.Generos.Length; g++) if (exp == null || Mundo.Generos[g] != exp["musica"]) lista.Add(g);
                int gen = lista[rng.Next(lista.Count)];
                if (Mundo.I) { Mundo.I.Estado.rocola = gen; Mundo.I.Estado.rocolaVez++; }
                Aplicar(new Efecto { p = -5 }, $"Alguien puso {Mundo.Generos[gen]} en la rocola... no es lo suyo");
                ella.Expresar(Expresion.Molesta, 2f);
                break;
            }
            case "luz":
                if (apagon || !Mundo.I) return;
                apagon = true; apagonDesde = Time.time; apagonDrena = Time.time + 4f;
                Mundo.I.Estado.luces = 3;
                Memorable("Se fue la luz... ¿o alguien bajó los fusibles?");
                AvisoRed("¡SE FUE LA LUZ! Suban los fusibles (pared del pasillo de los baños)");
                ella.Expresar(Expresion.Sorprendida, 2.5f);
                break;
            default:   // un mal consejo por el audífono, como si fuera el Wingman
                Wingman(MalosConsejos[rng.Next(MalosConsejos.Length)], 6f);
                Sonidos.I?.Blip(1.8f);
                break;
        }
    }

    // Lo llama Servido(): si alguien le echó chile, el platillo sale mal
    bool ChileEnElPlato()
    {
        if (!chileEnPlato) return false;
        chileEnPlato = false;
        Memorable($"Alguien le echó chile de más al platillo de {pj.nombre}");
        return true;
    }

    // ================= VOTACIÓN =================
    bool HayQueVotar => impostor >= 0 && revelado < 0 && enLinea && sospechosos.Count > 1 &&
                        Unity.Netcode.NetworkManager.Singleton && Unity.Netcode.NetworkManager.Singleton.ConnectedClientsIds.Count > 1;

    IEnumerator Votacion()
    {
        votando = true; votoHasta = Time.time + 30f; votos.Clear();
        AvisoRed("¡Se acabó la cita! ¿Quién era el impostor? Voten (teclas 1 a " + sospechosos.Count + ")");
        var nm = Unity.Netcode.NetworkManager.Singleton;
        while (Time.time < votoHasta && votos.Count < nm.ConnectedClientsIds.Count) yield return null;
        // Conteo
        var cuenta_ = new int[sospechosos.Count];
        foreach (var v in votos.Values) if (v >= 0 && v < cuenta_.Length) cuenta_[v]++;
        int mas = -1, max = 0;
        for (int i = 0; i < cuenta_.Length; i++) if (cuenta_[i] > max) { max = cuenta_[i]; mas = i; }
        atrapado = mas == impostor && max > 0;
        revelado = impostor;
        votando = false;
        if (atrapado) { puntosEquipo += 100; Memorable($"El equipo descubrió al impostor: {sospechosos[impostor]}"); }
        else
        {
            if (ImpostorEsJugador) Puntos(Red.I.RolDe((ulong)sospechososId[impostor]), 60 + sabotajes * 20, "Impostor sin descubrir");
            Memorable($"Nadie descubrió al impostor ({sospechosos[impostor]}) y saboteó {sabotajes} {(sabotajes == 1 ? "vez" : "veces")}");
        }
        AvisoRed(atrapado ? $"¡Lo agarraron! El impostor era {sospechosos[impostor]}" : $"Se les escapó: el impostor era {sospechosos[impostor]}");
        TerminarDeVerdad(pendiente.t, pendiente.f, pendiente.g);
    }

    public void Votar(ulong quien, int i)
    {
        if (!votando || i < 0 || i >= sospechosos.Count) return;
        votos[(long)quien] = i;
    }

    // El Galán vota con las teclas 1..n en su pantalla
    void VotoGalan()
    {
        if (!votando) return;
        for (int i = 0; i < sospechosos.Count && i < 9; i++)
            if (Teclas.Abajo(KeyCode.Alpha1 + i)) Votar(Unity.Netcode.NetworkManager.Singleton.LocalClientId, i);
    }

    public void EscribirImpostor(EstadoMundo e)
    {
        e.sospechosos = sospechosos.ToArray();
        e.impostorId = ImpostorEsJugador ? sospechososId[impostor] : -1;
        e.sabotajeListo = Mathf.Max(0, sabotajeListo - Time.time);
        e.votando = votando; e.votoQueda = votando ? Mathf.Max(0, votoHasta - Time.time) : 0;
        e.revelado = revelado; e.atrapado = atrapado;
        e.votosIds = new long[votos.Count]; e.votosA = new int[votos.Count];
        int k = 0; foreach (var kv in votos) { e.votosIds[k] = kv.Key; e.votosA[k] = kv.Value; k++; }
    }

    string LineaImpostor()
    {
        if (revelado < 0) return "";
        return atrapado ? $"El impostor era {sospechosos[revelado]}: ¡el equipo lo cachó!" : $"El impostor era {sospechosos[revelado]} y nadie se dio cuenta";
    }
}

// Pantalla de votación y avisos secretos del impostor (la ven todos, Galán incluido).
public class PanelImpostor : MonoBehaviour
{
    static ulong MiId => Unity.Netcode.NetworkManager.Singleton ? Unity.Netcode.NetworkManager.Singleton.LocalClientId : 0;
    public static bool SoyImpostor => Mundo.I && Mundo.I.Estado.impostorId >= 0 && (ulong)Mundo.I.Estado.impostorId == MiId &&
                                      Red.I && Red.I.Modo == ModoJuego.Wingman;
    float avisoHasta; long avisado = -2;

    void Update()
    {
        if (!Mundo.I || Red.I == null) return;
        var e = Mundo.I.Estado;
        if (SoyImpostor && avisado != e.impostorId) { avisado = e.impostorId; avisoHasta = Time.time + 9f; Sonidos.I?.Vibra(); }
        // Votar (los compañeros; el Galán vota desde CitaManager)
        if (e.votando && Red.I.Modo == ModoJuego.Wingman && e.sospechosos != null)
            for (int i = 0; i < e.sospechosos.Length && i < 9; i++)
                if (Teclas.Abajo(KeyCode.Alpha1 + i)) { Mundo.I.Accion("votar " + i); Sonidos.I?.Pop(); }
        // Mal consejo: tecla G, solo el impostor
        if (SoyImpostor && Teclas.Abajo(KeyCode.G) && !PanelConfig.Abierto) Mundo.I.Accion("sabotaje consejo");
    }

    int MiVoto(EstadoMundo e)
    {
        if (e.votosIds == null) return -1;
        for (int i = 0; i < e.votosIds.Length; i++) if ((ulong)e.votosIds[i] == MiId) return e.votosA[i];
        return -1;
    }

    void OnGUI()
    {
        if (!Mundo.I || Red.I == null || Red.I.Modo == ModoJuego.Ninguno) return;
        var e = Mundo.I.Estado;
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720;
        GUI.depth = -8;

        if (SoyImpostor && Time.time < avisoHasta)
        {
            var r = new Rect(W / 2 - 300, 120, 600, 110);
            Estilo.Tarjeta(r, new Color(0.12f, 0.05f, 0.1f), 12, 6, 2);
            Estilo.Texto(new Rect(r.x, r.y + 10, r.width, 36), "SHHH... ERES EL IMPOSTOR", 24, Estilo.Rojo, TextAnchor.MiddleCenter, true);
            Estilo.Texto(new Rect(r.x + 20, r.y + 48, r.width - 40, 60), "Sabotea la cita sin que te cachen: chile de más en el pase, la música que odia, los fusibles... y G para susurrarle un mal consejo al Galán.", 14, Estilo.Crema, TextAnchor.UpperCenter);
        }
        else if (SoyImpostor && !e.votando)
        {
            string t = e.sabotajeListo > 0 ? $"Sabotaje listo en {e.sabotajeListo:0} s" : "Sabotaje listo · G mal consejo";
            Estilo.Etiqueta(20, H - 46, "Shhh · " + t, new Color(0.25f, 0.08f, 0.15f), Estilo.Crema, 13);
            // En el celular no hay tecla G: ficha tocable arriba de la etiqueta
            if (Tactil.Activo && e.sabotajeListo <= 0) Estilo.Ficha(20, H - 84, "G", "Mal consejo", true);
        }

        if (!e.votando || e.sospechosos == null) return;
        int n = e.sospechosos.Length, mio = MiVoto(e);
        var p = new Rect(W / 2 - 280, H / 2 - 60 - n * 26, 560, 120 + n * 52);
        GUI.depth = -15;
        Estilo.Rect(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.5f));
        Estilo.Tarjeta(p, Estilo.Crema, 16, 6, 3);
        Estilo.Texto(new Rect(p.x, p.y + 12, p.width, 34), "¿QUIÉN ERA EL IMPOSTOR?", 26, Estilo.Vino, TextAnchor.MiddleCenter, true);
        Estilo.Texto(new Rect(p.x, p.y + 46, p.width, 22), $"Voten con las teclas 1 a {n}  ·  quedan {e.votoQueda:0} s", 14, Estilo.Tinta, TextAnchor.MiddleCenter);
        for (int i = 0; i < n; i++)
        {
            var b = new Rect(p.x + 30, p.y + 80 + i * 52, p.width - 60, 44);
            int votosAqui = 0;
            if (e.votosA != null) foreach (var v in e.votosA) if (v == i) votosAqui++;
            bool mia = mio == i, encima = b.Contains(Event.current.mousePosition);
            Estilo.Rect(b, mia ? Estilo.Rosa : encima ? Estilo.Mostaza : new Color(0, 0, 0, 0.08f), 10);
            Estilo.Texto(new Rect(b.x + 16, b.y, b.width - 32, b.height), $"<b>{i + 1}</b>   {e.sospechosos[i]}", 18, Estilo.Tinta, TextAnchor.MiddleLeft);
            if (votosAqui > 0) Estilo.Texto(new Rect(b.x + 16, b.y, b.width - 32, b.height), new string('●', votosAqui), 18, Estilo.Vino, TextAnchor.MiddleRight);
            if (Estilo.Clic(b))
            {
                if (Red.I.Modo == ModoJuego.Wingman) Mundo.I.Accion("votar " + i);
                else Red.I.cita.Votar(MiId, i);
                Sonidos.I?.Pop();
            }
        }
    }
}
