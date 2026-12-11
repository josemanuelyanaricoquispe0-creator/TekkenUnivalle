using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Piezas de interfaz compartidas por el menu y la pelea.</summary>
public static class Ui
{
    public static readonly Color Rojo = new Color32(216, 20, 60, 255);
    public static readonly Color Azul = new Color32(30, 130, 235, 255);
    public static readonly Color Hueso = new Color32(246, 241, 234, 255);
    public static readonly Color Tinta = new Color32(10, 9, 16, 255);
    public static readonly Color Oro = new Color32(255, 196, 40, 255);

    static Font fuente;
    static Sprite sesgo, degradado, degradadoLado;
    public static Font Fuente => fuente != null ? fuente : fuente = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI", "Arial" }, 64);

    public static Sprite Sesgo
    {
        get
        {
            if (sesgo != null) return sesgo;
            const int w = 256, h = 64;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float corte = 22f * y / (h - 1f);
                    float a = Mathf.Clamp01(x - (22f - corte) + 1f) * Mathf.Clamp01((w - corte) - x);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            return sesgo = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(24, 0, 24, 0));
        }
    }

    public static Sprite Degradado(bool lateral)
    {
        if (!lateral && degradado != null) return degradado;
        if (lateral && degradadoLado != null) return degradadoLado;
        const int n = 128;
        var t = new Texture2D(lateral ? n : 1, lateral ? 1 : n) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < n; i++)
            t.SetPixel(lateral ? i : 0, lateral ? 0 : i, new Color(1, 1, 1, Mathf.Pow(1f - i / (n - 1f), 1.4f)));
        t.Apply();
        var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
        if (lateral) degradadoLado = s;
        else degradado = s;
        return s;
    }

    public static RectTransform Caja(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, string nombre = "caja")
    {
        var r = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(padre, false);
        r.anchorMin = r.anchorMax = r.pivot = ancla;
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        return r;
    }

    public static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    public static Image Pintar(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color, Sprite s = null)
    {
        var i = Caja(padre, ancla, pos, tam).gameObject.AddComponent<Image>();
        i.color = color;
        i.sprite = s;
        if (s != null && s == sesgo) i.type = Image.Type.Sliced;
        i.raycastTarget = false;
        return i;
    }

    public static RawImage Foto(Transform padre, Texture textura, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        var r = Caja(padre, ancla, pos, tam).gameObject.AddComponent<RawImage>();
        r.texture = textura;
        r.raycastTarget = false;
        return r;
    }

    public static Text Letra(Transform padre, string texto, int tam, Color color, Vector2 ancla, Vector2 pos, Vector2 caja,
                             TextAnchor alinea, FontStyle estilo = FontStyle.BoldAndItalic)
    {
        var t = Caja(padre, ancla, pos, caja, "texto").gameObject.AddComponent<Text>();
        t.font = Fuente;
        t.text = texto;
        t.fontSize = tam;
        t.fontStyle = estilo;
        t.color = color;
        t.alignment = alinea;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0, 0, 0, 0.8f);
        s.effectDistance = new Vector2(3, -4);
        return t;
    }

    public static RectTransform Lienzo(string nombre, int orden)
    {
        var go = new GameObject(nombre, typeof(Canvas), typeof(CanvasScaler));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = orden;
        var e = go.GetComponent<CanvasScaler>();
        e.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        e.referenceResolution = new Vector2(1920, 1080);
        e.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return (RectTransform)go.transform;
    }
}

/// <summary>Confirmar y volver desde cualquier teclado o mando.</summary>
public static class Entradas
{
    public static bool bloqueadas;

    public static bool Confirmar()
    {
        if (bloqueadas) return false;
        var k = Keyboard.current;
        if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.uKey.wasPressedThisFrame)) return true;
        return Dispositivos.Confirmar();
    }

    public static bool Volver()
    {
        if (bloqueadas) return false;
        var k = Keyboard.current;
        if (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame)) return true;
        return Dispositivos.Volver();
    }

    public static bool Pausa()
    {
        if (bloqueadas) return false;
        var k = Keyboard.current;
        if (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame)) return true;
        return Dispositivos.Pausa();
    }
}
