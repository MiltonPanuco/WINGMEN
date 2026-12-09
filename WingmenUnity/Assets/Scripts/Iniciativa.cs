// Lo que el Galán puede hacer por su cuenta en la cita, sin que ella pregunte (tecla I o diciéndolo):
// contar un chiste, decir una adivinanza, contar una anécdota, echarle un cumplido o proponer un brindis.
// Cómo le cae depende de ella: su sentido del humor, si es sarcástica o cursi, y su expediente
// (una anécdota de escalar le encanta a la que escala; presumir dinero le choca a la que odia eso).
// Abusar cansa: cada vez que repites lo mismo funciona menos.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

public enum TipoIni { Chiste, Adivinanza, Anecdota, Cumplido, Brindis }

public class Ocurrencia
{
    public TipoIni tipo;
    public string texto;          // lo que dice el Galán
    public string remate = "";    // segunda parte (chiste) o respuesta (adivinanza)
    public string tema = "";      // anécdota: de qué trata (escalar, perro, ex, dinero...)
    public int estilo;            // chiste: 0 de papá, 1 ingenioso, 2 absurdo, 3 pesado · cumplido: 0 físico, 1 personalidad, 2 exagerado
    public string titulo;         // lo que se ve en el menú
}

public static class Iniciativas
{
    public static readonly string[] Nombres = { "Contar un chiste", "Decir una adivinanza", "Contar una anécdota", "Echarle un cumplido", "Proponer un brindis" };
    public static readonly string[][] PalabrasVoz =
    {
        new[] { "chiste", "broma", "chistoso" },
        new[] { "adivinanza", "adivina", "acertijo" },
        new[] { "anecdota", "te cuento", "una vez", "me paso", "historia" },
        new[] { "bonita", "guapa", "linda", "hermosa", "preciosa", "me encanta tu", "me gusta tu", "tus ojos", "tu sonrisa" },
        new[] { "salud", "brindis", "brindemos", "brindar" },
    };

    static Ocurrencia Ch(int estilo, string titulo, string texto, string remate) =>
        new Ocurrencia { tipo = TipoIni.Chiste, estilo = estilo, titulo = titulo, texto = texto, remate = remate };
    static Ocurrencia Ad(string texto, string respuesta) =>
        new Ocurrencia { tipo = TipoIni.Adivinanza, titulo = texto, texto = texto, remate = respuesta };
    static Ocurrencia An(string tema, string titulo, string texto) =>
        new Ocurrencia { tipo = TipoIni.Anecdota, tema = tema, titulo = titulo, texto = texto };
    static Ocurrencia Cu(int estilo, string texto) =>
        new Ocurrencia { tipo = TipoIni.Cumplido, estilo = estilo, titulo = texto, texto = texto };
    static Ocurrencia Br(string texto) =>
        new Ocurrencia { tipo = TipoIni.Brindis, titulo = texto, texto = texto };

