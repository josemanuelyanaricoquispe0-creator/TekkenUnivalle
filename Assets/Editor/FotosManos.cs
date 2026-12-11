using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Lámina de cerca de cada peleador en varias poses, para revisar manos y brazos.</summary>
public static class FotosManos
{
    public static void Todas()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var carpeta = "D:/TekkenUnivalle/fotos_manos";
        Directory.CreateDirectory(carpeta);
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f);
        cam.fieldOfView = 28;
        const int L = 400;
        var rt = new RenderTexture(L, L, 24);
        string[] poses = { "guardia", "jab", "recto", "bloqueo", "intro", "gana" };
        foreach (var id in new[] { "erick", "german", "guido", "donramon" })
        {
            var hoja = new Texture2D(L * poses.Length, L * 2, TextureFormat.RGB24, false);
            for (int i = 0; i < poses.Length; i++)
            {
                var raiz = new GameObject("raiz");
                var m = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Peleadores/{id}.glb"), raiz.transform);
                var c = new Cuerpo(raiz.transform, m);
                float manos = 1f;
                if (poses[i] == "guardia") c.Muestrear("box1", 0);
                else if (poses[i] == "jab") c.Muestrear("box1", Anim.Buscar("box1").impacto);
                else if (poses[i] == "recto") c.Muestrear("box2", Anim.Buscar("box2").impacto);
                else if (poses[i] == "bloqueo") c.Muestrear("bloqueo", c.Cuadros("bloqueo") * 0.7f);
                else if (poses[i] == "intro") { c.Aplicar(Pose.Brazos, true); manos = 0.3f; }
                else { c.Aplicar(Pose.Victoria, true); manos = 0f; }
                c.Manos(manos);
                c.Munecas();
                c.Despejar();
                var pecho = c.Punto("Spine02");
                for (int v = 0; v < 2; v++)
                {
                    var dir = Quaternion.Euler(0, v == 0 ? 20 : 100, 0) * Vector3.forward;
                    cam.transform.position = pecho + dir * 2.6f + Vector3.up * 0.15f;
                    cam.transform.LookAt(pecho);
                    if (v == 1)
                    {
                        var mano = c.Punto("L_Mid1");
                        cam.transform.position = mano + dir * 0.55f + Vector3.up * 0.12f;
                        cam.transform.LookAt(mano);
                    }
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    hoja.ReadPixels(new Rect(0, 0, L, L), i * L, (1 - v) * L);
                    RenderTexture.active = null;
                }
                Object.DestroyImmediate(raiz);
            }
            File.WriteAllBytes($"{carpeta}/{id}.png", hoja.EncodeToPNG());
        }
        Debug.Log("FOTOS LISTAS");
    }
}
