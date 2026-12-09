// Datos de la cita: personajes, expediente al azar y preguntas.
// Es la misma lógica que el kit de prueba (kit-prueba.html), pasada a C#.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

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
    public int paciencia = 70;
    public float tiempo = 10, sospechaMult = 1;
    public int comodinMult = 1, menuMult = 1;
    public string perfecta, victoria, derrota, descubre, vete;

    // Cómo se ve y cómo suena
    public Look look;
    public int rostro = -1;          // detalles dibujados en la cara (0 delineado, 1 curita, 2 lentes)
    public float tono = 1f;

    // Gustos: cómo le caen los chistes, las cursilerías y lo que pidas del menú
    public int humor = 6;
    public Efecto cursi = new Efecto { q = 2 };
    public Efecto flores = new Efecto { q = 3 };
    public Efecto violinista = new Efecto { p = -5 };
    public bool sarcastica;          // "lo que esté de moda" le choca
    public bool amaAnimales;         // nunca es alérgica y odia a quien no quiere a los animales
    public bool mamaIgual;           // contestarle a tu mamá no le da ternura

    // Preguntas y pláticas que solo hace ella (fase 2 o 3)
    public List<Paso> especiales = new List<Paso>();
}

public class ItemMenu
{
    public string nombre;
    public int precio;
    public string tipo; // plato, bebida, postre, flores, violinista
}

public static partial class Datos
{
    public static readonly Dictionary<char, Personaje> Personajes = CrearPersonajes();

    // El orden en la pantalla de elegir cita
    public static readonly char[] Orden = { 'V', 'R', 'M', 'S', 'L', 'D', 'X', 'C', 'P', 'F', 'A', 'G', 'J', 'K', 'N', 'E', 'T', 'Y' };

    static Paso Pr(int fase, string texto, string pista, params Opcion[] ops) =>
        new Paso { tipo = TipoPaso.Pregunta, fase = fase, texto = texto, pista = pista, opciones = ops.ToList() };
    static Paso Pl(int fase, string texto, string clave, string pista) =>
        new Paso { tipo = TipoPaso.Platica, fase = fase, texto = texto, clave = clave, pista = pista };
    static Color Col(float r, float g, float b) => new Color(r, g, b);
    static Color Piel(int i) => Munecos.TonosPiel[i];

