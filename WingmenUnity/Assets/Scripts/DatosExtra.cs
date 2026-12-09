// Más cosas que preguntan las citas: un repertorio general (rompehielos, juegos de "¿qué prefieres?",
// adivinanzas que ella te pone, preguntas profundas) y preguntas nuevas propias de cada una.
// En cada cita salen unas cuantas al azar, así que ninguna cita es igual a otra.
using System.Collections.Generic;
using System.Linq;
using Random = System.Random;

public static partial class Datos
{
    // Agrega 'cuantas' preguntas generales al azar de esa fase, más las extra del personaje.
    static void Extras(List<Paso> pasos, int fase, int cuantas, char id, Dictionary<string, string> e, Random r)
    {
        foreach (var p in Generales(fase, Personajes[id], e, r).OrderBy(_ => r.Next()).Take(cuantas))
        {
            p.opciones = Barajar(r, p.opciones);
            pasos.Add(p);
        }
        if (PorPersonaje.TryGetValue(id, out var propias))
            foreach (var x in propias.Where(x => x.fase == fase))
                pasos.Add(new Paso { tipo = x.tipo, fase = x.fase, texto = x.texto, pista = x.pista, clave = x.clave,
                                     opciones = x.opciones != null ? Barajar(r, x.opciones) : null });
    }

    static TipoResp Si(bool ok, TipoResp no = TipoResp.Neutral) => ok ? TipoResp.Acertada : no;

