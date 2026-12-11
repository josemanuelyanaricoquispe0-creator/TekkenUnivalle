using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Rodea cada escenario con edificios, vallas y publico.</summary>
public static class Ambientar
{
    static readonly Color[] Muros =
    {
        new Color32(164, 92, 70, 255), new Color32(196, 180, 154, 255), new Color32(122, 130, 144, 255), new Color32(146, 74, 62, 255),
    };

    static Material Fachada(int tipo, int escenario)
    {
        string ruta = $"Assets/Generado/fachada_{escenario}_{tipo}.mat";
        const int n = 256;
        var color = new Texture2D(n, n, TextureFormat.RGBA32, true);
        var luz = new Texture2D(n, n, TextureFormat.RGBA32, true);
        var azar = new System.Random(escenario * 17 + tipo);
        var encendida = new bool[4, 4];
        for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
                encendida[a, b] = azar.NextDouble() < (escenario == 1 ? 0.25 : 0.4);
        var calida = escenario == 0 ? new Color(0.55f, 0.75f, 1f) : new Color(1f, 0.72f, 0.4f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var c = Muros[tipo] * (0.9f + (float)azar.NextDouble() * 0.2f);
                if (tipo != 2 && (y % 8 == 0 || (x + (y / 8 % 2) * 8) % 16 == 0)) c *= 1.18f;
                int cx = x % 64, cy = y % 64;
                var e = Color.black;
                if (cx > 10 && cx < 54 && cy > 14 && cy < 50)
                {
                    c = new Color(0.13f, 0.18f, 0.26f);
                    if (cx == 32 || cy == 32) c = new Color(0.08f, 0.08f, 0.09f);
                    else if (encendida[x / 64, y / 64]) { c = calida; e = calida * (0.5f + cy / 128f); }
                }
                if (cy < 5) c = new Color(0.72f, 0.68f, 0.6f);
                c.a = 1;
                color.SetPixel(x, y, c);
                luz.SetPixel(x, y, e);
            }
        color.Apply();
        luz.Apply();
        AssetDatabase.CreateAsset(color, $"Assets/Generado/fachada_{escenario}_{tipo}_color.asset");
        AssetDatabase.CreateAsset(luz, $"Assets/Generado/fachada_{escenario}_{tipo}_luz.asset");
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", color);
        m.SetFloat("_Smoothness", 0.2f);
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", luz);
        m.SetColor("_EmissionColor", Color.white * 1.6f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    static Material Liso(string nombre, Color c, float brillo, float metal)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", brillo);
        m.SetFloat("_Metallic", metal);
        AssetDatabase.CreateAsset(m, $"Assets/Generado/{nombre}.mat");
        return m;
    }

    /// <summary>Caja con la textura repetida por metros (una ventana cada 3 m).</summary>
    static GameObject Edificio(Transform padre, Vector3 base_, float ancho, float alto, float fondo, float giro, Material m, Material techo, int i)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "edificio";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = base_ + Vector3.up * alto / 2f;
        go.transform.localRotation = Quaternion.Euler(0, giro, 0);
        go.transform.localScale = new Vector3(ancho, alto, fondo);
        var malla = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
        var uv = malla.uv;
        var normales = malla.normals;
        for (int k = 0; k < uv.Length; k++)
        {
            float u = Mathf.Abs(normales[k].x) > 0.5f ? fondo : ancho;
            uv[k] = new Vector2(uv[k].x * u / 12f, uv[k].y * alto / 12f);
        }
        malla.uv = uv;
        Directory.CreateDirectory("Assets/Generado/mallas");
        AssetDatabase.CreateAsset(malla, $"Assets/Generado/mallas/edificio_{padre.parent.name}_{i}.asset");
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;

        var tapa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(tapa.GetComponent<Collider>());
        tapa.transform.SetParent(padre, false);
        tapa.transform.localPosition = base_ + Vector3.up * (alto + 0.25f);
        tapa.transform.localRotation = go.transform.localRotation;
        tapa.transform.localScale = new Vector3(ancho + 0.5f, 0.5f, fondo + 0.5f);
        tapa.GetComponent<MeshRenderer>().sharedMaterial = techo;
        return go;
    }

