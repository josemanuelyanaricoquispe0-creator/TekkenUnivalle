using UnityEngine;

/// <summary>Santa saluda: levanta un brazo, lo agita y deja el otro abajo.</summary>
public class Saludo : MonoBehaviour
{
    Transform brazo, antebrazo, mano, otro, otroAnte, otroMano, columna;
    Quaternion q1, q2, q3, q4, q5;
    Vector3 inicio;

    Transform Buscar(string n)
    {
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (t.name == n) return t;
        return null;
    }

    void Awake()
    {
        brazo = Buscar("R_Upperarm"); antebrazo = Buscar("R_Forearm"); mano = Buscar("R_Hand");
        otro = Buscar("L_Upperarm"); otroAnte = Buscar("L_Forearm"); otroMano = Buscar("L_Hand");
        columna = Buscar("Spine01");
        if (brazo == null || otro == null || columna == null) { enabled = false; return; }
        q1 = brazo.localRotation; q2 = antebrazo.localRotation; q3 = otro.localRotation; q4 = otroAnte.localRotation;
        q5 = columna.localRotation;
        inicio = transform.localPosition;
    }

    static void Apuntar(Transform hueso, Transform hijo, Vector3 dir)
        => hueso.rotation = Quaternion.FromToRotation(hijo.position - hueso.position, dir) * hueso.rotation;

    void LateUpdate()
    {
        brazo.localRotation = q1; antebrazo.localRotation = q2; otro.localRotation = q3; otroAnte.localRotation = q4;
        columna.localRotation = q5;
        var lado = brazo.position - otro.position;
        lado.y = 0;
        lado.Normalize();
        float s = Mathf.Sin(Time.time * 5f);
        columna.rotation = Quaternion.AngleAxis(Mathf.Sin(Time.time * 1.6f) * 5f, Vector3.Cross(lado, Vector3.up)) * columna.rotation;
        Apuntar(brazo, antebrazo, lado + Vector3.up * 0.35f);
        Apuntar(antebrazo, mano, Vector3.up + lado * (0.15f + s * 0.55f));
        Apuntar(otro, otroAnte, -lado * 0.45f + Vector3.down);
        Apuntar(otroAnte, otroMano, -lado * 0.25f + Vector3.down);
        transform.localPosition = inicio + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 2.5f)) * 0.05f;
    }
}
