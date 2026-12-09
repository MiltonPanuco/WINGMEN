// Las luces del restaurante según Mundo.Estado.luces: normales, románticas (bajitas y rosadas),
// de fiesta (colores que giran) o apagón (solo quedan las velas y el letrero de afuera).
// Cada quien lo aplica en su pantalla; el estado viene del host.
using System.Collections.Generic;
using UnityEngine;

public class Luces : MonoBehaviour
{
    struct Foco { public Light luz; public Color color; public float intensidad; public bool comedor, siempre; }
    readonly List<Foco> focos = new List<Foco>();
    float mezcla;            // 0 normal .. 1 modo actual (para transiciones suaves)
    int modoVisto;
    Color ambienteBase, toonBase; Color toonActual;
    Ambiente ambiente;

    void Start()
    {
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional) continue;
            var p = l.transform.position;
            bool adentro = p.x > 0 && p.x < 26.5f && p.z > 0 && p.z < 16.5f;
            if (!adentro) continue;
            bool siempre = l.name == "Vela" || l.name.StartsWith("Neon");
            focos.Add(new Foco { luz = l, color = l.color, intensidad = l.intensity, comedor = p.x < 15f, siempre = siempre });
        }
        ambienteBase = RenderSettings.ambientLight;
        ambiente = FindFirstObjectByType<Ambiente>();
        toonBase = toonActual = ambiente ? ambiente.color : new Color(0.32f, 0.26f, 0.38f);
    }

    void Update()
    {
        int modo = Mundo.I ? Mundo.I.Estado.luces : 0;
        if (modo != modoVisto) { modoVisto = modo; mezcla = 0; if (modo == 3) Sonidos.I?.Pop(); }
        mezcla = Mathf.MoveTowards(mezcla, 1f, Time.deltaTime * (modo == 3 ? 6f : 1.5f));
        float t = Time.time;
        for (int i = 0; i < focos.Count; i++)
        {
            var f = focos[i];
            if (!f.luz) continue;
            Color c = f.color; float k = 1f;
            switch (modo)
            {
                case 1: if (f.comedor && !f.siempre) { c = Color.Lerp(f.color, new Color(1f, 0.45f, 0.55f), 0.5f); k = 0.45f; }
                        else if (f.siempre) k = 1.4f; break;
                case 2: if (f.comedor && !f.siempre) { c = Color.HSVToRGB(Mathf.Repeat(t * 0.25f + i * 0.17f, 1f), 0.8f, 1f); k = 0.8f + 0.4f * Mathf.Sin(t * 6f + i); } break;
                case 3: k = f.siempre ? 1.2f : (Random.value < 0.004f ? 0.3f : 0f); break;
            }
            f.luz.color = Color.Lerp(f.luz.color, c, mezcla);
            f.luz.intensity = Mathf.Lerp(f.luz.intensity, f.intensidad * k, mezcla);
        }
        var amb = modo == 3 ? ambienteBase * 0.35f : modo == 1 ? ambienteBase * 0.75f : ambienteBase;
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, amb, mezcla);
        float f2 = modo == 3 ? 0.45f : modo == 1 ? 0.8f : 1f;
        toonActual = Color.Lerp(toonActual, toonBase * f2, mezcla);
        Shader.SetGlobalColor("_AmbienteToon", toonActual);
    }
}
