using UnityEngine;
using UnityEngine.UI;

/// <summary>Aspecto de los menus: personaje en primer plano, fondo oscuro con luces, pestañas y filas inclinadas.</summary>
public partial class Menu
{
    public Texture2D fondoMenu, fondoDuelo;
    public GameObject trofeo;

    RawImage telon;
    GameObject copa;
    Light bordeRojo, bordeAzul;
    // quien aparece detras de cada opcion del menu principal
    static readonly string[] CaraDeOpcion = { "german", "erick", "guido", "donramon", "erick" };

    /// <summary>Telon, luces y trofeo de las pantallas que no muestran el escenario.</summary>
    void Ambiente(Pantalla p)
    {
        bool estudio = p == Pantalla.Inicio || p == Pantalla.Principal || p == Pantalla.Personaje || p == Pantalla.Dificultad
                       || p == Pantalla.Opciones || p == Pantalla.Controles || p == Pantalla.Mando && pelea == null;
        if (escenarioActivo >= 0) escenarios[escenarioActivo].gameObject.SetActive(!estudio);

        if (telon == null)
        {
            var lienzo = Ui.Lienzo("telon", -5);
            var c = lienzo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 12f;
            telon = Ui.Foto(lienzo, null, Vector2.zero, Vector2.zero, Vector2.zero);
            Ui.Estirar(telon.rectTransform);
            bordeRojo = Foco(new Color(1f, 0.12f, 0.22f));
            bordeAzul = Foco(new Color(0.2f, 0.5f, 1f));
            if (trofeo != null) copa = CrearCopa();
        }
        telon.transform.parent.gameObject.SetActive(estudio);
        telon.texture = p == Pantalla.Personaje ? fondoDuelo : fondoMenu;
        bordeRojo.enabled = bordeAzul.enabled = estudio;

        if (!estudio) { if (copa != null) copa.SetActive(false); return; }
        var centro = escenarios[escenarioActivo].centro;
        cam.transform.position = centro + new Vector3(0, 1.2f, 4.5f);
        cam.transform.rotation = Quaternion.LookRotation(Vector3.back);
        cam.fieldOfView = 36f;
        bordeRojo.transform.position = centro + new Vector3(1.9f, 2.1f, -0.7f);
        bordeAzul.transform.position = centro + new Vector3(-2.3f, 1.8f, -0.5f);

        if (copa == null) return;
        bool conCopa = p == Pantalla.Inicio || p == Pantalla.Dificultad || p == Pantalla.Opciones;
        copa.SetActive(conCopa);
        // en pantalla, la derecha es -x
        copa.transform.position = centro + (p == Pantalla.Inicio ? new Vector3(0, 1.22f, 1.4f) : new Vector3(-1.45f, 0.6f, 1.4f));
        copa.transform.localScale = Vector3.one * (p == Pantalla.Inicio ? 0.78f : 1.15f);
    }

    static Light Foco(Color c)
    {
        var l = new GameObject("luz_borde").AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 6f;
        l.intensity = 14f;
        l.color = c;
        return l;
    }

