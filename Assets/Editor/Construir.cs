using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Arma la escena y compila el juego. Menu: Tekken Univalle.</summary>
public static class Construir
{
    [Serializable] class Luz { public string tipo; public float[] color; public float energia; public float[] pos; public float[] dir; }
    [Serializable] class Luces { public Luz[] luces; }

    static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

    [MenuItem("Tekken Univalle/Armar escena")]
    public static void Todo()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear;
        var urp = Pipeline();
        AssetDatabase.SaveAssets();
        // los modelos deben importarse con URP ya activo para usar sus shaders
        foreach (var carpeta in new[] { "Assets/Escenarios", "Assets/Peleadores", "Assets/Interfaz" })
            foreach (var archivo in Directory.GetFiles(carpeta, "*.glb"))
                AssetDatabase.ImportAsset(archivo.Replace((char)92, '/'), ImportAssetOptions.ForceUpdate);
        // los peleadores usan animaciones "legacy" para poder muestrearlas cuadro a cuadro
        foreach (var archivo in Directory.GetFiles("Assets/Peleadores", "*.glb"))
        {
            var ruta = archivo.Replace((char)92, '/');
            var importador = AssetImporter.GetAtPath(ruta);
            var so = new SerializedObject(importador);
            so.FindProperty("importSettings.animationMethod").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            importador.SaveAndReimport();
        }
        AssetDatabase.Refresh();
        var perfil = Perfil();
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Camara", typeof(Camera), typeof(AudioListener));
        var cam = camGo.GetComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600f;
        cam.allowHDR = true;
        var datos = cam.GetUniversalAdditionalCameraData();
        datos.renderPostProcessing = true;
        datos.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        var vol = new GameObject("Post").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = perfil;

        string[] ids = { "informatica", "tecnologia", "entrada" };
        string[] titulos = { "Informática de noche", "Tecnología al atardecer", "Feria en la entrada" };
        string[] detalles =
        {
            "Facultad de Informática y Electrónica: neón, pantallas y piso mojado.",
            "Facultad de Tecnología: puños de piedra, braseros y hojas rojas.",
            "Bienvenidos a Univalle: banderines, salteñas y jacarandas.",
        };
        Color[] arriba = { Hex("46589a"), Hex("c08a8c"), Hex("6a548e") };
        Color[] abajo = { Hex("1c1c30"), Hex("6a4034"), Hex("2c2434") };
        Color[] niebla = { Hex("141a40"), Hex("c87870"), Hex("46305c") };