    static Dictionary<char, Personaje> CrearPersonajes()
    {
        var l = new List<Personaje>
        {
            new Personaje
            {
                id = 'V', nombre = "Valeria", paciencia = 70, tiempo = 10,
                descripcion = "28 años, diseñadora. Sarcástica y difícil de impresionar.",
                saludo = "Hola. Tú debes ser mi cita a ciegas. Llegué hace 10 minutos, pero no importa. De verdad.",
                perfecta = "Conozco un lugar de churros que está abierto hasta las 2. ¿Vienes o te da miedo?",
                victoria = "Ok. Te doy mi número. No lo arruines.",
                derrota = "Fue... una noche. Cuídate.",
                descubre = "¿Esa camioneta lleva toda la noche ahí? Wow. Wow.",
                vete = "¿Sabes qué? Me acordé de que dejé la estufa prendida. En otra ciudad.",
                look = new Look { piel = Piel(0), ropa = Col(0.7f, 0.07f, 0.22f), ropa2 = Col(0.2f, 0.05f, 0.1f), pelo = Col(0.07f, 0.05f, 0.08f),
                                  prenda = Prenda.Vestido, peinado = Peinado.Bob, accesorios = Accesorio.Arracadas, cara = "", alto = 1.06f, ancho = 0.86f },
                rostro = 0, humor = 12, cursi = new Efecto { p = -5 }, flores = new Efecto { p = -3 }, violinista = new Efecto { q = -3, p = -5 },
                sarcastica = true, mamaIgual = true,
                especiales =
                {
                    Pr(2, "Ay, qué bueno que me trajiste a un lugar tan... tranquilo. Me encanta el olor a fritura.",
                        "¡Es sarcasmo! Síguele el juego.",
                        Op("Sí, pedí que le pusieran extra fritura solo para ti.", TipoResp.Acertada),
                        Op("¿En serio te gusta? ¡Qué bueno!", TipoResp.Trampa),
                        Op("Perdón, ¿nos cambiamos de lugar?", TipoResp.Neutral),
                        Op("Es mi perfume, de hecho.", TipoResp.Graciosa)),
                    Pr(3, "Wow, ¿hasta ahorita no has visto tu celular? Voy a llamar a la prensa.",
                        "Otra vez sarcasmo.",
                        Op("Ya avisé a los periódicos, salgo mañana en primera plana.", TipoResp.Acertada),
                        Op("Sí, es que para mí es muy importante estar presente.", TipoResp.Trampa),
                        Op("Jaja, perdón.", TipoResp.Neutral),
                        Op("Lo dejé en la camioneta. Digo, en mi casa. En mi casa.", TipoResp.Graciosa, 10)),
                },
            },
            new Personaje
            {
                id = 'R', nombre = "Renata", paciencia = 55, tiempo = 8, comodinMult = 2, menuMult = 2,
                descripcion = "33 años, chef. Intensa, directa y con prisa.",
                saludo = "Hola, perdón, vengo directo del trabajo. Tengo hambre y poca paciencia. Nada personal.",
                perfecta = "Ya se me quitó el sueño. Vamos por un postre, yo invito el segundo.",
                victoria = "Mándame mensaje. Pero mensaje, no audio de 5 minutos.",
                derrota = "Gracias por la cena. Me voy, mañana entro temprano.",
                descubre = "¿Me trajiste un equipo de producción? ¿En serio?",
                vete = "No tengo tiempo para esto. Buenas noches.",
                look = new Look { piel = Piel(1), ropa = Col(0.96f, 0.96f, 0.98f), ropa2 = Col(0.2f, 0.2f, 0.25f), pelo = Col(0.22f, 0.11f, 0.06f),
                                  prenda = Prenda.Filipina, peinado = Peinado.ChongoLapiz, cara = "", alto = 0.9f, ancho = 1.25f },
                rostro = 1, tono = 0.85f,
                especiales =
                {
                    Pr(2, "Pregunta seria: ¿sabes cocinar?",
                        "Es chef. No le presumas, pídele que te enseñe.",
                        Op("Poquito, pero me encantaría que me enseñaras.", TipoResp.Acertada),
                        Op("Sí, soy mejor que cualquier chef. Sin ofender.", TipoResp.Trampa),
                        Op("Hago unos huevos estrellados legendarios.", TipoResp.Graciosa),
                        Op("No, para eso existen las apps.", TipoResp.Fallida)),
                    Pr(3, "*Se cae una copa en otra mesa.* Uy. Ese mesero no dura ni la semana en mi cocina.",
                        "Pregúntale de su trabajo, le encanta.",
                        Op("¿Eres de las jefas que gritan o de las que dan miedo en silencio?", TipoResp.Acertada),
                        Op("Pobre, a cualquiera le pasa.", TipoResp.Neutral),
                        Op("Fui yo, le metí el pie.", TipoResp.Graciosa, 5),
                        Op("Deberías ir a ayudarle, ¿no?", TipoResp.Trampa)),
                },
            },
            new Personaje
            {
                id = 'M', nombre = "Mariana", paciencia = 85, tiempo = 12, sospechaMult = 1.5f,
                descripcion = "25 años, veterinaria. Dulce, platicadora y fan del true crime.",
                saludo = "¡Hola! Ay, qué nervios. ¿Sabías que el 40 % de las parejas se conocen así? Me lo acabo de inventar.",
                perfecta = "¡No quiero que se acabe! ¿Vamos por un helado?",
                victoria = "Ay, me la pasé súper bien. ¡Escríbeme cuando llegues!",
                derrota = "Me caíste bien... como amigo. ¿Sí me entiendes?",
                descubre = "Lo sabía. LO SABÍA. Tengo un podcast entero sobre esto.",
                vete = "Perdón, creo que esto no está funcionando. Me voy.",
                look = new Look { piel = Piel(4), ropa = Col(1f, 0.6f, 0.75f), ropa2 = Col(0.25f, 0.42f, 0.78f), pelo = Col(0.55f, 0.32f, 0.16f),
                                  prenda = Prenda.Overol, peinado = Peinado.Coletas, accesorios = Accesorio.OrejasGato, cara = "" },
                rostro = 2, tono = 1.25f, cursi = new Efecto { q = 10, p = 5 }, flores = new Efecto { q = 8 }, violinista = new Efecto { q = 12 },
                amaAnimales = true,
                especiales =
                {
                    Pl(2, "...y por eso desde que se murió mi abuelita no he vuelto a hacer pan de muerto. Era nuestra tradición.",
                        "abuelita", "Lo de su abuelita es importante, no lo olvides."),
                    Pr(2, "Si desapareciera alguien en este restaurante, ¿quién crees que fue?",
                        "Ama el true crime. ¡Pero no te pongas nervioso!",
                        Op("Yo te ayudaría a resolver el caso. Tú de detective, yo de asistente.", TipoResp.Acertada),
                        Op("El mesero. Definitivamente el mesero.", TipoResp.Graciosa),
                        Op("Qué pregunta tan rara...", TipoResp.Fallida),
                        Op("Nadie, aquí todo es normal, no hay nadie raro, nadie nos está viendo.", TipoResp.Trampa, 15)),
                    Pr(3, "¿Te acuerdas de lo que te conté de mi abuelita?",
                        "¿Qué te contó de su abuelita?",
                        Op("Claro. Si quieres, un día hacemos pan juntos.", TipoResp.Acertada, 0, "abuelita"),
                        Op("¿Tu abuelita la que hacía tamales?", TipoResp.Trampa),
                        Op("Sí, sí, claro.", TipoResp.Neutral),
                        Op("Que era bien buena para el dominó, ¿no?", TipoResp.Fallida)),
                },
            },
            new Personaje
            {
                id = 'S', nombre = "Sofía", paciencia = 80, tiempo = 11,
                descripcion = "30 años, tarotista. Mística, cree en las señales y en tu signo.",
                saludo = "Hola. Antes de que digas nada: Mercurio está retrógrado, así que si me caes mal no es tu culpa.",
                perfecta = "Las cartas dijeron que la noche no se acababa aquí. ¿Caminamos?",
                victoria = "Te doy mi número. Lo vi venir, obvio.",
                derrota = "No era nuestro momento. Las estrellas no se equivocan.",
                descubre = "Sabía que sentía una energía rara... ¡era una camioneta entera!",
                vete = "Mi péndulo dice que me vaya. Y le hago caso a mi péndulo.",
                look = new Look { piel = Piel(1), ropa = Col(0.25f, 0.18f, 0.55f), ropa2 = Col(0.12f, 0.1f, 0.3f), pelo = Col(0.45f, 0.2f, 0.6f),
                                  prenda = Prenda.Vestido, peinado = Peinado.Largo, accesorios = Accesorio.Arracadas | Accesorio.Collar, cara = "" },
                tono = 1.1f, cursi = new Efecto { q = 8, p = 3 }, flores = new Efecto { q = 6 }, violinista = new Efecto { q = 5 },
                especiales =
                {
                    Pr(2, "¿De qué signo eres?",
                        "Es tarotista. Dile un signo compatible con el suyo: ¡Leo!",
                        Op("Leo, obvio.", TipoResp.Acertada),
                        Op("No creo en eso, es puro cuento.", TipoResp.Trampa),
                        Op("Del signo de pesos.", TipoResp.Graciosa),
                        Op("Ni idea, ¿cuál te gusta?", TipoResp.Neutral)),
                    Pr(3, "Saqué una carta para nosotros: la Torre. ¿Qué crees que signifique?",
                        "La Torre es un cambio. Dale la vuelta bonita.",
                        Op("Que algo nuevo está empezando.", TipoResp.Acertada),
                        Op("Que me vas a cobrar la lectura.", TipoResp.Graciosa),
                        Op("Que nos va a caer el techo encima.", TipoResp.Fallida),
                        Op("Que esto ya estaba escrito, mi amor.", TipoResp.Cursi)),
                },
            },
            new Personaje
            {
                id = 'L', nombre = "Lupita", paciencia = 65, tiempo = 9, sospechaMult = 1.3f,
                descripcion = "26 años, influencer de comida. Graba todo, hasta esta cita.",
                saludo = "¡Hola, hola! Perdón, estoy en vivo. Saluda a los seguidores. ¡Más fuerte!",
                perfecta = "Esto fue contenido de oro. ¿Hacemos la parte dos en una taquería?",
                victoria = "Te sigo de regreso. Eso es más que un número, ¿eh?",
                derrota = "Gracias, pero los comentarios votaron que no. Sorry.",
                descubre = "¡¿Hay una cámara escondida en la planta?! ¡Me robaron el contenido!",
                vete = "Ok, esto no está pegando. Corto la transmisión y me voy.",
                look = new Look { piel = Piel(4), ropa = Col(1f, 0.4f, 0.75f), ropa2 = Col(0.95f, 0.85f, 0.95f), pelo = Col(0.9f, 0.75f, 0.35f),
                                  prenda = Prenda.Blusa, peinado = Peinado.Coletas, accesorios = Accesorio.Mono, cara = "" },
                tono = 1.3f, humor = 8, flores = new Efecto { q = 2 }, violinista = new Efecto { q = 10 },
                especiales =
                {
                    Pr(2, "¿Te molesta si grabo un video de la comida?",
                        "Vive de sus videos. Apóyala.",
                        Op("¡Claro! ¿Quieres que te sostenga el celular?", TipoResp.Acertada),
                        Op("¿Neta vas a grabar todo?", TipoResp.Trampa),
                        Op("Solo si salgo de mi lado bueno.", TipoResp.Graciosa),
                        Op("Mientras no me etiquetes...", TipoResp.Neutral)),
                    Pr(3, "Mis seguidores votaron: ¿quién paga la cuenta?",
                        "Es contenido. Sé caballero, pero con humor.",
                        Op("Pago yo, y que lo sepan tus 200 mil seguidores.", TipoResp.Acertada),
                        Op("A la mitad, somos modernos.", TipoResp.Neutral),
                        Op("Que pague el que tenga más seguidores.", TipoResp.Fallida),
                        Op("¿Tus seguidores también vienen a lavar los platos?", TipoResp.Graciosa)),
                },
            },
            new Personaje
            {
                id = 'D', nombre = "Daniela", paciencia = 60, tiempo = 8, comodinMult = 2,
                descripcion = "31 años, abogada. Competitiva: todo lo convierte en un debate.",
                saludo = "Buenas noches. Llegaste un minuto tarde, pero no voy a presentar cargos. Todavía.",
                perfecta = "Caso cerrado: me caes bien. ¿Un café para el alegato final?",
                victoria = "Aquí está mi número. Esto no es un contrato. Aún.",
                derrota = "No hay pruebas suficientes. Se levanta la sesión.",
                descubre = "Esto es una operación encubierta. Tengo testigos. Y abogado: yo.",
                vete = "No tengo nada más que agregar. Buenas noches.",
                look = new Look { piel = Piel(1), ropa = Col(0.45f, 0.45f, 0.5f), ropa2 = Col(0.2f, 0.2f, 0.24f), pelo = Col(0.35f, 0.18f, 0.08f),
                                  prenda = Prenda.Saco, peinado = Peinado.Bob, accesorios = Accesorio.Lentes, cara = "" },
                tono = 0.95f, humor = 5, cursi = new Efecto { p = -3 }, flores = new Efecto { q = 2 }, violinista = new Efecto { p = -5 },
                especiales =
                {
                    Pr(2, "Te reto: dame un argumento para quedarme al postre.",
                        "Le encanta debatir. Dale un argumento sólido.",
                        Op("Uno: hay pastel de tres leches. Dos: yo. Tres: el pastel.", TipoResp.Acertada),
                        Op("Porque sí.", TipoResp.Trampa),
                        Op("Objeción, su señoría: la pregunta es tendenciosa.", TipoResp.Graciosa),
                        Op("Si te quieres ir, te entiendo.", TipoResp.Fallida)),
                    Pr(3, "Honestamente, ¿qué opinas de mí hasta ahorita?",
                        "Odia los rodeos. Sé directo.",
                        Op("Que eres brillante y un poco aterradora. Me gusta.", TipoResp.Acertada),
                        Op("Que eres muy linda.", TipoResp.Neutral),
                        Op("Que deberías relajarte un poquito.", TipoResp.Trampa),
                        Op("Que me ganarías un juicio y una carrera.", TipoResp.Graciosa)),
                },
            },
            new Personaje
            {
                id = 'X', nombre = "Ximena", paciencia = 60, tiempo = 9,
                descripcion = "24 años, baterista de una banda de punk. Odia todo lo fresa.",
                saludo = "Qué onda. Si esto se pone cursi, me voy por la ventana. Es en serio.",
                perfecta = "Mi banda toca en un bar en media hora. Vienes, ¿verdad? No era pregunta.",
                victoria = "Va, pásame tu número. Pero no me mandes stickers.",
                derrota = "Nah. No hubo química, carnal.",
                descubre = "¿Esto es un reality? ¿Esa camioneta es de la tele? Me voy.",
                vete = "Ya me aburrí. Bye.",
                look = new Look { piel = Piel(0), ropa = Col(0.12f, 0.12f, 0.14f), ropa2 = Col(0.3f, 0.3f, 0.36f), pelo = Col(1f, 0.35f, 0.6f),
                                  prenda = Prenda.Chamarra, peinado = Peinado.Mohicano, accesorios = Accesorio.Arracadas, cara = "" },
                tono = 0.9f, humor = 10, cursi = new Efecto { p = -5 }, flores = new Efecto { p = -3 }, violinista = new Efecto { q = -3, p = -5 },
                sarcastica = true, mamaIgual = true,
                especiales =
                {
                    Pr(2, "¿Alguna vez has salido de un concierto con un ojo morado?",
                        "Es baterista punk. Nada de fresa.",
                        Op("Dos veces. Y volvería.", TipoResp.Acertada),
                        Op("Uy no, a mí me gusta la música tranquila.", TipoResp.Fallida),
                        Op("Me regañó mi mamá por ir a uno. ¿Cuenta?", TipoResp.Graciosa),
                        Op("Eso suena peligroso, ¿no?", TipoResp.Trampa)),
                    Pr(3, "Si fueras un instrumento, ¿cuál serías?",
                        "No digas el violín, por favor.",
                        Op("La batería: ruidoso, pero con ritmo.", TipoResp.Acertada),
                        Op("El violín, romántico y elegante.", TipoResp.Trampa),
                        Op("El triángulo. Discreto, pero necesario.", TipoResp.Graciosa),
                        Op("Ninguno, no sé tocar nada.", TipoResp.Neutral)),
                },
            },
            new Personaje
            {
                id = 'C', nombre = "Camila", paciencia = 90, tiempo = 12,
                descripcion = "29 años, maestra de kínder. Paciente, tierna y muy observadora.",
                saludo = "¡Hola! Perdón si huelo a plastilina, hoy hicimos dinosaurios.",
                perfecta = "Te ganaste una estrellita dorada. ¿Vamos por un helado?",
                victoria = "Me la pasé muy bien. Te dejo mi número, con carita feliz.",
                derrota = "Eres lindo, pero no sé... Gracias por la cena.",
                descubre = "¿Esa camioneta nos está siguiendo? Voy a llamar a la directora.",
                vete = "Perdón, se me hizo tarde. Mañana tengo junta de padres.",
                look = new Look { piel = Piel(2), ropa = Col(1f, 0.82f, 0.3f), ropa2 = Col(0.3f, 0.5f, 0.8f), pelo = Col(0.35f, 0.18f, 0.08f),
                                  prenda = Prenda.Blusa, peinado = Peinado.Trenza, accesorios = Accesorio.Flor, cara = "" },
                tono = 1.2f, humor = 7, cursi = new Efecto { q = 8, p = 3 }, flores = new Efecto { q = 8 }, violinista = new Efecto { q = 6 },
                especiales =
                {
                    Pr(2, "Mis alumnos me preguntaron si hoy tenía una cita. ¿Qué les digo el lunes?",
                        "Es maestra de kínder. Ternura al máximo.",
                        Op("Que te portaste muy bien y te ganaste una estrellita.", TipoResp.Acertada),
                        Op("Que no es asunto suyo.", TipoResp.Trampa),
                        Op("Que saliste con un señor muy guapo y muy simpático.", TipoResp.Graciosa),
                        Op("Lo que tú quieras.", TipoResp.Neutral)),
                    Pr(3, "¿Tú quieres tener hijos algún día?",
                        "Quiere una familia, pero sin presión.",
                        Op("Algún día sí, sin prisas.", TipoResp.Acertada),
                        Op("¡Ya! Mañana, si quieres.", TipoResp.Trampa),
                        Op("Ya tengo tres... perros.", TipoResp.Graciosa),
                        Op("No, los niños me dan miedo.", TipoResp.Fallida)),
                },
            },
            new Personaje
            {
                id = 'P', nombre = "Paola", paciencia = 65, tiempo = 9, menuMult = 2,
                descripcion = "35 años, dueña de una cadena de tamalerías. Trabajadora y nada presumida.",
                saludo = "Buenas. Vengo de cerrar caja, así que si me ves contando con los dedos, no te asustes.",
                perfecta = "Ven, te invito un champurrado. Del bueno, del mío.",
                victoria = "Te doy mi número. Y un descuento del 10 %.",
                derrota = "Buen intento, joven. Que te vaya bien.",
                descubre = "En mi negocio sé cuando me quieren ver la cara. Y esa camioneta me la está viendo.",
                vete = "El tiempo es dinero y esto no está rindiendo. Me voy.",
                look = new Look { piel = Piel(3), ropa = Col(0.25f, 0.65f, 0.4f), ropa2 = Col(0.15f, 0.35f, 0.25f), pelo = Col(0.08f, 0.06f, 0.06f),
                                  prenda = Prenda.Vestido, peinado = Peinado.Chongo, accesorios = Accesorio.Collar, cara = "", ancho = 1.15f },
                tono = 0.9f,
                especiales =
                {
                    Pr(2, "Yo empecé vendiendo tamales en una esquina. ¿Tú qué harías con un millón de pesos?",
                        "Es empresaria. Habla de invertir, no de gastar.",
                        Op("Lo invertiría en un negocio... ¿me asesoras?", TipoResp.Acertada),
                        Op("Un carro deportivo y un viaje a Las Vegas.", TipoResp.Trampa),
                        Op("Tamales. Muchos tamales.", TipoResp.Graciosa),
                        Op("Lo guardaría en el banco.", TipoResp.Neutral)),
                    Pr(3, "¿Verde, rojo o de rajas?",
                        "Pregunta trampa: ella vende de los tres. ¡Di que todos!",
                        Op("Los tres. No discrimino a ningún tamal.", TipoResp.Acertada),
                        Op("De dulce, obvio.", TipoResp.Fallida),
                        Op("Guajolota con atole, campeona.", TipoResp.Graciosa),
                        Op("No me gustan los tamales.", TipoResp.Trampa)),
                },
            },
            new Personaje
            {
                id = 'F', nombre = "Fernanda", paciencia = 70, tiempo = 10,
                descripcion = "27 años, streamer de videojuegos. Competitiva y habla en memes.",
                saludo = "Hola. Si te digo que tengo 40 mil suscriptores, ¿te intimida o te emociona?",
                perfecta = "GG. ¿Vamos por unas maquinitas? Te dejo ganar una. Una.",
                victoria = "Agrégame. Pero si me ganas, te bloqueo.",
                derrota = "Esta partida fue puro lag. Adiós.",
                descubre = "¡Me están espiando! ¡Esa camioneta es de la competencia!",
                vete = "Me desconecto. Bye.",
                look = new Look { piel = Piel(4), ropa = Col(0.5f, 0.3f, 0.85f), ropa2 = Col(0.15f, 0.15f, 0.2f), pelo = Col(0.3f, 0.5f, 0.95f),
                                  prenda = Prenda.Sudadera, peinado = Peinado.ChonguitosDobles, accesorios = Accesorio.Audifonos, cara = "" },
                tono = 1.15f, humor = 12, cursi = new Efecto { p = -3 }, flores = new Efecto(), violinista = new Efecto { p = -5 },
                especiales =
                {
                    Pr(2, "Te reto a una partida en mi celular. El que pierda paga el postre.",
                        "Es streamer. Acepta el reto con confianza.",
                        Op("Acepto. Prepárate para perder con honor.", TipoResp.Acertada),
                        Op("No juego cosas de niños.", TipoResp.Trampa),
                        Op("Déjame ganar, es mi cumpleaños. No es mi cumpleaños.", TipoResp.Graciosa),
                        Op("Mejor no, soy malísimo.", TipoResp.Neutral)),
                    Pr(3, "¿Y cuál es tu personaje favorito para jugar?",
                        "Pregunta de gamer: di tu personaje favorito con orgullo.",
                        Op("El que esté más roto esta semana.", TipoResp.Acertada),
                        Op("¿Personaje? Yo nomás juego al buscaminas.", TipoResp.Fallida),
                        Op("Mi mamá: siempre me revive.", TipoResp.Graciosa),
                        Op("Yo juego para relajarme, no tengo favorito.", TipoResp.Neutral)),
                },
            },
            new Personaje
            {
                id = 'A', nombre = "Andrea", paciencia = 50, tiempo = 9, sospechaMult = 1.2f,
                descripcion = "32 años, doctora de urgencias. Lleva 30 horas despierta y tiene humor negro.",
                saludo = "Hola. Si me quedo dormida a media frase, tómame el pulso y sigue platicando.",
                perfecta = "Me despertaste más que tres cafés. ¿Un último café, de verdad?",
                victoria = "Este es mi número. Si te contesto a las 4 am, es normal.",
                derrota = "Diagnóstico: cero química. Lo siento.",
                descubre = "Tengo ojo clínico: esa camioneta está llena de gente viéndonos.",
                vete = "Me llamaron del hospital. Bueno, no. Pero me voy.",
                look = new Look { piel = Piel(1), ropa = Col(0.3f, 0.75f, 0.75f), ropa2 = Col(0.25f, 0.6f, 0.62f), pelo = Col(0.1f, 0.08f, 0.08f),
                                  prenda = Prenda.Playera, peinado = Peinado.MediaCola, cara = "" },
                tono = 0.95f, humor = 10,
                especiales =
                {
                    Pr(2, "Llevo 30 horas despierta. Si me duermo en el postre, no lo tomes personal.",
                        "Viene de guardia. Sé comprensivo.",
                        Op("Te pido un café doble y te cuido el sueño.", TipoResp.Acertada),
                        Op("¿Tan aburrido estoy?", TipoResp.Fallida),
                        Op("Si te duermes, te despierto con el desfibrilador.", TipoResp.Graciosa),
                        Op("Deberías haber cancelado.", TipoResp.Trampa)),
                    Pr(3, "¿Te desmayas con la sangre?",
                        "Es doctora. No le cuentes tus achaques.",
                        Op("Un poquito. Pero por ti aguanto.", TipoResp.Acertada),
                        Op("Oye, ya que eres doctora, me duele aquí...", TipoResp.Trampa),
                        Op("Solo con la mía.", TipoResp.Graciosa),
                        Op("No sé, nunca he visto.", TipoResp.Neutral)),
                },
            },
            new Personaje
            {
                id = 'G', nombre = "Gaby", paciencia = 80, tiempo = 11,
                descripcion = "23 años, estudiante de arte. Distraída, poética y muy dramática.",
                saludo = "Hola... perdón, estaba viendo cómo la luz de la vela pinta tu cara. Hola.",
                perfecta = "Quiero pintar esta noche entera. ¿Me acompañas a ver el amanecer?",
                victoria = "Te dejo mi número escrito en una servilleta. Es arte, no la tires.",
                derrota = "Fue bonito, como un boceto que no se terminó.",
                descubre = "¿Esto es un performance? ¿Me están filmando para una instalación?",
                vete = "Necesito ir a llorar a mi taller. Adiós.",
                look = new Look { piel = Piel(3), ropa = Col(1f, 0.8f, 0.25f), ropa2 = Col(0.3f, 0.45f, 0.75f), pelo = Col(0.75f, 0.2f, 0.15f),
                                  prenda = Prenda.Overol, peinado = Peinado.Rizos, accesorios = Accesorio.Diadema, cara = "" },
                tono = 1.2f, cursi = new Efecto { q = 10, p = 5 }, flores = new Efecto { q = 8 }, violinista = new Efecto { q = 12 },
                especiales =
                {
                    Pr(2, "Si nuestra cita fuera una pintura, ¿de qué color sería?",
                        "Es artista. Contesta con imaginación.",
                        Op("Rosa con dorado, como la luz de la vela.", TipoResp.Acertada),
                        Op("Café, como la mesa.", TipoResp.Fallida),
                        Op("Gris, como mi cuenta del banco.", TipoResp.Graciosa),
                        Op("No sé nada de arte.", TipoResp.Trampa)),
                    Pr(3, "¿Me dejarías dibujarte?",
                        "Quiere dibujarte. Di que sí, con gusto.",
                        Op("Me encantaría. ¿Poso así?", TipoResp.Acertada),
                        Op("Solo si me dibujas más guapo.", TipoResp.Graciosa),
                        Op("¿Cuánto me vas a cobrar?", TipoResp.Fallida),
                        Op("Mejor otro día, me da pena.", TipoResp.Neutral)),
                },
            },
            new Personaje
            {
                id = 'J', nombre = "Jimena", paciencia = 70, tiempo = 8,
                descripcion = "28 años, coach de crossfit. Energía infinita: todo es un reto.",
                saludo = "¡Hola! Vine corriendo. Literal, vine corriendo desde mi casa. ¿Calentamos?",
                perfecta = "Esto merece otra ronda. ¿Vamos a caminar al parque? ¡Rápido!",
                victoria = "Toma mi número. Mañana te mando la rutina.",
                derrota = "No te veo con condición para esto. ¡Suerte!",
                descubre = "¡Esa camioneta lleva 40 minutos estacionada! Yo cuento los minutos, siempre.",
                vete = "Se me enfrió el músculo. Me voy.",
                look = new Look { piel = Piel(2), ropa = Col(0.95f, 0.3f, 0.3f), ropa2 = Col(0.15f, 0.15f, 0.2f), pelo = Col(0.85f, 0.65f, 0.3f),
                                  prenda = Prenda.Playera, peinado = Peinado.MediaCola, accesorios = Accesorio.Diadema, cara = "", ancho = 1.15f },
                tono = 1.05f, humor = 7, cursi = new Efecto { q = 2 },
                especiales =
                {
                    Pr(2, "¿Cuántas lagartijas haces seguidas?",
                        "Es coach. Ni presumas ni te achiques.",
                        Op("Las suficientes. Pero me encantaría que me entrenaras.", TipoResp.Acertada),
                        Op("Cien, sin sudar.", TipoResp.Trampa),
                        Op("Una, y me tomo una foto.", TipoResp.Graciosa),
                        Op("Uff, ninguna.", TipoResp.Fallida)),
                    Pr(3, "Mañana a las 6 de la mañana entreno en el parque. ¿Vienes?",
                        "Acepta, aunque sufras.",
                        Op("Ahí estaré. Con café, pero ahí estaré.", TipoResp.Acertada),
                        Op("¿Las 6 de la mañana existen?", TipoResp.Graciosa),
                        Op("Mejor otro plan, ¿no?", TipoResp.Fallida),
                        Op("Solo si después vamos por tacos.", TipoResp.Neutral)),
                },
            },
            new Personaje
            {
                id = 'K', nombre = "Karla", paciencia = 70, tiempo = 10, sospechaMult = 2f,
                descripcion = "34 años, investigadora de fraudes. Desconfiada: nota TODO.",
                saludo = "Hola. Te reconocí por la descripción. Aunque en la foto eras más alto.",
                perfecta = "Me convenciste. Y eso es muy difícil. ¿Seguimos la plática en otro lado?",
                victoria = "Mi número. Ya revisé tus redes, por cierto. Pasaste.",
                derrota = "Caso archivado. Cuídate.",
                descubre = "Camioneta sin placas, cámara en la planta, audífono en tu oreja. Caso resuelto.",
                vete = "Algo no me cuadra. Me voy.",
                look = new Look { piel = Piel(0), ropa = Col(0.75f, 0.62f, 0.42f), ropa2 = Col(0.3f, 0.25f, 0.2f), pelo = Col(0.55f, 0.25f, 0.12f),
                                  prenda = Prenda.Chamarra, peinado = Peinado.Bob, cara = "" },
                tono = 0.9f, humor = 6, cursi = new Efecto { q = 2 },
                especiales =
                {
                    Pr(2, "Trabajo investigando fraudes. Siempre sé cuándo alguien me miente.",
                        "¡Cuidado! Es investigadora. No exageres nada.",
                        Op("Entonces sabrás que estoy nervioso de verdad.", TipoResp.Acertada),
                        Op("Yo nunca he mentido en mi vida.", TipoResp.Trampa, 10),
                        Op("Pues yo soy agente secreto. Es broma. ¿O no?", TipoResp.Graciosa, 10),
                        Op("Qué interesante tu trabajo.", TipoResp.Neutral)),
                    Pr(3, "¿Por qué volteas tanto hacia la ventana?",
                        "¡Notó algo! Distráela, no te pongas nervioso.",
                        Op("Porque tu reflejo se ve muy bonito ahí.", TipoResp.Acertada),
                        Op("¿Yo? No volteo a ningún lado. Nada. Nadie.", TipoResp.Trampa, 15),
                        Op("Estaba viendo si sigue mi carro.", TipoResp.Neutral, 5),
                        Op("Hay un gato espiándonos.", TipoResp.Graciosa)),
                },
            },
            new Personaje
            {
                id = 'N', nombre = "Natalia", paciencia = 75, tiempo = 10,
                descripcion = "26 años, bailarina de cumbia. Alegre, y no soporta a los aburridos.",
                saludo = "¡Hola! Ay, ¿oyes esa música? No puedo estar quieta, perdón.",
                perfecta = "¡Vámonos a bailar! Conozco un salón que cierra hasta que salga el sol.",
                victoria = "Toma mi número. Y practica tus pasos, eh.",
                derrota = "No hubo ritmo, ¿verdad? Nos vemos.",
                descubre = "¿Ustedes me están grabando para un concurso de baile? ¡¿Sin avisarme?!",
                vete = "Me voy, aquí ni la música me ayuda.",
                look = new Look { piel = Piel(2), ropa = Col(0.9f, 0.15f, 0.25f), ropa2 = Col(0.4f, 0.05f, 0.1f), pelo = Col(0.1f, 0.07f, 0.06f),
                                  prenda = Prenda.Vestido, peinado = Peinado.Largo, accesorios = Accesorio.Flor | Accesorio.Arracadas, cara = "" },
                tono = 1.1f, humor = 8, cursi = new Efecto { q = 5 }, flores = new Efecto { q = 5 }, violinista = new Efecto { q = 3 },
                especiales =
                {
                    Pr(2, "¿Sabes bailar?",
                        "Es bailarina. Muestra ganas, aunque no sepas.",
                        Op("Poquito, pero tú me enseñas, ¿va?", TipoResp.Acertada),
                        Op("No, bailar es ridículo.", TipoResp.Trampa),
                        Op("Solo el baile del gusanito.", TipoResp.Graciosa),
                        Op("Mmm, más o menos.", TipoResp.Neutral)),
                    Pr(3, "Si suena una cumbia ahorita, ¿te paras a bailar conmigo?",
                        "¡Di que sí!",
                        Op("Ya me estoy parando.", TipoResp.Acertada),
                        Op("Aquí no, qué pena.", TipoResp.Fallida),
                        Op("Solo si nadie nos graba. Bueno, que nos graben.", TipoResp.Graciosa),
                        Op("Mejor en otra ocasión.", TipoResp.Neutral)),
                },
            },
            new Personaje
            {
                id = 'E', nombre = "Esperanza", paciencia = 80, tiempo = 11,
                descripcion = "31 años, bombera. Valiente, directa y siempre huele un poquito a humo.",
                saludo = "¡Hola! Perdón la tardanza, rescatamos a un gato de un poste. Otra vez el mismo gato.",
                perfecta = "Vente el domingo a la estación. Te dejo prender la sirena. Una vez.",
                victoria = "Te paso mi número. Si no contesto, es que estoy apagando algo.",
                derrota = "No hubo chispa. Y créeme, yo de chispas sé.",
                descubre = "¡Esa camioneta tiene una antena! En la estación usamos esas para coordinar. ¿Me están coordinando?",
                vete = "Me llaman de la estación: se quemó una cocina. Lo siento.",
                look = new Look { piel = Piel(1), ropa = Col(0.85f, 0.2f, 0.12f), ropa2 = Col(0.95f, 0.8f, 0.15f), pelo = Col(0.6f, 0.3f, 0.12f),
                                  prenda = Prenda.Chamarra, peinado = Peinado.Coletas, accesorios = Accesorio.Ninguno, cara = "" },
                tono = 1.05f, humor = 7, amaAnimales = true,
                cursi = new Efecto { q = 2 }, flores = new Efecto { q = 2 }, violinista = new Efecto { p = -3 },
                especiales =
                {
                    Pr(2, "¿Qué es lo más valiente que has hecho?",
                        "Es bombera: no presumas, que ella sí arriesga la vida. Sé honesto.",
                        Op("Pedirle a un desconocido que me ayudara cuando lo necesité.", TipoResp.Acertada),
                        Op("Saqué a diez niños de un edificio en llamas. Yo solo.", TipoResp.Trampa),
                        Op("Comerme un taco de la esquina a las 3 a. m.", TipoResp.Graciosa),
                        Op("No sé, nada muy especial.", TipoResp.Neutral)),
                    Pr(3, "Trabajo turnos de 24 horas. ¿Eso te molestaría?",
                        "Su trabajo es lo primero. Apóyala.",
                        Op("Para nada. Te espero con café cuando salgas.", TipoResp.Acertada),
                        Op("Pues sí, ¿quién me haría de cenar?", TipoResp.Trampa),
                        Op("Mientras no me dejes encargado al gato del poste.", TipoResp.Graciosa),
                        Op("Supongo que nos acomodaríamos.", TipoResp.Neutral)),
                },
            },
            new Personaje
            {
                id = 'T', nombre = "Teresa", paciencia = 55, tiempo = 8, menuMult = 2,
                descripcion = "34 años, crítica de restaurantes. Califica todo, hasta cómo agarras el tenedor.",
                saludo = "Buenas noches. No se ofenda si tomo notas: es la costumbre. Y el restaurante, por cierto, ya va en 6.",
                perfecta = "Cinco estrellas. No lo pongo en mi columna porque usted no está a la venta.",
                victoria = "Le dejo mi tarjeta. Pero si me lleva a otro lugar así, lo reseño.",
                derrota = "Servicio correcto, presentación regular, sabor olvidable. Buenas noches.",
                descubre = "Ese mesero le hace señas a una camioneta. He visto cocinas ocultas, pero esto es nuevo.",
                vete = "Me retiro. Esta noche no merece ni una estrella.",
                look = new Look { piel = Piel(0), ropa = Col(0.18f, 0.18f, 0.22f), ropa2 = Col(0.1f, 0.1f, 0.12f), pelo = Col(0.05f, 0.04f, 0.04f),
                                  prenda = Prenda.Saco, peinado = Peinado.Bob, accesorios = Accesorio.Arracadas | Accesorio.Lentes, cara = "" },
                rostro = 0, tono = 0.92f, humor = 5, sarcastica = true,
                cursi = new Efecto { p = -4 }, flores = new Efecto { q = 1 }, violinista = new Efecto { p = -6 },
                especiales =
                {
                    Pr(2, "Pruebe esto y dígame, sin pensarlo: ¿qué le falta?",
                        "Es crítica de comida. Opina con detalle, sin miedo.",
                        Op("Un poquito de acidez. Un limón le levantaría todo.", TipoResp.Acertada),
                        Op("Nada, está perfecto, como usted.", TipoResp.Trampa),
                        Op("Le falta... que me lo invite usted.", TipoResp.Graciosa),
                        Op("Sal, ¿no?", TipoResp.Neutral)),
                    Pr(3, "¿Cuál ha sido la mejor comida de su vida?",
                        "Le encantan las historias de comida sencilla y con cariño.",
                        Op("Los chilaquiles de mi abuela un domingo cualquiera.", TipoResp.Acertada),
                        Op("Un menú de degustación de 12 tiempos en París. Obvio.", TipoResp.Fallida),
                        Op("Una sopa instantánea a las 4 a. m. en exámenes finales.", TipoResp.Graciosa),
                        Op("Las hamburguesas de cadena son mis favoritas.", TipoResp.Trampa)),
                },
            },
            new Personaje
            {
                id = 'Y', nombre = "Yuridia", paciencia = 75, tiempo = 10,
                descripcion = "25 años, luchadora profesional. Ruda en el ring, cursi en la mesa.",
                saludo = "¡Quiubo! Si me ves cojeando es por una plancha desde la tercera cuerda. Gané, eh.",
                perfecta = "¡Dos de tres caídas sin límite de tiempo! Vamos por unos tacos y te enseño una llave.",
                victoria = "Te doy mi número. Y una máscara autografiada, pa' que presumas.",
                derrota = "Me rindo. Y eso que yo nunca me rindo. Adiós.",
                descubre = "¡¿Te están dictando?! ¡Eso es trampa! ¡Réferi! ¡¿Dónde está el réferi?!",
                vete = "Ya me voy, mañana hay función y tengo que calentar.",
                look = new Look { piel = Piel(3), ropa = Col(0.15f, 0.55f, 0.85f), ropa2 = Col(0.85f, 0.75f, 0.15f), pelo = Col(0.15f, 0.05f, 0.1f),
                                  prenda = Prenda.Playera, peinado = Peinado.Largo, accesorios = Accesorio.Diadema, cara = "", ancho = 1.1f },
                tono = 1.12f, humor = 8,
                cursi = new Efecto { q = 7, p = 2 }, flores = new Efecto { q = 6 }, violinista = new Efecto { q = 7 },
                especiales =
                {
                    Pr(2, "¿Técnico o rudo?",
                        "Es luchadora. Escoge un bando con pasión (y sin burlarte de la lucha).",
                        Op("Rudo de corazón, pero le aplaudo a los técnicos.", TipoResp.Acertada),
                        Op("La lucha libre es puro teatro, ¿no?", TipoResp.Trampa),
                        Op("Técnico, porque la única llave que me sé es la de mi casa.", TipoResp.Graciosa),
                        Op("No sé mucho de eso.", TipoResp.Neutral)),
                    Pr(3, "Si un día pierdo la máscara en el ring, ¿me seguirías viendo igual?",
                        "En el fondo es muy tierna. Dile algo bonito.",
                        Op("Te vería mejor: por fin te vería la cara completa.", TipoResp.Acertada),
                        Op("Depende de qué haya debajo.", TipoResp.Trampa),
                        Op("Yo te hago una máscara nueva con papel de china.", TipoResp.Graciosa),
                        Op("Supongo que sí.", TipoResp.Neutral)),
                },
            },
        };
        var d = new Dictionary<char, Personaje>();
        foreach (var x in l) d[x.id] = x;
        return d;
    }

