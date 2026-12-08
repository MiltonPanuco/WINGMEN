// Luz ambiente para el shader caricatura (WINGMEN/Toon). Funciona también en el editor.
using UnityEngine;

[ExecuteAlways]
public class Ambiente : MonoBehaviour
{
    public Color color = new Color(0.32f, 0.26f, 0.38f);

    void OnEnable() => Aplicar();
    void OnValidate() => Aplicar();

    public void Aplicar() => Shader.SetGlobalColor("_AmbienteToon", color);
}
