using UnityEngine;

/// <summary>Palma y muñecas de cada mano, y el movimiento de guardia: nadie espera tieso.</summary>
public partial class Cuerpo
{
    float reloj, pesoVivo;

    /// <summary>Hacia donde mira la palma ahora mismo.</summary>
    bool Palma(string l, out Vector3 dedosDir, out Vector3 normal)
    {
        dedosDir = normal = Vector3.zero;
        if (!huesos.TryGetValue(l + "_Hand", out var mano) || !huesos.TryGetValue(l + "_Index1", out var indice)
            || !huesos.TryGetValue(l + "_Pinky1", out var menique) || !huesos.TryGetValue(l + "_Mid1", out var medio)) return false;
        dedosDir = (medio.position - mano.position).normalized;
        normal = Vector3.Cross(indice.position - mano.position, menique.position - mano.position).normalized * (l == "L" ? 1f : -1f);
        return true;
    }

    /// <summary>Muñeca recta con el antebrazo y palma hacia el centro del cuerpo, como en una guardia.</summary>
    public void Munecas()
    {
        foreach (var l in new[] { "L", "R" })
        {
            if (!Palma(l, out var dir, out var normal)) continue;
            var antebrazo = H(l + "_Forearm");
            var mano = H(l + "_Hand");
            var eje = (mano.position - antebrazo.position).normalized;
            var adentro = raiz.right * (l == "L" ? 1f : -1f) - raiz.up * 0.35f;
            var meta = Vector3.ProjectOnPlane(adentro, eje);
            if (meta.sqrMagnitude < 0.05f) meta = Vector3.ProjectOnPlane(-raiz.up, eje);
            meta.Normalize();
            // la mitad del giro la hace el antebrazo, para que la muñeca no se retuerza
            var ahora = Vector3.ProjectOnPlane(normal, eje);
            if (ahora.sqrMagnitude > 0.01f)
                antebrazo.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(ahora, meta, eje) * 0.5f, eje) * antebrazo.rotation;
            Palma(l, out dir, out normal);
            mano.rotation = Quaternion.LookRotation(eje, meta) * Quaternion.Inverse(Quaternion.LookRotation(dir, normal)) * mano.rotation;
        }
    }

    /// <summary>
    /// Rebote de rodillas, balanceo del torso y puños que no paran. ritmo: rebotes por segundo;
    /// fuerza: amplitud; activo: false mientras camina, golpea, etc.
    /// </summary>
    public void Vivo(bool activo, float ritmo, float fuerza, float desfase, float dt)
    {
        pesoVivo = Mathf.MoveTowards(pesoVivo, activo ? 1f : 0f, dt * (activo ? 4f : 12f));
        reloj += dt;
        if (pesoVivo <= 0f) return;
        float k = pesoVivo * fuerza;
        float w = (reloj + desfase) * ritmo * Mathf.PI * 2f;
        float rebote = 0.5f - 0.5f * Mathf.Cos(w);
        float vaiven = Mathf.Sin(w * 0.5f);

        void Girar(string hueso, Vector3 eje, float grados)
        {
            if (huesos.TryGetValue(hueso, out var h)) h.rotation = Quaternion.AngleAxis(grados, eje) * h.rotation;
        }

        float rodilla = rebote * 9f * k;
        foreach (var l in new[] { "L", "R" })
        {
            Girar(l + "_Thigh", raiz.right, -rodilla);
            Girar(l + "_Calf", raiz.right, rodilla * 2f);
            Girar(l + "_Foot", raiz.right, -rodilla);
        }
        float bajo = Mathf.Min(raiz.InverseTransformPoint(H("L_Foot").position).y, raiz.InverseTransformPoint(H("R_Foot").position).y);
        cadera.position += raiz.up * (tobillo - bajo) * pesoVivo;

        Girar("Waist", raiz.forward, vaiven * 3.5f * k);
        Girar("Spine01", raiz.up, Mathf.Sin(w * 0.5f + 1.1f) * 6f * k);
        Girar("Spine02", raiz.right, rebote * 3f * k);
        Girar("Head", raiz.forward, -vaiven * 3f * k);
        Girar("L_Upperarm", raiz.right, Mathf.Sin(w + 0.4f) * 5f * k);
        Girar("R_Upperarm", raiz.right, Mathf.Sin(w + 2.4f) * 5f * k);
        Girar("L_Forearm", raiz.right, Mathf.Sin(w + 1.3f) * 8f * k);
        Girar("R_Forearm", raiz.right, Mathf.Sin(w + 3.3f) * 8f * k);
    }
}
