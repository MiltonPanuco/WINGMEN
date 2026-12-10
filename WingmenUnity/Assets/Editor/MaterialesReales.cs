// Comedor más realista: pasa algunos materiales del comedor (piso, papel tapiz, manteles, madera, tela)
// del sombreado de caricatura a materiales físicos (URP Lit) con texturas de Poly Haven (CC0):
// madera de mesa, lino, terciopelo y yeso fino. Los dibujos (ajedrez, cuadros, papel tapiz) se quedan;
// solo ganan relieve y brillo de verdad. Se corre sola al final de ConstructorEscena.Construir,
// o a mano: -executeMethod MaterialesReales.Aplicar
using UnityEditor;
using UnityEngine;

public static class MaterialesReales
{
    const string Mats = "Assets/Materiales/";
    const string Tex = "Assets/Realista/Texturas/Cuartos/";

    [MenuItem("Flores y Plomería/Comedor realista")]
    public static void Aplicar()
    {
        AssetDatabase.Refresh();
        var madera = T("wood_table_001_color"); var maderaN = T("wood_table_001_normal");
        var lino = T("rough_linen_color"); var linoN = T("rough_linen_normal");
        var velvetN = T("velour_velvet_normal");
        var yesoN = T("white_plaster_02_normal");

        // Madera: la textura ya es café; el color original solo la oscurece o aclara un poco
        foreach (var (n, tono, rep) in new[] { ("Barra", 0.95f, 3f), ("Madera oscura", 0.6f, 1f), ("Madera puesto", 0.9f, 1f),
                                               ("Madera repisa", 0.85f, 2f), ("Madera silla", 0.7f, 1f), ("Tabla", 1f, 1f),
                                               ("Panel barra", 0.75f, 3f), ("Marco", 0.8f, 1f) })
            Lit(n, madera, maderaN, 0.42f, 1f, new Color(tono, tono, tono), new Vector2(rep, rep));

        // Telas: el dibujo de siempre con relieve de lino o terciopelo
        Lit("Mantel", null, linoN, 0.12f, 0.9f, null, null);
        Lit("Mantel cita", lino, linoN, 0.15f, 0.9f, new Color(1f, 0.5f, 0.68f), new Vector2(3, 3));
        Lit("Cortina", null, linoN, 0.1f, 0.8f, null, new Vector2(4, 4));
        Lit("Silla", null, velvetN, 0.32f, 0.7f, null, new Vector2(2, 2));
        Lit("Cojin banco", null, velvetN, 0.3f, 0.7f, null, new Vector2(2, 2));

        // Paredes y piso: el dibujo se queda; el piso brilla como loseta encerada
        Lit("Papel tapiz norte", null, yesoN, 0.2f, 0.35f, null, null);
        Lit("Papel tapiz oeste", null, yesoN, 0.2f, 0.35f, null, null);
        Lit("Piso ajedrez", null, yesoN, 0.68f, 0.2f, null, null);

        AssetDatabase.SaveAssets();
        Debug.Log("WINGMEN: comedor con materiales realistas");
    }

    static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n + ".jpg");

    // Cambia el material a URP Lit. color null = conserva el de antes; baseMap null = conserva la textura de antes.
    static void Lit(string nombre, Texture2D baseMap, Texture2D normal, float liso, float relieve, Color? color, Vector2? repetir)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + nombre + ".mat");
        if (!m) { Debug.LogWarning("WINGMEN: no encontré el material " + nombre); return; }
        var antes = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
        var texAntes = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
        var escala = m.HasProperty("_BaseMap") ? m.GetTextureScale("_BaseMap") : Vector2.one;
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", baseMap ? baseMap : texAntes);
        m.SetTextureScale("_BaseMap", repetir ?? escala);
        m.SetColor("_BaseColor", color ?? antes);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", 0f);
        if (normal)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", relieve);
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetColor("_EmissionColor", Color.black);
        m.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(m);
    }
}
