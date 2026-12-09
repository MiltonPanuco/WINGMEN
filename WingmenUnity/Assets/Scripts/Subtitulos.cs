// Subtítulos para los compañeros: lo que se dice en la mesa (Ella y el Galán) y lo que el Galán oye por el
// audífono. El Galán ya tiene su cuadro de diálogo; en la consola de la Van y en la barra ya se ve la plática,
// así que ahí no se repite. Se apagan en F1 › General › Subtítulos.
using UnityEngine;

public class Subtitulos : MonoBehaviour
{
    string ultimo = ""; float desde;

    void OnGUI()
    {
        var r = Red.I;
        if (!Config.Subtitulos || r == null || r.Modo != ModoJuego.Wingman || !r.RolAsignado) return;
        if (MenuPausa.Abierta || PanelConfig.Abierto) return;
        if ((r.van && r.van.EnConsola) || (Interaccion.I && Interaccion.I.EnBarra)) return;
        var f = r.UltimaFoto;
        if (f == null || f.fase < 2) return;

        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float W = Screen.width / escala, H = 720;
        GUI.depth = -3;

        float y = H - 150;
        if (!string.IsNullOrEmpty(f.subTexto))
        {
            if (f.subTexto != ultimo) { ultimo = f.subTexto; desde = Time.time; }
            string quien = string.IsNullOrEmpty(f.subQuien) ? "" : (f.subQuien == "Tú" ? "Galán" : f.subQuien) + ": ";
            Linea(W, y, quien, f.subTexto, new Color(1f, 0.85f, 0.92f));
            y -= 44;
        }
        if (!string.IsNullOrEmpty(f.audifono)) Linea(W, y, "Audífono: ", f.audifono, new Color(0.6f, 0.95f, 0.9f));
    }

    static void Linea(float W, float y, string quien, string texto, Color c)
    {
        string t = $"<b>{quien}</b>{texto}";
        float ancho = Mathf.Min(820, Estilo.Ancho(quien + texto, 17, false) + 40);
        var r = new Rect(W / 2 - ancho / 2, y, ancho, 38);
        Estilo.Rect(r, new Color(0, 0, 0, 0.62f), 10);
        Estilo.Texto(r, t, 17, c, TextAnchor.MiddleCenter);
    }
}
