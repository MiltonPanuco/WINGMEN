// Lo que puede hacer con E cualquier jugador del equipo que anda caminando (Wingman, Ayudante, Cliente):
//   · Sentarse en la consola de la Van (Wingman) o en la laptop (Ayudante)
//   · Subirse al volante de la Van
//   · Ponerse o quitarse el uniforme de mesero (en la cocina)
//   · Tomar un platillo del pase y servirlo; rellenar las copas de la cita
//   · Poner una canción en la rocola
//   · Sentarse en la barra
// Sentado en cualquier lado, ESPACIO para pararse. También dibuja la mira, el letrero de la acción y los avisos.
using System.Collections.Generic;
using UnityEngine;

public class Interaccion : MonoBehaviour
{
    public static Interaccion I;

    public bool Uniformado { get; private set; }
    public bool EnBarra { get; private set; }
    bool enExcusado;   // sentado en el excusado: E le jala
    public bool HayOpcion => actual.HasValue;

    struct Opcion { public string texto; public System.Action hacer; public float dist; public Vector3? mira; }
    Opcion? actual;
    GameObject platoEnMano; int platoPuesto = -1;
    string toast = ""; float toastHasta; int avisoVisto;

    void Awake() { I = this; }

    // Pruebas: -wingmen-usar "x,z,yaw,segundos" -> a esa hora se para ahí y aprieta E (lo que tenga enfrente)
    void Start()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-wingmen-usar");
        if (i >= 0 && i + 1 < a.Length) StartCoroutine(PruebaUsar(a[i + 1]));
        i = System.Array.IndexOf(a, "-wingmen-cocina");
        if (i >= 0 && i + 1 < a.Length) StartCoroutine(PruebaCocina(a[i + 1]));
    }

    // Pruebas: -wingmen-cocina demo -> el Chef saca una comanda y la cocina entera con los minijuegos jugando solos
    System.Collections.IEnumerator PruebaCocina(string arg)
    {
        while (Time.realtimeSinceStartup < 8f || !(Activo || GalanPaseando)) yield return null;
        MiniCocina.Demo = true;
        R.jugador.Teletransportar(Lugares.Refri + new Vector3(0, 0, -1f), Quaternion.identity);
        yield return new WaitForSeconds(0.5f);
        Mundo.I.Accion("chef_comanda");
        float fin = Time.realtimeSinceStartup + 90f;
        while (Time.realtimeSinceStartup < fin)
        {
            yield return new WaitForSeconds(0.4f);
            int paso = Personal.I.ChefPaso;
            if (MiniCocina.Abierta || paso == 0) continue;
            if (paso == 4)
            {
                R.jugador.Teletransportar(Lugares.PaseCocina + new Vector3(0.9f, 0, 0), Quaternion.Euler(0, -90, 0));
                yield return new WaitForSeconds(0.4f);
                Mundo.I.Accion("chef_pase");
                Debug.Log("WINGMEN-COCINA: platillo al pase");
                yield break;
            }
            var donde = paso == 5 ? Lugares.Tarja : paso == 2 || paso == 3 ? Lugares.Estufas[0] : Lugares.TablaPicar;
            R.jugador.Teletransportar(donde + new Vector3(-0.9f, 0, 0), Quaternion.Euler(0, 90, 0));
            yield return new WaitForSeconds(0.3f);
            MiniCocina.Abrir(paso == 5 ? MiniCocina.Tipo.Lavar : paso == 1 ? MiniCocina.Tipo.Picar : paso == 6 ? MiniCocina.Tipo.Emplatar : MiniCocina.Tipo.Estufa);
            Debug.Log($"WINGMEN-COCINA: t={Time.realtimeSinceStartup:0} paso {paso} abro {MiniCocina.Actual}");
        }
    }

    System.Collections.IEnumerator PruebaUsar(string arg)
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        var v = arg.Split(',');
        float t = float.Parse(v[3], ci);
        while (Time.realtimeSinceStartup < t || !(Activo || GalanPaseando)) yield return null;
        if (R.van && R.van.EnConsola) R.van.Levantarse();
        yield return null;
        R.jugador.Teletransportar(new Vector3(float.Parse(v[0], ci), R.jugador.transform.position.y, float.Parse(v[1], ci)), Quaternion.Euler(0, float.Parse(v[2], ci), 0));
        yield return new WaitForSeconds(0.6f);
        var op = Buscar();
        Debug.Log($"WINGMEN-USAR: en {R.jugador.transform.position} la opción es «{(op.HasValue ? op.Value.texto : "nada")}»");
        if (op.HasValue) op.Value.hacer();
        yield return new WaitForSeconds(0.6f);
        Debug.Log($"WINGMEN-USAR: después quedó en {R.jugador.transform.position}");
    }

    static Red R => Red.I;
    static bool pruebaListo = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-listo") >= 0;
    static bool Activo => R && R.Modo == ModoJuego.Wingman && R.RolAsignado && R.MiRol != RolJugador.Galan && !R.EnSala;
    static ulong MiId => Unity.Netcode.NetworkManager.Singleton ? Unity.Netcode.NetworkManager.Singleton.LocalClientId : 0;

    bool Ocupado => MiniCocina.Abierta || MenuPausa.Abierta || Bano.Ocupado || R.van.EnConsola || (Laptop.I && Laptop.I.Sentado) || (Manejo.I && (Manejo.I.Manejando || Time.time - Manejo.I.BajoEn < 0.35f)) || (Rocola.I && Rocola.I.Abierta) || PanelConfig.Abierto || R.van.Escribiendo || CitaManager.GalanEscribiendo;

    // El Galán, cuando se levanta de la mesa (al "baño"), también puede meterse a la cocina, a la Van,
    // a la laptop o a la cabina del DJ. Lo demás de su paseo (el baño, regresar a la silla) lo lleva la cita.
    // (sea quien sea el que hospeda la sala o juegue solo: todos usan las cosas del entorno)
    static bool GalanPaseando => R && R.RolAsignado && R.MiRol == RolJugador.Galan && !R.EnSala && R.cita && R.cita.Paseando;

    void Update()
    {
        // O: plegar o desplegar la tarjeta de la cita y las metas (para que no tapen)
        if (R && Teclas.Abajo(KeyCode.O) && !CitaManager.GalanEscribiendo && !(R.van && R.van.Escribiendo) && !PanelConfig.Abierto && !MenuPausa.Abierta)
            Estilo.Compacto = !Estilo.Compacto;
        // Cocinando (minijuego): mientras esté abierto no se hace nada más
        if (MiniCocina.Abierta) { MiniCocina.Actualizar(); actual = null; return; }
        if (GalanPaseando)
        {
            if (EnBarra)
            {
                if (Teclas.Abajo(KeyCode.Space) && !PanelConfig.Abierto) Pararse();
                else if (enExcusado && Teclas.Abajo(KeyCode.E)) Bano.Jalarle();
                actual = null;
                return;
            }
            if (Ocupado || !R.jugador.enabled) { actual = null; return; }
            if (R.cita.EGuardada || (Manejo.I && Manejo.I.Manejando)) { actual = null; return; }
            actual = Buscar();
            if (actual.HasValue && (Teclas.Abajo(KeyCode.E) || Mando.Boton(Mando.B.A))) actual.Value.hacer();
            return;
        }
        if (!Activo) return;
        var e = Mundo.I.Estado;
        if (R.UltimaFoto != null && R.UltimaFoto.fase == 0 && (Teclas.Abajo(KeyCode.L) || Mando.Boton(Mando.B.Y) || pruebaListo)) { pruebaListo = false; R.AlternarListo(); }
        if (e.avisoId != avisoVisto) { avisoVisto = e.avisoId; if (e.aviso != "" && e.aviso[0] != '@') { toast = e.aviso; toastHasta = Time.time + 5f; } }

        // El platillo que llevo en las manos (en primera persona)
        int carga = Personal.I.Carga(MiId);
        if (carga != platoPuesto)
        {
            if (platoEnMano) Destroy(platoEnMano);
            platoEnMano = carga >= 0 ? Platillos.Crear(carga, R.jugador.camara) : null;
            if (platoEnMano)
            {
                platoEnMano.transform.localPosition = new Vector3(0.18f, -0.42f, 0.62f);
                platoEnMano.transform.localRotation = Quaternion.Euler(-10, 0, 0);
            }
            platoPuesto = carga;
        }

        if (EnBarra)
        {
            if (Teclas.Abajo(KeyCode.Space) && !PanelConfig.Abierto) Pararse();
            else if (enExcusado && Teclas.Abajo(KeyCode.E)) Bano.Jalarle();
            actual = null;
            return;
        }
        if (Input.anyKeyDown && R.autoLog) Debug.Log($"WINGMEN-TECLA: «{Input.inputString}» E={Teclas.Abajo(KeyCode.E)} ocupado={Ocupado} activo={R.jugador.enabled} en {R.jugador.transform.position}");
        if (Ocupado || !R.jugador.enabled) { actual = null; return; }
        actual = Buscar();
        if (actual.HasValue && (Teclas.Abajo(KeyCode.E) || Mando.Boton(Mando.B.A))) actual.Value.hacer();
        if (sabotaje.HasValue && Teclas.Abajo(KeyCode.F)) Sabotaje(sabotaje.Value.tipo);
    }

    delegate void SiFn(bool cond, Vector3 lugar, float alcance, string texto, System.Action hacer);

    // Las estaciones de cada rol: cualquiera las puede usar (la consola de la Van, la laptop, la cocina, la cabina)
    void Estaciones(SiFn si, bool llevo)
    {
        var van = R.van;
        si(van && van.consola, van && van.consola ? van.consola.position : Vector3.zero, 1.3f, "Sentarte en la consola", () => { if (!van.Lista) van.Preparar(null); van.Sentarse(); });
        si(Laptop.I && Laptop.I.asiento, Laptop.I && Laptop.I.asiento ? Laptop.I.asiento.position : Vector3.zero, 1.3f, "Sentarte en la laptop", () => Laptop.I.Sentarse());
        if (llevo) return;
        // El Chef: comanda -> picar -> estufa -> pase
        // (antes solo el Chef; ahora cualquiera del equipo puede cocinar)
        {
            var per = Personal.I;
            si(per.ChefPaso == 0, Lugares.Refri, 1.6f, per.ComandasCita > 0 ? $"Sacar ingredientes ({per.ComandasCita} comanda{(per.ComandasCita == 1 ? "" : "s")})" : "Cocinar algo (sin comandas)", () => Mundo.I.Accion("chef_comanda"));
            var rec = Recetas.De(per.ChefItem);
            si(per.ChefPaso == 5, Lugares.Tarja, 1.6f, $"{rec.lavar} ({per.ChefPicadas}/{Personal.LavadasNecesarias})", () => MiniCocina.Abrir(MiniCocina.Tipo.Lavar));
            si(per.ChefPaso == 1, Lugares.TablaPicar, 1.6f, $"{rec.picar} ({per.ChefPicadas}/{Personal.PicadasNecesarias})", () => MiniCocina.Abrir(MiniCocina.Tipo.Picar));
            si(per.ChefPaso == 2, Lugares.Estufas[0], 1.7f, rec.cocinar, () => MiniCocina.Abrir(MiniCocina.Tipo.Estufa));
            si(per.ChefPaso == 3, Lugares.Estufas[0], 1.7f, rec.punto, () => MiniCocina.Abrir(MiniCocina.Tipo.Estufa));
            si(per.ChefPaso == 6, Lugares.TablaPicar, 1.6f, $"{rec.emplatar}: {rec.adornos[Mathf.Clamp(per.ChefPicadas, 0, rec.adornos.Length - 1)].ToLower()}", () => MiniCocina.Abrir(MiniCocina.Tipo.Emplatar));
            si(per.ChefPaso == 4, Lugares.PaseCocina, 1.6f, "Dejar en el pase", () => Mundo.I.Accion("chef_pase"));
        }
        si(true, Lugares.CabinaDJ, 1.6f, "Ponerte en la cabina de DJ", () => Rocola.I.Abrir(true));
    }

    // Las cosas del escenario (refris, lámparas, columpios, bancas...). Un poquito menos prioridad que lo del juego.
    void Cosas(Vector3 pos, bool llevo, List<Opcion> lista)
    {
        foreach (var c in Cosa.Todas)
        {
            if (!c || !c.isActiveAndEnabled || (llevo && c.tipo == Cosa.Tipo.Asiento)) continue;
            var p = c.Punto;
            float d = Lugares.DistPlano(pos, p);
            if (d >= c.alcance || Mathf.Abs(pos.y - p.y) > 1.5f) continue;
            var cosa = c;
            System.Action hacer = cosa.tipo == Cosa.Tipo.Asiento
                ? () => SentarseEn(cosa.asiento, cosa.altoOjos, cosa.mirar, cosa.pararse)
                : (System.Action)cosa.Pedir;
            // Para saber si la tienes enfrente: la pieza que se mueve (la puerta) o el foco, no el lugar donde te paras
            var mira = cosa.pieza ? cosa.pieza.position : cosa.foco ? cosa.foco.transform.position : cosa.transform.position;
            lista.Add(new Opcion { texto = cosa.Texto, hacer = hacer, dist = d + 0.3f, mira = mira });
        }
    }

    // Gana lo más cerca, pero contando hacia dónde ves: lo que tienes enfrente le gana a lo que tienes a la espalda
    // (en el baño, con la puerta cerrada, la puerta está enfrente y la taza atrás).
    static Opcion? Mejor(List<Opcion> lista)
    {
        Opcion? mejor = null; float mejorP = 0;
        var cam = Camara.Activa;
        foreach (var o in lista)
        {
            float p = o.dist;
            if (cam && o.mira.HasValue)
            {
                var v = o.mira.Value - cam.position; v.y = 0;
                var f = cam.forward; f.y = 0;
                if (v.sqrMagnitude > 0.01f && f.sqrMagnitude > 0.01f)
                    p += (1f - Vector3.Dot(v.normalized, f.normalized)) * 0.75f;
            }
            if (!mejor.HasValue || p < mejorP) { mejor = o; mejorP = p; }
        }
        return mejor;
    }

    Opcion? Buscar(bool soloEstaciones = false)
    {
        var pos = R.jugador.transform.position;
        var lista = new List<Opcion>();
        void Si(bool cond, Vector3 lugar, float alcance, string texto, System.Action hacer)
        {
            if (!cond) return;
            float d = Lugares.DistPlano(pos, lugar);
            if (d < alcance && Mathf.Abs(pos.y - lugar.y) < 1.5f) lista.Add(new Opcion { texto = texto, hacer = hacer, dist = d, mira = lugar + Vector3.up * 0.8f });
        }
        var van = R.van;
        int carga = Personal.I.Carga(MiId);
        bool llevo = carga >= 0;

        Cosas(pos, llevo, lista);
        if (soloEstaciones) { Estaciones(Si, llevo); return Mejor(lista); }

        int wc = Lugares.InodoroCerca(pos);
        if (wc >= 0)
        {
            var w = Lugares.Inodoros[wc];
            Si(!llevo, w, 1.2f, "Sentarte en el excusado", () => { SentarseEn(w, 1.05f, w + new Vector3(0, 1.05f, -3f), w + new Vector3(0, 0.1f, -0.9f)); enExcusado = true; });
        }
        // Lavabos y secadores
        if (!llevo && Bano.Cerca(pos, out var textoBano, out var hacerBano)) lista.Add(new Opcion { texto = textoBano, hacer = hacerBano, dist = 0 });
        // La banca del pasillo de los baños
        var bp = Lugares.BancaPasillo;
        Si(!llevo, bp + new Vector3(0, 0, 0.45f), 1.1f, "Sentarte en la banca", () => SentarseEn(bp, 1.15f, bp + new Vector3(0, 1.1f, 3f), bp + new Vector3(0, 0.1f, 0.85f)));
        Estaciones(Si, llevo);
        Si(Manejo.I && !llevo, Manejo.I.volante.position, 1.2f, "Manejar la Van", () => Manejo.I.Subir());
        // La puerta de atrás de la Van: bajarse y subirse con E (antes había que atinarle al hueco)
        if (Manejo.I)
        {
            var cv = Manejo.I.carroceria;
            var adentroPuerta = cv.position + cv.rotation * new Vector3(-1.9f, 0.3f, 0);
            var afueraPuerta = cv.position + cv.rotation * new Vector3(-3.4f, 0.05f, 0);
            bool adentro = Manejo.I.Adentro(pos);
            Si(adentro, adentroPuerta, 1.6f, "Bajarte de la Van", () => { R.jugador.Teletransportar(afueraPuerta, Quaternion.LookRotation(-cv.right)); Sonidos.I?.Pop(); });
            Si(!adentro, afueraPuerta, 1.5f, "Subirte a la Van", () => { R.jugador.Teletransportar(adentroPuerta, Quaternion.LookRotation(cv.right)); Sonidos.I?.Pop(); });
            // Las puertas de la cabina: desde afuera te subes directo a manejar
            foreach (int lado in new[] { 1, -1 })
            {
                int l = lado;
                Si(!adentro && !llevo && !Manejo.I.Manejando, Manejo.I.PuertaCabina(l), 1.3f, "Manejar la Van", () => Manejo.I.Subir(l));
            }
        }
        Si(R.MiRol != RolJugador.Mesero, Lugares.Uniformes, 1.4f, Uniformado ? "Quitarte el uniforme de mesero" : "Ponerte el uniforme de mesero", CambiarUniforme);

        Si(Mundo.I.Estado.luces == 3, Lugares.Fusibles, 1.6f, "Subir los fusibles", () => { Mundo.I.Accion("fusibles"); Sonidos.I?.Pop(); });
        Si(Uniformado && !llevo && Personal.I.HayEnPase(), Lugares.PaseComedor, 1.8f, "Tomar el platillo del pase", () => Mundo.I.Accion("tomar"));
        if (llevo)
        {
            int mesa = Personal.I.DestinoCarga(MiId);
            var destino = mesa >= 0 ? Lugares.Mesas[mesa] : Lugares.MesaCita;
            if (mesa == -2) destino = Lugares.MesaCita;
            Si(true, destino, 2.1f, mesa >= 0 ? "Servir en esta mesa" : "Servir en la mesa de la cita", () => { Mundo.I.Accion("servir"); Sonidos.I?.Pop(); });
        }
        Si(Uniformado && !llevo, Lugares.MesaCita, 2.1f, "Rellenar las copas de la cita", () => { Mundo.I.Accion("rellenar"); Sonidos.I?.Pop(); });

        // Impostor: sabotajes con F (solo los ve el impostor; la E sigue haciendo lo normal)
        sabotaje = null;
        if (PanelImpostor.SoyImpostor && Mundo.I.Estado.sabotajeListo <= 0)
        {
            void Sab(bool cond, Vector3 lugar, float alcance, string texto, string tipo)
            {
                if (cond && Lugares.DistPlano(pos, lugar) < alcance) sabotaje = (texto, tipo);
            }
            Sab(true, Lugares.PaseCocina, 1.8f, "Echarle chile de más al platillo", "chile");
            Sab(true, Lugares.PaseComedor, 1.8f, "Echarle chile de más al platillo", "chile");
            Sab(true, Lugares.CabinaDJ, 1.8f, "Poner música que ella odia", "musica");
            Sab(Mundo.I.Estado.luces != 3, Lugares.Fusibles, 1.6f, "Bajar los fusibles", "luz");
        }

        // Antojos: comprar en la tienda / la barra y llevarlo a la mesa
        var est = Mundo.I.Estado;
        int traigo = MiAntojo();
        int tienda = Antojos.TiendaCerca(pos);
        if (tienda >= 0 && est.antojo >= 0 && traigo < 0)
        {
            var a = Antojos.Lista[est.antojo];
            int precio = a.precios[tienda];
            if (precio > 0) Si(true, Antojos.Mostrador[tienda], 2f, $"Comprar {a.nombre} (${precio})", () => { Mundo.I.Accion("comprar " + est.antojo); Sonidos.I?.Pop(); });
            else if (tienda >= 1) Si(true, Antojos.Mostrador[tienda], 2f, $"Preguntar por {a.nombre}", () => { Antojos.Hablar(tienda, $"¿{a.nombre}? No, joven, aquí no hay. Búsquele en: {Antojos.Donde(est.antojo)}."); Sonidos.I?.Pop(); });
            else Si(true, Antojos.Mostrador[tienda], 2f, $"Aquí no venden {a.nombre}", () => Toast($"Busca {a.nombre} en: {Antojos.Donde(est.antojo)}"));
        }
        else if (tienda >= 1 && traigo < 0)
        {
            // Sin antojo: se platica con quien atiende
            string[][] frases =
            {
                new string[0],
                new[] { "¿Qué le damos, joven? Hay de todo, menos fiado.", "Los chocolates rellenos se acaban rápido, ¿eh?", "¿Va a la cita de enfrente? Suerte, mijo.",
                        "Yo conocí a mi señora en ese restaurante. Treinta años y sigue sin reírse de mis chistes.", "Si la muchacha pide chocolates, ya la hizo. Si pide chicles, ni modo.",
                        "Esos de la Van roja llevan horas ahí estacionados... yo no vi nada, ¿eh?" },
                new[] { "Abierto las 24 horas. Bueno, casi: a las 4 me echo un sueñito.", "El helado está en el refri del fondo.", "Si va a cargar gasolina, es allá afuera.",
                        "¿Otra cita a ciegas? Esta semana ya van tres. Ninguno volvió por segunda.", "Llévese un chicle de menta, por si las dudas, joven." },
                new[] { "Las rosas rojas nunca fallan, joven.", "¿Para la muchacha? Le armo un ramito bonito.", "Los girasoles son para alegrar, las rosas para enamorar.",
                        "Nunca le regale crisantemos a una cita: esos son para los difuntos.", "Si no sabe qué le gusta, pregúntele por su color favorito. Así no falla." },
            };
            Si(true, Antojos.Mostrador[tienda], 2f, $"Platicar con {Antojos.Tenderos[tienda]}", () =>
            {
                var f = frases[tienda];
                Antojos.Hablar(tienda, f[platica++ % f.Length]);   // en un globo sobre su cabeza, no abajo
                Sonidos.I?.Pop();
            });
        }
        if (traigo >= 0) Si(true, Lugares.MesaCita, 2.4f, $"Darle {Antojos.Lista[traigo].articulo} {Antojos.Lista[traigo].nombre}", () => { Mundo.I.Accion("entregar"); Sonidos.I?.Pop(); });
        var banco = Lugares.Bancos[Lugares.BancoCliente];
        Si(!llevo && (R.MiRol == RolJugador.Cliente || !(Gente.I && Gente.I.clienteBarra && Gente.I.clienteBarra.activeSelf)), banco, 1.2f, "Sentarte en la barra", SentarseEnBarra);

        return Mejor(lista);
    }

    (string texto, string tipo)? sabotaje;
    void Sabotaje(string t) { Mundo.I.Accion("sabotaje " + t); Sonidos.I?.Pop(); Toast("Hecho. Ahora disimula..."); }

    int MiAntojo()
    {
        var e = Mundo.I.Estado;
        if (e.antojoIds == null) return -1;
        for (int i = 0; i < e.antojoIds.Length; i++) if ((ulong)e.antojoIds[i] == MiId) return e.antojoItems[i];
        return -1;
    }

    // Tarjeta del antojo: qué quiere, dónde hay y cuánto falta
    void PintarAntojo(float W, float H)
    {
        var e = Mundo.I.Estado;
        int traigo = MiAntojo();
        if (e.antojo < 0 && traigo < 0) return;
        var r = new Rect(W - 318, 300, 300, traigo >= 0 ? 74 : 132);
        Estilo.Tarjeta(r, Estilo.Crema, 10, 4, 2);
        Estilo.Rect(new Rect(r.x, r.y, r.width, 30), Estilo.Rosa, 10);
        if (traigo >= 0)
        {
            Estilo.Texto(new Rect(r.x + 12, r.y, r.width - 24, 30), "LLEVAS EN LAS MANOS", 14, Estilo.Crema, TextAnchor.MiddleLeft, true);
            Estilo.Texto(new Rect(r.x + 12, r.y + 34, r.width - 24, 34), $"{Antojos.Lista[traigo].nombre} → a la mesa de la cita", 15, Estilo.Tinta, TextAnchor.MiddleLeft, true);
            return;
        }
        var a = Antojos.Lista[e.antojo];
        Estilo.Texto(new Rect(r.x + 12, r.y, r.width - 24, 30), "SE LE ANTOJÓ", 14, Estilo.Crema, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 12, r.y, r.width - 24, 30), $"{(int)e.antojoQueda / 60}:{(int)e.antojoQueda % 60:00}", 15, e.antojoQueda < 30 ? Estilo.Mostaza : Estilo.Crema, TextAnchor.MiddleRight, true);
        Estilo.Texto(new Rect(r.x + 12, r.y + 34, r.width - 24, 26), $"{a.articulo} {a.nombre}".ToUpper(), 18, Estilo.Vino, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 12, r.y + 60, r.width - 24, 70), "Hay en: " + Antojos.Donde(e.antojo), 13, Estilo.Tinta, TextAnchor.UpperLeft, false);
    }

    public void PonerUniforme()
    {
        if (Uniformado) return;
        Uniformado = true;
        Toast("Eres el mesero: los platillos de la cita solo los llevas tú. Recógelos en el pase.");
    }

    void CambiarUniforme()
    {
        Uniformado = !Uniformado;
        if (!Uniformado && Personal.I.Carga(MiId) >= 0) Mundo.I.Accion("soltar");
        Sonidos.I?.Pop();
        Toast(Uniformado ? "Ya eres mesero. Toma platillos del pase y llévalos a la mesa: así nadie sospecha." : "Te quitaste el uniforme.");
    }

    Vector3 alPararse;

    public void SentarseEnBarra()
    {
        var banco = Lugares.Bancos[Lugares.BancoCliente];
        SentarseEn(banco, 1.35f, Lugares.MesaCita + Vector3.up * 1.2f, banco + new Vector3(0, 0.1f, -0.7f));
    }

    // Sentarse en cualquier lado (la barra, un excusado...). ESPACIO para pararse.
    public void SentarseEn(Vector3 asiento, float altoOjos, Vector3 mirar, Vector3 pararseEn)
    {
        EnBarra = true;
        alPararse = pararseEn;
        var d = mirar - asiento; d.y = 0;
        R.jugador.Teletransportar(asiento + Vector3.up * 0.1f, Quaternion.LookRotation(d));
        R.jugador.Sentar(asiento + Vector3.up * altoOjos, mirar);
        Sonidos.I?.Pop();
    }

    void Pararse()
    {
        EnBarra = false; enExcusado = false;
        R.jugador.Teletransportar(alPararse, Quaternion.LookRotation(Vector3.back));
        Sonidos.I?.Pop();
    }

    void Toast(string t) { toast = Estilo.SinTeclas(t); toastHasta = Time.time + 5f; }
    // Lo que te contesta alguien con quien platicas (abajo, como subtítulo con su nombre)
    string dialogoQuien = "", dialogoTexto = ""; float dialogoHasta; int platica;
    void Dialogo(string quien, string texto) { dialogoQuien = quien; dialogoTexto = texto; dialogoHasta = Time.time + 4f + texto.Length * 0.04f; }
    void PintarDialogo(float W, float H)
    {
        if (Time.time > dialogoHasta) return;
        string t = $"<b><color=#7A1A3A>{dialogoQuien}:</color></b> {dialogoTexto}";
        float w = Mathf.Min(620, Estilo.Ancho(t, 16) + 48);
        float h = Estilo.Alto(t, 16, w - 40) + 26;
        var r = new Rect(W / 2 - w / 2, H - 150 - h, w, h);
        Estilo.Rect(new Rect(r.x, r.y + 3, r.width, r.height), new Color(0, 0, 0, 0.2f), 18);
        Estilo.Rect(r, new Color(1f, 0.98f, 0.95f, 0.95f), 18);
        Estilo.Texto(new Rect(r.x + 20, r.y, r.width - 40, r.height), t, 16, Estilo.Tinta, TextAnchor.MiddleCenter);
    }

    // ================= INTERFAZ =================
    Texture2D blanco; GUIStyle estilo;

    void OnGUI()
    {
        if (MiniCocina.Abierta && (Activo || GalanPaseando))
        {
            GUI.depth = -6;   // encima del HUD de la cita
            float k = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            MiniCocina.Pintar(Screen.width / k, 720f);
            return;
        }
        GUI.depth = 0;
        if (!(Activo || GalanPaseando) || Ocupado) return;
        if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720f;

        if (!EnBarra && !GalanPaseando) Txt(new Rect(W / 2 - 10, H / 2 - 12, 20, 24), "+", 18, Color.white, TextAnchor.MiddleCenter);
        if (actual.HasValue)
        {
            Estilo.Accion(W / 2, H / 2 + 40, actual.Value.texto);
        }
        PintarDialogo(W, H);
        if (GalanPaseando)
        {
            if (Personal.I.ChefPaso > 0) PintarComanda(W, H);
            if (Time.time < toastHasta) PintarToast(W);
            if (EnBarra)
            {
                var fs = enExcusado ? new[] { ("ESPACIO", "Pararte"), ("E", "Jalarle") } : new[] { ("ESPACIO", "Pararte") };
                float yy = H - 40;
                for (int i = fs.Length - 1; i >= 0; i--) { Estilo.Ficha(W - 18, yy, fs[i].Item1, fs[i].Item2, false, true); yy -= 30; }
            }
            return;   // el resto del HUD es de la cita
        }
        if (sabotaje.HasValue)
        {
            string t = "Sabotaje: " + sabotaje.Value.texto;
            float w = Estilo.Ancho(t, 16, true) + 70;
            Estilo.Ficha(W / 2 - w / 2, H / 2 + 80, "F", t, true);
        }
        if (Time.time < toastHasta) PintarToast(W);
        PintarResto(W, H);
    }

    void PintarToast(float W)
    {
        {
            // Si está el aviso rojo de la ventana (arriba al centro), la notificación se baja para no encimarse
            bool avisoRojo = Mundo.I.Estado.ventanaQueda > 0;
            var r = new Rect(W / 2 - 220, avisoRojo ? 64 : 16, 440, 58);
            Estilo.Tarjeta(r, Estilo.Crema, 8, 4, 2);
            Estilo.Rect(new Rect(r.x + 3, r.y + 3, 8, r.height - 6), Estilo.Mostaza, 3);
            Estilo.Texto(new Rect(r.x + 18, r.y, r.width - 28, r.height), toast, 14, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        }
    }

    void PintarResto(float W, float H)
    {
        string rol = Cuerpos.NombreRol(R.MiRol) + (Uniformado ? " (de mesero)" : "");
        var e = Mundo.I.Estado;
        if (e.ventanaQueda > 0)
        {
            var a = new Rect(W / 2 - 260, 16, 520, 36);
            Estilo.Tarjeta(a, Estilo.Rojo, 8, 5, 2.5f);
            Estilo.Texto(a, $"¡Ella va a voltear a la calle en {e.ventanaQueda:0} s! Quiten la Van de la ventana", 16, Estilo.Crema, TextAnchor.MiddleCenter, true);
        }
        // Controles como fichas de teclas en la orilla derecha; el rol, en una etiqueta
        Estilo.Etiqueta(20, H - 112, rol.ToUpper(), Estilo.Vino, Estilo.Mostaza, 13);   // arriba del micrófono
        bool ayuda = Estilo.Ayuda();
        var fichas = EnBarra
            ? (enExcusado ? new[] { ("ESPACIO", "Pararte"), ("E", "Jalarle") } : new[] { ("ESPACIO", "Pararte") })
            : Tactil.Activo ? new[] { ("F1", "Configuración") }
            : ayuda ? new[] { ("WASD", "Caminar"), ("SHIFT", "Correr"), ("E", "Usar"), ("V", "Micrófono"), ("H", "Ver controles") }
            : new (string, string)[0];
        float yF = H - 40;
        for (int i = fichas.Length - 1; i >= 0; i--) { Estilo.Ficha(W - 18, yF, fichas[i].Item1, fichas[i].Item2, false, true); yF -= 30; }

        PintarMetasEquipo(W);
        PintarEspera(W, H);
        PintarIntroRol(W, H);
        PintarAntojo(W, H);
        if (R.MiRol == RolJugador.Chef || Personal.I.ChefPaso > 0) PintarComanda(W, H);
        if (R.MiRol == RolJugador.Mesero && Personal.I.HayEnPase() && Personal.I.Carga(MiId) < 0)
            Estilo.Etiqueta(20, 166, "¡Hay platillos en el pase!", Estilo.Mostaza, Estilo.Tinta, 15);

        // En la barra se alcanza a oír la cita
        var f = R.UltimaFoto;
        if (EnBarra && f != null && f.fase >= 2 && !string.IsNullOrEmpty(f.subTexto))
        {
            string quien = string.IsNullOrEmpty(f.subQuien) ? "" : $"<b>{(f.subQuien == "Tú" ? "Galán" : f.subQuien)}:</b> ";
            var r = new Rect(W / 2 - 400, H - 130, 800, 62);
            GUI.DrawTexture(r, blanco, ScaleMode.StretchToFill, true, 0, new Color(0, 0, 0, 0.6f), 0, 12);
            Txt(new Rect(r.x + 12, r.y, r.width - 24, r.height), quien + f.subTexto, 17, new Color(1f, 0.85f, 0.92f), TextAnchor.MiddleCenter);
        }
    }

    // Las metas de la cita (las manda el Galán en su foto)
    void PintarMetasEquipo(float W)
    {
        var f = R.UltimaFoto;
        if (f == null || f.fase != 2 || f.metas == null || f.metas.Length == 0) return;
        Estilo.Metas(W, f.metas, f.metasOk);
    }

    // La primera vez que juegas un rol: una serie corta de consejos (los de su rol y los que valen para todos)
    static readonly Dictionary<RolJugador, string[]> Intro = new Dictionary<RolJugador, string[]>
    {
        [RolJugador.Wingman] = new[] {
            "Siéntate en la consola de la Van: ves la cita en los monitores y le mandas pistas al Galán. Que Ella no vea la Van por la ventana.",
            "La Van se maneja con E en la puerta del conductor. Entre más cerca de la mesa, mejor se oye el audífono; muy lejos, se corta.",
        },
        [RolJugador.Ayudante] = new[] {
            "En la laptop de la Van descifras el expediente de la cita: lo que le gusta, lo que odia, su ex. Cada dato ayuda al Galán.",
            "Si ella pide un antojo, a ti te toca correr: hay tiendita en la gasolinera, abarrotes y el puesto de flores de Doña Lupe.",
        },
        [RolJugador.Chef] = new[] {
            "Las comandas de la cita llegan a tu ticket: refri, picar (E varias veces), estufa (sácalo en la zona verde) y al pase.",
            "Ojo con el pase: si alguien le echa chile a su plato, ella lo va a notar. El impostor anda suelto.",
        },
        [RolJugador.Mesero] = new[] {
            "Solo tú llevas los platillos de la cita: recógelos en el pase y sírvelos rápido. Rellena copas con E en su mesa, pero no te quedes ahí.",
            "En la barra venden algunos antojos más baratos que afuera, pero no todo: si no hay, te dice dónde buscar.",
        },
        [RolJugador.DJ] = new[] {
            "Tu cabina está junto a la rocola: pon su música favorita y cambia las luces. Si se va la luz, ¡fusibles en la pared, junto a los baños!",
            "En la cabina: Q y E cambian de disco y R hace un rayón. A ella le puede encantar... o no, depende de su humor.",
        },
        [RolJugador.Cliente] = new[] {
            "Siéntate en la barra y oye la cita de cerca. Pon canciones y ayuda en lo que puedas... sin quedarte viendo.",
        },
    };
    static readonly string[] IntroTodos = {
        "Si ella dice \"se me antoja...\", alguien tiene que comprarlo y dárselo en la mesa antes de que se acabe el tiempo.",
        "Cuidado: uno de ustedes (o alguien del restaurante) es un impostor que sabotea. Al final votan quién fue.",
    };
    float introHasta = -1; int introPaso; string[] introLista;
    const float SegundosConsejo = 9f;

    void PintarIntroRol(float W, float H)
    {
        if (!Intro.TryGetValue(R.MiRol, out var propios)) return;
        if (introHasta < 0)
        {
            string vistos = PlayerPrefs.GetString("wingmen_roles_vistos", "");
            bool pruebaIntro = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wingmen-intro") >= 0;   // pruebas: verlos otra vez
            if (pruebaIntro) vistos = "";
            if (vistos.Contains("|" + R.MiRol)) { introHasta = 0; return; }
            var l = new List<string>(propios);
            if (!vistos.Contains("|todos")) l.AddRange(IntroTodos);
            if (!pruebaIntro) { PlayerPrefs.SetString("wingmen_roles_vistos", vistos + "|" + R.MiRol + (vistos.Contains("|todos") ? "" : "|todos")); PlayerPrefs.Save(); }
            introLista = l.ToArray(); introPaso = 0;
            introHasta = Time.time + SegundosConsejo;
        }
        if (introLista == null || introPaso >= introLista.Length) return;
        if (Time.time > introHasta) { introPaso++; introHasta = Time.time + SegundosConsejo; if (introPaso >= introLista.Length) return; }
        string texto = Estilo.SinTeclas(introLista[introPaso]);
        float w = 440, alto = Estilo.Alto(texto, 16, w - 36) + 54;
        var r = new Rect(W / 2 - w / 2, H - 200 - alto, w, alto);
        Estilo.Tarjeta(r, Estilo.Mostaza, 8, 5, 2.5f);
        Estilo.Texto(new Rect(r.x + 18, r.y + 8, r.width - 36, 24), "ERES EL " + Cuerpos.NombreRol(R.MiRol).ToUpper(), 14, Estilo.Vino, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 18, r.y + 8, r.width - 36, 24), $"{introPaso + 1}/{introLista.Length}", 13, Estilo.Vino, TextAnchor.MiddleRight, true);
        Estilo.Texto(new Rect(r.x + 18, r.y + 34, r.width - 36, alto - 42), texto, 16, Estilo.Tinta, TextAnchor.UpperLeft, false);
        // Barrita de cuánto le queda a este consejo
        float k = Mathf.Clamp01((introHasta - Time.time) / SegundosConsejo);
        Estilo.Rect(new Rect(r.x + 18, r.yMax - 8, (r.width - 36) * k, 3), Estilo.Vino);
    }

    // Mientras el Galán elige con quién sale: avísale que ya estás en tu lugar
    void PintarEspera(float W, float H)
    {
        var f = R.UltimaFoto;
        if (f == null || f.fase != 0) return;
        var r = new Rect(W / 2 - 230, 70, 460, 92);
        Estilo.Tarjeta(r, R.YoListo ? new Color(0.75f, 0.92f, 0.7f) : Estilo.Crema, 10, 5, 2.5f);
        Estilo.Texto(new Rect(r.x, r.y + 8, r.width, 26), "El Galán está eligiendo la cita...", 18, Estilo.Vino, TextAnchor.MiddleCenter, true);
        var b = new Rect(r.x + 90, r.y + 42, r.width - 180, 40);
        Estilo.Tarjeta(b, R.YoListo ? new Color(0.25f, 0.6f, 0.35f) : Estilo.Mostaza, 20, 3, 2);
        Estilo.Texto(b, R.YoListo ? "✓ ¡Listo!  <size=13>(L para quitar)</size>" : "L  ·  Ya estoy en mi lugar", 17, R.YoListo ? Color.white : Estilo.Tinta, TextAnchor.MiddleCenter, true);
        if (Estilo.Clic(b)) R.AlternarListo();
    }

    // La comanda del Chef: un ticket de papel con los pasos y la barra de cocción
    void PintarComanda(float W, float H)
    {
        var per = Personal.I;
        // (al Galán le queda debajo de la tarjeta de su cita)
        float y0 = GalanPaseando ? (Estilo.Compacto ? 62 : 238) : 184;
        var r = new Rect(20, y0, 270, per.ChefPaso == 3 ? 290 : 240);
        Estilo.Tarjeta(r, Estilo.Crema, 4, 4, 2);
        Estilo.Rect(new Rect(r.x, r.y, r.width, 34), Estilo.Vino, 4);
        Estilo.Texto(new Rect(r.x + 12, r.y, r.width - 24, 34), per.ChefPaso == 0 ? $"COMANDAS PENDIENTES: {per.ComandasCita}" : per.ChefMesa < 0 ? "COMANDA · MESA DE LA CITA" : $"COMANDA · MESA {per.ChefMesa + 1}", 14, Estilo.Crema, TextAnchor.MiddleLeft, true);
        if (per.ChefPaso == 0)
        {
            Estilo.Texto(new Rect(r.x + 14, r.y + 44, r.width - 28, 140), per.ComandasCita > 0
                ? "Ve al refri por los ingredientes.\n\nLo de las otras mesas lo hacen los cocineros."
                : "Cuando el Galán pida algo de comer, la comanda llega aquí.\n\nMientras, puedes ayudar en lo que sea.", 14, Estilo.Tinta);
            return;
        }
        Estilo.Texto(new Rect(r.x + 14, r.y + 40, r.width - 28, 26), Datos.Menu[per.ChefItem].nombre, 17, Estilo.Tinta, TextAnchor.MiddleLeft, true);
        var rec = Recetas.De(per.ChefItem);
        string[] pasos =
        {
            "Sacar ingredientes del refri",
            per.ChefPaso == 5 ? $"{rec.lavar} ({per.ChefPicadas}/{Personal.LavadasNecesarias})" : rec.lavar,
            per.ChefPaso == 1 ? $"{rec.picar} ({per.ChefPicadas}/{Personal.PicadasNecesarias})" : rec.picar,
            rec.cocinar, rec.punto,
            per.ChefPaso == 6 ? $"{rec.emplatar} ({per.ChefPicadas}/{Personal.AdornosNecesarios})" : rec.emplatar,
            "Dejar en el pase",
        };
        // orden de los pasos: 0 comanda, 5 lavar, 1 picar, 2 estufa, 3 cocinando, 6 emplatar, 4 pase
        int hecho = new[] { 0, 2, 3, 4, 6, 1, 5 }[Mathf.Clamp(per.ChefPaso, 0, 6)];
        for (int i = 0; i < pasos.Length; i++)
        {
            bool ok = i < hecho;
            bool ahora = i == hecho;
            Estilo.Texto(new Rect(r.x + 14, r.y + 70 + i * 22, r.width - 28, 22), (ok ? "✓  " : ahora ? "▶  " : "·  ") + pasos[i], 13,
                         ok ? new Color(0.2f, 0.5f, 0.25f) : ahora ? Estilo.Rojo : new Color(0, 0, 0, 0.45f), TextAnchor.MiddleLeft, ahora);
        }
        if (per.ChefPaso == 3 && per.ChefItem >= 0)
        {
            var v = Personal.Punto(per.ChefItem);
            float total = v.y + 9f;
            var barra = new Rect(r.x + 14, r.y + 236, r.width - 28, 22);
            Estilo.Rect(barra, new Color(0, 0, 0, 0.15f), 6);
            Estilo.Rect(new Rect(barra.x + barra.width * v.x / total, barra.y, barra.width * (v.y - v.x) / total, barra.height), Estilo.Verde, 4);
            Estilo.Rect(new Rect(barra.x + barra.width * (v.y + 3f) / total, barra.y, barra.width * (6f / total), barra.height), new Color(0.3f, 0.15f, 0.1f, 0.6f), 4);
            float t = Mathf.Clamp01(per.ChefCoccion / total);
            Estilo.Rect(new Rect(barra.x + barra.width * t - 2, barra.y - 4, 4, barra.height + 8), Estilo.Rojo, 2);
            Estilo.Texto(new Rect(barra.x, barra.yMax, barra.width, 16), "crudo        en su punto        quemado", 11, new Color(0, 0, 0, 0.5f), TextAnchor.MiddleCenter);
        }
    }

    void Txt(Rect r, string t, int tam, Color c, TextAnchor a = TextAnchor.UpperLeft)
    {
        estilo.fontSize = tam; estilo.alignment = a; estilo.normal.textColor = c;
        GUI.Label(r, t, estilo);
    }
}