    public static readonly List<Ocurrencia> Todas = new List<Ocurrencia>
    {
        // ---- Chistes ----
        Ch(0, "El del pez (de papá)", "¿Qué le dijo un pez a otro pez?", "¡Nada! Porque los peces no hablan... bueno, nadan."),
        Ch(0, "El del café (de papá)", "¿Cómo se despiden los químicos?", "Ácido un placer."),
        Ch(0, "El del vaquero (de papá)", "¿Cómo se llama el vaquero más rápido del oeste?", "Rápido Rodríguez. Ya, perdón."),
        Ch(1, "El del GPS (ingenioso)", "Mi GPS me dijo \"gire a la derecha en 200 metros\"...", "...y llevo tres años intentando. Así me va en el amor también."),
        Ch(1, "El del gimnasio (ingenioso)", "Me inscribí al gimnasio en enero.", "Ya fui dos veces: a inscribirme y a preguntar si me devolvían el dinero."),
        Ch(1, "El de la dieta (ingenioso)", "Estoy en una dieta de mariscos.", "Veo comida y me la como. Mar-iscos. Ok, ese estuvo flojo."),
        Ch(2, "El del ajolote (absurdo)", "¿Sabías que los ajolotes pueden regenerar el corazón?", "Yo no. Por eso salgo a citas: a ver si alguien me presta uno."),
        Ch(2, "El de la vaca (absurdo)", "¿Qué hace una vaca con los ojos cerrados?", "Leche concentrada. Lo saqué de una paleta, no me juzgues."),
        Ch(3, "Uno de suegras (pesado)", "¿Te sabes el de las suegras?", "...Mejor no, ya vi tu cara. Es que todos son de cómo odiamos a las suegras."),
        Ch(3, "Uno de exnovias (pesado)", "Mi ex era como el wifi del aeropuerto...", "...gratis, pero nadie la quería. Jaja... ¿no?"),

        // ---- Adivinanzas ----
        Ad("Blanco por dentro, verde por fuera; si quieres que te lo diga, espera.", "la pera"),
        Ad("Tengo agujas y no sé coser, tengo números y no sé leer.", "el reloj"),
        Ad("Oro parece, plata no es. Quien no lo adivine, bien tonto es.", "el plátano"),
        Ad("Vuela sin alas, silba sin boca, pega sin manos y no lo ves ni lo tocas.", "el viento"),
        Ad("Entre más grande, menos se ve.", "la oscuridad"),
        Ad("Tiene ojos y no ve, tiene agua y no la bebe.", "el coco"),
        Ad("Mientras más le quitas, más grande se hace.", "un hoyo"),
        Ad("Si me nombras, desaparezco.", "el silencio"),

        // ---- Anécdotas (el tema se compara con su expediente) ----
        An("escalar", "Cuando me quedé atorado escalando", "Una vez fui a escalar y me quedé atorado a medio muro. Un niño de ocho años me pasó por un lado y me dijo \"¿quiere ayuda, señor?\"."),
        An("videojuegos", "Mi récord en videojuegos", "Una vez jugué videojuegos 14 horas seguidas para pasar un nivel. Lo pasé. Luego mi mamá desconectó la tele."),
        An("cocinar", "Cuando cociné para mi familia", "Una vez cociné para toda mi familia. Mi tía todavía me pregunta si ese arroz era arroz."),
        An("karaoke", "Mi noche de karaoke", "Una vez en un karaoke canté \"Ella\" de José José. Lloró el mesero, lloré yo, lloró el señor de la barra."),
        An("correr maratones", "Mi primer medio maratón", "Corrí un medio maratón. Bueno, corrí 3 kilómetros y caminé los otros 18, pero llegué."),
        An("perro", "El perro que me adoptó", "Un perro me siguió tres cuadras y se metió a mi casa. No lo adopté yo: él me adoptó a mí. Se llama Señor Croquetas."),
        An("gato", "El gato de mi vecina", "El gato de mi vecina se mete a mi casa a dormir en mi cama. Ya le pago renta. El gato a mí, digo."),
        An("ajolote", "Cuando conocí un ajolote", "Fui a Xochimilco y un ajolote me sonrió. Te lo juro. Desde ese día creo en el amor."),
        An("viaje", "Cuando me perdí en un viaje", "Me perdí en Oaxaca y terminé en una boda. Me dieron mole, bailé con la abuelita y todavía me mandan saludos."),
        An("vergonzosa", "La vez que saludé a un desconocido", "Una vez saludé de beso a alguien pensando que era mi prima. No era. Ahora somos amigos, de hecho."),
        An("vergonzosa", "Cuando me caí en una presentación", "Me tropecé subiendo al escenario en mi graduación. Me levanté, saludé y aplaudieron más que a todos."),
        An("dinero", "Mi coche nuevo (presumir)", "Cuando me compré mi coche nuevo, el del año, fui a enseñárselo a todos mis amigos. Les cobré el aventón, obvio."),
        An("ex", "Lo que me hizo mi ex", "Mi ex una vez me dejó en visto tres días y luego me pidió prestado para su boda. Con otro. Te lo juro."),
        An("familia", "Las comidas con mi abuela", "Cada domingo como con mi abuela. Me sirve tres veces aunque le diga que no. Es mi persona favorita."),

        // ---- Cumplidos ----
        Cu(0, "Qué bonita sonrisa tienes."),
        Cu(0, "Ese color te queda increíble."),
        Cu(1, "Me encanta cómo te ríes de todo."),
        Cu(1, "Se nota que eres muy apasionada con lo que haces."),
        Cu(2, "Eres más bonita que el atardecer en Acapulco... y que mi coche."),
        Cu(2, "Si fueras un taco, serías de los de la esquina: los mejores."),

        // ---- Brindis ----
        Br("¡Salud! Por las citas a ciegas que sí funcionan."),
        Br("Por que esta noche sea la primera de muchas."),
        Br("¡Salud! Por el mesero, que todavía no nos odia."),
    };

