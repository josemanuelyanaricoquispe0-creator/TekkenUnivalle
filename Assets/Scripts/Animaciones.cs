using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Clips de Tripo convertidos a poses (ver Peleadores/animaciones/convertir.py).</summary>
public static class Anim
{
    [Serializable] public class Clip { public string nombre; public float fps; public int n, impacto; public float[] datos; }
    [Serializable] class Todos { public Clip[] clips; }

    const int Ancho = 30; // 5 angulos, 8 direcciones y la altura de la cadera
    static Dictionary<string, Clip> clips;

    public static Clip Buscar(string nombre)
    {
        if (clips == null)
        {
            clips = new Dictionary<string, Clip>();
            var texto = Resources.Load<TextAsset>("Animaciones");
            if (texto != null)
                foreach (var c in JsonUtility.FromJson<Todos>(texto.text).clips) clips[c.nombre] = c;
        }
        return clips.TryGetValue(nombre, out var x) ? x : null;
    }

    static Pose Cuadro(Clip c, int i)
    {
        int b = Mathf.Clamp(i, 0, c.n - 1) * Ancho;
        var d = c.datos;
        Vector3 V(int k) => new Vector3(d[b + 5 + k * 3], d[b + 6 + k * 3], d[b + 7 + k * 3]).normalized;
        return new Pose
        {
            giro = d[b], inclina = d[b + 1], ladea = d[b + 2], torso = d[b + 3], pecho = d[b + 4],
            bI = V(0), aI = V(1), bD = V(2), aD = V(3), mI = V(4), pI = V(5), mD = V(6), pD = V(7),
        };
    }

    /// <summary>Pose en un cuadro con decimales del clip.</summary>
    public static Pose En(Clip c, float cuadro)
    {
        int i = Mathf.FloorToInt(cuadro);
        return Pose.Mezcla(Cuadro(c, i), Cuadro(c, i + 1), cuadro - i);
    }
}
