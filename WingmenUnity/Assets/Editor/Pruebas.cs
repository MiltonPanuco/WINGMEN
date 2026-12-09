// Revisión rápida de los datos: genera cientos de citas y busca errores.
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class Pruebas
{
    [MenuItem("Flores y Plomería/Probar datos de la cita")]
    public static void Correr()
    {
        int errores = 0, citas = 0;
        var r = new System.Random(1);
        foreach (char pj in new[] { 'V', 'R', 'M' })
        {
            for (int n = 0; n < 400; n++)
            {
                citas++;
                var e = Datos.GenerarExpediente(pj, r);
                var pasos = Datos.GenerarPasos(pj, e, r);
                if (pasos.Last().tipo != TipoPaso.Despedida) { errores++; Debug.LogError("Falta la despedida"); }
                foreach (var p in pasos.Where(x => x.tipo == TipoPaso.Pregunta))
                {
                    int acertadas = p.opciones.Count(o => o.tipo == TipoResp.Acertada);
                    bool excepcion = p.texto.Contains("casi nadie sepa");
                    if (p.opciones.Count != 4 || (!excepcion && acertadas != 1) || p.opciones.Select(o => o.texto).Distinct().Count() != 4)
                    {
                        errores++;
                        Debug.LogError($"Pregunta con problema ({pj}): {p.texto}");
                    }
                }
            }
        }
        Debug.Log($"WINGMEN: {citas} citas generadas, {errores} errores.");
    }
}
