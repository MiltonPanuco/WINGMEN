// Cuando la sospecha llega a 100: ella descubre al equipo y se arma el chisme en todo el restaurante.
// Se ve en la mesa (subtítulos para todos), salen flashes de celulares y termina en la primera plana.
using System.Collections;
using UnityEngine;

public partial class CitaManager
{
    bool escandalo;

    static readonly (string quien, string texto)[] Chismes =
    {
        ("Señora de la mesa 4", "¡Ay, no! ¡Le estaban soplando las respuestas desde una camioneta!"),
        ("El señor de la barra", "Yo sabía. Nadie se sabe tantos datos de ajolotes."),
        ("Toño, el mesero", "Con razón pedía tan raro... le dictaban hasta el postre."),
        ("Doña Lupe", "Mañana lo sabe toda la colonia. Bueno, hoy en la noche."),
        ("Niño de la mesa 2", "Mamá, ¿por qué el señor habla solo con su oreja?"),
        ("Muchacha del celular", "¡Ya lo subí! Lleva 300 likes y contando."),
        ("Beto, el cocinero", "¿Otra vez los de la Van? Les dije que se estacionaran más lejos."),
    };

    static readonly string[] NotasEscandalo =
    {
        "Un comensal lo grabó todo: el video ya va en 40 mil vistas",
        "Doña Lupe se lo contó a media colonia antes del postre",
        "La Van salió quemando llanta con todo y antena",
        "Nadie pagó la cuenta del pastel",
    };

    // Lo llama Aplicar cuando la sospecha llega a 100
    void Descubrir()
    {
        if (escandalo || estado == Estado.Fin) return;
        escandalo = true;
        StopAllCoroutines();
        mostrarOpciones = ventanaAsentir = menuAbierto = alertaActiva = celularAbierto = false;
        GalanEscribiendo = false; iniMenu = 0;
        StartCoroutine(Escandalo());
    }

    IEnumerator Escandalo()
    {
        OidoGalan.I?.Apagar();
        Vector3 sobre = ella.cabeza.position + Vector3.up * 0.35f;
        ella.Expresar(Expresion.Molesta, 0);
        Efectos.Estallido(sobre, TipoEfecto.Nube, 10);
        Sonidos.I?.Buzzer();
        Temblor.Temblar(0.08f, 0.6f);
        Destello(new Color(1f, 0.1f, 0.1f, 0.4f));
        Wingman("¡NOS CACHARON! ¡Abortar misión! ¡Prendan la Van!", 6f);
        yield return Decir(pj.nombre, pj.descubre, 3.6f);

        // Todo el restaurante voltea: chismes y flashes de celular
        subQuien = ""; subTexto = "(Todo el restaurante voltea a verlos)";
        yield return new WaitForSeconds(1.2f);
        var orden = new System.Collections.Generic.List<int>();
        for (int i = 0; i < Chismes.Length; i++) orden.Insert(Random.Range(0, orden.Count + 1), i);
        for (int i = 0; i < 3; i++)
        {
            var c = Chismes[orden[i]];
            subQuien = c.quien; subTexto = c.texto;
            for (int f = 0; f < 2; f++)
            {
                Destello(new Color(1f, 1f, 1f, 0.55f));   // flash de celular
                Sonidos.I?.Pop();
                yield return new WaitForSeconds(0.25f);
            }
            yield return new WaitForSeconds(1.6f);
        }
        ella.Expresar(Expresion.Molesta, 0);
        Sonidos.I?.Suspiro(ella.tonoVoz * 0.9f);
        foreach (var n in NotasEscandalo) Memorable(n);
        escandaloListo = true;
        Terminar("Derrota: descubrió al equipo", pj.descubre, false);
    }

    bool escandaloListo;

    // Pruebas: -wingmen-escandalo (la sospecha llega a 100 a los 6 s) y -wingmen-ex (llega el ex a los 4 s)
    IEnumerator PruebaEscandalo()
    {
        while (estado != Estado.Cita) yield return null;
        yield return new WaitForSeconds(6f);
        Memorable("El Galán pidió el menú en voz muy baja, como si alguien le dictara");
        Aplicar(new Efecto { s = 200 }, "Prueba: sospecha al máximo");
    }

    IEnumerator PruebaEvento(int cual)
    {
        while (estado != Estado.Cita) yield return null;
        yield return new WaitForSeconds(4f);
        eventosUsados.Add(cual);
        yield return cual == 4 ? EventoMariachi() : cual == 5 ? EventoRosas() : EventoEx();
    }

    IEnumerator PruebaEx()
    {
        while (estado != Estado.Cita) yield return null;
        yield return new WaitForSeconds(4f);
        eventosUsados.Add(0);
        yield return EventoEx();
    }
    void ReiniciarEscandalo() { escandalo = escandaloListo = false; }
}
