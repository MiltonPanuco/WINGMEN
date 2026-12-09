// Más eventos a media cita (además del ex, la charola, el apagón y la rocola): el mariachi que se equivoca
// de mesa y el vendedor de rosas. Los muñecos van por red (Extras), así que todo el equipo los ve.
using System.Collections;
using UnityEngine;

public partial class CitaManager
{
    TipoResp ultimoTipo; bool respondio;
    static readonly Vector3 PuertaEvento = new Vector3(13.4f, 0, -1.2f);

    IEnumerator CaminarA(Caminante c, Vector3[] ruta, Animo alLlegar, float rapidez = 1.9f)
    {
        var pos = c.transform.position; pos.y = 0;
        foreach (var meta in ruta)
        {
            while (c && Lugares.DistPlano(pos, meta) > 0.05f)
            {
                var d = meta - pos; d.y = 0;
                pos += d.normalized * Mathf.Min(d.magnitude, rapidez * Time.deltaTime);
                c.objetivo = pos; c.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; c.animo = Animo.Caminando;
                yield return null;
            }
        }
        if (!c) yield break;
        var hacia = Lugares.MesaCita - pos;
        c.yaw = Mathf.Atan2(hacia.x, hacia.z) * Mathf.Rad2Deg;
        c.animo = alLlegar;
    }

    // Se va por la puerta y desaparece
    IEnumerator Retirar(Caminante c)
    {
        if (!c) yield break;
        yield return CaminarA(c, new[] { new Vector3(13.4f, 0, 0.9f), PuertaEvento }, Animo.Parado, 2.4f);
        Extras.Quitar(c);
    }

    IEnumerator EventoMariachi()
    {
        var junto = Lugares.MesaCita + new Vector3(1.5f, 0, 1.0f);
        var c = Extras.Agregar(Extras.Mariachi, PuertaEvento, 0);
        StartCoroutine(CaminarA(c, new[] { new Vector3(13.4f, 0, 0.9f), junto }, Animo.Violin));
        Memorable("Un mariachi le cantó a la mesa equivocada");
        AvisoRed("¡Llegó un mariachi a la mesa de la cita... y nadie lo pidió!");
        yield return new WaitForSeconds(4.5f);
        Sonidos.I?.Ding();
        ella.Expresar(Expresion.Sorprendida, 2.5f);
        yield return Decir(pj.nombre, "¿Tú lo contrataste? Está cantando Las Mañanitas... y no es mi cumpleaños.", 3.2f);
        if (estado == Estado.Cita)
            yield return Pregunta(PasoEvento("¿Y ahora qué hacemos con él?", "Síguele la corriente con humor, sin hacerla pasar vergüenza.",
                O("Ya que está aquí... ¿le pedimos una que te guste?", TipoResp.Acertada),
                O("*Te paras a cantar con él a todo pulmón*", TipoResp.Graciosa),
                O("¡Lárguese, nadie lo llamó!", TipoResp.Trampa),
                O("Sí, fui yo. Sorpresa... de cumpleaños falso.", TipoResp.Fallida)));
        if (respondio && ultimoTipo == TipoResp.Acertada && estado == Estado.Cita)
        {
            string cancion = exp != null && exp.TryGetValue("musica", out var m) ? m : "algo romántico";
            yield return Decir("El mariachi", $"¡Con mucho gusto! Una de {cancion}, para la bella dama.", 2.8f);
        }
        StartCoroutine(Retirar(c));
    }

    IEnumerator EventoRosas()
    {
        var junto = Lugares.MesaCita + new Vector3(-1.2f, 0, 1.1f);
        var c = Extras.Agregar(Extras.Rosero, PuertaEvento, 0);
        StartCoroutine(CaminarA(c, new[] { new Vector3(13.4f, 0, 0.9f), junto }, Animo.Saludando));
        AvisoRed("Un vendedor de rosas se acercó a la mesa de la cita");
        yield return new WaitForSeconds(4f);
        yield return Decir("El de las rosas", "¿Una rosita para la señorita? Nomás cincuenta pesitos, joven.", 3f);
        if (estado == Estado.Cita)
            yield return Pregunta(PasoEvento($"*{pj.nombre} se te queda viendo a ver qué haces*", $"Las flores le dan {(pj.flores.q >= 5 ? "mucho gusto" : pj.flores.q <= 0 ? "igual" : "algo de gusto")}. Cuesta $50.",
                O("Deme una, por favor. *Se la das*", pj.flores.q >= 3 ? TipoResp.Acertada : TipoResp.Cursi),
                O("¿Y si me la deja en 30 y le canto una?", TipoResp.Graciosa),
                O("No, gracias. *Le sonríes al señor*", TipoResp.Neutral),
                O("¡Váyase, aquí no queremos vendedores!", TipoResp.Trampa)));
        if (respondio && (ultimoTipo == TipoResp.Acertada || ultimoTipo == TipoResp.Cursi) && estado == Estado.Cita && dinero >= 50)
        {
            dinero -= 50; cuenta += 50;
            Memorable($"El Galán le compró una rosa a {pj.nombre}");
            Aplicar(pj.flores, "Le regalaste una rosa");
            ella.Aplaudir(1.2f);
        }
        StartCoroutine(Retirar(c));
    }
}
