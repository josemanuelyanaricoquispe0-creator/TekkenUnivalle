using System.Collections.Generic;
using UnityEngine;

/// <summary>Cadena propia de un peleador. Pasos: 1 2 puños, 3 4 patadas, f2 adelante+2, df2 abajo-adelante+puño.</summary>
public class Combo
{
    public string nombre;
    public string[] pasos;
    public Golpe[] golpes;

    static Combo C(string nombre, string pasos, params Golpe[] golpes) => new Combo { nombre = nombre, pasos = pasos.Split(' '), golpes = golpes };

    public static Combo[] De(string id)
    {
        switch (id)
        {
            case "german": return new[]
            {
                C("Uno dos", "1 1 2", Golpe.Jab, Golpe.Jab, Golpe.Recto),
                C("Gancho del rector", "1 2 f2", Golpe.Jab, Golpe.Recto, Golpe.Gancho),
                C("Boxeo en el aire", "df2 1 1 2", Golpe.Uppercut, Golpe.Jab, Golpe.Jab, Golpe.Recto),
            };
            case "guido": return new[]
            {
                C("Golpe doble", "1 2", Golpe.Jab, Golpe.Recto),
                C("Aplanadora", "f2 2 4", Golpe.Gancho, Golpe.Recto, Golpe.Patada),
                C("Examen final", "df2 1 2", Golpe.Uppercut, Golpe.Jab, Golpe.Recto),
            };
            case "donramon": return new[]
            {
                C("Tres cachetadas", "1 1 1", Golpe.Jab, Golpe.Jab, Golpe.Gancho),
                C("Berrinche", "3 2 4", Golpe.Patada, Golpe.Recto, Golpe.Alta),
                C("Toma lo que es tuyo", "df2 1 1 4", Golpe.Uppercut, Golpe.Jab, Golpe.Jab, Golpe.Alta),
            };
            default: return new[]
            {
                C("Triple patada", "3 3 4", Golpe.Patada, Golpe.Patada, Golpe.Alta),
                C("Cuatro tiempos", "1 2 3 4", Golpe.Jab, Golpe.Recto, Golpe.Patada, Golpe.Alta),
                C("Lluvia de patadas", "df2 3 3 4", Golpe.Uppercut, Golpe.Patada, Golpe.Patada, Golpe.Alta),
            };
        }
    }

    static bool Empieza(Combo c, List<string> historia)
    {
        if (c.pasos.Length < historia.Count) return false;
        for (int i = 0; i < historia.Count; i++) if (c.pasos[i] != historia[i]) return false;
        return true;
    }

    /// <summary>Combos que todavia admiten otro paso despues de lo ya pulsado.</summary>
    public static List<Combo> Siguen(string id, List<string> historia)
    {
        var r = new List<Combo>();
        if (historia.Count == 0) return r;
        foreach (var c in De(id)) if (c.pasos.Length > historia.Count && Empieza(c, historia)) r.Add(c);
        return r;
    }

    public static Combo Completo(string id, List<string> historia)
    {
        foreach (var c in De(id)) if (c.pasos.Length == historia.Count && Empieza(c, historia)) return c;
        return null;
    }

    /// <summary>Los mismos pasos en un mando tipo Xbox.</summary>
    public string Botones()
    {
        var r = new List<string>();
        foreach (var p in pasos)
            r.Add(p == "1" ? "X" : p == "2" ? "Y" : p == "3" ? "A" : p == "4" ? "B" : p == "f2" ? "Ad+Y" : "Diag+Y");
        return string.Join(" ", r);
    }

    /// <summary>Teclas del jugador 1, para la lista de golpes.</summary>
    public string Teclas()
    {
        var r = new List<string>();
        foreach (var p in pasos)
            r.Add(p == "1" ? "U" : p == "2" ? "I" : p == "3" ? "J" : p == "4" ? "K" : p == "f2" ? "D+I" : "S+D+I");
        return string.Join(", ", r);
    }
}

/// <summary>Agarre propio: poses del que agarra y momentos en los que hace daño.</summary>
public class Llaveo
{
    public struct Marca { public int t; public Pose pose; }
    public struct Impacto { public int t, dano; public bool lanza; public float arriba, atras; public string hueso; }

    public string nombre;
    public int dura;
    public float distancia = 1f;
    public int alza, baja;          // cuadros en los que levanta al rival
    public float altura;
    public bool victimaDoblada = true;
    public Marca[] poses;
    public Impacto[] impactos;

