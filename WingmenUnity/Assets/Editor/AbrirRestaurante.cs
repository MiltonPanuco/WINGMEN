using UnityEditor;
using UnityEditor.SceneManagement;

// Si el editor arranca con una escena vacía ("Untitled"), abre el restaurante.
[InitializeOnLoad]
public static class AbrirRestaurante
{
    const string Ruta = "Assets/Scenes/Restaurante.unity";

    static AbrirRestaurante()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var activa = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(activa.path) && !activa.isDirty)
                EditorSceneManager.OpenScene(Ruta);
        };
    }

    [MenuItem("Flores y Plomería/Abrir restaurante")]
    static void Abrir()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(Ruta);
    }
}
