using UnityEngine;

/// <summary>Piernas y torso del salto, sobre la guardia: los brazos no se mueven de su sitio.</summary>
public partial class Cuerpo
{
    struct Piernas
    {
        public Vector3 mI, pI, mD, pD; // muslo y pierna, izquierda y derecha
        public float torso;            // grados hacia delante
        public Piernas(Vector3 mI, Vector3 pI, Vector3 mD, Vector3 pD, float torso)
        { this.mI = mI.normalized; this.pI = pI.normalized; this.mD = mD.normalized; this.pD = pD.normalized; this.torso = torso; }
    }

    // rodillas dobladas con los pies en el piso
    static readonly Piernas Flexion = new Piernas(new Vector3(-0.14f, -0.72f, 0.69f), new Vector3(-0.03f, -0.78f, -0.62f),
                                                  new Vector3(0.16f, -0.82f, 0.55f), new Vector3(0.05f, -0.68f, -0.73f), 20f);
    // despegue y llegada: piernas casi estiradas
    static readonly Piernas Estirado = new Piernas(new Vector3(-0.1f, -0.97f, 0.22f), new Vector3(-0.02f, -0.99f, -0.1f),
                                                   new Vector3(0.12f, -0.99f, -0.06f), new Vector3(0.03f, -0.93f, -0.37f), 6f);
    // arriba: rodillas al pecho
    static readonly Piernas Recogido = new Piernas(new Vector3(-0.15f, -0.08f, 0.98f), new Vector3(-0.03f, -0.93f, -0.36f),
                                                   new Vector3(0.17f, -0.38f, 0.91f), new Vector3(0.05f, -0.5f, -0.86f), 18f);

    public void PosarSalto(int t, int impulso, int vuelo, int caida)
    {
        if (t <= impulso)
        {
            // baja y vuelve a estirar para empujarse
            float u = t / (float)impulso;
            if (u < 0.6f) Doblar(Flexion, Flexion, 0f, Suave(u / 0.6f), true);
            else Doblar(Flexion, Estirado, Suave((u - 0.6f) / 0.4f), 1f, true);
        }
        else if (t <= impulso + vuelo)
        {
            float u = (t - impulso) / (float)vuelo;
            float recoge = u < 0.4f ? Suave(u / 0.4f) : u < 0.65f ? 1f : 1f - Suave((u - 0.65f) / 0.35f);
            Doblar(Estirado, Recogido, recoge, 1f, false);
        }
        else
        {
            // amortigua y regresa a la guardia
            float u = Mathf.Clamp01((t - impulso - vuelo) / (float)caida);
            if (u < 0.35f) Doblar(Estirado, Flexion, Suave(u / 0.35f), 1f, true);
            else Doblar(Flexion, Flexion, 0f, 1f - Suave((u - 0.35f) / 0.65f), true);
        }
    }

    static float Suave(float x) => Mathf.SmoothStep(0f, 1f, x);

    /// <summary>peso 0 deja las piernas de la guardia; 1 pone la mezcla de a y b.</summary>
    void Doblar(Piernas a, Piernas b, float mezcla, float peso, bool piesPlanos)
    {
        var pieI = H("L_Foot").rotation;
        var pieD = H("R_Foot").rotation;
        void Hueso(string hueso, string hijo, Vector3 dir)
        {
            var h = H(hueso);
            var q = Quaternion.FromToRotation(H(hijo).position - h.position, raiz.rotation * dir);
            h.rotation = Quaternion.Slerp(Quaternion.identity, q, peso) * h.rotation;
        }
        Hueso("L_Thigh", "L_Calf", Vector3.Slerp(a.mI, b.mI, mezcla));
        Hueso("L_Calf", "L_Foot", Vector3.Slerp(a.pI, b.pI, mezcla));
        Hueso("R_Thigh", "R_Calf", Vector3.Slerp(a.mD, b.mD, mezcla));
        Hueso("R_Calf", "R_Foot", Vector3.Slerp(a.pD, b.pD, mezcla));
        if (piesPlanos) { H("L_Foot").rotation = pieI; H("R_Foot").rotation = pieD; }
        else
        {
            // en el aire el pie sigue a la pierna, sin colgar del todo
            H("L_Foot").rotation = Quaternion.Slerp(H("L_Foot").rotation, pieI, 0.4f);
            H("R_Foot").rotation = Quaternion.Slerp(H("R_Foot").rotation, pieD, 0.4f);
        }
        GirarEnRaiz(cintura, Quaternion.Euler(Mathf.Lerp(a.torso, b.torso, mezcla) * peso, 0, 0));
    }
}
