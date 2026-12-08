// Datos de la cita: personajes, expediente al azar y preguntas.
// Es la misma lógica que el kit de prueba (kit-prueba.html), pasada a C#.
using System;
using System.Collections.Generic;
using System.Linq;

public enum TipoResp { Acertada, Fallida, Neutral, Graciosa, Trampa, Cursi }
public enum TipoPaso { Pregunta, Platica, Despedida }

public class Opcion
{
    public string texto;
    public TipoResp tipo;
    public int sospecha;      // sospecha extra al elegirla
    public string requiere;   // clave de una plática en la que el Galán tuvo que asentir
}

public class Paso
{
    public TipoPaso tipo;
    public int fase;
    public string texto;
    public List<Opcion> opciones;
    public string clave;   // para pláticas (momentos de atención)
    public string pista;   // lo que el Wingman simulado le dice al Galán
}

public struct Efecto
{
    public int q, p, rf, s, dinero;
}

public class Personaje
{
    public char id;
    public string nombre, descripcion, saludo;
    public int paciencia;
    public float tiempo, sospechaMult;
    public int comodinMult, menuMult;
    public string perfecta, victoria, derrota, descubre, vete;
}

public class ItemMenu
{
    public string nombre;
    public int precio;
    public string tipo; // plato, bebida, postre, flores, violinista
}

public static class Datos
{
    public static readonly Dictionary<char, Personaje> Personajes = new Dictionary<char, Personaje>
    {
        ['V'] = new Personaje
        {
            id = 'V', nombre = "Valeria", paciencia = 70, tiempo = 10, sospechaMult = 1, comodinMult = 1, menuMult = 1,
            descripcion = "28 años, diseñadora. Sarcástica y difícil de impresionar.",
            saludo = "Hola. Tú debes ser mi cita a ciegas. Llegué hace 10 minutos, pero no importa. De verdad.",
            perfecta = "Conozco un lugar de churros que está abierto hasta las 2. ¿Vienes o te da miedo?",
            victoria = "Ok. Te doy mi número. No lo arruines.",
            derrota = "Fue... una noche. Cuídate.",
            descubre = "¿Esa camioneta lleva toda la noche ahí? Wow. Wow.",
            vete = "¿Sabes qué? Me acordé de que dejé la estufa prendida. En otra ciudad.",
        },
        ['R'] = new Personaje
        {
            id = 'R', nombre = "Renata", paciencia = 55, tiempo = 8, sospechaMult = 1, comodinMult = 2, menuMult = 2,
            descripcion = "33 años, chef. Intensa, directa y con prisa.",
            saludo = "Hola, perdón, vengo directo del trabajo. Tengo hambre y poca paciencia. Nada personal.",
            perfecta = "Ya se me quitó el sueño. Vamos por un postre, yo invito el segundo.",
            victoria = "Mándame mensaje. Pero mensaje, no audio de 5 minutos.",
            derrota = "Gracias por la cena. Me voy, mañana entro temprano.",
            descubre = "¿Me trajiste un equipo de producción? ¿En serio?",
            vete = "No tengo tiempo para esto. Buenas noches.",
        },
        ['M'] = new Personaje
        {
            id = 'M', nombre = "Mariana", paciencia = 85, tiempo = 12, sospechaMult = 1.5f, comodinMult = 1, menuMult = 1,
            descripcion = "25 años, veterinaria. Dulce, platicadora y fan del true crime.",
            saludo = "¡Hola! Ay, qué nervios. ¿Sabías que el 40 % de las parejas se conocen así? Me lo acabo de inventar.",
            perfecta = "¡No quiero que se acabe! ¿Vamos por un helado?",
            victoria = "Ay, me la pasé súper bien. ¡Escríbeme cuando llegues!",
            derrota = "Me caíste bien... como amigo. ¿Sí me entiendes?",
            descubre = "Lo sabía. LO SABÍA. Tengo un podcast entero sobre esto.",
            vete = "Perdón, creo que esto no está funcionando. Me voy.",
        },
    };

