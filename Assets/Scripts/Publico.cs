using UnityEngine;

/// <summary>Aficionados que saltan y se agitan; se animan mas con los golpes fuertes.</summary>
public class Publico : MonoBehaviour
{
    public static float emocion;
    public Transform[] gente;
    Vector3[] base_;
    Quaternion[] giro;
    float[] fase, ritmo;

    void OnEnable()
    {
        if (gente == null) return;
        base_ = new Vector3[gente.Length];
        giro = new Quaternion[gente.Length];
        fase = new float[gente.Length];
        ritmo = new float[gente.Length];
        var azar = new System.Random(7);
        for (int i = 0; i < gente.Length; i++)
        {
            base_[i] = gente[i].localPosition;
            giro[i] = gente[i].localRotation;
            fase[i] = (float)azar.NextDouble() * 6.28f;
            ritmo[i] = 4f + (float)azar.NextDouble() * 4.5f;
        }
    }

    void Update()
    {
        if (base_ == null) return;
        emocion = Mathf.MoveTowards(emocion, 0f, Time.deltaTime * 0.45f);
        float t = Time.time;
        for (int i = 0; i < gente.Length; i++)
        {
            float s = Mathf.Sin(t * ritmo[i] + fase[i]);
            // unos saltan, otros se balancean
            float salto = i % 3 == 0 ? Mathf.Max(0f, s) * (0.12f + emocion * 0.3f) : Mathf.Abs(s) * (0.03f + emocion * 0.14f);
            gente[i].localPosition = base_[i] + Vector3.up * salto;
            gente[i].localRotation = giro[i] * Quaternion.Euler(s * (3f + emocion * 7f), Mathf.Sin(t * 1.7f + fase[i]) * 9f,
                                                                Mathf.Sin(t * ritmo[i] * 0.5f + fase[i]) * (4f + emocion * 6f));
        }
    }
}