    static void Barra(Transform padre, Vector3 pos, Vector3 escala, Quaternion giro, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = giro;
        go.transform.localScale = escala;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    public static void Rodear(Escenario escenario, int indice)
    {
        var raiz = new GameObject("alrededor").transform;
        raiz.SetParent(escenario.transform, false);
        var c = escenario.centro;
        var azar = new System.Random(100 + indice);
        float R() => (float)azar.NextDouble();

        var fachadas = new Material[4];
        for (int t = 0; t < 4; t++) fachadas[t] = Fachada(t, indice);
        var techo = Liso($"techo_{indice}", new Color(0.22f, 0.24f, 0.3f), 0.35f, 0.4f);

        // la camara mira hacia -Z; el edificio principal esta en ese lado (angulo 180)
        int n = 0;
        for (int anillo = 0; anillo < 2; anillo++)
            for (float ang = 0; ang < 360; ang += anillo == 0 ? 24 : 19)
            {
                float delante = Mathf.Abs(Mathf.DeltaAngle(ang, 180f));
                if (anillo == 0 && delante < 62) continue;
                if (anillo == 1 && delante < 20) continue;
                float radio = (anillo == 0 ? 34f : 56f) + R() * 6f;
                var dir = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad));
                var pos = c + dir * radio;
                if (delante < 62) pos = c + dir * (radio + 12f);
                float alto = (anillo == 0 ? 8f : 16f) + R() * (anillo == 0 ? 10f : 16f);
                Edificio(raiz, new Vector3(pos.x, 0, pos.z), 10f + R() * 6f, alto, 7f + R() * 3f, ang, fachadas[azar.Next(4)], techo, n++);
            }

        // suelo de apoyo bajo los edificios
        var piso = Liso($"suelo_{indice}", indice == 0 ? new Color(0.09f, 0.09f, 0.12f) : new Color(0.2f, 0.15f, 0.14f), 0.4f, 0f);
        Barra(raiz, new Vector3(c.x, -0.45f, c.z), new Vector3(180, 0.4f, 180), Quaternion.identity, piso);

        // vallas y publico en arco detras y a los costados, dejando libre el lado de la camara
        var metal = Liso($"valla_{indice}", new Color(0.7f, 0.72f, 0.76f), 0.7f, 0.9f);
        var tela = Liso($"pancarta_{indice}", new Color(0.55f, 0.04f, 0.12f), 0.2f, 0f);
        var modelos = new List<GameObject>();
        foreach (var id in new[] { "a", "b", "c" })
        {
            var g = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Publico/{id}.glb");
            if (g != null) modelos.Add(g);
        }
        const float radioValla = 8.2f;
        for (float ang = 68; ang <= 292; ang += 9)
        {
            var dir = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad));
            var pos = c + dir * radioValla;
            var giro = Quaternion.Euler(0, ang, 0);
            Barra(raiz, pos + Vector3.up * 1.0f, new Vector3(1.28f, 0.07f, 0.07f), giro, metal);
            Barra(raiz, pos + Vector3.up * 0.5f, new Vector3(1.28f, 0.05f, 0.05f), giro, metal);
            Barra(raiz, pos + Vector3.up * 0.5f + giro * Vector3.right * 0.62f, new Vector3(0.08f, 1.05f, 0.08f), giro, metal);
            if (((int)ang / 9) % 4 == 0) Barra(raiz, pos + Vector3.up * 0.68f, new Vector3(1.15f, 0.56f, 0.03f), giro, tela);
        }
        if (modelos.Count == 0) return;
        var gente = new List<Transform>();
        for (int fila = 0; fila < 3; fila++)
        {
            float radio = radioValla + 0.75f + fila * 0.95f;
            float paso = 0.82f / radio * Mathf.Rad2Deg;
            for (float ang = 70 + fila * 2; ang <= 290; ang += paso)
            {
                var dir = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad));
                var p = c + dir * (radio + (R() - 0.5f) * 0.35f);
                var persona = (GameObject)PrefabUtility.InstantiatePrefab(modelos[azar.Next(modelos.Count)]);
                persona.transform.SetParent(raiz, false);
                persona.transform.localPosition = new Vector3(p.x, fila * 0.28f, p.z);
                persona.transform.localRotation = Quaternion.Euler(0, ang + 180f + (R() - 0.5f) * 30f, 0);
                persona.transform.localScale = Vector3.one * (0.92f + R() * 0.14f);
                foreach (var r in persona.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    foreach (var m in r.sharedMaterials) if (m != null) m.enableInstancing = true;
                }
                gente.Add(persona.transform);
            }
            // grada bajo cada fila
            if (fila > 0)
                for (float ang = 70; ang <= 290; ang += 10)
                {
                    var dir = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad));
                    Barra(raiz, c + dir * radio + Vector3.up * (fila * 0.28f - 0.15f), new Vector3(radio * 0.185f, 0.28f, 0.95f), Quaternion.Euler(0, ang, 0), piso);
                }
        }
        var publico = raiz.gameObject.AddComponent<Publico>();
        publico.gente = gente.ToArray();
        // luz para que el publico se vea
        for (int i = 0; i < 3; i++)
        {
            float ang = 110 + i * 70;
            var l = new GameObject("foco_publico").AddComponent<Light>();
            l.transform.SetParent(raiz, false);
            l.type = LightType.Point;
            l.color = indice == 0 ? new Color(0.6f, 0.75f, 1f) : new Color(1f, 0.8f, 0.62f);
            l.intensity = 14f;
            l.range = 11f;
            l.transform.localPosition = c + new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad)) * 8f + Vector3.up * 4.2f;
        }
    }
}