    static Marca M(int t, Pose p) => new Marca { t = t, pose = p };
    static Impacto I(int t, int dano, string hueso) => new Impacto { t = t, dano = dano, hueso = hueso };
    static Impacto F(int t, int dano, string hueso, float arriba, float atras) => new Impacto { t = t, dano = dano, hueso = hueso, lanza = true, arriba = arriba, atras = atras };

    static Pose Con(Pose p, System.Action<Pose[]> cambio) { var a = new[] { p }; cambio(a); return a[0]; }

    static Pose Cabezazo => Con(Pose.Agarre, p => { p[0].inclina = 38; p[0].cadera = new Vector3(0, 0, 0.12f); });
    static Pose Atras => Con(Pose.Agarre, p => { p[0].inclina = -10; });
    static Pose Cargar => Con(Pose.Agachado, p =>
    {
        p[0].inclina = 30;
        p[0].bI = new Vector3(-0.28f, -0.45f, 0.85f).normalized; p[0].aI = new Vector3(0.18f, 0.1f, 0.98f).normalized;
        p[0].bD = new Vector3(0.28f, -0.45f, 0.85f).normalized; p[0].aD = new Vector3(-0.18f, 0.1f, 0.98f).normalized;
    });
    static Pose Alzar => Con(Pose.Agarre, p =>
    {
        p[0].inclina = -12;
        p[0].bI = new Vector3(-0.3f, 0.35f, 0.89f).normalized; p[0].aI = new Vector3(0.12f, 0.75f, 0.65f).normalized;
        p[0].bD = new Vector3(0.3f, 0.35f, 0.89f).normalized; p[0].aD = new Vector3(-0.12f, 0.75f, 0.65f).normalized;
    });
    static Pose PunoArriba => Con(Pose.Agarre, p =>
    {
        p[0].inclina = -6;
        p[0].bD = new Vector3(0.35f, 0.75f, 0.56f).normalized; p[0].aD = new Vector3(-0.2f, 0.95f, 0.2f).normalized;
    });
    static Pose Coscorron => Con(Pose.Agarre, p =>
    {
        p[0].inclina = 20;
        p[0].bD = new Vector3(0.2f, 0.42f, 0.89f).normalized; p[0].aD = new Vector3(-0.2f, 0.02f, 0.98f).normalized;
    });

    public static Llaveo De(string id)
    {
        switch (id)
        {
            case "german": return new Llaveo
            {
                nombre = "Cabezazo y gancho", dura = 66, distancia = 0.82f, victimaDoblada = false,
                poses = new[] { M(0, Pose.Agarre), M(10, Atras), M(18, Cabezazo), M(28, Pose.GanchoCarga), M(40, Pose.Uppercut), M(54, Pose.Guardia) },
                impactos = new[] { I(20, 12, "Head"), F(40, 20, "Head", 3f, 1.6f) },
            };
            case "guido": return new Llaveo
            {
                nombre = "Azote de laboratorio", dura = 78, distancia = 0.82f, alza = 24, baja = 46, altura = 0.55f,
                poses = new[] { M(0, Pose.Agarre), M(14, Cargar), M(32, Alzar), M(48, Cargar), M(64, Pose.Guardia) },
                impactos = new[] { F(46, 32, "Spine01", -3f, 0.6f) },
            };
            case "donramon": return new Llaveo
            {
                nombre = "Coscorrón", dura = 88, distancia = 0.86f,
                poses = new[] { M(0, Pose.Agarre), M(16, PunoArriba), M(24, Coscorron), M(34, PunoArriba), M(42, Coscorron), M(56, PunoArriba), M(64, Coscorron), M(76, Pose.Guardia) },
                impactos = new[] { I(24, 8, "Head"), I(42, 8, "Head"), F(64, 14, "Head", 2.4f, 1.8f) },
            };
            default: return new Llaveo
            {
                nombre = "Barrida y patada", dura = 64,
                poses = new[] { M(0, Pose.Agarre), M(14, Pose.Barrido), M(26, Pose.PatadaCarga), M(38, Pose.Patada), M(52, Pose.Guardia) },
                impactos = new[] { F(19, 12, "Spine01", 2.8f, 0.9f), F(39, 20, "Spine01", 2.2f, 2.4f) },
            };
        }
    }

    public Pose En(int t)
    {
        int i = 0;
        while (i + 1 < poses.Length && t >= poses[i + 1].t) i++;
        if (i + 1 >= poses.Length) return poses[i].pose;
        float u = (t - poses[i].t) / (float)(poses[i + 1].t - poses[i].t);
        return Pose.Mezcla(poses[i].pose, poses[i + 1].pose, Mathf.SmoothStep(0, 1, u));
    }
}
