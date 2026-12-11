using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>Al abrir el proyecto carga la escena del menu, lista para darle Play.</summary>
[InitializeOnLoad]
public static class AbrirMenu
{
    const string Escena = "Assets/Escenas/Menu.unity";

    static AbrirMenu()
    {
        EditorApplication.delayCall += () =>
        {
            if (UnityEngine.Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var activa = SceneManager.GetActiveScene();
            if ((string.IsNullOrEmpty(activa.path) || activa.name == "SampleScene") && !activa.isDirty && File.Exists(Escena))
                EditorSceneManager.OpenScene(Escena);
        };
    }
}