    static readonly Dictionary<string, string[]> Valores = new Dictionary<string, string[]>
    {
        ["comida"] = new[] { "sushi", "tacos al pastor", "pasta", "comida tailandesa", "mariscos" },
        ["bebida"] = new[] { "vino tinto", "mezcal", "cerveza artesanal", "sin alcohol" },
        ["musica"] = new[] { "rock de los 2000", "reguetón viejito", "jazz", "regional mexicano", "k-pop" },
        ["mascota"] = new[] { "tiene perro", "tiene gato", "es alérgica", "quiere un perro", "tiene un ajolote" },
        ["odia"] = new[] { "cilantro", "mariscos", "picante", "cebolla cruda", "queso azul" },
        ["ex"] = new[] { "músico", "contador", "gamer", "su compañero de trabajo" },
        ["hobby"] = new[] { "escalar", "videojuegos", "cocinar", "karaoke", "correr maratones" },
        ["series"] = new[] { "terror", "anime", "comedias románticas", "documentales", "reality shows" },
        ["molestia"] = new[] { "la impuntualidad", "que mastiquen con la boca abierta", "que hablen de su ex", "que presuman dinero" },
        ["porque"] = new[] { "él era celoso", "él no tenía planes", "él presumía mucho", "él nunca la escuchaba" },
        ["familia"] = new[] { "hija única", "tiene 4 hermanos", "es muy unida a su abuela", "no habla con su hermana" },
        ["sueno"] = new[] { "viajar a Japón", "poner su propio negocio", "tener una casa con jardín", "aprender a surfear" },
    };

    // Platos que contienen lo que ella odia
    static readonly Dictionary<string, string[]> Contiene = new Dictionary<string, string[]>
    {
        ["cilantro"] = new[] { "tacos al pastor", "comida tailandesa" },
        ["mariscos"] = new[] { "mariscos", "sushi" },
        ["picante"] = new[] { "comida tailandesa" },
        ["cebolla cruda"] = new[] { "tacos al pastor" },
        ["queso azul"] = new[] { "pasta" },
    };

    static readonly Dictionary<string, string> BebidaConArticulo = new Dictionary<string, string>
    {
        ["vino tinto"] = "un vino tinto", ["mezcal"] = "un mezcal", ["cerveza artesanal"] = "una cerveza artesanal",
    };

    public static readonly List<ItemMenu> Menu = new List<ItemMenu>
    {
        new ItemMenu { nombre = "sushi", precio = 260, tipo = "plato" },
        new ItemMenu { nombre = "tacos al pastor", precio = 150, tipo = "plato" },
        new ItemMenu { nombre = "pasta", precio = 200, tipo = "plato" },
        new ItemMenu { nombre = "comida tailandesa", precio = 230, tipo = "plato" },
        new ItemMenu { nombre = "mariscos", precio = 280, tipo = "plato" },
        new ItemMenu { nombre = "vino tinto", precio = 350, tipo = "bebida" },
        new ItemMenu { nombre = "mezcal", precio = 150, tipo = "bebida" },
        new ItemMenu { nombre = "cerveza artesanal", precio = 110, tipo = "bebida" },
        new ItemMenu { nombre = "limonada (sin alcohol)", precio = 50, tipo = "bebida" },
        new ItemMenu { nombre = "postre", precio = 120, tipo = "postre" },
        new ItemMenu { nombre = "flores", precio = 100, tipo = "flores" },
        new ItemMenu { nombre = "violinista", precio = 200, tipo = "violinista" },
    };

