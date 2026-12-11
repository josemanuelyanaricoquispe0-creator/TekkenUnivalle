using System.Collections.Generic;
using UnityEngine;

/// <summary>Animaciones completas (rotacion de cada hueso), mezcla entre poses, cara y mirada.</summary>
public partial class Cuerpo
{
    GameObject modelo;
    readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
    Transform[] lista;
    Quaternion[] actual;
    Vector3 caderaActual;
    bool hayActual;
    readonly List<Transform> dedos = new List<Transform>();
    readonly List<Quaternion> puno = new List<Quaternion>();
    SkinnedMeshRenderer cara;
    int iBoca = -1, iOjos = -1, iCeno = -1;
    float boca, ojos, ceno, parpadeo = 2f;

    public float apoyo; // altura del tobillo
    readonly Dictionary<Transform, Quaternion> abierto = new Dictionary<Transform, Quaternion>();
    float cerradoActual = 1f;
    int iSonrisa = -1, iCejas = -1;
    float sonrisa, cejas;

    static bool EsDedo(string n) => n.Contains("Index") || n.Contains("Mid") || n.Contains("Ring") || n.Contains("Pinky") || n.Contains("Thumb");

    /// <summary>0 mano abierta, 1 puño cerrado.</summary>
    public void Manos(float cerrado)
    {
        cerradoActual = Mathf.Lerp(cerradoActual, cerrado, 1f - Mathf.Exp(-14f * Time.deltaTime));
        for (int i = 0; i < dedos.Count; i++)
            if (abierto.TryGetValue(dedos[i], out var a)) dedos[i].localRotation = Quaternion.Slerp(a, puno[i], cerradoActual);
    }