    /// <summary>El trofeo medido a 1 metro de alto, con el origen en su base.</summary>
    GameObject CrearCopa()
    {
        var raizCopa = new GameObject("copa");
        var m = Instantiate(trofeo, raizCopa.transform);
        var partes = m.GetComponentsInChildren<Renderer>();
        var b = partes[0].bounds;
        foreach (var r in partes) b.Encapsulate(r.bounds);
        float k = 1f / Mathf.Max(0.001f, b.size.y);
        m.transform.localScale *= k;
        m.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z) * k;
        return raizCopa;
    }

    void GirarCopa()
    {
        if (copa != null && copa.activeSelf) copa.transform.rotation = Quaternion.Euler(0, 180f + Mathf.Sin(Time.unscaledTime * 0.55f) * 38f, 0);
    }

    // ---------------------------------------------------------------- piezas
    /// <summary>Entra deslizando desde un costado.</summary>
    static void Entrar(RectTransform r, Vector2 desde, float espera = 0f)
    {
        var e = r.gameObject.AddComponent<Entrada>();
        e.desde = desde;
        e.espera = espera;
    }

    void Encabezado(string texto)
    {
        Franja(false, 240, 0.8f);
        var chapa = Ui.Pintar(panel, new Vector2(0, 1), new Vector2(56, -48), new Vector2(34, 88), Ui.Rojo, Ui.Sesgo);
        var letras = Ui.Letra(panel, texto, 64, Ui.Hueso, new Vector2(0, 1), new Vector2(116, -42), new Vector2(1200, 100), TextAnchor.MiddleLeft);
        Ui.Pintar(panel, new Vector2(0, 1), new Vector2(116, -146), new Vector2(760, 3), new Color(1, 1, 1, 0.35f), Ui.Degradado(true));
        Entrar(chapa.rectTransform, new Vector2(-120, 0));
        Entrar(letras.rectTransform, new Vector2(-70, 0), 0.03f);
    }

    void Lista(string[] textos, float arriba)
    {
        for (int i = 0; i < textos.Length; i++)
        {
            var pos = new Vector2(104, arriba - i * 88);
            var riel = Ui.Pintar(panel, new Vector2(0, 1), pos, new Vector2(720, 76), new Color(0.03f, 0.02f, 0.06f, 0.72f), Ui.Sesgo);
            var f = Ui.Pintar(riel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 76), Color.clear, Ui.Sesgo);
            Ui.Letra(riel.transform, textos[i].ToUpperInvariant(), 40, Ui.Hueso, new Vector2(0, 0.5f), new Vector2(56, 0), new Vector2(640, 70), TextAnchor.MiddleLeft);
            Entrar(riel.rectTransform, new Vector2(-90, 0), i * 0.035f);
            filas.Add(riel.rectTransform);
            fondos.Add(f);
        }
    }

    void PantallaInicio()
    {
        Franja(true, 560, 0.9f);
        var nombre = Ui.Letra(panel, "TEKKEN", 230, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(1400, 240), TextAnchor.MiddleCenter);
        var metal = nombre.gameObject.AddComponent<Metal>();
        metal.arriba = Color.white;
        metal.abajo = new Color(0.55f, 0.57f, 0.66f);
        var barra = Ui.Pintar(panel, new Vector2(0.5f, 0.5f), new Vector2(0, -255), new Vector2(720, 88), Ui.Rojo, Ui.Sesgo);
        Ui.Letra(barra.transform, "UNIVALLE", 72, Ui.Hueso, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 88), TextAnchor.MiddleCenter);
        if (logo != null) Ui.Foto(panel, logo, new Vector2(0, 1), new Vector2(60, -50), new Vector2(130, 130));
        presiona = Ui.Letra(panel, "PRESIONA ENTER  O  START", 36, Ui.Hueso, new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(1000, 60), TextAnchor.MiddleCenter);
        Entrar(nombre.rectTransform, new Vector2(-160, 0));
        Entrar(barra.rectTransform, new Vector2(160, 0), 0.05f);
    }

    void PantallaPrincipal()
    {
        Franja(false, 220, 0.9f);
        Franja(true, 240, 0.85f);
        Ui.Letra(panel, "MENÚ PRINCIPAL", 30, Ui.Oro, new Vector2(0, 1), new Vector2(90, -30), new Vector2(600, 40), TextAnchor.MiddleLeft);
        for (int i = 0; i < Opciones.Length; i++)
        {
            var pestana = Ui.Pintar(panel, new Vector2(0, 1), new Vector2(80 + i * 266, -84), new Vector2(262, 68), new Color(1, 1, 1, 0.07f), Ui.Sesgo);
            var f = Ui.Pintar(pestana.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(262, 68), Color.clear, Ui.Sesgo);
            Ui.Letra(pestana.transform, Opciones[i].ToUpperInvariant(), 32, Ui.Hueso, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(262, 60), TextAnchor.MiddleCenter);
            filas.Add(pestana.rectTransform);
            fondos.Add(f);
        }
        titulo = Ui.Letra(panel, "", 150, Ui.Hueso, new Vector2(0, 0.5f), new Vector2(84, -40), new Vector2(1100, 180), TextAnchor.MiddleLeft);
        Ui.Pintar(panel, new Vector2(0, 0.5f), new Vector2(96, -150), new Vector2(240, 10), Ui.Rojo, Ui.Sesgo);
        detalle = Ui.Letra(panel, "", 34, Ui.Hueso, new Vector2(0, 0.5f), new Vector2(96, -205), new Vector2(1000, 50), TextAnchor.MiddleLeft, FontStyle.Normal);
        Ayuda("← → elegir     Enter / A confirmar     Esc / B volver");
    }

    /// <summary>Al cambiar de pestaña: titulo grande y el peleador en primer plano.</summary>
    void MarcarPrincipal()
    {
        titulo.text = Opciones[sel].ToUpperInvariant();
        detalle.text = Explica[sel];
        Entrar(titulo.rectTransform, new Vector2(-50, 0));
        int ficha = System.Array.FindIndex(fichas, x => x.id == CaraDeOpcion[sel]);
        var c = escenarios[escenarioActivo].centro;
        PonerVitrina(1, Mathf.Max(0, ficha), c + new Vector3(-0.62f, 0, 0.4f), 16f);
        // la camara se acerca a la cara, a la altura de cada peleador
        float cabeza = cuerpoVitrina[1].Punto("Head").y - c.y;
        cam.transform.position = c + new Vector3(0, cabeza - 0.1f, 2.15f);
        cam.fieldOfView = 32f;
        bordeRojo.transform.position = c + new Vector3(0.1f, cabeza + 0.35f, -0.35f);
        bordeAzul.transform.position = c + new Vector3(-1.5f, cabeza, -0.1f);
    }

    void PantallaVersus()
    {
        var f = Ui.Foto(panel, fondoDuelo, Vector2.zero, Vector2.zero, Vector2.zero);
        Ui.Estirar(f.rectTransform);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? 1 : -1;
            var foto = Ui.Foto(panel, fichas[elegido[i]].retrato, new Vector2(i, 0), new Vector2(s * 60, 0), new Vector2(760, 950));
            if (i == 1) foto.uvRect = new Rect(1, 0, -1, 1);
            var placa = Ui.Pintar(panel, new Vector2(i, 0), new Vector2(s * 40, 60), new Vector2(880, 130), i == 0 ? Ui.Rojo : Ui.Azul, Ui.Sesgo);
            Ui.Letra(placa.transform, fichas[elegido[i]].nombre.ToUpperInvariant(), 84, Ui.Hueso, new Vector2(0.5f, 0.5f), Vector2.zero,
                     new Vector2(820, 120), TextAnchor.MiddleCenter);
            Entrar(foto.rectTransform, new Vector2(-s * 500, 0));
            Entrar(placa.rectTransform, new Vector2(-s * 700, 0), 0.08f);
        }
        var vs = Ui.Letra(panel, "VS", 270, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500, 300), TextAnchor.MiddleCenter);
        var metal = vs.gameObject.AddComponent<Metal>();
        metal.arriba = new Color(1f, 0.93f, 0.6f);
        metal.abajo = new Color(0.85f, 0.5f, 0.05f);
        Entrar(vs.rectTransform, new Vector2(0, 90), 0.12f);
        if (modo == Modo.Arcade) Ui.Letra(panel, etapa == 2 ? "COMBATE FINAL" : "COMBATE " + (etapa + 1) + " DE 3", 50, Ui.Hueso,
                                           new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 70), TextAnchor.MiddleCenter);
        Sonido.Efecto("estallido");
        StartCoroutine(Despues(2.4f, EmpezarPelea));
    }
}

