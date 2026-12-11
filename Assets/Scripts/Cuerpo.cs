using System.Collections.Generic;
using UnityEngine;

/// <summary>Una pose en espacio del peleador: x derecha, y arriba, z adelante.</summary>
public struct Pose
{
    public Vector3 cadera;              // desplazamiento en metros
    public float giro, inclina, ladea, torso, pecho; // grados: cadera Y, espalda X, espalda Z, torso Y, volteo del cuerpo X
    public Vector3 bI, aI, bD, aD;      // brazo y antebrazo izquierdo / derecho
    public Vector3 mI, pI, mD, pD;      // muslo y pantorrilla izquierda / derecha

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z).normalized;

    public static Pose Mezcla(in Pose a, in Pose b, float t)
    {
        Pose r;
        r.cadera = Vector3.LerpUnclamped(a.cadera, b.cadera, t);
        r.giro = Mathf.LerpUnclamped(a.giro, b.giro, t);
        r.inclina = Mathf.LerpUnclamped(a.inclina, b.inclina, t);
        r.ladea = Mathf.LerpUnclamped(a.ladea, b.ladea, t);
        r.torso = Mathf.LerpUnclamped(a.torso, b.torso, t);
        r.pecho = Mathf.LerpUnclamped(a.pecho, b.pecho, t);
        r.bI = Vector3.Slerp(a.bI, b.bI, t); r.aI = Vector3.Slerp(a.aI, b.aI, t);
        r.bD = Vector3.Slerp(a.bD, b.bD, t); r.aD = Vector3.Slerp(a.aD, b.aD, t);
        r.mI = Vector3.Slerp(a.mI, b.mI, t); r.pI = Vector3.Slerp(a.pI, b.pI, t);
        r.mD = Vector3.Slerp(a.mD, b.mD, t); r.pD = Vector3.Slerp(a.pD, b.pD, t);
        return r;
    }

    // ---------------------------------------------------------------- biblioteca
    static Pose? guardia;
    public static Pose Guardia
    {
        get
        {
            if (guardia == null)
            {
                var c = Anim.Buscar("box1");
                guardia = c != null ? Anim.En(c, 0) : Respaldo;
            }
            return guardia.Value;
        }
    }

    static Pose Respaldo => new Pose
    {
        giro = 22, inclina = 7, torso = 4,
        bI = V(-0.28f, -0.82f, 0.46f), aI = V(0.16f, 0.72f, 0.66f),
        bD = V(0.32f, -0.9f, 0.18f), aD = V(-0.3f, 0.84f, 0.45f),
        mI = V(-0.14f, -0.92f, 0.36f), pI = V(-0.04f, -0.98f, -0.12f),
        mD = V(0.2f, -0.94f, -0.24f), pD = V(0.06f, -0.9f, -0.44f),
    };

    public static Pose Parado => new Pose
    {
        bI = V(-0.22f, -0.97f, 0.02f), aI = V(-0.1f, -0.99f, 0.08f),
        bD = V(0.22f, -0.97f, 0.02f), aD = V(0.1f, -0.99f, 0.08f),
        mI = V(-0.09f, -0.99f, 0f), pI = V(-0.04f, -1f, 0f),
        mD = V(0.09f, -0.99f, 0f), pD = V(0.04f, -1f, 0f),
    };

    public static Pose Agachado
    {
        get
        {
            var p = Guardia;
            p.inclina = 24;
            p.mI = V(-0.22f, -0.22f, 0.95f); p.pI = V(-0.02f, -0.93f, -0.36f);
            p.mD = V(0.3f, -0.5f, 0.8f); p.pD = V(0.06f, -0.4f, -0.92f);
            return p;
        }
    }

    public static Pose Bloqueo
    {
        get
        {
            var p = Guardia;
            p.inclina = -6;
            p.bI = V(-0.14f, -0.52f, 0.84f); p.aI = V(0.3f, 0.95f, 0.12f);
            p.bD = V(0.14f, -0.52f, 0.84f); p.aD = V(-0.3f, 0.95f, 0.12f);
            return p;
        }
    }

    public static Pose BloqueoBajo
    {
        get
        {
            var p = Agachado;
            p.bI = V(-0.1f, -0.85f, 0.5f); p.aI = V(0.45f, -0.1f, 0.9f);
            p.bD = V(0.1f, -0.85f, 0.5f); p.aD = V(-0.45f, -0.1f, 0.9f);
            return p;
        }
    }

    public static Pose Jab
    {
        get
        {
            var p = Guardia;
            p.giro = 34; p.torso = 22; p.inclina = 10; p.cadera = new Vector3(0, 0, 0.1f);
            p.bI = V(-0.04f, 0.02f, 1f); p.aI = V(0.02f, 0.03f, 1f);
            return p;
        }
    }

    public static Pose RectoCarga { get { var p = Guardia; p.giro = 38; p.torso = 18; p.bD = V(0.55f, -0.7f, -0.45f); p.aD = V(-0.25f, 0.5f, 0.83f); return p; } }

    public static Pose Recto
    {
        get
        {
            var p = Guardia;
            p.giro = -18; p.torso = -30; p.inclina = 15; p.cadera = new Vector3(0, 0, 0.2f);
            p.bD = V(-0.08f, 0.02f, 1f); p.aD = V(-0.1f, 0.02f, 1f);
            p.mD = V(0.14f, -0.88f, -0.45f); p.pD = V(0.04f, -0.8f, -0.6f);
            return p;
        }
    }

    public static Pose GanchoCarga { get { var p = Agachado; p.giro = 40; p.torso = 20; p.bD = V(0.5f, -0.85f, -0.2f); p.aD = V(0.1f, -0.2f, 0.97f); return p; } }

    public static Pose Gancho
    {
        get
        {
            var p = Guardia;
            p.giro = -20; p.torso = -28; p.inclina = 26; p.cadera = new Vector3(0, 0, 0.3f);
            p.bD = V(0.25f, -0.55f, 0.8f); p.aD = V(-0.55f, 0.18f, 0.8f);
            p.mI = V(-0.14f, -0.7f, 0.7f); p.pI = V(-0.04f, -0.96f, -0.25f);
            return p;
        }
    }

    public static Pose Uppercut
    {
        get
        {
            var p = Guardia;
            p.giro = -15; p.torso = -22; p.inclina = -10; p.cadera = new Vector3(0, 0, 0.25f);
            p.bD = V(0.12f, 0.22f, 0.96f); p.aD = V(-0.08f, 0.98f, 0.2f);
            p.mD = V(0.12f, -0.98f, -0.1f); p.pD = V(0.04f, -0.98f, -0.2f);
            return p;
        }
    }

    public static Pose PatadaCarga
    {
        get
        {
            var p = Guardia;
            p.inclina = -4;
            p.mI = V(-0.1f, -0.05f, 1f); p.pI = V(0f, -0.95f, -0.3f);
            p.mD = V(0.08f, -1f, -0.06f); p.pD = V(0.02f, -1f, 0f);
            return p;
        }
    }

    public static Pose Patada
    {
        get
        {
            var p = PatadaCarga;
            p.inclina = -20; p.cadera = new Vector3(0, 0, 0.18f);
            p.mI = V(-0.08f, 0.04f, 1f); p.pI = V(-0.02f, 0.08f, 1f);
            p.bI = V(-0.6f, -0.7f, 0.2f); p.bD = V(0.6f, -0.75f, -0.1f);
            return p;
        }
    }

    public static Pose AltaCarga
    {
        get
        {
            var p = Guardia;
            p.giro = -10; p.inclina = -8;
            p.mD = V(0.7f, -0.2f, 0.55f); p.pD = V(0.35f, -0.45f, -0.82f);
            p.mI = V(-0.1f, -0.99f, 0.05f); p.pI = V(-0.03f, -1f, 0f);
            return p;
        }
    }

    public static Pose Alta
    {
        get
        {
            var p = AltaCarga;
            p.giro = -62; p.torso = -10; p.inclina = -16; p.ladea = 26; p.cadera = new Vector3(0, 0, 0.12f);
            p.mD = V(0.06f, 0.42f, 0.9f); p.pD = V(-0.16f, 0.5f, 0.85f);
            p.bI = V(-0.55f, -0.6f, 0.55f); p.aI = V(0.2f, 0.6f, 0.7f);
            p.bD = V(0.7f, -0.7f, -0.15f); p.aD = V(0.5f, -0.5f, -0.4f);
            return p;
        }
    }

    public static Pose Barrido
    {
        get
        {
            var p = Agachado;
            p.giro = -35; p.inclina = 8;
            p.mI = V(-0.4f, -0.12f, 0.9f); p.pI = V(0f, -0.92f, -0.4f);
            p.mD = V(0.14f, -0.52f, 0.84f); p.pD = V(-0.18f, -0.46f, 0.87f);
            return p;
        }
    }

    public static Pose JabAgachado { get { var p = Agachado; p.torso = 20; p.bI = V(-0.04f, -0.08f, 1f); p.aI = V(0f, -0.05f, 1f); return p; } }

    public static Pose Salto
    {
        get
        {
            var p = Guardia;
            p.mI = V(-0.12f, -0.45f, 0.88f); p.pI = V(-0.02f, -0.85f, -0.52f);
            p.mD = V(0.15f, -0.7f, 0.7f); p.pD = V(0.04f, -0.55f, -0.83f);
            return p;
        }
    }

    public static Pose Rodillazo
    {
        get
        {
            var p = Guardia;
            p.inclina = -24; p.giro = -20;
            p.mD = V(0.08f, 0.55f, 0.83f); p.pD = V(0f, 0.82f, 0.57f);
            p.mI = V(-0.1f, -0.9f, -0.4f); p.pI = V(-0.02f, -0.5f, -0.86f);
            p.bI = V(-0.7f, -0.3f, 0.5f); p.bD = V(0.75f, -0.3f, -0.2f);
            return p;
        }
    }

    public static Pose Agarre
    {
        get
        {
            var p = Guardia;
            p.giro = 0; p.torso = 0; p.inclina = 18; p.cadera = new Vector3(0, 0, 0.15f);
            p.bI = V(-0.25f, -0.15f, 0.95f); p.aI = V(0.2f, 0.12f, 0.97f);
            p.bD = V(0.25f, -0.15f, 0.95f); p.aD = V(-0.2f, 0.12f, 0.97f);
            return p;
        }
    }

    public static Pose Lanzando { get { var p = Agarre; p.giro = -60; p.torso = -30; p.inclina = 38; p.bI = V(0.3f, -0.5f, 0.8f); p.bD = V(0.8f, -0.5f, 0.2f); return p; } }

    public static Pose GolpeCabeza
    {
        get
        {
            var p = Guardia;
            p.inclina = -28; p.torso = -14; p.cadera = new Vector3(0, 0, -0.12f);
            p.bI = V(-0.55f, -0.8f, 0.1f); p.aI = V(-0.2f, 0.1f, 0.95f);
            p.bD = V(0.6f, -0.75f, -0.2f); p.aD = V(0.2f, -0.2f, 0.9f);
            return p;
        }
    }

    public static Pose GolpeCuerpo
    {
        get
        {
            var p = Guardia;
            p.inclina = 36; p.cadera = new Vector3(0, 0, -0.14f);
            p.bI = V(-0.25f, -0.85f, 0.45f); p.aI = V(0.7f, -0.2f, 0.68f);
            p.bD = V(0.25f, -0.85f, 0.45f); p.aD = V(-0.7f, -0.2f, 0.68f);
            return p;
        }
    }

    public static Pose Aire
    {
        get
        {
            var p = Parado;
            p.pecho = -48; p.inclina = -14; p.cadera = new Vector3(0, -0.22f, 0); // cuerpo bajo: queda a la altura de los puños
            p.bI = V(-0.8f, 0.1f, 0.5f); p.aI = V(-0.4f, 0.6f, 0.6f);
            p.bD = V(0.8f, 0.2f, 0.4f); p.aD = V(0.4f, 0.7f, 0.5f);
            p.mI = V(-0.2f, -0.9f, -0.35f); p.pI = V(-0.1f, -0.55f, -0.83f); // piernas colgando, no hacia el rival
            p.mD = V(0.2f, -0.8f, -0.57f); p.pD = V(0.1f, -0.4f, -0.91f);
            return p;
        }
    }

    public static Pose Tendido
    {
        get
        {
            var p = Parado;
            p.pecho = -90;
            p.bI = V(-0.8f, -0.55f, 0.05f); p.aI = V(-0.7f, -0.7f, 0.05f);
            p.bD = V(0.85f, -0.5f, 0.05f); p.aD = V(0.75f, -0.65f, 0.05f);
            p.mI = V(-0.18f, -0.98f, 0.02f); p.mD = V(0.18f, -0.98f, 0.02f);
            return p;
        }
    }

    public static Pose Victoria
    {
        get
        {
            var p = Parado;
            p.inclina = -5; p.torso = -8;
            p.bD = V(0.28f, 0.94f, 0.18f); p.aD = V(-0.05f, 1f, 0.05f);
            p.bI = V(-0.5f, -0.85f, 0.1f); p.aI = V(0.55f, -0.35f, 0.35f);
            return p;
        }
    }

    public static Pose Brazos
    {
        get
        {
            var p = Parado;
            p.inclina = -4;
            p.bI = V(-0.3f, -0.9f, 0.32f); p.aI = V(0.96f, 0.05f, 0.28f);
            p.bD = V(0.3f, -0.9f, 0.32f); p.aD = V(-0.96f, 0.14f, 0.24f);
            p.mI = V(-0.14f, -0.99f, 0f); p.mD = V(0.14f, -0.99f, 0f);
            return p;
        }
    }
}