        var lista = new Escenario[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            string ruta = $"Assets/Escenarios/{ids[i]}";
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta + ".glb");
            if (modelo == null) throw new Exception("No se importo " + ruta + ".glb");
            var raiz = new GameObject(ids[i]);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            inst.transform.SetParent(raiz.transform, false);
            foreach (var r in raiz.GetComponentsInChildren<Renderer>())
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);

            var e = raiz.AddComponent<Escenario>();
            e.id = ids[i];
            e.centro = i == 0 ? new Vector3(0, 0, 14f) : i == 1 ? new Vector3(0, 0, 19f) : new Vector3(0, -0.05f, 14.5f);
            e.titulo = titulos[i];
            e.detalle = detalles[i];
            e.ambienteCielo = arriba[i];
            e.ambienteSuelo = abajo[i];
            e.niebla = niebla[i];
            e.densidadNiebla = 0.0045f;
            e.cielo = Cielo(ids[i]);
            e.miniatura = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Interfaz/{ids[i]}_mini.jpg");

            var sonda = new GameObject("reflejos").AddComponent<ReflectionProbe>();
            sonda.transform.SetParent(raiz.transform, false);
            sonda.transform.position = new Vector3(0, 2.5f, i == 2 ? 14f : 8f);
            sonda.mode = ReflectionProbeMode.Realtime;
            sonda.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            sonda.resolution = 256;
            sonda.size = new Vector3(70, 40, 70);
            sonda.boxProjection = true;
            sonda.hdr = true;
            e.reflejos = sonda;

            PonerLuces(raiz.transform, ruta + "_luces.json");
            lista[i] = e;
            Ambientar.Rodear(e, i);
            raiz.SetActive(i == 0);
        }

        var todos = new System.Collections.Generic.List<Escenario>(lista) { Navidad.Crear() };
        lista = todos.ToArray();

        var director = camGo.AddComponent<Director>();
        director.camara = cam;
        var menu = new GameObject("Menu").AddComponent<Menu>();
        menu.escenarios = lista;
        menu.director = director;
        menu.logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Interfaz/logo_redondo.png");
        menu.fondoMenu = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Interfaz/fondo_menu.jpg");
        menu.fondoDuelo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Interfaz/fondo_duelo.jpg");
        menu.trofeo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Interfaz/trofeo.glb");
        menu.fichas = new[]
        {
            Ficha("erick", "Erick", "Ingeniero de videojuegos", "Pelea con puños, patadas altas y rodillazo."),
            Ficha("german", "German Rico", "Director de carrera", "Jefe final del modo Arcade."),
            Ficha("guido", "Ing. Guido Pérez", "Ingeniero de Univalle", "Resuelve las peleas como una integral."),
            Ficha("donramon", "Don Ramón", "Vecino de la vecindad", "Cuidado con los cocotazos."),
        };
        var chispa = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        AssetDatabase.CreateAsset(chispa, "Assets/Generado/Chispa.mat");
        menu.chispa = chispa;

        Directory.CreateDirectory("Assets/Escenas");
        EditorSceneManager.SaveScene(escena, "Assets/Escenas/Menu.unity");

        PlayerSettings.companyName = "Univalle";
        PlayerSettings.productName = "Tekken Univalle";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false; // en segundo plano el juego se detiene y no calienta
        AssetDatabase.SaveAssets();

        Debug.Log("ESCENA LISTA");
    }

    static Ficha Ficha(string id, string nombre, string estilo, string detalle)
    {
        var f = new Ficha
        {
            id = id, nombre = nombre, estilo = estilo, detalle = detalle,
            modelo = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Peleadores/{id}.glb"),
            retrato = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Interfaz/{id}_retrato.png"),
        };
        if (f.modelo == null) throw new Exception("No se importo el peleador " + id);
        return f;
    }

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString("#" + h, out var c);
        return c;
    }

    static void PonerLuces(Transform padre, string json)
    {
        var datos = JsonUtility.FromJson<Luces>(File.ReadAllText(json));
        bool conSombra = false;
        Array.Sort(datos.luces, (a, b) => b.energia.CompareTo(a.energia));
        foreach (var d in datos.luces)
        {
            var l = new GameObject("luz").AddComponent<Light>();
            l.transform.SetParent(padre, false);
            l.color = new Color(d.color[0], d.color[1], d.color[2]);
            l.transform.position = V(d.pos);
            if (d.tipo == "SUN")
            {
                l.type = LightType.Directional;
                l.transform.rotation = Quaternion.LookRotation(V(d.dir));
                l.intensity = Mathf.Clamp(d.energia * 0.42f, 0.25f, 2.2f);
            }
            else
            {
                l.type = LightType.Point;
                l.intensity = Mathf.Clamp(d.energia / 22f, 2f, 38f);
                l.range = Mathf.Clamp(Mathf.Sqrt(d.energia) * 0.65f, 5f, 24f);
            }
        }
        // una sola sombra por escenario: la del sol mas fuerte
        foreach (var l in padre.GetComponentsInChildren<Light>())
        {
            if (l.type != LightType.Directional) continue;
            if (!conSombra || l.intensity > 0.9f)
            {
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.8f;
                conSombra = true;
                break;
            }
        }
    }

    static Material Cielo(string id)
    {
        string png = $"Assets/Escenarios/{id}_cielo.png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(png);
        imp.maxTextureSize = 2048;
        imp.mipmapEnabled = false;
        imp.wrapModeU = TextureWrapMode.Repeat;
        imp.wrapModeV = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        var m = new Material(Shader.Find("Skybox/Panoramic"));
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
        m.SetFloat("_Exposure", 1.0f);
        Directory.CreateDirectory("Assets/Generado");
        AssetDatabase.CreateAsset(m, $"Assets/Generado/cielo_{id}.mat");
        return m;
    }

    static UniversalRenderPipelineAsset Pipeline()
    {
        Directory.CreateDirectory("Assets/Generado");
        var datos = ScriptableObject.CreateInstance<UniversalRendererData>();
        datos.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        datos.renderingMode = RenderingMode.ForwardPlus; // muchas luces puntuales sin limite por objeto
        AssetDatabase.CreateAsset(datos, "Assets/Generado/Renderer.asset");
        ResourceReloader.ReloadAllNullIn(datos, UniversalRenderPipelineAsset.packagePath);
        var urp = UniversalRenderPipelineAsset.Create(datos);
        urp.supportsHDR = true;
        urp.msaaSampleCount = 1; // el suavizado ya lo hace FXAA, MSAA en HDR es muy caro
        urp.shadowDistance = 40f;
        urp.shadowCascadeCount = 2;
        urp.mainLightShadowmapResolution = 1024;
        urp.hdrColorBufferPrecision = HDRColorBufferPrecision._32Bits;
        AssetDatabase.CreateAsset(urp, "Assets/Generado/URP.asset");
        var so = new SerializedObject(urp);
        so.FindProperty("m_SoftShadowsSupported").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        GraphicsSettings.defaultRenderPipeline = urp;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = urp;
        }
        return urp;
    }

    static VolumeProfile Perfil()
    {
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, "Assets/Generado/Cine.asset");
        T Poner<T>() where T : VolumeComponent
        {
            var c = p.Add<T>(true);
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }
        var bloom = Poner<Bloom>();
        bloom.intensity.Override(0.85f);
        bloom.threshold.Override(1.0f);
        bloom.scatter.Override(0.68f);
        var tono = Poner<Tonemapping>();
        tono.mode.Override(TonemappingMode.Neutral);
        var color = Poner<ColorAdjustments>();
        color.contrast.Override(16f);
        color.saturation.Override(12f);
        color.postExposure.Override(0.1f);
        var vin = Poner<Vignette>();
        vin.intensity.Override(0.3f);
        vin.smoothness.Override(0.5f);
        EditorUtility.SetDirty(p);
        return p;
    }
}