    // Tres opciones de ese tipo para el menú. En las anécdotas a veces sale una que le va a gustar.
    public static List<Ocurrencia> Opciones(TipoIni tipo, Random r, Dictionary<string, string> exp, HashSet<Ocurrencia> usadas)
    {
        var lista = Todas.Where(o => o.tipo == tipo && !usadas.Contains(o)).OrderBy(_ => r.Next()).ToList();
        if (lista.Count == 0) lista = Todas.Where(o => o.tipo == tipo).OrderBy(_ => r.Next()).ToList();
        var salida = lista.Take(3).ToList();
        if (tipo == TipoIni.Anecdota && exp != null && r.NextDouble() < 0.6)
        {
            var buena = lista.FirstOrDefault(o => Gusta(o, exp) > 0);
            if (buena != null && !salida.Contains(buena)) salida[r.Next(salida.Count)] = buena;
        }
        return salida;
    }

    // ¿La anécdota tiene que ver con lo que a ella le gusta (+) o le choca (-)?
    static int Gusta(Ocurrencia o, Dictionary<string, string> exp)
    {
        if (o.tema == exp["hobby"]) return 2;
        string m = exp["mascota"];
        if (o.tema == "perro" && (m == "tiene perro" || m == "quiere un perro")) return 2;
        if (o.tema == "gato" && m == "tiene gato") return 2;
        if (o.tema == "ajolote" && m == "tiene un ajolote") return 2;
        if (o.tema == "familia" && exp["familia"] == "es muy unida a su abuela") return 2;
        if (o.tema == "dinero" && exp["molestia"] == "que presuman dinero") return -2;
        if (o.tema == "ex" && exp["molestia"] == "que hablen de su ex") return -2;
        if (o.tema == "dinero" || o.tema == "ex") return -1;
        if ((o.tema == "perro" || o.tema == "gato") && m == "es alérgica") return -1;
        return 0;
    }