    void PrepararClips(GameObject m)
    {
        modelo = m;
        var anim = m.GetComponentInChildren<Animation>(true);
        if (anim != null)
        {
            foreach (AnimationState s in anim) clips[s.name] = s.clip;
            anim.playAutomatically = false;
            anim.enabled = false;
        }
        var todos = new List<Transform>(huesos.Values);
        lista = todos.ToArray();
        actual = new Quaternion[lista.Length];
        foreach (var kv in huesos)
            if (kv.Key.Contains("Index") || kv.Key.Contains("Mid") || kv.Key.Contains("Ring") || kv.Key.Contains("Pinky") || kv.Key.Contains("Thumb"))
            {
                dedos.Add(kv.Value);
                puno.Add(kv.Value.localRotation);
            }
        foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var malla = r.sharedMesh;
            if (malla == null || malla.blendShapeCount < 3) continue;
            cara = r;
            for (int i = 0; i < malla.blendShapeCount; i++)
            {
                var n = malla.GetBlendShapeName(i);
                if (n.Contains("boca")) iBoca = i;
                else if (n.Contains("ojos")) iOjos = i;
                else if (n.Contains("ceno")) iCeno = i;
                else if (n.Contains("sonrisa")) iSonrisa = i;
                else if (n.Contains("cejas")) iCejas = i;
            }
            if (iBoca < 0) { iBoca = 0; iOjos = 1; iCeno = 2; }
        }
    }

    public bool Tiene(string clip) => clips.ContainsKey(clip);
    public float Cuadros(string clip) => clips.TryGetValue(clip, out var c) ? c.length * 24f : 0f;

    /// <summary>Coloca el esqueleto en un cuadro del clip.</summary>
    public bool Muestrear(string clip, float cuadro)
    {
        if (!clips.TryGetValue(clip, out var c)) return false;
        foreach (var kv in local) kv.Key.localRotation = kv.Value;
        cadera.localPosition = caderaReposo;
        c.SampleAnimation(modelo, Mathf.Clamp(cuadro / 24f, 0f, c.length - 0.001f));
        for (int i = 0; i < dedos.Count; i++) dedos[i].localRotation = puno[i];
        return true;
    }

    /// <summary>Guarda las piernas del clip y toma el resto de otro: caminar sin bajar la guardia.</summary>
    public void PiernasDe(string piernas, float cuadroPiernas, string resto, float cuadroResto)
    {
        if (!Muestrear(piernas, cuadroPiernas)) return;
        var guardadas = new Dictionary<Transform, Quaternion>();
        foreach (var kv in huesos)
            if (kv.Key.Contains("Thigh") || kv.Key.Contains("Calf") || kv.Key.Contains("Foot") || kv.Key.Contains("Toe") || kv.Key.Contains("Knee"))
                guardadas[kv.Value] = kv.Value.localRotation;
        Muestrear(resto, cuadroResto);
        foreach (var kv in guardadas) kv.Key.localRotation = kv.Value;
    }

    /// <summary>Acerca el esqueleto desde la pose anterior a la que acaba de colocarse.</summary>
    public void Mezclar(float peso, bool apoyar)
    {
        var meta = cadera.localPosition;
        for (int i = 0; i < lista.Length; i++)
        {
            var q = lista[i].localRotation;
            actual[i] = hayActual ? Quaternion.Slerp(actual[i], q, peso) : q;
            lista[i].localRotation = actual[i];
        }
        caderaActual = hayActual ? Vector3.Lerp(caderaActual, meta, peso) : meta;
        cadera.localPosition = caderaActual;
        hayActual = true;
        if (!apoyar) return;
        float bajo = Mathf.Min(raiz.InverseTransformPoint(H("L_Foot").position).y, raiz.InverseTransformPoint(H("R_Foot").position).y);
        cadera.position += raiz.up * (tobillo - bajo);
    }

    /// <summary>Saca codos y manos del interior del torso: el torso es una elipse alrededor de la columna.</summary>
    public void Despejar()
    {
        var cad = H("Hip").position;
        var cuello = H("Head").position;
        var eje = cuello - cad;
        float largo = eje.magnitude;
        if (largo < 0.01f) return;
        var arriba = eje / largo;
        var hi = H("L_Upperarm").position;
        var hd = H("R_Upperarm").position;
        var der = Vector3.ProjectOnPlane(hd - hi, arriba);
        float ancho = der.magnitude * 0.5f;
        if (ancho < 0.01f) return;
        der.Normalize();
        var frente = Vector3.Cross(der, arriba).normalized;
        float a = ancho * 0.98f, b = ancho * 0.95f;

        Vector3 Fuera(Vector3 p)
        {
            float t = Vector3.Dot(p - cad, arriba) / largo;
            if (t < 0.05f || t > 0.98f) return p;
            var centro = cad + arriba * (t * largo);
            var v = p - centro;
            float x = Vector3.Dot(v, der), z = Vector3.Dot(v, frente);
            float n = Mathf.Sqrt((x * x) / (a * a) + (z * z) / (b * b));
            if (n >= 1f) return p;
            if (n < 0.05f) { x = 0; z = b * 0.05f; n = 0.05f; }
            float k = 1.08f / n;
            return centro + arriba * Vector3.Dot(v, arriba) + der * (x * k) + frente * (z * k);
        }

        foreach (var lado in new[] { "L_", "R_" })
        {
            var brazo = H(lado + "Upperarm");
            var antebrazo = H(lado + "Forearm");
            var mano = H(lado + "Hand");
            var codo = antebrazo.position;
            var codoNuevo = Fuera(codo);
            if ((codoNuevo - codo).sqrMagnitude > 1e-8f)
                brazo.rotation = Quaternion.FromToRotation(codo - brazo.position, codoNuevo - brazo.position) * brazo.rotation;
            var m = mano.position;
            var mNueva = Fuera(m);
            if ((mNueva - m).sqrMagnitude > 1e-8f)
                antebrazo.rotation = Quaternion.FromToRotation(m - antebrazo.position, mNueva - antebrazo.position) * antebrazo.rotation;
            // los dedos tambien: la muneca puede estar fuera y la mano apuntar hacia dentro
            for (int vuelta = 0; vuelta < 2; vuelta++)
            {
                var hondo = Vector3.zero;
                var punta = Vector3.zero;
                foreach (var d in mano.GetComponentsInChildren<Transform>())
                {
                    var p = d.position;
                    var empuje = Fuera(p) - p;
                    if (empuje.sqrMagnitude > hondo.sqrMagnitude) { hondo = empuje; punta = p; }
                }
                if (hondo.sqrMagnitude < 1e-8f) break;
                antebrazo.rotation = Quaternion.FromToRotation(punta - antebrazo.position, punta + hondo - antebrazo.position) * antebrazo.rotation;
            }
        }
    }

    public void MirarA(Vector3 punto, float peso)
    {
        var d = punto - cabeza.position;
        var local_ = raiz.InverseTransformDirection(d.normalized);
        float giro = Mathf.Clamp(Mathf.Atan2(local_.x, local_.z) * Mathf.Rad2Deg, -35f, 35f);
        float alto = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(local_.y, -1f, 1f)) * Mathf.Rad2Deg, -18f, 18f);
        var actualFrente = raiz.InverseTransformDirection(cabeza.rotation * Quaternion.Inverse(raiz.rotation * enRaiz[cabeza]) * raiz.forward);
        float ahora = Mathf.Atan2(actualFrente.x, actualFrente.z) * Mathf.Rad2Deg;
        float falta = Mathf.Clamp(Mathf.DeltaAngle(ahora, giro), -45f, 45f) * peso;
        // corrige tambien el menton hundido de la guardia
        float inclinada = Mathf.Asin(Mathf.Clamp(actualFrente.y, -1f, 1f)) * Mathf.Rad2Deg;
        float subir = Mathf.Clamp(alto - inclinada, -30f, 30f) * peso * 0.85f;
        cabeza.rotation = Quaternion.AngleAxis(falta, raiz.up) * Quaternion.AngleAxis(-subir, raiz.right) * cabeza.rotation;
    }

    /// <summary>Expresion deseada (0 a 1); parpadea sola.</summary>
    public void Cara(float abrirBoca, float cerrarOjos, float fruncir, float sonreir = 0f, float subirCejas = 0f)
    {
        if (cara == null) return;
        parpadeo -= Time.deltaTime;
        float pest = parpadeo < 0.12f ? 1f : 0f;
        if (parpadeo <= 0f) parpadeo = Random.Range(2f, 4.5f);
        float k = 1f - Mathf.Exp(-18f * Time.deltaTime);
        boca = Mathf.Lerp(boca, abrirBoca, k);
        ojos = Mathf.Lerp(ojos, Mathf.Max(cerrarOjos, pest), Mathf.Min(1f, k * 2f));
        ceno = Mathf.Lerp(ceno, fruncir, k);
        // cada importador define cuanto vale "completo" (glTFast usa 1, no 100)
        void Poner(int i, float v) => cara.SetBlendShapeWeight(i, v * cara.sharedMesh.GetBlendShapeFrameWeight(i, 0));
        Poner(iBoca, boca);
        Poner(iOjos, ojos);
        Poner(iCeno, ceno);
        sonrisa = Mathf.Lerp(sonrisa, sonreir, k);
        cejas = Mathf.Lerp(cejas, subirCejas, k);
        if (iSonrisa >= 0) Poner(iSonrisa, sonrisa);
        if (iCejas >= 0) Poner(iCejas, cejas);
    }
}
