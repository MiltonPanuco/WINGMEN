// Lo que le da vida a la cita además de la plática:
//   · Metas del equipo (3 por cita) y puntos por rol
//   · Eventos a media cita: llega su ex, al mesero se le cae todo, se va la luz, la rocola toca sola
//   · El final: la nota en el periódico de la colonia y, si te fue bien, la segunda cita
//   · El tutorial de la primera vez
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class CitaManager
{
    // ================= PUNTOS POR ROL =================
    readonly Dictionary<RolJugador, int> puntosRol = new Dictionary<RolJugador, int>();
    int puntosEquipo;
    readonly List<string> bitacora = new List<string>();       // lo memorable de la noche (para el periódico)
    int risas, acertadas, escuchas, rellenos, datosAbiertos, ronda;
    bool comidaFav, musicaFav, platoPerfecto, cachadoCel;

    bool RolEnJuego(RolJugador r) => r == RolJugador.Galan || (enLinea && Red.I && Red.I.HayJugador(r));

    public void Puntos(RolJugador r, int n, string motivo)
    {
        if (!RolEnJuego(r)) return;
        puntosRol.TryGetValue(r, out int v);
        puntosRol[r] = v + n;
    }

    void Memorable(string t) { if (!bitacora.Contains(t)) bitacora.Add(t); }

    // Lo que pasó con una respuesta (para metas y puntos)
    void Contar(TipoResp t)
    {
        switch (t)
        {
            case TipoResp.Acertada: acertadas++; Puntos(RolJugador.Galan, 20, ""); break;
            case TipoResp.Graciosa: risas++; Puntos(RolJugador.Galan, 15, ""); break;
            case TipoResp.Cursi: Puntos(RolJugador.Galan, 5, ""); break;
            case TipoResp.Neutral: Puntos(RolJugador.Galan, 5, ""); break;
            case TipoResp.Trampa: Puntos(RolJugador.Galan, -15, ""); break;
        }
    }

    public void DatoAbierto() { datosAbiertos++; Puntos(RolJugador.Ayudante, 15, "Dato descifrado"); }

    // ================= METAS DEL EQUIPO =================
    class Meta { public string texto; public System.Func<bool> ok; public bool hecha; public RolJugador? rol; }
    readonly List<Meta> metas = new List<Meta>();

    void ElegirMetas()
    {
        metas.Clear();
        var todas = new List<Meta>
        {
            new Meta { texto = "Hazla reír 2 veces", ok = () => risas >= 2 },
            new Meta { texto = "Química arriba de 75", ok = () => q >= 75 },
            new Meta { texto = "3 respuestas acertadas", ok = () => acertadas >= 3 },
            new Meta { texto = "3 minutos sin red flags", ok = () => rf == 0 && Time.time - inicioCita > 180f },
            new Meta { texto = "Asiente 2 veces cuando te cuente algo", ok = () => escuchas >= 2 },
            new Meta { texto = "Que le sirvan su comida favorita", ok = () => comidaFav },
            new Meta { texto = "Que suene su música favorita", ok = () => musicaFav, rol = RolJugador.DJ },
            new Meta { texto = "Un platillo en su punto", ok = () => platoPerfecto, rol = RolJugador.Chef },
            new Meta { texto = "Rellénale la copa", ok = () => rellenos >= 1, rol = RolJugador.Mesero },
            new Meta { texto = "Descifren 3 datos del expediente", ok = () => datosAbiertos >= 3, rol = RolJugador.Ayudante },
        };
        // Primero una de un rol que sí esté jugando (si hay), luego dos generales
        var deRol = todas.FindAll(m => m.rol.HasValue && RolEnJuego(m.rol.Value));
        var generales = todas.FindAll(m => !m.rol.HasValue);
        if (deRol.Count > 0) metas.Add(deRol[rng.Next(deRol.Count)]);
        while (metas.Count < 3 && generales.Count > 0)
        {
            int i = rng.Next(generales.Count);
            metas.Add(generales[i]); generales.RemoveAt(i);
        }
    }

    void RevisarMetas()
    {
        foreach (var m in metas)
        {
            if (m.hecha || !m.ok()) continue;
            m.hecha = true;
            puntosEquipo += 50;
            Aviso($"¡Meta cumplida! {m.texto}  (+50 al equipo)", Estilo.Mostaza);
            AvisoRed($"¡Meta del equipo cumplida! {m.texto}");
            Sonidos.I?.Ding();
            Memorable($"El equipo cumplió: {m.texto.ToLower()}");
        }
    }

    void PintarMetas(float W, float H)
    {
        if (metas.Count == 0) return;
        var r = new Rect(16, 288, 286, 34 + metas.Count * 26);
        Estilo.Tarjeta(r, Estilo.Crema, 8, 4, 2);
        Estilo.Rect(new Rect(r.x + 3, r.y + 3, r.width - 6, 26), Estilo.Morado, 6);
        Estilo.Texto(new Rect(r.x + 12, r.y + 3, r.width - 24, 26), "METAS DEL EQUIPO", 13, Estilo.Crema, TextAnchor.MiddleLeft, true);
        for (int i = 0; i < metas.Count; i++)
            Estilo.Texto(new Rect(r.x + 12, r.y + 32 + i * 26, r.width - 24, 24), (metas[i].hecha ? "✓  " : "○  ") + metas[i].texto, 14,
                         metas[i].hecha ? new Color(0.2f, 0.5f, 0.25f) : Estilo.Tinta, TextAnchor.MiddleLeft, metas[i].hecha);
    }

    // Para el equipo (va en la foto que se manda por la red)
    public string[] MetasTexto() { var a = new string[metas.Count]; for (int i = 0; i < a.Length; i++) a[i] = metas[i].texto; return a; }
    public bool[] MetasHechas() { var a = new bool[metas.Count]; for (int i = 0; i < a.Length; i++) a[i] = metas[i].hecha; return a; }

    // ================= EVENTOS A MEDIA CITA =================
    float siguienteEvento; int eventosHechos;
    readonly List<int> eventosUsados = new List<int>();
    GameObject exObj;
    bool apagon; float apagonDesde, apagonDrena;

    bool TocaEvento => AjustesSala.Actual.eventos && eventosHechos < 3 && Time.time > siguienteEvento;

    IEnumerator Evento()
    {
        eventosHechos++;
        siguienteEvento = Time.time + Random.Range(70f, 110f);
        var lista = new List<int> { 0, 1, 2, 3, 4, 5 };
        lista.RemoveAll(e => eventosUsados.Contains(e));
        if (Mundo.I == null) lista.Remove(2);
        if (lista.Count == 0) yield break;
        int cual = lista[rng.Next(lista.Count)];
        eventosUsados.Add(cual);
        switch (cual)
        {
            case 0: yield return EventoEx(); break;
            case 1: yield return EventoMesero(); break;
            case 2: yield return EventoApagon(); break;
            case 4: yield return EventoMariachi(); break;
            case 5: yield return EventoRosas(); break;
            default: yield return EventoRocola(); break;
        }
    }

    Paso PasoEvento(string texto, string pista, params Opcion[] ops)
    {
        var l = new List<Opcion>(ops);
        for (int i = l.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); }
        return new Paso { tipo = TipoPaso.Pregunta, texto = texto, pista = pista, opciones = l };
    }
    static Opcion O(string t, TipoResp tipo) => new Opcion { texto = t, tipo = tipo };

    IEnumerator EventoEx()
    {
        string ex = exp != null && exp.TryGetValue("ex", out var e) ? e : "un tipo raro";
        // Entra por la puerta y se sienta en la barra (el muñeco se manda por red: todo el equipo lo ve)
        var puerta = new Vector3(13.4f, 0, -1.2f);
        var c = Extras.Agregar(Extras.Ex, puerta, 0);
        exObj = c.gameObject;
        StartCoroutine(CaminarEx(c, new[] { new Vector3(13.4f, 0, 0.9f), new Vector3(13.5f, 0, 11.2f), new Vector3(11.2f, 0, 12.9f), Lugares.Bancos[3] }));

        ella.Expresar(Expresion.Sorprendida, 3f);
        Memorable($"Llegó el ex de {pj.nombre} al restaurante");
        AvisoRed($"¡Llegó el ex de {pj.nombre}! ({ex})");
        yield return Decir(pj.nombre, "No. Puede. Ser. Acaba de entrar mi ex...", 3f);
        if (estado != Estado.Cita) yield break;
        yield return Pregunta(PasoEvento("¿Qué hago? ¿Lo saludo? ¿Nos vamos?", $"Su ex era {ex}. Tranquilo y seguro de ti mismo.",
            O("Tranquila, tú estás aquí conmigo. Que se le antoje.", TipoResp.Acertada),
            O("¿Ese? Jaja, ya sé por qué terminaron.", TipoResp.Graciosa),
            O("¿Quieres que vaya a decirle algo? Porque voy, ¿eh?", TipoResp.Trampa),
            O("Uy, ¿y todavía te habla?", TipoResp.Fallida)));
    }

    IEnumerator CaminarEx(Caminante c, Vector3[] ruta)
    {
        var pos = c.transform.position; pos.y = 0;
        foreach (var meta in ruta)
        {
            while (c && Lugares.DistPlano(pos, meta) > 0.05f)
            {
                var d = meta - pos; d.y = 0;
                pos += d.normalized * Mathf.Min(d.magnitude, 1.9f * Time.deltaTime);
                c.objetivo = pos; c.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; c.animo = Animo.Caminando;
                yield return null;
            }
        }
        if (!c) yield break;
        var hacia = Lugares.MesaCita - pos;
        c.yaw = Mathf.Atan2(hacia.x, hacia.z) * Mathf.Rad2Deg;
        c.animo = Animo.SentadoBarra;
    }

    IEnumerator EventoMesero()
    {
        var donde = Lugares.MesaCita + new Vector3(2.4f, 0.4f, 1.6f);
        Efectos.Estallido(donde, TipoEfecto.Nube, 10);
        Sonidos.I?.Buzzer();
        Temblor.Temblar(0.04f, 0.4f);
        ella.Expresar(Expresion.Sorprendida, 2.5f);
        Memorable("A un mesero se le cayó una charola entera junto a la mesa");
        AvisoRed("¡Se le cayó la charola a un mesero junto a la mesa de la cita!");
        yield return Decir(pj.nombre, "¡Ay! ¡Pobre! Se le cayó todo...", 2.5f);
        if (estado != Estado.Cita) yield break;
        yield return Pregunta(PasoEvento("¿Lo ayudamos o qué?", "Ser amable con el personal le dice mucho de ti.",
            O("Ahorita vengo, le ayudo a levantar.", TipoResp.Acertada),
            O("*Aplaude* ¡Otra, otra!", TipoResp.Graciosa),
            O("Jaja, qué torpe. Ojalá lo corran.", TipoResp.Trampa),
            O("Mientras no sea nuestra comida...", TipoResp.Fallida)));
    }

    IEnumerator EventoApagon()
    {
        apagon = true; apagonDesde = Time.time; apagonDrena = Time.time + 4f;
        Mundo.I.Estado.luces = 3;
        Memorable("Se fue la luz en pleno restaurante");
        AvisoRed("¡SE FUE LA LUZ! Suban los fusibles (pared del pasillo de los baños)");
        ella.Expresar(Expresion.Sorprendida, 2.5f);
        yield return Decir(pj.nombre, "¡Ay! ¿Se fue la luz?", 2f);
        if (estado != Estado.Cita) yield break;
        yield return Pregunta(PasoEvento("No veo nada... ¿y ahora?", "Saca la lámpara del celular o ponle humor.",
            O("Espérame, prendo la lámpara del cel.", TipoResp.Acertada),
            O("*Voz de fantasma* Uuuuuh... soy el mesero de la carta...", TipoResp.Graciosa),
            O("Es el destino: nos quiere a solas.", TipoResp.Cursi),
            O("¡Ay no, me dan miedo las tinieblas!", TipoResp.Fallida)));
    }

    void MientrasApagon()
    {
        if (!apagon) return;
        if (Mundo.I == null || Mundo.I.Estado.luces != 3) { apagon = false; return; }
        if (Time.time > apagonDrena) { apagonDrena = Time.time + 4f; Aplicar(new Efecto { p = -2 }, "Siguen a oscuras..."); }
        // Si nadie del equipo los sube, el gerente lo hace a los 25 s
        bool hayEquipo = enLinea && Red.I && (Red.I.HayJugador(RolJugador.DJ) || Red.I.HayJugador(RolJugador.Mesero) || Red.I.HayJugador(RolJugador.Cliente) || Red.I.HayJugador(RolJugador.Chef));
        if (Time.time - apagonDesde > (hayEquipo ? 45f : 22f)) { Mundo.I.Estado.luces = 0; FinApagon(false); }
    }

    public void FinApagon(bool porEquipo)
    {
        apagon = false;
        if (estado != Estado.Cita) return;
        if (porEquipo)
        {
            Aplicar(new Efecto { q = 4, p = 4 }, "¡Volvió la luz! (alguien del equipo subió los fusibles)");
            Puntos(RolJugador.DJ, 15, "Fusibles"); puntosEquipo += 15;
            Memorable("El equipo regresó la luz en tiempo récord");
        }
        else Aviso("El gerente subió los fusibles: volvió la luz", Color.white);
    }

    IEnumerator EventoRocola()
    {
        if (exp == null || Mundo.I == null) yield break;
        bool leGusta = rng.Next(2) == 0;
        int g = System.Array.IndexOf(Mundo.Generos, exp["musica"]);
        if (!leGusta || g < 0)
        {
            var otros = new List<int>();
            for (int i = 0; i < Mundo.Generos.Length; i++) if (Mundo.Generos[i] != exp["musica"]) otros.Add(i);
            g = otros[rng.Next(otros.Count)]; leGusta = false;
        }
        Mundo.I.Estado.rocola = g; Mundo.I.Estado.rocolaVez++;
        AvisoRed($"La rocola se puso a tocar sola: {Mundo.Generos[g]}");
        if (leGusta)
        {
            musicaFav = true;
            ella.Expresar(Expresion.Feliz, 3f);
            Memorable($"Sonó {Mundo.Generos[g]} y {pj.nombre} casi se pone a bailar");
            yield return Decir(pj.nombre, "¡No manches! ¡Amo esta canción!", 2.5f);
            if (estado != Estado.Cita) yield break;
            yield return Pregunta(PasoEvento("¿A ti te gusta?", "Le encanta: síguele la corriente.",
                O("¡Es de mis favoritas! ¿Bailamos?", TipoResp.Acertada),
                O("*Canta desafinado a todo pulmón*", TipoResp.Graciosa),
                O("Mmm, está algo pasada de moda, ¿no?", TipoResp.Trampa),
                O("No la conocía.", TipoResp.Fallida)));
        }
        else
        {
            ella.Expresar(Expresion.Molesta, 2.5f);
            Memorable($"La rocola tocó {Mundo.Generos[g]} sin que nadie la pidiera");
            yield return Decir(pj.nombre, "Ugh... ¿quién puso esto?", 2.5f);
            if (estado != Estado.Cita) yield break;
            yield return Pregunta(PasoEvento("¿Te gusta esta música?", $"A ella le gusta {exp["musica"]}, no esto.",
                O($"Nah. Yo hubiera puesto {exp["musica"]}.", TipoResp.Acertada),
                O("*Hace playback exagerado*", TipoResp.Graciosa),
                O("¡Es lo mejor que existe! Súbanle.", TipoResp.Fallida),
                O("A mí me da igual la música.", TipoResp.Neutral)));
        }
    }

    // Prueba: termina la cita a los pocos segundos con algo de historia (para revisar el periódico)
    IEnumerator PruebaFin()
    {
        while (estado != Estado.Cita) yield return null;
        yield return new WaitForSeconds(4f);
        Memorable($"Llegó el ex de {pj.nombre} al restaurante");
        Memorable("Se fue la luz en pleno restaurante");
        Memorable("El equipo cumplió: hazla reír 2 veces");
        Puntos(RolJugador.Galan, 85, ""); puntosEquipo = 50;
        if (metas.Count > 0) metas[0].hecha = true;
        q = 72; cuenta = 340;
        Despedida();
    }

    // ================= EL FINAL: LA NOTA EN EL PERIÓDICO =================
    string Titular()
    {
        string g = ronda > 0 ? "la segunda cita" : "la cita";
        if (s >= 100) return "¡ESCÁNDALO! GALÁN ERA DIRIGIDO DESDE UNA VAN";
        if (rf >= 5) return $"{pj.nombre.ToUpper()} HUYE DE {g.ToUpper()} TRAS CINCO RED FLAGS";
        if (p <= 0) return $"{pj.nombre.ToUpper()} SE VA ANTES DEL POSTRE";
        if (gano && q >= 90) return "¡AMOR EN LA COLONIA! LA PAREJA CIERRA EL RESTAURANTE";
        if (gano) return ronda > 0 ? $"¡YA SON NOVIOS! {pj.nombre.ToUpper()} DICE QUE SÍ" : $"HAY SEGUNDA CITA: {pj.nombre.ToUpper()} DIO SU NÚMERO";
        return "CENA CORDIAL, CERO CHISPA";
    }

    void PintarPeriodico(float W, float H)
    {
        Estilo.Rect(new Rect(0, 0, W, H), new Color(0.08f, 0.03f, 0.06f, 0.82f));
        var r = new Rect(W / 2 - 460, 34, 920, 640);
        var m = GUI.matrix; GUIUtility.RotateAroundPivot(-1.2f, r.center);
        var papel = new Color(0.94f, 0.91f, 0.84f);
        Estilo.Tarjeta(r, papel, 3, 10, 0);
        var tinta = new Color(0.1f, 0.09f, 0.08f);
        float x = r.x + 34, w = r.width - 68;

        // Cabezal
        Estilo.Texto(new Rect(x, r.y + 14, w, 22), $"AÑO 1  ·  NÚM. {137 + ronda}  ·  $5 PESOS", 12, tinta, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(x, r.y + 14, w, 22), "EDICIÓN NOCTURNA", 12, tinta, TextAnchor.MiddleRight, true);
        Estilo.Texto(new Rect(x, r.y + 34, w, 60), "EL CHISMOSO DE LA COLONIA", 48, tinta, TextAnchor.MiddleCenter, true);
        Estilo.Rect(new Rect(x, r.y + 98, w, 3), tinta);
        Estilo.Rect(new Rect(x, r.y + 104, w, 1), tinta);

        // Titular
        var col = gano ? new Color(0.1f, 0.45f, 0.4f) : Estilo.Vino;
        Estilo.Texto(new Rect(x, r.y + 112, w, 82), Titular(), 34, col, TextAnchor.MiddleCenter, true);
        Estilo.Texto(new Rect(x + 40, r.y + 194, w - 80, 44), $"“{finFrase}”, declaró {pj.nombre} a este diario.", 17, tinta, TextAnchor.MiddleCenter, false);
        Estilo.Rect(new Rect(x, r.y + 246, w, 1), tinta);
        if (s >= 100)
        {
            // Sello de exclusiva: "fotos de nuestros lectores"
            var sello = new Rect(r.xMax - 270, r.y + 440, 210, 56);
            var ms = GUI.matrix; GUIUtility.RotateAroundPivot(12f, sello.center);
            Estilo.Rect(sello, new Color(0.75f, 0.1f, 0.12f, 0.9f), 6);
            Estilo.Texto(new Rect(sello.x, sello.y + 4, sello.width, 28), "¡EXCLUSIVA!", 22, Estilo.Crema, TextAnchor.MiddleCenter, true);
            Estilo.Texto(new Rect(sello.x, sello.y + 30, sello.width, 20), "Fotos de nuestros lectores", 12, Estilo.Crema, TextAnchor.MiddleCenter, true);
            GUI.matrix = ms;
        }

        // Columna 1: la crónica
        float cx = x, cw = w * 0.42f, top = r.y + 258;
        Estilo.Texto(new Rect(cx, top, cw, 24), "LA CRÓNICA", 15, tinta, TextAnchor.MiddleLeft, true);
        var notas = new List<string>(bitacora);
        if (notas.Count == 0) notas.Add("Noche tranquila: ni el ex, ni apagones, ni charolas voladoras.");
        float yy = top + 30;
        for (int i = 0; i < notas.Count && i < 6; i++)
        {
            float alto = Estilo.Alto("— " + notas[i], 14, cw);
            Estilo.Texto(new Rect(cx, yy, cw, alto), "— " + notas[i], 14, tinta, TextAnchor.UpperLeft, false);
            yy += alto + 6;
        }
        Estilo.Rect(new Rect(x + cw + 14, top, 1, 300), tinta);

        // Columna 2: los números
        float nx = x + cw + 28, nw = w * 0.25f;
        Estilo.Texto(new Rect(nx, top, nw, 24), "LOS NÚMEROS", 15, tinta, TextAnchor.MiddleLeft, true);
        var nums = new[] { ("Química", q.ToString(), Estilo.Rojo), ("Paciencia", p.ToString(), Estilo.Turquesa), ("Sospecha", s.ToString(), Estilo.Morado),
                           ("Red flags", $"{rf}/5", Estilo.Rojo), ("Gastó", $"${cuenta}", Estilo.Verde), ("Cartera", $"${dinero}", Estilo.Verde) };
        for (int i = 0; i < nums.Length; i++)
        {
            Estilo.Texto(new Rect(nx, top + 30 + i * 34, nw, 30), nums[i].Item1, 15, tinta, TextAnchor.MiddleLeft, false);
            Estilo.Texto(new Rect(nx, top + 30 + i * 34, nw, 30), nums[i].Item2, 22, nums[i].Item3, TextAnchor.MiddleRight, true);
        }
        Estilo.Rect(new Rect(nx + nw + 14, top, 1, 300), tinta);

        // Columna 3: el equipo
        float ex = nx + nw + 28, ew = x + w - ex;
        Estilo.Texto(new Rect(ex, top, ew, 24), "EL EQUIPO", 15, tinta, TextAnchor.MiddleLeft, true);
        float ey = top + 30; int total = puntosEquipo;
        foreach (var rol in new[] { RolJugador.Galan, RolJugador.Wingman, RolJugador.Ayudante, RolJugador.Chef, RolJugador.Mesero, RolJugador.DJ, RolJugador.Cliente })
        {
            if (!RolEnJuego(rol)) continue;
            puntosRol.TryGetValue(rol, out int v); total += v;
            Estilo.Texto(new Rect(ex, ey, ew, 26), Cuerpos.NombreRol(rol), 15, tinta, TextAnchor.MiddleLeft, false);
            Estilo.Texto(new Rect(ex, ey, ew, 26), v.ToString(), 17, tinta, TextAnchor.MiddleRight, true);
            ey += 28;
        }
        int hechas = metas.FindAll(mm => mm.hecha).Count;
        Estilo.Texto(new Rect(ex, ey, ew, 26), $"Metas ({hechas}/{metas.Count})", 15, tinta, TextAnchor.MiddleLeft, false);
        Estilo.Texto(new Rect(ex, ey, ew, 26), puntosEquipo.ToString(), 17, tinta, TextAnchor.MiddleRight, true);
        ey += 32;
        Estilo.Rect(new Rect(ex, ey, ew, 2), tinta);
        Estilo.Texto(new Rect(ex, ey + 4, ew, 34), "TOTAL", 17, tinta, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(ex, ey + 4, ew, 34), total.ToString(), 28, col, TextAnchor.MiddleRight, true);

        // Pie: qué sigue
        Estilo.Rect(new Rect(x, r.yMax - 76, w, 1), tinta);
        if (gano && ronda == 0)
        {
            if (resumenProgreso != "") Estilo.Texto(new Rect(x, r.yMax - 100, w, 22), resumenProgreso, 14, new Color(0.1f, 0.4f, 0.2f), TextAnchor.MiddleLeft, true);
            Estilo.Texto(new Rect(x, r.yMax - 72, w * 0.55f, 60), $"<b>PRÓXIMAMENTE:</b> la segunda cita. {pj.nombre} ya te conoce, así que será más exigente.", 14, tinta, TextAnchor.MiddleLeft, false);
            float a = Estilo.Ficha(0, -100, "S", "Segunda cita", true), b = Estilo.Ficha(0, -100, "R", "Otra persona");
            Estilo.Ficha(x + w - a - b - 16, r.yMax - 56, "S", "Segunda cita", true);
            Estilo.Ficha(x + w - b, r.yMax - 56, "R", "Otra persona");
        }
        else
        {
            if (resumenProgreso != "") Estilo.Texto(new Rect(x, r.yMax - 100, w, 22), resumenProgreso, 14, new Color(0.1f, 0.4f, 0.2f), TextAnchor.MiddleLeft, true);
            Estilo.Texto(new Rect(x, r.yMax - 72, w * 0.6f, 60), gano ? "Esta historia continuará... fuera de este periódico." : "La colonia ya está comentando. Mejor suerte en la próxima.", 14, tinta, TextAnchor.MiddleLeft, false);
            float b = Estilo.Ficha(0, -100, "R", "Jugar otra vez", true);
            Estilo.Ficha(x + w - b, r.yMax - 56, "R", "Jugar otra vez", true);
        }
        GUI.matrix = m;
    }

    // La segunda cita: la misma persona (mismo expediente) pero más exigente
    void SegundaCita()
    {
        if (!(gano && ronda == 0) || pj == null) return;
        var quien = pj; var expGuardado = exp;
        Reiniciar();
        ronda = 1;
        pj = quien; exp = expGuardado;
        IaCita.NuevaCita();
        pasos = Datos.GenerarPasos(pj.id, exp, rng);
        q = 40; p = Mathf.Max(30, pj.paciencia - 15); rf = 0; s = 0;
        ella.SetPersonaje(pj.id);
        estado = Estado.Explorando;
        JugadorFPS.BloquearCursor(true);
        Mundo.I?.NuevaCita(exp);
        Wingman($"Segunda cita con {pj.nombre}. Ya te conoce: menos paciencia y nada de repetir chistes.", 8f);
        AlEmpezar?.Invoke();
    }

    void LimpiarExtras()
    {
        puntosRol.Clear(); puntosEquipo = 0; bitacora.Clear(); metas.Clear();
        risas = acertadas = escuchas = rellenos = datosAbiertos = 0; ronda = 0;
        comidaFav = musicaFav = platoPerfecto = cachadoCel = false;
        eventosHechos = 0; eventosUsados.Clear(); apagon = false;
        ReiniciarEscandalo(); resumenProgreso = "";
        if (exObj) { Extras.Quitar(exObj.GetComponent<Caminante>()); exObj = null; }
        if (Mundo.I != null) Mundo.I.Estado.luces = 0;
    }

    // ================= TUTORIAL DE LA PRIMERA VEZ =================
    const string ClaveTuto = "wingmen_tutorial";
    static readonly string[] Tutorial =
    {
        "Eres el Galán. Camina con WASD hasta el restaurante y siéntate en la mesa de la vela con E.",
        "Te está preguntando algo: contesta con 1-4, dilo en voz alta con el micrófono o escribe lo que quieras con ENTER. ¡Ojo con el tiempo!",
        "Te está contando algo: asiente con ESPACIO (o di \"ajá\", \"qué padre\"...). Si no la escuchas, pierde paciencia.",
        "Momento libre: toma la iniciativa con I, pide la carta con M o escápate al baño con B. Tu equipo te ayuda por el audífono.",
        "¡Te vibró el cel! Mantén TAB para verlo y haz la chamba con las flechas... pero si ella te cacha, baja la paciencia.",
    };
    int tutoPaso = -1; float tutoHasta;

    void RevisarTutorial()
    {
        int visto = PlayerPrefs.GetInt(ClaveTuto, 0);
        int toca = -1;
        if (estado == Estado.Explorando) toca = 0;
        else if (estado == Estado.Cita)
        {
            if (mostrarOpciones) toca = 1;
            else if (ventanaAsentir) toca = 2;
            else if (libre && !iniOcupado && iniMenu == 0 && !Fuera) toca = 3;
            if (alertaActiva) toca = 4;
        }
        if (toca < 0 || (visto & (1 << toca)) != 0) return;
        PlayerPrefs.SetInt(ClaveTuto, visto | (1 << toca)); PlayerPrefs.Save();
        tutoPaso = toca; tutoHasta = Time.time + (toca == 0 ? 12f : 9f);
    }

    public static void ReiniciarTutorial() { PlayerPrefs.DeleteKey(ClaveTuto); PlayerPrefs.DeleteKey("wingmen_roles_vistos"); }

    void PintarTutorial(float W, float H)
    {
        if (tutoPaso < 0 || Time.time > tutoHasta) return;
        float w = 380, alto = Estilo.Alto(Tutorial[tutoPaso], 16, w - 40) + 56;
        var r = new Rect(W - w - 18, 96, w, alto);
        Estilo.Tarjeta(r, Estilo.Mostaza, 8, 5, 2.5f);
        Estilo.Texto(new Rect(r.x + 18, r.y + 8, r.width - 36, 24), $"TUTORIAL  {tutoPaso + 1}/{Tutorial.Length}", 13, Estilo.Vino, TextAnchor.MiddleLeft, true);
        Estilo.Texto(new Rect(r.x + 18, r.y + 34, r.width - 36, alto - 44), Tutorial[tutoPaso], 16, Estilo.Tinta, TextAnchor.UpperLeft, false);
        float f = Mathf.Clamp01((tutoHasta - Time.time) / 9f);
        Estilo.Rect(new Rect(r.x + 10, r.yMax - 8, (r.width - 20) * f, 3), Estilo.Vino, 1);
    }
}