    // Cómo le cae. usos = cuántas veces ya hiciste algo de este tipo en la cita.
    public static (Efecto ef, string reaccion, Expresion cara, string motivo) Resolver(Ocurrencia o, Personaje pj, Dictionary<string, string> exp,
                                                                                       int usos, bool hayBebida, bool adivino, Random r)
    {
        var ef = new Efecto(); string reac; var cara = Expresion.Neutral; string motivo;
        int h = pj.humor;
        switch (o.tipo)
        {
            case TipoIni.Chiste:
                switch (o.estilo)
                {
                    case 0: // de papá
                        if (pj.sarcastica) { ef.q = 3; ef.p = -2; reac = "Ese chiste es tan malo que me dio risa. Ugh."; cara = Expresion.Confundida; }
                        else { ef.q = h / 2 + 2; reac = "Jajaja, ¡qué malo! Me encantó."; cara = Expresion.Risa; }
                        break;
                    case 1: ef.q = h; ef.p = 2; reac = "Jajaja, ok, ese estuvo bueno."; cara = Expresion.Risa; break;
                    case 2:
                        if (h >= 10) { ef.q = h + 2; reac = "¿Qué? Jajaja, eres rarísimo. Me gusta."; cara = Expresion.Risa; }
                        else { ef.q = 1; ef.p = -2; reac = "...No entendí, pero ok."; cara = Expresion.Confundida; }
                        break;
                    default: ef.q = -5; ef.rf = 1; reac = "Wow. Ok. Eso no fue gracioso."; cara = Expresion.Molesta; break;
                }
                motivo = o.estilo == 3 ? "Chiste pesado" : "Contaste un chiste";
                break;

            case TipoIni.Adivinanza:
                if (adivino) { ef.q = 6; ef.p = 3; reac = $"¡Es {o.remate}! ¡Lo adiviné! Otra, otra."; cara = Expresion.Feliz; motivo = "Adivinó tu adivinanza"; }
                else if (h >= 8) { ef.q = 5; reac = $"¿{o.remate}? ¡No manches! Ok, esa no me la sabía."; cara = Expresion.Risa; motivo = "Una adivinanza difícil"; }
                else { ef.p = -3; ef.q = 1; reac = $"Ah, {o.remate}... ok. Ya no me pongas acertijos, me estresan."; cara = Expresion.Confundida; motivo = "No le gustó la adivinanza"; }
                break;

            case TipoIni.Anecdota:
                int g = Gusta(o, exp);
                if (g >= 2) { ef.q = 10; ef.p = 4; reac = "¡No manches! ¡Me encanta! Yo también... cuéntame más."; cara = Expresion.Enamorada; motivo = "¡Anécdota perfecta para ella!"; }
                else if (g == -2) { ef.q = -6; ef.rf = 1; reac = "...Ajá. Qué interesante. No."; cara = Expresion.Molesta; motivo = "Le contaste justo lo que le choca"; }
                else if (g == -1) { ef.p = -5; reac = "Mmm... ok."; cara = Expresion.Confundida; motivo = "Esa anécdota no ayudó"; }
                else if (o.tema == "vergonzosa") { ef.q = h / 2 + 2; ef.p = 2; reac = "¡Jajaja! Qué oso. Me caes bien."; cara = Expresion.Risa; motivo = "Te reíste de ti mismo"; }
                else { ef.q = 4; ef.p = 2; reac = "Jaja, qué buena historia."; cara = Expresion.Feliz; motivo = "Contaste una anécdota"; }
                break;

            case TipoIni.Cumplido:
                if (o.estilo == 2)
                {
                    ef.q = pj.sarcastica ? 6 : h / 2 + 2; reac = pj.sarcastica ? "Jaja, ok, ese fue tan malo que fue bueno." : "¡Jajaja! ¿Neta? Ay, qué lindo y qué raro.";
                    cara = Expresion.Risa;
                }
                else if (o.estilo == 1) { ef.q = pj.cursi.q >= 0 ? 6 : 3; ef.p = 2; reac = "Ay... gracias. Nadie me había dicho eso."; cara = Expresion.Enamorada; }
                else
                {
                    ef = pj.cursi; ef.q = Mathf.Max(ef.q, 2);
                    reac = pj.cursi.q >= 8 ? "¡Aaay! Me sonrojé." : pj.cursi.p < 0 ? "Gracias. Supongo." : "Ay, gracias.";
                    cara = pj.cursi.q >= 8 ? Expresion.Enamorada : Expresion.Feliz;
                }
                motivo = "Le echaste un cumplido";
                break;

            default: // brindis
                if (hayBebida) { ef.q = 5; ef.p = 3; reac = "¡Salud!"; cara = Expresion.Feliz; motivo = "Brindaron"; }
                else { ef.q = 1; reac = "¿Con qué brindamos? ¿Con el agua del florero?"; cara = Expresion.Confundida; motivo = "Brindis sin nada que tomar (pidan algo)"; }
                break;
        }

        // Abusar cansa: la segunda vez funciona menos, la cuarta ya molesta.
        if (usos >= 1)
        {
            float mult = 1f / (1f + usos * 0.6f);
            ef.q = Mathf.RoundToInt(ef.q * (ef.q > 0 ? mult : 1f));
            if (usos >= 3) { ef.p -= 6; reac = UsosDe(o.tipo, r); cara = Expresion.Confundida; motivo += " (otra vez...)"; }
        }
        return (ef, reac, cara, motivo);
    }

    static string UsosDe(TipoIni t, Random r)
    {
        string[] l = t == TipoIni.Chiste ? new[] { "Ya, payaso, ¿podemos platicar normal?", "¿Traes un libro de chistes o qué?" }
                   : t == TipoIni.Adivinanza ? new[] { "¿Otra adivinanza? ¿Esto es una cita o un concurso?" }
                   : t == TipoIni.Cumplido ? new[] { "Ok, ya entendí que te gusto. Relájate." }
                   : t == TipoIni.Brindis ? new[] { "¿Otro brindis? Me vas a emborrachar con puro \"salud\"." }
                   : new[] { "Hablas mucho de ti, ¿eh?" };
        return l[r.Next(l.Length)];
    }
}