/// <summary>Coloca los huesos del esqueleto de Tripo segun una pose.</summary>
public partial class Cuerpo
{
    Vector3 caderaReposo;
    public readonly Transform raiz;
    readonly Dictionary<string, Transform> huesos = new Dictionary<string, Transform>();
    readonly Dictionary<Transform, Quaternion> local = new Dictionary<Transform, Quaternion>();
    readonly Dictionary<Transform, Quaternion> enRaiz = new Dictionary<Transform, Quaternion>();
    readonly Vector3 caderaLocal;
    readonly float tobillo;
    readonly Transform cadera, cintura, espalda, cabeza;

    Transform H(string n) => huesos[n];

    public Vector3 Punto(string hueso) => huesos[hueso].position;

    public Cuerpo(Transform raiz, GameObject modelo)
    {
        this.raiz = raiz;
        foreach (var t in modelo.GetComponentsInChildren<Transform>(true))
        {
            huesos[t.name] = t;
        }
        foreach (var r in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
        foreach (var kv in huesos)
            if (EsDedo(kv.Key)) abierto[kv.Value] = kv.Value.localRotation;
        Puno("L");
        Puno("R");
        foreach (var t in huesos.Values)
        {
            local[t] = t.localRotation;
            enRaiz[t] = Quaternion.Inverse(raiz.rotation) * t.rotation;
        }
        cadera = H("Hip");
        cintura = H("Waist");
        espalda = H("Spine01");
        cabeza = H("Head");
        caderaReposo = cadera.localPosition;
        caderaLocal = raiz.InverseTransformPoint(cadera.position);
        tobillo = raiz.InverseTransformPoint(H("L_Foot").position).y;
        PrepararClips(modelo);
    }

    /// <summary>Cierra los dedos hacia la palma de este modelo, sea cual sea su postura de reposo.</summary>
    void Puno(string l)
    {
        if (!Palma(l, out _, out var palma)) return;
        foreach (var dedo in new[] { "Index", "Mid", "Ring", "Pinky" })
        {
            if (!huesos.ContainsKey($"{l}_{dedo}1") || !huesos.ContainsKey($"{l}_{dedo}3")) continue;
            var a = H($"{l}_{dedo}1");
            var b = H($"{l}_{dedo}2");
            var c = H($"{l}_{dedo}3");
            var eje = Vector3.Cross((b.position - a.position).normalized, palma).normalized;
            a.rotation = Quaternion.AngleAxis(70, eje) * a.rotation;
            b.rotation = Quaternion.AngleAxis(80, eje) * b.rotation;
            c.rotation = Quaternion.AngleAxis(50, eje) * c.rotation;
        }
        // el pulgar se recoge por delante de los dedos
        if (!huesos.ContainsKey($"{l}_Thumb1") || !huesos.ContainsKey($"{l}_Thumb2")) return;
        var p1 = H($"{l}_Thumb1");
        var p2 = H($"{l}_Thumb2");
        // cada falange apunta cruzando por encima de los dedos cerrados
        void Doblar(Transform hueso, Transform punta, Vector3 meta, float cuanto)
            => hueso.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(punta.position - hueso.position, meta - hueso.position), cuanto) * hueso.rotation;
        Doblar(p1, p2, H($"{l}_Index1").position + palma * 0.032f, 0.8f);
        if (huesos.TryGetValue($"{l}_Thumb3", out var p3))
        {
            Doblar(p2, p3, H($"{l}_Mid2").position + palma * 0.012f, 0.85f);
            var siguiente = p3.childCount > 0 ? p3.GetChild(0) : null;
            if (siguiente != null) Doblar(p3, siguiente, H($"{l}_Ring2").position + palma * 0.01f, 0.8f);
            else p3.rotation = Quaternion.FromToRotation(p3.position - p2.position, Vector3.Slerp(p3.position - p2.position, H($"{l}_Ring2").position - p3.position, 0.6f)) * p3.rotation;
        }
    }