/// <summary>Desliza un elemento hasta su sitio con salida suave.</summary>
public class Entrada : MonoBehaviour
{
    public Vector2 desde;
    public float espera;
    const float Dura = 0.22f;
    Vector2 meta;
    float t;
    bool listo;

    void Start()
    {
        var anterior = GetComponents<Entrada>();
        if (anterior.Length > 1 && anterior[0] != this) { desde = anterior[0].desde; Destroy(anterior[0]); }
        var r = (RectTransform)transform;
        meta = r.anchoredPosition;
        r.anchoredPosition = meta + desde;
        listo = true;
    }

    void Update()
    {
        if (!listo) return;
        t += Time.unscaledDeltaTime;
        float u = Mathf.Clamp01((t - espera) / Dura);
        ((RectTransform)transform).anchoredPosition = meta + desde * Mathf.Pow(1f - u, 3f);
        if (u >= 1f) Destroy(this);
    }

    void OnDestroy()
    {
        if (listo) ((RectTransform)transform).anchoredPosition = meta;
    }
}

/// <summary>Degradado vertical en letras, para el aspecto metalico.</summary>
public class Metal : BaseMeshEffect
{
    public Color arriba = Color.white, abajo = Color.gray;

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0) return;
        var v = new UIVertex();
        float min = float.MaxValue, max = float.MinValue;
        for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); min = Mathf.Min(min, v.position.y); max = Mathf.Max(max, v.position.y); }
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            if (v.color.r + v.color.g + v.color.b < 60) continue; // la sombra se queda negra
            v.color = (Color)v.color * Color.Lerp(abajo, arriba, Mathf.InverseLerp(min, max, v.position.y));
            vh.SetUIVertex(v, i);
        }
    }
}

/// <summary>Solo para las pruebas: una foto de cada pantalla de menu.</summary>
public partial class Menu
{
    System.Collections.IEnumerator FotografiarMenus(string carpeta)
    {
        TerminarPelea();
        Time.timeScale = 1f;
        ActivarEscenario(0, false);
        System.Collections.IEnumerator Foto(string nombre, float espera = 0.8f)
        {
            yield return new WaitForSecondsRealtime(espera);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta, "menu_" + nombre + ".png"));
            yield return new WaitForSecondsRealtime(0.4f);
        }
        Ir(Pantalla.Inicio); yield return Foto("inicio");
        Ir(Pantalla.Principal); yield return Foto("principal");
        sel = 1; Marcar(); yield return Foto("principal_versus");
        sel = 3; Marcar(); yield return Foto("principal_opciones");
        modo = Modo.Versus; Ir(Pantalla.Personaje); yield return Foto("personaje");
        Ir(Pantalla.Opciones); yield return Foto("opciones");
        ActivarEscenario(selEscenario, false); Ir(Pantalla.Escenarios); yield return Foto("escenarios", 1.5f);
        Ir(Pantalla.Versus); yield return Foto("versus");
        Ir(Pantalla.Principal);
    }
}