    public static string[] OpcionesDe(string clave) => Valores.TryGetValue(clave, out var v) ? v : new string[0];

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
        if (Personajes[pj].amaAnimales) while (e["mascota"] == "es alérgica") e["mascota"] = Elegir(r, Valores["mascota"]);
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
        void Especiales(int fase)
        {
            foreach (var x in Personajes[pj].especiales)
                if (x.fase == fase)
                    pasos.Add(new Paso { tipo = x.tipo, fase = x.fase, texto = x.texto, clave = x.clave, pista = x.pista,
                                         opciones = x.opciones != null ? Barajar(r, x.opciones) : null });
        }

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
            $"Escucha {e["musica"]}." + (Personajes[pj].sarcastica ? " Odia a la gente sin personalidad." : ""),
            Op($"Últimamente mucho {e["musica"]}.", TipoResp.Acertada),
            Op($"Puro {Otro(r, Valores["musica"], e["musica"])}, sin pena.", TipoResp.Fallida),
            Op("Lo que esté de moda, no me complico.", Personajes[pj].sarcastica ? TipoResp.Trampa : TipoResp.Neutral),
            Op("Solo escucho el sonido de mi propio éxito.", TipoResp.Graciosa));

        string m = e["mascota"];
        TipoResp Masc(bool ok) => ok ? TipoResp.Acertada : TipoResp.Fallida;
        P(1, "¿Te gustan los animales?",
            $"Ella {m}." + (Personajes[pj].amaAnimales ? " ¡Ama a los animales!" : ""),
            Op("Soy más de perros, la verdad.", Masc(m == "tiene perro" || m == "quiere un perro")),
            Op("Soy de gatos, sin duda.", Masc(m == "tiene gato")),
            Op("Mi sueño es tener un ajolote.", Masc(m == "tiene un ajolote")),
            Op("Los animales están bien... pero lejos.", m == "es alérgica" ? TipoResp.Acertada : (Personajes[pj].amaAnimales ? TipoResp.Trampa : TipoResp.Fallida)));

        Extras(pasos, 1, 2, pj, e, r);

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

        Especiales(2);
        Extras(pasos, 2, 3, pj, e, r);

        P(2, "¿Y qué buscas tú en una relación?",
            Personajes[pj].cursi.q >= 8 ? "Le encantan las cursilerías." : "Sé tú mismo. Nada de cursilerías.",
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

        Especiales(3);
        Extras(pasos, 3, 2, pj, e, r);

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
            case TipoResp.Graciosa: return new Efecto { q = Personajes[pj].humor, p = 3 };
            case TipoResp.Trampa: return new Efecto { q = -5, rf = 1 };
            case TipoResp.Cursi: return Personajes[pj].cursi;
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
                if (Contiene_(e["odia"], it.nombre)) return new Efecto { rf = 1, p = pj.menuMult > 1 ? -5 : 0 };
                return new Efecto();
            case "bebida":
                bool noToma = e["bebida"] == "sin alcohol";
                if (noToma && it.nombre.StartsWith("limonada")) return new Efecto { q = 8 * mult };
                if (noToma) return new Efecto { p = -5 * mult };
                if (it.nombre == e["bebida"]) return new Efecto { q = 8 * mult };
                return new Efecto();
            case "postre": return new Efecto { q = 3 * mult };
            case "flores": return pj.flores;
            case "violinista": return pj.violinista;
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
            case TipoResp.Graciosa: l = Personajes[pj].humor >= 10 ? new[] { "Jajaja, ok, eso sí me dio risa.", "Eres raro. Me gusta." } : new[] { "¡Jajaja! ¿Qué?", "Ay, no, jajaja." }; break;
            case TipoResp.Trampa: l = new[] { "...ok.", "Wow. Ok.", "Eso fue... interesante. Y no en el buen sentido." }; break;
            default:
                var c = Personajes[pj].cursi;
                l = c.q >= 8 ? new[] { "¡Aaay, qué lindo!", "Ay, me derrito." } : c.p < 0 ? new[] { "Ugh. No.", "¿Neta?" } : new[] { "Je. Ok." }; break;
        }
        return Elegir(r, l);
    }
}
