using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Mapa de Navidad: Polo Norte, taller de Santa, duendes y nieve.</summary>
public static class Navidad
{
    static readonly Vector3 C = new Vector3(0, 0, 14f);
    static Transform raiz;
    static System.Random azar;
    static float R() => (float)azar.NextDouble();

    static Material Mate(string nombre, Color c, float brillo = 0.25f, Texture2D tex = null, Color emite = default)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", brillo);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        if (emite != default)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emite);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, $"Assets/Generado/nav_{nombre}.mat");
        return m;
    }

    static Texture2D Textura(string nombre, int n, Func<float, float, Color> pintar)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, true);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                t.SetPixel(x, y, pintar((x + 0.5f) / n, (y + 0.5f) / n));
        t.Apply();
        AssetDatabase.CreateAsset(t, $"Assets/Generado/nav_{nombre}.asset");
        return t;
    }

    static GameObject Pieza(PrimitiveType tipo, Vector3 pos, Vector3 escala, Material m, Quaternion? giro = null, Transform padre = null)
    {
        var go = GameObject.CreatePrimitive(tipo);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre != null ? padre : raiz, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        go.transform.localRotation = giro ?? Quaternion.identity;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static Mesh Guardar(Mesh m, string nombre)
    {
        m.name = nombre;
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, $"Assets/Generado/nav_{nombre}.asset");
        return m;
    }

    static Mesh Cono(string nombre, int lados)
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        for (int i = 0; i < lados; i++)
        {
            float a = i * Mathf.PI * 2 / lados, b = (i + 1) * Mathf.PI * 2 / lados;
            int k = v.Count;
            v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
            v.Add(Vector3.up);
            v.Add(new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)));
            t.AddRange(new[] { k, k + 1, k + 2 });
        }
        var m = new Mesh();
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        return Guardar(m, nombre);
    }

    static Mesh Disco(string nombre, int lados)
    {
        var v = new List<Vector3> { Vector3.zero };
        var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
        var t = new List<int>();
        for (int i = 0; i <= lados; i++)
        {
            float a = i * Mathf.PI * 2 / lados;
            v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
            uv.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            if (i < lados) t.AddRange(new[] { 0, i + 2, i + 1 });
        }
        var m = new Mesh();
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        return Guardar(m, nombre);
    }

    static GameObject Malla(Mesh malla, Material m, Vector3 pos, Vector3 escala, Transform padre = null)
    {
        var go = new GameObject(malla.name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre != null ? padre : raiz, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    /// <summary>Caja real de la pieza: la de una malla con huesos viene inflada, se mide vertice a vertice.</summary>
    static Bounds Caja(Renderer r)
    {
        if (!(r is SkinnedMeshRenderer s)) return r.bounds;
        var m = new Mesh();
        s.BakeMesh(m, true);
        var v = m.vertices;
        var b = new Bounds(s.transform.TransformPoint(v[0]), Vector3.zero);
        foreach (var p in v) b.Encapsulate(s.transform.TransformPoint(p));
        Object.DestroyImmediate(m);
        return b;
    }

    /// <summary>Pieza de Tripo: escalada a la altura pedida, apoyada en el piso; giro 0 = mirando a la camara.</summary>
    static GameObject Modelo(string id, Vector3 pos, float alto, float giro, bool sombra = true)
    {
        var g = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Navidad/{id}.glb");
        if (g == null) throw new Exception("Falta Assets/Navidad/" + id + ".glb");
        var envoltura = new GameObject(id).transform;
        envoltura.SetParent(raiz, false);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(g);
        inst.transform.SetParent(envoltura, false);
        inst.transform.localRotation = Quaternion.Euler(0, 90f, 0) * inst.transform.localRotation;
        var cajas = inst.GetComponentsInChildren<Renderer>();
        var b = Caja(cajas[0]);
        foreach (var r in cajas)
        {
            b.Encapsulate(Caja(r));
            if (!sombra) r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var m in r.sharedMaterials) if (m != null) m.enableInstancing = true;
        }
        float k = alto / Mathf.Max(0.01f, b.size.y);
        var origen = inst.transform.position;
        inst.transform.localScale *= k;
        // centrado en X y Z, con la base en el piso
        inst.transform.localPosition = new Vector3(origen.x - (origen.x + (b.center.x - origen.x) * k), -(b.min.y - origen.y) * k - origen.y * k,
                                                   origen.z - (origen.z + (b.center.z - origen.z) * k));
        envoltura.localPosition = pos;
        envoltura.localRotation = Quaternion.Euler(0, giro, 0);
        return envoltura.gameObject;
    }

    static Vector3 Polar(float ang, float radio) => C + new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad)) * radio;

    static void Luz(Vector3 pos, Color c, float fuerza, float alcance)
    {
        var l = new GameObject("luz").AddComponent<Light>();
        l.transform.SetParent(raiz, false);
        l.transform.localPosition = pos;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = fuerza;
        l.range = alcance;
    }

    public static Escenario Crear()
    {
        Directory.CreateDirectory("Assets/Generado");
        foreach (var f in Directory.GetFiles("Assets/Navidad", "*.glb"))
            AssetDatabase.ImportAsset(f.Replace((char)92, '/'), ImportAssetOptions.ForceUpdate);
        azar = new System.Random(2512);
        var go = new GameObject("navidad");
        raiz = go.transform;

        var nieveTex = Textura("nieve", 256, (u, v) =>
        {
            float r = Mathf.PerlinNoise(u * 9, v * 9) * 0.6f + Mathf.PerlinNoise(u * 40, v * 40) * 0.4f;
            return Color.Lerp(new Color(0.55f, 0.63f, 0.8f), new Color(0.88f, 0.91f, 0.98f), r);
        });
        var nieve = Mate("nieve", Color.white, 0.3f, nieveTex);
        var suelo = Mate("suelo", Color.white, 0.3f, nieveTex);
        suelo.SetTextureScale("_BaseMap", new Vector2(20, 20));
        Pieza(PrimitiveType.Cube, new Vector3(C.x, -0.25f, C.z), new Vector3(180, 0.5f, 180), suelo);

        // circulo de pelea: borde de baston de caramelo y un copo en el centro
        var ringTex = Textura("ring", 1024, (u, v) =>
        {
            float x = u * 2 - 1, y = v * 2 - 1, r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            if (r > 0.9f) return Mathf.Repeat(a + r * 60f, 15f) < 7.5f ? new Color(0.72f, 0.05f, 0.08f) : new Color(0.9f, 0.9f, 0.9f);
            if (r > 0.87f) return new Color(0.95f, 0.74f, 0.25f);
            float brazo = Mathf.Abs(Mathf.Repeat(a, 60f) - 30f) * Mathf.Deg2Rad * r;
            bool rama = r > 0.2f && r < 0.5f && Mathf.Repeat((r - brazo * 1.2f) * 8f, 1f) < 0.16f && brazo < 0.09f;
            bool copo = (r < 0.56f && brazo < 0.014f) || rama || Mathf.Abs(r - 0.63f) < 0.012f || r < 0.07f;
            if (copo) return new Color(0.82f, 0.92f, 1f);
            return Color.Lerp(new Color(0.04f, 0.17f, 0.26f), new Color(0.09f, 0.32f, 0.42f), Mathf.PerlinNoise(u * 14, v * 14));
        });
        Malla(Disco("disco", 96), Mate("ring", Color.white, 0.55f, ringTex), C + Vector3.up * 0.012f, Vector3.one * 6.6f);

        // ---- fondo: taller, Santa, arbol, trineo y munecos
        Modelo("taller", C + new Vector3(0, 0, -21f), 11f, 0);
        // Santa en su tarima, justo detras de la valla, saludando
        var sitio = Polar(197f, 9.2f);
        Pieza(PrimitiveType.Cube, sitio + Vector3.up * 0.45f, new Vector3(2f, 0.9f, 1.4f), Mate("tarima", new Color(0.45f, 0.06f, 0.08f)), Quaternion.Euler(0, 197f, 0));
        var santa = Modelo("santa", sitio + Vector3.up * 0.9f, 2.5f, 17f);
        santa.AddComponent<Saludo>();
        Luz(sitio + new Vector3(0.6f, 2.8f, 1.8f), new Color(1f, 0.88f, 0.76f), 10f, 6f);
        Modelo("arbol", C + new Vector3(10.5f, 0, -11f), 8.5f, 0);
        Modelo("trineo", C + new Vector3(-11f, 0, -8.5f), 3.2f, 50f);
        Modelo("muneco", Polar(108, 7.3f), 1.8f, 108 + 180);
        Modelo("muneco", Polar(252, 7.3f), 1.5f, 252 + 180);

        var letrero = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        letrero.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Escenarios/navidad_letrero.png"));
        letrero.SetColor("_BaseColor", Color.white * 0.95f);
        AssetDatabase.CreateAsset(letrero, "Assets/Generado/nav_letrero.mat");
        Pieza(PrimitiveType.Quad, C + new Vector3(2.6f, 2.55f, -12.2f), new Vector3(5.8f, 1.2f, 1f), letrero, Quaternion.Euler(0, 180, 0));
        var poste = Mate("poste", new Color(0.2f, 0.12f, 0.08f));
        foreach (var x in new[] { -0.4f, 5.6f }) Pieza(PrimitiveType.Cylinder, C + new Vector3(x, 1.7f, -12.28f), new Vector3(0.16f, 1.7f, 0.16f), poste);

        // ---- valla de bastones de caramelo
        var rayas = Textura("rayas", 64, (u, v) => Mathf.Repeat(u * 2 + v * 4, 1f) < 0.5f ? new Color(0.8f, 0.05f, 0.08f) : Color.white);
        var baston = Mate("baston", Color.white, 0.6f, rayas);
        for (float ang = 70; ang <= 290; ang += 9)
        {
            var p = Polar(ang, 8.2f);
            Pieza(PrimitiveType.Cylinder, p + Vector3.up * 0.5f, new Vector3(0.12f, 0.5f, 0.12f), baston);
            Pieza(PrimitiveType.Sphere, p + Vector3.up * 1.04f, Vector3.one * 0.17f, baston);
            Pieza(PrimitiveType.Cylinder, Polar(ang + 4.5f, 8.18f) + Vector3.up * 0.75f, new Vector3(0.07f, 0.65f, 0.07f), baston, Quaternion.Euler(0, ang + 4.5f, 90));
        }

        // ---- duendes de publico en tres filas
        var gente = new List<Transform>();
        var grada = Mate("grada", new Color(0.7f, 0.76f, 0.9f));
        for (int fila = 0; fila < 3; fila++)
        {
            float radio = 8.95f + fila * 0.9f;
            float paso = 0.76f / radio * Mathf.Rad2Deg;
            for (float ang = 74 + fila * 2; ang <= 286; ang += paso)
            {
                // un hueco para que se vea a Santa
                if (Mathf.Abs(Mathf.DeltaAngle(ang, 197f)) < 9f) continue;
                var p = Polar(ang, radio + (R() - 0.5f) * 0.3f);
                p.y = fila * 0.3f;
                var duende = Modelo(R() < 0.5f ? "duende_a" : "duende_b", p, 1.05f + R() * 0.2f, ang + 180f + (R() - 0.5f) * 28f, false);
                gente.Add(duende.transform);
            }
            if (fila > 0)
                for (float ang = 74; ang <= 286; ang += 10)
                    Pieza(PrimitiveType.Cube, Polar(ang, radio) + Vector3.up * (fila * 0.3f - 0.16f), new Vector3(radio * 0.185f, 0.3f, 0.9f), grada, Quaternion.Euler(0, ang, 0));
        }
        go.AddComponent<Publico>().gente = gente.ToArray();

        // ---- pinos nevados alrededor
        var verde = Mate("pino", new Color(0.05f, 0.24f, 0.17f));
        var cono = Cono("cono", 9);
        var tronco = Mate("tronco", new Color(0.22f, 0.13f, 0.08f));
        for (int i = 0; i < 150; i++)
        {
            float ang = R() * 360f, radio = 15f + R() * 30f;
            var p = Polar(ang, radio);
            if (Mathf.Abs(p.x - C.x) < 10f && p.z < C.z - 9f && p.z > C.z - 28f) continue; // delante del taller
            if (Mathf.Abs(Mathf.DeltaAngle(ang, 0f)) < 35f && radio < 24f) continue;      // lado de la camara
            var pino = new GameObject("pino").transform;
            pino.SetParent(raiz, false);
            pino.localPosition = p;
            float alto = 3f + R() * 4f;
            Pieza(PrimitiveType.Cylinder, Vector3.up * alto * 0.1f, new Vector3(alto * 0.07f, alto * 0.1f, alto * 0.07f), tronco, null, pino);
            for (int piso = 0; piso < 3; piso++)
            {
                float y = alto * (0.14f + piso * 0.24f), r = alto * (0.3f - piso * 0.06f), h = alto * 0.42f;
                Malla(cono, verde, Vector3.up * y, new Vector3(r, h, r), pino);
                Malla(cono, nieve, Vector3.up * (y + h * 0.52f), new Vector3(r * 0.52f, h * 0.5f, r * 0.52f), pino);
            }
        }

        // ---- regalos
        var papeles = new[] { Mate("regalo0", new Color(0.75f, 0.06f, 0.1f), 0.6f), Mate("regalo1", new Color(0.07f, 0.45f, 0.2f), 0.6f), Mate("regalo2", new Color(0.1f, 0.25f, 0.7f), 0.6f) };
        var cinta = Mate("cinta", new Color(0.95f, 0.76f, 0.22f), 0.7f);
        foreach (var centro in new[] { Polar(120, 7.4f), Polar(240, 7.4f), C + new Vector3(8f, 0, -9.5f), C + new Vector3(-8.5f, 0, -7f), C + new Vector3(-1.2f, 0, -11.4f) })
            for (int i = 0; i < 4; i++)
            {
                float l = 0.3f + R() * 0.4f;
                var g = Quaternion.Euler(0, R() * 90f, 0);
                var p = centro + new Vector3((R() - 0.5f) * 1.3f, l / 2, (R() - 0.5f) * 0.7f);
                Pieza(PrimitiveType.Cube, p, Vector3.one * l, papeles[azar.Next(3)], g);
                Pieza(PrimitiveType.Cube, p, new Vector3(l * 0.18f, l * 1.03f, l * 1.03f), cinta, g);
                Pieza(PrimitiveType.Cube, p, new Vector3(l * 1.03f, l * 1.03f, l * 0.18f), cinta, g);
            }

        // ---- faroles y guirnaldas de luces
        var colores = new[]
        {
            Mate("bombilla0", Color.red, 0.5f, null, new Color(4f, 0.3f, 0.25f)), Mate("bombilla1", Color.green, 0.5f, null, new Color(0.25f, 3.4f, 0.6f)),
            Mate("bombilla2", Color.yellow, 0.5f, null, new Color(4f, 2.6f, 0.4f)), Mate("bombilla3", Color.blue, 0.5f, null, new Color(0.4f, 1.2f, 4.5f)),
        };
        var farol = Mate("farol", Color.white, 0.5f, null, new Color(3.5f, 2.4f, 1.1f));
        var hierro = Mate("hierro", new Color(0.08f, 0.09f, 0.1f), 0.5f);
        var puntas = new List<Vector3>();
        foreach (var ang in new[] { 75f, 110f, 145f, 172f, 225f, 255f, 285f })
        {
            var p = Polar(ang, 11.9f);
            Pieza(PrimitiveType.Cylinder, p + Vector3.up * 1.8f, new Vector3(0.14f, 1.8f, 0.14f), hierro);
            Pieza(PrimitiveType.Sphere, p + Vector3.up * 3.75f, Vector3.one * 0.38f, farol);
            puntas.Add(p + Vector3.up * 3.55f);
        }
        int n = 0;
        for (int i = 0; i + 1 < puntas.Count; i++)
            for (int k = 1; k < 16; k++)
            {
                float f = k / 16f;
                var p = Vector3.Lerp(puntas[i], puntas[i + 1], f) + Vector3.down * Mathf.Sin(f * Mathf.PI) * 0.75f;
                var b = Pieza(PrimitiveType.Sphere, p, Vector3.one * 0.14f, colores[n++ % 4]);
                b.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        go.AddComponent<Fiesta>().colores = colores;

        Nevar();

        // ---- luces: luna fria, ventanas calidas y color de fiesta
        var luna = new GameObject("luna").AddComponent<Light>();
        luna.transform.SetParent(raiz, false);
        luna.type = LightType.Directional;
        luna.color = new Color(0.66f, 0.76f, 1f);
        luna.intensity = 0.9f;
        luna.transform.rotation = Quaternion.Euler(42f, 155f, 0);
        luna.shadows = LightShadows.Soft;
        luna.shadowStrength = 0.7f;
        Luz(C + new Vector3(0, 3f, -13.5f), new Color(1f, 0.66f, 0.3f), 45f, 15f);
        Luz(C + new Vector3(9f, 3f, -8.5f), new Color(1f, 0.6f, 0.35f), 18f, 10f);
        Luz(C + new Vector3(-9f, 3f, -6f), new Color(1f, 0.45f, 0.35f), 16f, 10f);
        for (int i = 0; i < 3; i++) Luz(Polar(112 + i * 68, 7.6f) + Vector3.up * 3.8f, new Color(1f, 0.82f, 0.62f), 12f, 10f);
        Luz(C + new Vector3(0, 4.2f, 4.5f), new Color(1f, 0.9f, 0.82f), 11f, 11f);

        var e = go.AddComponent<Escenario>();
        e.id = "navidad";
        e.centro = C;
        e.titulo = "Navidad en el Polo Norte";
        e.detalle = "El taller de Santa, duendes de público, nieve y Jingle Bells.";
        e.ambienteCielo = new Color(0.34f, 0.43f, 0.66f);
        e.ambienteSuelo = new Color(0.2f, 0.2f, 0.3f);
        e.niebla = new Color(0.12f, 0.2f, 0.36f);
        e.densidadNiebla = 0.006f;
        var cielo = new Material(Shader.Find("Skybox/Panoramic"));
        cielo.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Escenarios/navidad_cielo.png"));
        AssetDatabase.CreateAsset(cielo, "Assets/Generado/cielo_navidad.mat");
        e.cielo = cielo;
        e.miniatura = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Interfaz/navidad_mini.jpg");
        var sonda = new GameObject("reflejos").AddComponent<ReflectionProbe>();
        sonda.transform.SetParent(raiz, false);
        sonda.transform.position = new Vector3(0, 2.5f, 12f);
        sonda.mode = ReflectionProbeMode.Realtime;
        sonda.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        sonda.resolution = 256;
        sonda.size = new Vector3(70, 40, 70);
        sonda.boxProjection = true;
        sonda.hdr = true;
        e.reflejos = sonda;
        go.SetActive(false);
        return e;
    }

    static void Nevar()
    {
        var punto = Textura("copo", 32, (u, v) =>
        {
            float r = new Vector2(u * 2 - 1, v * 2 - 1).magnitude;
            return new Color(1, 1, 1, Mathf.Clamp01((1 - r) * 1.8f));
        });
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetTexture("_BaseMap", punto);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(m, "Assets/Generado/nav_copo_mat.mat");

        var ps = new GameObject("nevada").AddComponent<ParticleSystem>();
        ps.transform.SetParent(raiz, false);
        ps.transform.localPosition = C + new Vector3(0, 9f, -3f);
        var p = ps.main;
        p.loop = true;
        p.prewarm = true;
        p.startLifetime = 10f;
        p.startSpeed = 0f;
        p.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        p.maxParticles = 2000;
        p.simulationSpace = ParticleSystemSimulationSpace.World;
        var emision = ps.emission;
        emision.rateOverTime = 180f;
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(34f, 0.5f, 28f);
        var cae = ps.velocityOverLifetime;
        cae.enabled = true;
        cae.space = ParticleSystemSimulationSpace.World;
        cae.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.15f);
        cae.y = new ParticleSystem.MinMaxCurve(-1.15f, -0.7f);
        cae.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        var viento = ps.noise;
        viento.enabled = true;
        viento.strength = 0.22f;
        viento.frequency = 0.35f;
        var dibujo = ps.GetComponent<ParticleSystemRenderer>();
        dibujo.sharedMaterial = m;
        dibujo.maxParticleSize = 0.011f;
        dibujo.shadowCastingMode = ShadowCastingMode.Off;
    }
}
