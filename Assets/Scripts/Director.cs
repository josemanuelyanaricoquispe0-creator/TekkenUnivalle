using UnityEngine;

/// <summary>Camara cinematografica: tomas con travelling suave y corte con fundido.</summary>
public class Director : MonoBehaviour
{
    struct Toma
    {
        public Vector3 a, b, miraA, miraB;
        public float fov, dur;
    }

    // Las tomas se escriben en coordenadas de Blender (x derecha, y fondo, z arriba).
    static Vector3 B(float x, float y, float z) => new Vector3(-x, z, -y);

    static Toma T(Vector3 a, Vector3 b, Vector3 ma, Vector3 mb, float fov, float dur) =>
        new Toma { a = a, b = b, miraA = ma, miraB = mb, fov = fov, dur = dur };

    static readonly Toma[][] Tomas =
    {
        new[] // informatica
        {
            T(B(-10, -29, 1.5f), B(5, -26, 2.2f), B(0, 6, 7), B(0, 6, 8), 40, 8f),
            T(B(0, -22, 0.7f), B(0, -20, 1.6f), B(0, -9, 0.2f), B(0, 7, 11), 42, 6f),
            T(B(13, -16, 2.6f), B(5, -11, 9.5f), B(0, 7, 8), B(0, 7, 11), 36, 6f),
            T(B(-20, -17, 7), B(-9, -27, 3.5f), B(1, 4, 6), B(0, 5, 7), 40, 7f),
        },
        new[] // tecnologia
        {
            T(B(8, -38, 1.8f), B(-5, -33, 2.4f), B(0, 6, 9), B(-1, 7, 10), 40, 8f),
            T(B(-20, -17, 1.2f), B(-12, -16, 3.0f), B(-15, -5, 3.5f), B(-9, 2, 6), 42, 6f),
            T(B(0, -28, 0.8f), B(0, -26, 2.0f), B(0, -16, 0.2f), B(-3, 8, 13), 44, 6.5f),
            T(B(21, -19, 5), B(14, -27, 9), B(2, 4, 7), B(-2, 7, 9), 38, 7f),
        },
        new[] // entrada
        {
            T(B(-8, -28, 1.4f), B(6, -26, 2.1f), B(0, -6, 3), B(0, -6, 3.4f), 34, 8f),
            T(B(-13, -17, 2.4f), B(-7, -15, 1.6f), B(-8.5f, -8, 2.0f), B(-3, -7, 3), 34, 6f),
            T(B(0, -24, 0.6f), B(0, -19, 2.6f), B(0, -15, 0.1f), B(0, -7, 4), 38, 6f),
            T(B(14, -18, 5.5f), B(8, -16, 2.2f), B(5, -8, 2.5f), B(0, -6, 3), 36, 7f),
        },
    };

    public Camera camara;
    public float negro; // 0..1, lo lee el menu para el fundido
    [System.NonSerialized] public float subir; // 1: encuadre mas alto para dejar sitio a las miniaturas
    float alza;
    int escenario, toma;
    float t;
    bool soloPrincipal;

    public void Mostrar(int indiceEscenario, bool quieto)
    {
        escenario = Mathf.Clamp(indiceEscenario, 0, Tomas.Length - 1);
        toma = 0;
        t = 0f;
        negro = 1f;
        soloPrincipal = quieto;
        Colocar();
    }

    void LateUpdate()
    {
        var lista = Tomas[escenario];
        t += Time.deltaTime;
        float dur = lista[toma].dur;
        if (t >= dur)
        {
            t = 0f;
            if (!soloPrincipal) toma = (toma + 1) % lista.Length;
            negro = soloPrincipal ? 0f : 1f;
        }
        negro = Mathf.MoveTowards(negro, 0f, Time.deltaTime * 2.8f);
        if (!soloPrincipal && dur - t < 0.28f) negro = Mathf.Max(negro, 1f - (dur - t) / 0.28f);
        Colocar();
    }

    void Colocar()
    {
        var k = Tomas[escenario][toma];
        float p = Mathf.Clamp01(t / k.dur);
        if (soloPrincipal) p = 0.5f - 0.5f * Mathf.Cos(Time.time * 0.25f);
        float s = Mathf.SmoothStep(0f, 1f, p) * 0.7f + p * 0.3f;
        var pos = Vector3.Lerp(k.a, k.b, s);
        var mira = Vector3.Lerp(k.miraA, k.miraB, s);
        // respiracion de camara en mano, muy leve
        mira += new Vector3(Mathf.PerlinNoise(Time.time * 0.35f, 0f) - 0.5f,
                            Mathf.PerlinNoise(0f, Time.time * 0.3f) - 0.5f, 0f) * 0.16f;
        alza = Mathf.Lerp(alza, subir, 1f - Mathf.Exp(-6f * Time.deltaTime));
        mira.y -= alza * (mira - pos).magnitude * 0.11f;
        camara.transform.position = pos;
        camara.transform.rotation = Quaternion.LookRotation(mira - pos, Vector3.up);
        // el FOV se da para 16:9; en pantallas mas angostas se abre
        float v = k.fov * Mathf.Max(1f, (16f / 9f) / camara.aspect);
        camara.fieldOfView = Mathf.Min(v, 75f);
    }
}
