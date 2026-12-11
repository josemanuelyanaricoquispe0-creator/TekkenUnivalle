using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Lista las texturas mas pesadas del proyecto.</summary>
public static class InformeTexturas
{
    public static void Correr()
    {
        var sb = new StringBuilder();
        long total = 0;
        foreach (var ruta in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && (p.EndsWith(".glb") || p.EndsWith(".png") || p.EndsWith(".jpg"))))
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ruta))
                if (o is Texture2D t)
                {
                    long b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                    total += b;
                    sb.AppendLine($"{b / 1048576f,8:F1} MB  {t.width}x{t.height} {t.format} mip={t.mipmapCount}  {ruta} :: {t.name}");
                }
        File.WriteAllText("texturas.txt", $"TOTAL {total / 1048576f:F0} MB\n" + string.Join("\n", sb.ToString().Split('\n').OrderByDescending(l => l.Length > 10 && float.TryParse(l.Substring(0, 8).Trim(), out var x) ? x : 0)));
    }
}