    static T Elegir<T>(Random r, IList<T> lista) => lista[r.Next(lista.Count)];
    static string Otro(Random r, IEnumerable<string> lista, params string[] evitar) => Elegir(r, lista.Where(x => !evitar.Contains(x)).ToList());
    static List<T> Barajar<T>(Random r, List<T> lista)
    {
        var a = new List<T>(lista);
        for (int i = a.Count - 1; i > 0; i--) { int j = r.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); }
        return a;
    }
    static string EnPrimera(string t) => t.Replace("su propio", "mi propio");
    static Opcion Op(string t, TipoResp tipo, int sospecha = 0, string requiere = null) =>
        new Opcion { texto = t, tipo = tipo, sospecha = sospecha, requiere = requiere };

    public static bool Contiene_(string odia, string plato) => Contiene.TryGetValue(odia, out var l) && l.Contains(plato);

    // ================= EXPEDIENTE =================
    public static Dictionary<string, string> GenerarExpediente(char pj, Random r)
    {
        var e = new Dictionary<string, string>();
        foreach (var kv in Valores) e[kv.Key] = Elegir(r, kv.Value);
        if (pj == 'M') while (e["mascota"] == "es alérgica") e["mascota"] = Elegir(r, Valores["mascota"]);
        while (e["odia"] == e["comida"] || Contiene_(e["odia"], e["comida"])) e["odia"] = Elegir(r, Valores["odia"]);
        return e;
    }

    // ================= PREGUNTAS =================
    public static List<Paso> GenerarPasos(char pj, Dictionary<string, string> e, Random r)
    {
        var pasos = new List<Paso>();
        void P(int fase, string texto, string pista, params Opcion[] ops) =>
            pasos.Add(new Paso { tipo = TipoPaso.Pregunta, fase = fase, texto = texto, pista = pista, opciones = Barajar(r, ops.ToList()) });
        void PL(int fase, string texto, string clave, string pista) =>
            pasos.Add(new Paso { tipo = TipoPaso.Platica, fase = fase, texto = texto, clave = clave, pista = pista });

        // ---------- FASE 1 ----------
        var platosOk = Valores["comida"].Where(c => c != e["comida"] && !Contiene_(e["odia"], c)).ToList();
        P(1, "Me muero de hambre. ¿Tú qué vas a pedir?",
            $"Su comida favorita es {e["comida"]}. Y odia {e["odia"]}.",
            Op($"Se me antoja {e["comida"]}.", TipoResp.Acertada),
            Op($"Algo con {e["odia"]}, me encanta.", TipoResp.Trampa),
            Op($"Creo que {Elegir(r, platosOk)}.", TipoResp.Fallida),
            Op("Lo que pidas tú, pero doble.", TipoResp.Graciosa));

        bool noToma = e["bebida"] == "sin alcohol";
        var alcoholes = new[] { "vino tinto", "mezcal", "cerveza artesanal" };
        string otraBebida = Otro(r, alcoholes, e["bebida"]);
        P(1, "¿Pedimos algo de tomar?",
            noToma ? "No toma alcohol." : $"Le gusta el {e["bebida"]}.",
            noToma ? Op("Yo voy a pedir algo sin alcohol, ¿y tú?", TipoResp.Acertada)
                   : Op($"Yo voy por {BebidaConArticulo[e["bebida"]]}, ¿te late?", TipoResp.Acertada),
            Op($"Yo voy por {BebidaConArticulo[otraBebida]}, ¿te late?", TipoResp.Fallida),
            Op("Un vaso de leche tibia, por favor.", TipoResp.Graciosa),
            Op("¡Shots para todos! Hoy invito yo... bueno, tú.", TipoResp.Trampa));

        P(1, "Bueno, ¿y qué música escuchas?",
            $"Escucha {e["musica"]}." + (pj == 'V' ? " Odia a la gente sin personalidad." : ""),
            Op($"Últimamente mucho {e["musica"]}.", TipoResp.Acertada),
            Op($"Puro {Otro(r, Valores["musica"], e["musica"])}, sin pena.", TipoResp.Fallida),
            Op("Lo que esté de moda, no me complico.", pj == 'V' ? TipoResp.Trampa : TipoResp.Neutral),
            Op("Solo escucho el sonido de mi propio éxito.", TipoResp.Graciosa));

        string m = e["mascota"];
        TipoResp Masc(bool ok) => ok ? TipoResp.Acertada : TipoResp.Fallida;
        P(1, "¿Te gustan los animales?",
            $"Ella {m}." + (pj == 'M' ? " ¡Es veterinaria!" : ""),
            Op("Soy más de perros, la verdad.", Masc(m == "tiene perro" || m == "quiere un perro")),
            Op("Soy de gatos, sin duda.", Masc(m == "tiene gato")),
            Op("Mi sueño es tener un ajolote.", Masc(m == "tiene un ajolote")),
            Op("Los animales están bien... pero lejos.", m == "es alérgica" ? TipoResp.Acertada : (pj == 'M' ? TipoResp.Trampa : TipoResp.Fallida)));

        // ---------- FASE 2 ----------
        string exFrase = e["ex"] == "su compañero de trabajo" ? "mi compañero de trabajo" : e["ex"];
        PL(2, $"Mi ex era {exFrase}... y la verdad terminamos porque {e["porque"].Replace("él ", "")}. Ya lo superé, eh. Bueno, más o menos.",
            "ex", "¡Ojo! Acuérdate de eso, seguro lo pregunta después.");

        var hobby = new Dictionary<string, string>
        {
            ["escalar"] = "escalar", ["videojuegos"] = "jugar videojuegos", ["cocinar"] = "cocinar",
            ["karaoke"] = "ir al karaoke", ["correr maratones"] = "correr, quiero hacer un maratón",
        };
        P(2, "¿Y qué haces los fines de semana?",
            $"Su hobby: {e["hobby"]}.",
            Op($"Me ha dado por {hobby[e["hobby"]]}.", TipoResp.Acertada),
            Op($"Me ha dado por {hobby[Otro(r, Valores["hobby"], e["hobby"])]}.", TipoResp.Fallida),
            Op("Descansar, la semana me mata.", TipoResp.Neutral),
            Op("Ver videos de gente lavando alfombras. Es mi paz.", TipoResp.Graciosa));

        var serie = new Dictionary<string, string>
        {
            ["terror"] = "una serie de terror", ["anime"] = "un anime", ["comedias románticas"] = "una comedia romántica",
            ["documentales"] = "un documental", ["reality shows"] = "un reality show",
        };
        P(2, "¿Qué estás viendo ahorita?",
            $"Ve {e["series"]}.",
            Op($"Estoy viendo {serie[e["series"]]}, me tiene enganchado.", TipoResp.Acertada),
            Op($"Estoy viendo {serie[Otro(r, Valores["series"], e["series"])]}, me tiene enganchado.", TipoResp.Fallida),
            Op("Nada, casi no veo tele.", TipoResp.Neutral),
            Op("Las noticias. Bueno, los memes de las noticias.", TipoResp.Graciosa));

        var familiaPlatica = new Dictionary<string, string>
        {
            ["hija única"] = "Yo soy hija única, así que me encanta estar sola... a veces.",
            ["tiene 4 hermanos"] = "Somos cinco hermanos. En mi casa nunca, nunca hay silencio.",
            ["es muy unida a su abuela"] = "Mi abuela es mi persona favorita en el mundo. Hablo con ella diario.",
            ["no habla con su hermana"] = "No hablo con mi hermana desde hace dos años... es complicado.",
        };
        PL(2, familiaPlatica[e["familia"]], "familia", "Esto de su familia es importante, ponle atención.");

        string mol = e["molestia"];
        P(2, "Cuéntame algo de ti que casi nadie sepa.",
            $"Cuidado: le choca {mol}.",
            Op("Siempre llego 10 minutos antes a todo. Odio la impuntualidad.", mol == "la impuntualidad" ? TipoResp.Acertada : TipoResp.Neutral),
            Op("Acabo de comprarme un carro nuevo, por cierto. Del año.", mol == "que presuman dinero" ? TipoResp.Trampa : TipoResp.Fallida),
            Op("Mi ex decía que soy muy intenso, pero no sé.", mol == "que hablen de su ex" ? TipoResp.Trampa : TipoResp.Fallida),
            Op("Puedo comerme una hamburguesa en 3 mordidas. *ñam ñam*", mol == "que mastiquen con la boca abierta" ? TipoResp.Trampa : TipoResp.Graciosa));

        P(2, "¿Y tú todavía hablas con tu ex?",
            "¡Ni se te ocurra hablar mal de tu ex!",
            Op("No, quedamos bien, pero cada quien por su lado.", TipoResp.Acertada),
            Op("Uff, déjame contarte todo lo que me hizo...", TipoResp.Trampa),
            Op("¿Cuál de todas?", TipoResp.Trampa),
            Op("Solo para devolverle su ajolote.", TipoResp.Graciosa));

        if (pj == 'V')
        {
            P(2, "Ay, qué bueno que me trajiste a un lugar tan... tranquilo. Me encanta el olor a fritura.",
                "¡Es sarcasmo! Síguele el juego.",
                Op("Sí, pedí que le pusieran extra fritura solo para ti.", TipoResp.Acertada),
                Op("¿En serio te gusta? ¡Qué bueno!", TipoResp.Trampa),
                Op("Perdón, ¿nos cambiamos de lugar?", TipoResp.Neutral),
                Op("Es mi perfume, de hecho.", TipoResp.Graciosa));
        }
        else if (pj == 'R')
        {
            P(2, "Pregunta seria: ¿sabes cocinar?",
                "Es chef. No le presumas, pídele que te enseñe.",
                Op("Poquito, pero me encantaría que me enseñaras.", TipoResp.Acertada),
                Op("Sí, soy mejor que cualquier chef. Sin ofender.", TipoResp.Trampa),
                Op("Hago unos huevos estrellados legendarios.", TipoResp.Graciosa),
                Op("No, para eso existen las apps.", TipoResp.Fallida));
        }
        else
        {
            PL(2, "...y por eso desde que se murió mi abuelita no he vuelto a hacer pan de muerto. Era nuestra tradición.",
                "abuelita", "Lo de su abuelita es importante, no lo olvides.");
            P(2, "Si desapareciera alguien en este restaurante, ¿quién crees que fue?",
                "Ama el true crime. ¡Pero no te pongas nervioso!",
                Op("Yo te ayudaría a resolver el caso. Tú de detective, yo de asistente.", TipoResp.Acertada),
                Op("El mesero. Definitivamente el mesero.", TipoResp.Graciosa),
                Op("Qué pregunta tan rara...", TipoResp.Fallida),
                Op("Nadie, aquí todo es normal, no hay nadie raro, nadie nos está viendo.", TipoResp.Trampa, 15));
        }

        P(2, "¿Y qué buscas tú en una relación?",
            pj == 'M' ? "Le encantan las cursilerías." : "Sé tú mismo. Nada de cursilerías.",
            Op("Alguien con quien pueda ser yo mismo.", TipoResp.Acertada),
            Op("Alguien que me haga de comer y no pregunte mucho.", TipoResp.Trampa),
            Op("Encontrar a mi alma gemela... y creo que ya la vi.", TipoResp.Cursi),
            Op("Alguien que tenga Netflix, el mío lo comparto con mi ex.", mol == "que hablen de su ex" ? TipoResp.Trampa : TipoResp.Graciosa));

        PL(2, $"¿Sabes qué? Mi sueño siempre ha sido {EnPrimera(e["sueno"])}. Algún día.", "sueno", "Anota eso de su sueño.");

        // ---------- FASE 3 ----------
        // Para los datos difíciles el Wingman no alcanzó a oír: hay que acordarse.
        var relacion = new Dictionary<string, string>
        {
            ["él era celoso"] = "Doy mucho espacio. Confío en la gente.",
            ["él no tenía planes"] = "Me gusta tener planes a futuro, la verdad.",
            ["él presumía mucho"] = "Soy de detalles sencillos, no me gusta presumir.",
            ["él nunca la escuchaba"] = "Soy mejor escuchando que hablando.",
        };
        P(3, "¿Y tú qué tal eres de pareja?",
            "¿Qué contó de su ex? Yo no alcancé a oír. ¡Dile lo contrario de lo que hacía él!",
            relacion.Select(kv => Op(kv.Value, kv.Key == e["porque"] ? TipoResp.Acertada : TipoResp.Neutral)).ToArray());

        var familiaResp = new Dictionary<string, string>
        {
            ["hija única"] = "No, soy hijo único también. Nos entendemos.",
            ["tiene 4 hermanos"] = "¡Sí! Me encantan las familias grandes.",
            ["es muy unida a su abuela"] = "Más o menos, pero mi abuela es lo máximo.",
            ["no habla con su hermana"] = "Mi familia es complicada, como todas, ¿no?",
        };
        P(3, "¿Tú eres de familia grande?",
            "Algo contó de su familia... ¿te acuerdas?",
            familiaResp.Select(kv => Op(kv.Value, kv.Key == e["familia"] ? TipoResp.Acertada : TipoResp.Fallida)).ToArray());

        P(3, "Oye, ¿y tú qué sueño tienes?",
            "¿Cuál era su sueño? Dile que es el tuyo también.",
            Op($"Siempre he querido {EnPrimera(e["sueno"])}.", TipoResp.Acertada),
            Op($"Siempre he querido {EnPrimera(Otro(r, Valores["sueno"], e["sueno"]))}.", TipoResp.Fallida),
            Op("Mi sueño ya se está cumpliendo esta noche.", TipoResp.Cursi),
            Op("Ganarle a mi primo en FIFA. Algún día.", TipoResp.Graciosa));

        if (pj == 'V')
        {
            P(3, "Wow, ¿hasta ahorita no has visto tu celular? Voy a llamar a la prensa.",
                "Otra vez sarcasmo.",
                Op("Ya avisé a los periódicos, salgo mañana en primera plana.", TipoResp.Acertada),
                Op("Sí, es que para mí es muy importante estar presente.", TipoResp.Trampa),
                Op("Jaja, perdón.", TipoResp.Neutral),
                Op("Lo dejé en la camioneta. Digo, en mi casa. En mi casa.", TipoResp.Graciosa, 10));
        }
        else if (pj == 'R')
        {
            P(3, "*Se cae una copa en otra mesa.* Uy. Ese mesero no dura ni la semana en mi cocina.",
                "Pregúntale de su trabajo, le encanta.",
                Op("¿Eres de las jefas que gritan o de las que dan miedo en silencio?", TipoResp.Acertada),
                Op("Pobre, a cualquiera le pasa.", TipoResp.Neutral),
                Op("Fui yo, le metí el pie.", TipoResp.Graciosa, 5),
                Op("Deberías ir a ayudarle, ¿no?", TipoResp.Trampa));
        }
        else
        {
            P(3, "¿Te acuerdas de lo que te conté de mi abuelita?",
                "¿Qué te contó de su abuelita?",
                Op("Claro. Si quieres, un día hacemos pan juntos.", TipoResp.Acertada, 0, "abuelita"),
                Op("¿Tu abuelita la que hacía tamales?", TipoResp.Trampa),
                Op("Sí, sí, claro.", TipoResp.Neutral),
                Op("Que era bien buena para el dominó, ¿no?", TipoResp.Fallida));
        }

        pasos.Add(new Paso { tipo = TipoPaso.Despedida, fase = 3 });
        return pasos;
    }

    // ================= EFECTOS =================
    public static Efecto EfectoBase(TipoResp t, char pj)
    {
        switch (t)
        {
            case TipoResp.Acertada: return new Efecto { q = 10, p = 5 };
            case TipoResp.Fallida: return new Efecto { p = -3 };
            case TipoResp.Neutral: return new Efecto { q = 2 };
            case TipoResp.Graciosa: return pj == 'V' ? new Efecto { q = 12, p = 3 } : new Efecto { q = 6, p = 3 };
            case TipoResp.Trampa: return new Efecto { q = -5, rf = 1 };
            case TipoResp.Cursi: return pj == 'M' ? new Efecto { q = 10, p = 5 } : pj == 'V' ? new Efecto { p = -5 } : new Efecto { q = 2 };
        }
        return new Efecto();
    }

    public static Efecto EfectoMenu(ItemMenu it, Personaje pj, Dictionary<string, string> e)
    {
        int mult = pj.menuMult;
        switch (it.tipo)
        {
            case "plato":
                if (it.nombre == e["comida"]) return new Efecto { q = 8 * mult };
                if (Contiene_(e["odia"], it.nombre)) return new Efecto { rf = 1, p = pj.id == 'R' ? -5 : 0 };
                return new Efecto();
            case "bebida":
                bool noToma = e["bebida"] == "sin alcohol";
                if (noToma && it.nombre.StartsWith("limonada")) return new Efecto { q = 8 * mult };
                if (noToma) return new Efecto { p = -5 * mult };
                if (it.nombre == e["bebida"]) return new Efecto { q = 8 * mult };
                return new Efecto();
            case "postre": return new Efecto { q = 3 * mult };
            case "flores": return pj.id == 'M' ? new Efecto { q = 8 } : pj.id == 'V' ? new Efecto { p = -3 } : new Efecto { q = 3 };
            case "violinista": return pj.id == 'M' ? new Efecto { q = 12 } : pj.id == 'V' ? new Efecto { q = -3, p = -5 } : new Efecto { p = -5 };
        }
        return new Efecto();
    }

    public static string Reaccion(TipoResp t, char pj, Random r)
    {
        string[] l;
        switch (t)
        {
            case TipoResp.Acertada: l = new[] { "¡No manches, yo también!", "Ok, me caes bien.", "¡Exacto! Por fin alguien que entiende." }; break;
            case TipoResp.Fallida: l = new[] { "Ah... ok.", "Mmm, yo no tanto.", "Bueno... cada quien." }; break;
            case TipoResp.Neutral: l = new[] { "Ajá.", "Mmm, ok.", "Ya veo." }; break;
            case TipoResp.Graciosa: l = pj == 'V' ? new[] { "Jajaja, ok, eso sí me dio risa.", "Eres raro. Me gusta." } : new[] { "¡Jajaja! ¿Qué?", "Ay, no, jajaja." }; break;
            case TipoResp.Trampa: l = new[] { "...ok.", "Wow. Ok.", "Eso fue... interesante. Y no en el buen sentido." }; break;
            default: l = pj == 'M' ? new[] { "¡Aaay, qué lindo!" } : pj == 'V' ? new[] { "Ugh. No." } : new[] { "Je. Ok." }; break;
        }
        return Elegir(r, l);
    }
}