    static List<Paso> Generales(int fase, Personaje pj, Dictionary<string, string> e, Random r)
    {
        var l = new List<Paso>();
        string mol = e["molestia"], hob = e["hobby"], masc = e["mascota"], ser = e["series"], mus = e["musica"];

        if (fase == 1)
        {
            l.Add(Pr(1, "Pregunta importante: ¿pizza con piña, sí o no?",
                "No hay respuesta correcta: que se note tu personalidad." + (pj.sarcastica ? " Odia a los tibios." : ""),
                Op("Sí, y sin vergüenza.", TipoResp.Neutral),
                Op("Jamás. Es un crimen contra Italia.", TipoResp.Neutral),
                Op("Con piña, jamón y cátsup. Soy un rebelde.", TipoResp.Graciosa),
                Op("Me da igual, lo que tú quieras.", pj.sarcastica ? TipoResp.Trampa : TipoResp.Neutral)));

            l.Add(Pr(1, "¿Eres de los que llegan temprano o tarde a todo?",
                mol == "la impuntualidad" ? "¡Odia la impuntualidad!" : "Ni le va ni le viene. Hazla reír.",
                Op("Siempre llego antes, odio hacer esperar.", Si(mol == "la impuntualidad")),
                Op("Siempre tarde. Es parte de mi encanto.", mol == "la impuntualidad" ? TipoResp.Trampa : TipoResp.Graciosa),
                Op("Llego justo a tiempo... para el postre.", TipoResp.Graciosa),
                Op("Depende, ¿hay comida?", TipoResp.Neutral)));

            string otra = Otro(r, Valores["comida"], e["comida"], e["odia"]);
            l.Add(Pr(1, "¿Cuál es tu antojo de las 3 de la mañana?",
                $"Le encanta {e["comida"]}.",
                Op($"{Mayus(e["comida"])}, sin pensarlo.", TipoResp.Acertada),
                Op($"{Mayus(otra)}, siempre.", TipoResp.Fallida),
                Op("Cereal con agua. Fue una mala época.", TipoResp.Graciosa),
                Op("A esa hora duermo como bebé.", TipoResp.Neutral)));

            var canciones = new Dictionary<string, string>
            {
                ["rock de los 2000"] = "Mr. Brightside, a todo pulmón", ["reguetón viejito"] = "Gasolina, con todo y coreografía",
                ["jazz"] = "Fly Me to the Moon, bien elegante", ["regional mexicano"] = "El Rey, con grito incluido", ["k-pop"] = "Dynamite, sí me sé el baile",
            };
            l.Add(Pr(1, "Si estuviéramos en un karaoke, ¿qué cantarías?",
                $"Escucha {mus}.",
                Op(canciones[mus] + ".", TipoResp.Acertada),
                Op(canciones[Otro(r, canciones.Keys, mus)] + ".", TipoResp.Fallida),
                Op("El himno nacional. Completo.", TipoResp.Graciosa),
                Op("Ninguna, canto horrible... pero por ti lo intento.", TipoResp.Cursi)));

            bool montana = hob == "escalar" || hob == "correr maratones", playa = e["sueno"] == "aprender a surfear";
            l.Add(Pr(1, "¿Eres más de playa o de montaña?",
                montana ? $"Le gusta {hob}: es de montaña." : playa ? "Quiere aprender a surfear: es de playa." : "No sé, improvisa.",
                Op("Montaña, nada como llegar a la cima.", Si(montana)),
                Op("Playa, con un coco en la mano.", Si(playa)),
                Op("De sillón, la verdad.", TipoResp.Graciosa),
                Op("Donde estés tú.", TipoResp.Cursi)));
        }
        else if (fase == 2)
        {
            l.Add(Pr(2, "Juguemos algo: ¿qué prefieres, poder volar o ser invisible?",
                "Es un juego. Diviértete, pero no seas raro.",
                Op("Volar, para nunca llegar tarde.", Si(mol == "la impuntualidad")),
                Op("Invisible, para robarme papitas del súper.", TipoResp.Graciosa),
                Op("Volar... contigo de copiloto.", TipoResp.Cursi),
                Op("Invisible, para espiar a mi ex.", TipoResp.Trampa)));

            var adiv = new[]
            {
                ("¿Qué tiene dientes pero no muerde?", "El peine.", "Un cocodrilo dormido."),
                ("¿Qué se moja mientras más seca?", "La toalla.", "La lluvia."),
                ("¿Qué tiene cuello pero no cabeza?", "La botella.", "Una jirafa tímida."),
                ("¿Qué sube y nunca baja?", "La edad.", "Un globo."),
            };
            var a = adiv[r.Next(adiv.Length)];
            l.Add(Pr(2, "A ver, a ver, te tengo una adivinanza: " + a.Item1,
                "¡Es " + a.Item2.TrimEnd('.').ToLower() + "!",
                Op(a.Item2, TipoResp.Acertada),
                Op(a.Item3, TipoResp.Fallida),
                Op("Mi suegra. Digo, mi futura suegra. Digo...", TipoResp.Graciosa),
                Op("Me rindo, eres más lista que yo.", TipoResp.Neutral)));

            l.Add(Pr(2, "¿Qué es lo más loco que has hecho en tu vida?",
                "Algo divertido, nada que dé miedo.",
                Op("Me aventé del bungee y grité como niña de cinco años.", TipoResp.Graciosa),
                Op("Me comí 30 tacos en una sentada. Récord de la colonia.", TipoResp.Graciosa),
                Op("Me tatué el nombre de mi ex.", TipoResp.Trampa),
                Op("Venir a una cita a ciegas. Y no me arrepiento.", TipoResp.Cursi)));

            string sueno = EnPrimera(e["sueno"]);
            l.Add(Pr(2, "¿Qué harías si te ganaras la lotería?",
                $"Su sueño es {e["sueno"]}." + (mol == "que presuman dinero" ? " ¡Y odia que presuman dinero!" : ""),
                Op($"Cumplir mi sueño: {sueno}.", TipoResp.Acertada),
                Op("Tres coches, un yate y un tigre.", mol == "que presuman dinero" ? TipoResp.Trampa : TipoResp.Fallida),
                Op("Le pago la casa a mi mamá.", TipoResp.Neutral),
                Op("Nada. Se la donaría a los ajolotes.", TipoResp.Graciosa)));

            l.Add(Pr(2, "¿Crees en el amor a primera vista?",
                pj.cursi.q >= 8 ? "Es cursi: ¡dile que sí!" : pj.sarcastica ? "No es cursi. Sé honesto." : "Mejor sé sincero.",
                Op("Sí. Desde que entraste.", TipoResp.Cursi),
                Op("Creo en el amor a segunda cita.", pj.sarcastica ? TipoResp.Acertada : TipoResp.Graciosa),
                Op("No, el amor se construye.", pj.sarcastica ? TipoResp.Acertada : TipoResp.Neutral),
                Op("Creo en los tacos a primera vista.", TipoResp.Graciosa)));

            l.Add(Pr(2, "¿Qué te da miedo?",
                ser == "terror" ? "Ve series de terror: hazte el valiente." : "Algo sincero o algo chistoso.",
                Op("Nada, veo películas de terror sin pestañear.", Si(ser == "terror")),
                Op("Las arañas. Y los payasos. Y las arañas payaso.", TipoResp.Graciosa),
                Op("Que esta noche termine.", TipoResp.Cursi),
                Op("Comprometerme, la verdad.", TipoResp.Trampa)));

            l.Add(Pr(2, "¿Cuál es tu animal favorito?",
                $"Ella {masc}.",
                Op("Los perros: leales y siempre felices de verte.", Si(masc == "tiene perro" || masc == "quiere un perro", TipoResp.Fallida)),
                Op("Los gatos: independientes, pero cariñosos.", Si(masc == "tiene gato", TipoResp.Fallida)),
                Op("El ajolote. Siempre está sonriendo.", Si(masc == "tiene un ajolote", TipoResp.Fallida)),
                Op("El perezoso. Es mi animal espiritual.", TipoResp.Graciosa)));
        }
        else
        {
            l.Add(Pr(3, "Si esta cita fuera una película, ¿de qué género sería?",
                $"Ve {ser}. ¡Y ni se te ocurra mencionar cámaras!",
                Op("Una comedia romántica, obvio.", Si(ser == "comedias románticas", TipoResp.Cursi)),
                Op("Un documental: dos especies conociéndose.", Si(ser == "documentales", TipoResp.Graciosa)),
                Op("De terror: el mesero no ha traído la cuenta.", Si(ser == "terror", TipoResp.Graciosa)),
                Op("Un reality show, con todo y cámaras escondidas.", TipoResp.Graciosa, 12)));

            var acompanar = new Dictionary<string, string>
            {
                ["escalar"] = "a escalar", ["videojuegos"] = "a una noche de videojuegos", ["cocinar"] = "a una clase de cocina",
                ["karaoke"] = "al karaoke", ["correr maratones"] = "a correr el domingo",
            };
            l.Add(Pr(3, $"Oye... ¿me acompañarías {acompanar[hob]} un día de estos?",
                "¡Di que sí! Es lo que más le gusta.",
                Op("¡Claro! Yo llevo las botanas.", TipoResp.Acertada),
                Op("Uy, eso suena aburridísimo.", TipoResp.Trampa),
                Op("Solo si después vamos por tacos.", TipoResp.Graciosa),
                Op("Mmm, lo pensaré.", TipoResp.Fallida)));

            l.Add(Pr(3, "¿Qué fue lo que más te gustó de esta noche?",
                "Algo sincero.",
                Op("Platicar contigo, la verdad.", TipoResp.Acertada),
                Op("Tu risa.", TipoResp.Cursi),
                Op("El pan de la canasta. Bueno, y tú.", TipoResp.Graciosa),
                Op("Que ya casi se acaba.", TipoResp.Trampa)));

            l.Add(Pr(3, "¿Y tú por qué aceptaste una cita a ciegas?",
                "¡Cuidado! No digas nada del equipo.",
                Op("Mis amigos me convencieron... y qué bueno.", TipoResp.Acertada),
                Op("Porque tengo un equipo secreto que me ayuda. Es broma. ¿O no?", TipoResp.Graciosa, 15),
                Op("Para salir de la rutina.", TipoResp.Neutral),
                Op("Perdí una apuesta.", TipoResp.Trampa)));
        }
        return l;
    }

