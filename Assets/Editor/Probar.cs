using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Corre las pruebas dentro del editor: Unity.exe -executeMethod Probar.Correr -pruebas archivo.txt</summary>
public static class Probar
{
    public static void Correr()
    {
        EditorSceneManager.OpenScene("Assets/Escenas/Menu.unity");
        EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
    }
}
