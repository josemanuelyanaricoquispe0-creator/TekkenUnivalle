using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Genera el ejecutable de Windows en Build/TekkenUnivalle.</summary>
public static class Compilar
{
    [MenuItem("Tekken Univalle/Compilar para Windows")]
    public static void Windows()
    {
        var informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Escenas/Menu.unity" },
            locationPathName = "Build/TekkenUnivalle/TekkenUnivalle.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        if (informe.summary.result != BuildResult.Succeeded) throw new Exception("Fallo la compilacion: " + informe.summary.result);
        Debug.Log("COMPILADO " + informe.summary.totalSize / 1000000 + " MB");
    }
}