    static string Mayus(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

    // ================= PREGUNTAS PROPIAS DE CADA CITA =================
    static readonly Dictionary<char, List<Paso>> PorPersonaje = new Dictionary<char, List<Paso>>
    {
        ['V'] = new List<Paso>
        {
            Pr(2, "¿Qué opinas de las fuentes Comic Sans?", "Es diseñadora. Odia Comic Sans.",
                Op("Deberían ser ilegales.", TipoResp.Acertada), Op("Me encantan, son alegres.", TipoResp.Trampa),
                Op("¿Las fuentes de agua?", TipoResp.Graciosa), Op("Nunca lo había pensado.", TipoResp.Neutral)),
            Pr(3, "Dime algo que te guste de mí. Y no me digas \"tus ojos\", que es lo que dicen todos.", "Sarcástica: nada cursi.",
                Op("Que no te ríes de mis chistes por compromiso.", TipoResp.Acertada), Op("Tus ojos.", TipoResp.Trampa),
                Op("Tu sarcasmo. Me da miedo, pero me gusta.", TipoResp.Graciosa), Op("Eres la mujer más hermosa del universo.", TipoResp.Cursi)),
        },
        ['R'] = new List<Paso>
        {
            Pr(2, "¿Sabes cocinar o eres de los que queman el agua?", "Es chef: sé honesto.",
                Op("Lo básico, pero quiero aprender.", TipoResp.Acertada), Op("Cocino mejor que cualquier chef.", TipoResp.Trampa),
                Op("Quemé el agua. Dos veces.", TipoResp.Graciosa), Op("Pido a domicilio.", TipoResp.Neutral)),
            Pr(3, "Si te cocino algo, ¿qué me pides?", "Lo que sea, pero con ganas.",
                Op("Lo que tú más disfrutes cocinar.", TipoResp.Acertada), Op("Una sopa Maruchan, para empezar leve.", TipoResp.Graciosa),
                Op("Algo rápido, no quiero esperar.", TipoResp.Trampa), Op("Lo que sea, me como todo.", TipoResp.Neutral)),
        },
        ['M'] = new List<Paso>
        {
            Pr(2, "¿Has visto algún documental de true crime? Estoy obsesionada.", "Le fascina el true crime.",
                Op("¡Todos! ¿Viste el del caso de las momias?", TipoResp.Acertada), Op("Qué morboso, la verdad.", TipoResp.Trampa),
                Op("No, pero sé esconder un cuerpo. ...De la tele.", TipoResp.Graciosa, 5), Op("Alguno, sí.", TipoResp.Neutral)),
            Pr(3, "Si adoptáramos un perrito juntos, ¿cómo le pondríamos?", "Ama a los animales: síguele el juego.",
                Op("Señor Croquetas.", TipoResp.Graciosa), Op("Uy, no, los perros dan mucha lata.", TipoResp.Trampa),
                Op("Le pones tú, yo lo cargo.", TipoResp.Acertada), Op("Firulais, clásico.", TipoResp.Neutral)),
        },
        ['S'] = new List<Paso>
        {
            Pr(2, "Saqué una carta para ti: la Torre. ¿Sabes qué significa?", "Cree en el tarot. Respétalo.",
                Op("Un cambio fuerte... ¿bueno o malo?", TipoResp.Acertada), Op("Que el tarot es puro cuento.", TipoResp.Trampa),
                Op("¿Que voy a comprar un edificio?", TipoResp.Graciosa), Op("No sé nada de cartas.", TipoResp.Neutral)),
            Pr(3, "¿Crees que nuestros caminos se cruzaron por algo?", "Cree en el destino: dile que sí.",
                Op("Estoy seguro de que sí.", TipoResp.Acertada), Op("Se cruzaron por una app.", TipoResp.Fallida),
                Op("Por algo y por alguien. Bueno, por una app.", TipoResp.Graciosa), Op("El universo conspira, dicen.", TipoResp.Cursi)),
        },
        ['L'] = new List<Paso>
        {
            Pr(2, "¿Me ayudas con una foto para mis historias? ¿Cuál ángulo me queda mejor?", "Es influencer. Apóyala.",
                Op("El de la izquierda, con la luz de la vela.", TipoResp.Acertada), Op("¿Otra foto? Ya, guarda el celular.", TipoResp.Trampa),
                Op("Todos, pero déjame salir de fondo.", TipoResp.Graciosa), Op("No sé de fotos.", TipoResp.Neutral)),
            Pr(3, "¿Puedo subir que salimos? Mis seguidores preguntan.", "Dile que sí... pero que no enfoque la calle.",
                Op("Claro, pero sin etiquetarme en la ubicación.", TipoResp.Acertada), Op("¡No! Nadie puede saber que estoy aquí.", TipoResp.Trampa, 10),
                Op("Si me pones filtro de perrito, sí.", TipoResp.Graciosa), Op("Como quieras.", TipoResp.Neutral)),
        },
        ['D'] = new List<Paso>
        {
            Pr(2, "Debate rápido: ¿el cereal es una sopa?", "Le encanta debatir. ¡Defiende algo!",
                Op("Técnicamente sí: es líquido con cosas. Caso cerrado.", TipoResp.Acertada), Op("Lo que tú digas.", TipoResp.Trampa),
                Op("Objeción, su señoría: el cereal es un estilo de vida.", TipoResp.Graciosa), Op("Nunca lo había pensado.", TipoResp.Neutral)),
            Pr(3, "Si te demandara por robarme el corazón, ¿cómo te defenderías?", "Juégale al abogado.",
                Op("Me declaro culpable y pido cadena perpetua.", TipoResp.Cursi), Op("Fue en defensa propia.", TipoResp.Graciosa),
                Op("Presentaría pruebas: tú también me lo robaste.", TipoResp.Acertada), Op("Ni sé qué es una demanda.", TipoResp.Fallida)),
        },
        ['X'] = new List<Paso>
        {
            Pr(2, "¿Cuál fue tu primer concierto?", "Es punk: nada fresa.",
                Op("Uno de punk en un sótano. Salí sin un zapato.", TipoResp.Acertada), Op("Uno de Timbiriche con mi mamá.", TipoResp.Graciosa),
                Op("Uno de pop en el palco VIP.", TipoResp.Trampa), Op("No voy a conciertos.", TipoResp.Fallida)),
            Pr(3, "¿Te rapaste o te pintaste el pelo alguna vez?", "Le gustan los rebeldes.",
                Op("Una vez me lo pinté verde. Parecía lechuga.", TipoResp.Acertada), Op("Jamás, qué naco.", TipoResp.Trampa),
                Op("Mi mamá no me deja.", TipoResp.Graciosa), Op("No, nunca.", TipoResp.Neutral)),
        },
        ['C'] = new List<Paso>
        {
            Pr(2, "Mis alumnos me hicieron un dibujo hoy. ¿Te gustan los niños?", "Es maestra de kínder.",
                Op("Me encantan, son los más sinceros.", TipoResp.Acertada), Op("Los niños me dan alergia.", TipoResp.Trampa),
                Op("Me llevo bien, tengo la misma edad mental.", TipoResp.Graciosa), Op("Más o menos.", TipoResp.Neutral)),
            Pr(3, "Si fueras mi alumno, ¿qué calificación te pondría hoy?", "Es observadora: sé humilde.",
                Op("Un 8, pero con ganas de sacar 10.", TipoResp.Acertada), Op("Un 10 con estrellita, obvio.", TipoResp.Fallida),
                Op("Una carita feliz y un sello de \"buen trabajo\".", TipoResp.Graciosa), Op("No sé, tú dime.", TipoResp.Neutral)),
        },
        ['P'] = new List<Paso>
        {
            Pr(2, "¿Tamal verde, de rajas o de dulce?", "Es tamalera: tómalo en serio.",
                Op("Verde, con su atole de chocolate.", TipoResp.Acertada), Op("No me gustan los tamales.", TipoResp.Trampa),
                Op("Guajolota: tamal en torta, dieta balanceada.", TipoResp.Graciosa), Op("El que sea.", TipoResp.Neutral)),
            Pr(3, "Yo empecé vendiendo en una bicicleta. ¿Tú qué sueñas construir?", "No presumas: es trabajadora y sencilla.",
                Op("Algo mío, poquito a poquito, como tú.", TipoResp.Acertada), Op("Ya tengo todo: casa, coche, yate.", TipoResp.Trampa),
                Op("Un imperio de quesadillas. Sin queso, para que haya pleito.", TipoResp.Graciosa), Op("Todavía no sé.", TipoResp.Neutral)),
        },
        ['F'] = new List<Paso>
        {
            Pr(2, "¿Qué juego me recomiendas para mi próximo stream?", "Es streamer: habla de juegos.",
                Op("Uno de terror en cooperativo, para gritar juntos.", TipoResp.Acertada), Op("Los videojuegos son para niños.", TipoResp.Trampa),
                Op("Buscaminas en modo experto.", TipoResp.Graciosa), Op("No juego mucho.", TipoResp.Neutral)),
            Pr(3, "Del 1 al 10, ¿qué tan \"GG\" estuvo esta cita?", "Habla en memes. Síguele.",
                Op("GG, sin lag y con buen loot.", TipoResp.Acertada), Op("¿GG? ¿Qué es eso?", TipoResp.Fallida),
                Op("Pido revancha, quiero otra partida.", TipoResp.Cursi), Op("Un 7, faltó el postre.", TipoResp.Graciosa)),
        },
        ['A'] = new List<Paso>
        {
            Pr(2, "Llevo 30 horas despierta. ¿Te molesta si bostezo?", "Está agotada: sé comprensivo.",
                Op("Para nada. Si te duermes, te cuido.", TipoResp.Acertada), Op("Un poco, la verdad.", TipoResp.Trampa),
                Op("Bosteza, yo hago como que no vi.", TipoResp.Graciosa), Op("Está bien.", TipoResp.Neutral)),
            Pr(3, "Hoy llegó un paciente con un control remoto atorado. ¿Adivina dónde?", "Humor negro de doctora: ríete.",
                Op("Prefiero no adivinar... ¿pero sí cambiaba de canal?", TipoResp.Acertada), Op("Qué asco, no me cuentes.", TipoResp.Trampa),
                Op("¿En el corazón? Porque así me dejaste.", TipoResp.Cursi), Op("¿En la tele?", TipoResp.Graciosa)),
        },
        ['G'] = new List<Paso>
        {
            Pr(2, "Si yo fuera un cuadro, ¿cuál sería?", "Es artista y dramática.",
                Op("La noche estrellada: intensa y bonita.", TipoResp.Acertada), Op("Un calendario del Oxxo.", TipoResp.Graciosa),
                Op("No sé nada de arte.", TipoResp.Fallida), Op("La Mona Lisa, por tu sonrisa misteriosa.", TipoResp.Cursi)),
            Pr(3, "Escribí un poema sobre esta noche. Es una sola palabra: \"quizás\". ¿Qué opinas?", "Hazle segunda al drama.",
                Op("Es perfecto. Dice todo y nada.", TipoResp.Acertada), Op("¿Una palabra? Qué flojera.", TipoResp.Trampa),
                Op("Yo tengo uno: \"tacos\".", TipoResp.Graciosa), Op("Está bonito.", TipoResp.Neutral)),
        },
        ['J'] = new List<Paso>
        {
            Pr(2, "Reto: ¿cuántas lagartijas haces ahorita mismo?", "Todo es un reto para ella. ¡Acéptalo!",
                Op("Las que aguante. ¿Me cuentas tú?", TipoResp.Acertada), Op("Ninguna, estoy comiendo.", TipoResp.Fallida),
                Op("Una y media, y la media es emocional.", TipoResp.Graciosa), Op("El ejercicio es para gente aburrida.", TipoResp.Trampa)),
            Pr(3, "¿Mañana vienes a mi clase de las 6 de la mañana?", "¡Dile que sí aunque te duela!",
                Op("Ahí estaré. Con café, pero ahí estaré.", TipoResp.Acertada), Op("¿A las 6? Ni muerto.", TipoResp.Trampa),
                Op("Solo si me cargas en las sentadillas.", TipoResp.Graciosa), Op("A lo mejor.", TipoResp.Neutral)),
        },
        ['K'] = new List<Paso>
        {
            Pr(2, "Noté que el mesero viene muy seguido. ¿Lo conoces?", "¡Sospecha! Hazte el desentendido.",
                Op("Para nada. Será que le caes bien.", TipoResp.Acertada), Op("Eh... sí, es mi primo. Digo, no.", TipoResp.Graciosa, 12),
                Op("Es que le dejé propina por adelantado.", TipoResp.Neutral), Op("¿Qué mesero?", TipoResp.Fallida, 6)),
            Pr(3, "Una última pregunta, y dime la verdad: ¿esto es lo que parece?", "Tranquilo. Sé sincero sin delatarte.",
                Op("Es una cita con alguien que me cae muy bien.", TipoResp.Acertada), Op("¿Qué crees que parece?", TipoResp.Neutral, 5),
                Op("Es un programa de concursos. Es broma.", TipoResp.Graciosa, 12), Op("No sé de qué hablas.", TipoResp.Fallida, 8)),
        },
        ['N'] = new List<Paso>
        {
            Pr(2, "¿Qué canción no puede faltar en una fiesta?", "Es bailarina de cumbia.",
                Op("La cumbia sobre el río, obviamente.", TipoResp.Acertada), Op("Ninguna, odio las fiestas.", TipoResp.Trampa),
                Op("La Macarena. Soy de la vieja escuela.", TipoResp.Graciosa), Op("No sé, la que pongan.", TipoResp.Neutral)),
            Pr(3, "Si te enseño un paso ahorita, ¿lo bailas aquí en el restaurante?", "¡Que no se te note el miedo!",
                Op("Enséñame, que se acabe el mundo.", TipoResp.Acertada), Op("Aquí no, me da pena.", TipoResp.Fallida),
                Op("Solo si el mesero nos acompaña.", TipoResp.Graciosa), Op("Bailar es ridículo.", TipoResp.Trampa)),
        },
    };
}
