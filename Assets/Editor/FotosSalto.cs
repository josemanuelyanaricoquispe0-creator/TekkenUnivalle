using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Lámina de lado y en diagonal del salto largo de cada peleador, cuadro a cuadro.</summary>
public static class FotosSalto
{
    public static void Todas()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var carpeta = "D:/TekkenUnivalle/fotos_salto";
        Directory.CreateDirectory(carpeta);
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f);
        cam.orthographic = true;
        cam.orthographicSize = 1.4f;
        const int W = 260, A = 420;
        var rt = new RenderTexture(W, A, 24);
        var piso = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piso.transform.localScale = new Vector3(8, 0.02f, 8);
        piso.transform.position = new Vector3(0, -0.04f, 0);
        int[] cuadros = { 0, 3, 5, 10, 16, 24, 32, 39, 43, 46, 50, 52 };
        const int impulso = Peleador.Impulso, vuelo = 38, caida = Peleador.Caida;
        foreach (var id in new[] { "erick", "german", "guido", "donramon" })
        {
            var hoja = new Texture2D(W * cuadros.Length, A * 2, TextureFormat.RGB24, false);
            for (int i = 0; i < cuadros.Length; i++)
            {
                // un muñeco nuevo por foto: Unity no vuelve a deformar el mismo dentro de un cuadro
                var raiz = new GameObject("raiz");
                var m = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Peleadores/{id}.glb"), raiz.transform);
                var c = new Cuerpo(raiz.transform, m);
                for (int t = 0; t <= cuadros[i]; t++)
                {
                    float u = Mathf.Clamp01((t - impulso) / (float)vuelo);
                    bool enVuelo = t > impulso && t <= impulso + vuelo;
                    raiz.transform.position = Vector3.up * (4f * u * (1f - u) * 0.62f);
                    c.Muestrear("box1", 0);
                    if (t > 0) c.PosarSalto(t, impulso, vuelo, caida);
                    c.Mezclar(0.6f, !enVuelo);
                    c.Manos(1f);
                    c.Munecas();
                    c.Despejar();
                }
                for (int v = 0; v < 2; v++)
                {
                    var dir = Quaternion.Euler(0, v == 0 ? 90 : 35, 0) * Vector3.forward;
                    cam.transform.position = new Vector3(0, 1.2f, 0) + dir * 4f;
                    cam.transform.rotation = Quaternion.LookRotation(-dir);
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    hoja.ReadPixels(new Rect(0, 0, W, A), i * W, (1 - v) * A);
                    RenderTexture.active = null;
                }
                Object.DestroyImmediate(raiz);
            }
            File.WriteAllBytes($"{carpeta}/{id}.png", hoja.EncodeToPNG());
        }
        Debug.Log("FOTOS LISTAS");
    }
}