    void GirarEnRaiz(Transform t, Quaternion q) => t.rotation = raiz.rotation * q * Quaternion.Inverse(raiz.rotation) * t.rotation;

    void Apuntar(string hueso, string hijo, Vector3 dir, Quaternion volteo)
    {
        var h = H(hueso);
        var actual = H(hijo).position - h.position;
        var meta = raiz.rotation * (volteo * dir);
        h.rotation = Quaternion.FromToRotation(actual, meta) * h.rotation;
    }

    /// <summary>apoyar: baja o sube el cuerpo para que el pie mas bajo toque el piso.</summary>
    public void Aplicar(in Pose p, bool apoyar)
    {
        foreach (var kv in local) kv.Key.localRotation = kv.Value;
        var volteo = Quaternion.Euler(p.pecho, 0, 0);
        cadera.position = raiz.TransformPoint(caderaLocal + p.cadera);
        cadera.rotation = raiz.rotation * volteo * Quaternion.Euler(0, p.giro, 0) * enRaiz[cadera];
        var medio = Quaternion.Euler(p.inclina * 0.5f, p.torso * 0.5f, p.ladea * 0.5f);
        GirarEnRaiz(cintura, medio);
        GirarEnRaiz(espalda, medio);
        cabeza.rotation = raiz.rotation * volteo * Quaternion.Euler(p.inclina * 0.25f, 0, 0) * enRaiz[cabeza];

        Apuntar("L_Upperarm", "L_Forearm", p.bI, volteo);
        Apuntar("L_Forearm", "L_Hand", p.aI, volteo);
        Apuntar("R_Upperarm", "R_Forearm", p.bD, volteo);
        Apuntar("R_Forearm", "R_Hand", p.aD, volteo);
        Apuntar("L_Thigh", "L_Calf", p.mI, volteo);
        Apuntar("L_Calf", "L_Foot", p.pI, volteo);
        Apuntar("R_Thigh", "R_Calf", p.mD, volteo);
        Apuntar("R_Calf", "R_Foot", p.pD, volteo);

        // pies planos cuando estan cerca del piso
        foreach (var l in new[] { "L", "R" })
        {
            var pie = H(l + "_Foot");
            float altura = raiz.InverseTransformPoint(pie.position).y;
            var plano = raiz.rotation * volteo * Quaternion.Euler(0, p.giro * 0.6f, 0) * enRaiz[pie];
            if (altura < 0.45f) pie.rotation = Quaternion.Slerp(plano, pie.rotation, Mathf.InverseLerp(0.2f, 0.45f, altura));
        }

        if (!apoyar) return;
        float bajo = Mathf.Min(raiz.InverseTransformPoint(H("L_Foot").position).y,
                               raiz.InverseTransformPoint(H("R_Foot").position).y);
        cadera.position += raiz.up * (tobillo - bajo + p.cadera.y);
    }
}
