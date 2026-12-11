using UnityEngine;
using UnityEngine.UI;

/// <summary>Barras de vida, reloj, rondas, super, combos y letreros.</summary>
public class Hud : MonoBehaviour
{
    public Pelea pelea;
    public Texture2D[] retratos = new Texture2D[2];

    RectTransform raiz;
    readonly RectTransform[] vida = new RectTransform[2], rastro = new RectTransform[2], carga = new RectTransform[2];
    readonly Image[] vidaColor = new Image[2], cargaColor = new Image[2];
    readonly Image[][] puntos = new Image[2][];
    readonly Text[] combo = new Text[2], aviso = new Text[2], lleno = new Text[2];
    readonly float[] tCombo = new float[2], tAviso = new float[2], estela = { 1f, 1f };
    Text tiempo, grande, lectura;
    Image franja;
    float tGrande, duraGrande;
    const float Largo = 700f;

    public void Armar()
    {
        raiz = Ui.Lienzo("hud", 5);
        raiz.SetParent(transform, false);
        for (int i = 0; i < 2; i++)
        {
            var a = new Vector2(i, 1);
            float s = i == 0 ? 1 : -1;
            Ui.Pintar(raiz, a, new Vector2(s * 24, -20), new Vector2(124, 140), Ui.Hueso);
            Ui.Pintar(raiz, a, new Vector2(s * 29, -25), new Vector2(114, 130), i == 0 ? new Color32(90, 8, 30, 255) : new Color32(10, 45, 90, 255));
            var f = Ui.Foto(raiz, retratos[i], a, new Vector2(s * 29, -25), new Vector2(114, 130));
            if (i == 1) f.uvRect = new Rect(1, 0, -1, 1);

            Ui.Pintar(raiz, a, new Vector2(s * 160, -48), new Vector2(Largo + 12, 46), Ui.Tinta, Ui.Sesgo);
            rastro[i] = Ui.Pintar(raiz, a, new Vector2(s * 166, -53), new Vector2(Largo, 36), new Color32(220, 40, 40, 255)).rectTransform;
            vidaColor[i] = Ui.Pintar(raiz, a, new Vector2(s * 166, -53), new Vector2(Largo, 36), Ui.Oro);
            vida[i] = vidaColor[i].rectTransform;
            Ui.Letra(raiz, pelea.p[i].nombre.ToUpperInvariant(), 40, Ui.Hueso, a, new Vector2(s * 170, -102), new Vector2(500, 46),
                     i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            puntos[i] = new Image[pelea.paraGanar];
            for (int k = 0; k < pelea.paraGanar; k++)
                puntos[i][k] = Ui.Pintar(raiz, new Vector2(0.5f, 1), new Vector2((i == 0 ? -1 : 1) * (110 + k * 40), -104), new Vector2(34, 18), Ui.Tinta, Ui.Sesgo);

            // barra de super abajo
            var b = new Vector2(i, 0);
            Ui.Pintar(raiz, b, new Vector2(s * 40, 42), new Vector2(512, 40), Ui.Tinta, Ui.Sesgo);
            cargaColor[i] = Ui.Pintar(raiz, b, new Vector2(s * 46, 48), new Vector2(0, 28), Ui.Azul);
            carga[i] = cargaColor[i].rectTransform;
            lleno[i] = Ui.Letra(raiz, "", 30, Ui.Hueso, b, new Vector2(s * 56, 90), new Vector2(560, 40),
                                i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);

            var m = new Vector2(i, 0.5f);
            combo[i] = Ui.Letra(raiz, "", 56, Ui.Oro, m, new Vector2(s * 60, 80), new Vector2(600, 140), i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            aviso[i] = Ui.Letra(raiz, "", 44, Ui.Hueso, m, new Vector2(s * 60, -40), new Vector2(600, 60), i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
        }
        Ui.Pintar(raiz, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(150, 92), Ui.Tinta, Ui.Sesgo);
        tiempo = Ui.Letra(raiz, "60", 76, Ui.Hueso, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(150, 92), TextAnchor.MiddleCenter);
        if (pelea.modo == Modo.Practica)
            lectura = Ui.Letra(raiz, "", 30, Ui.Hueso, new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(1400, 90), TextAnchor.LowerCenter, FontStyle.Bold);
        franja = Ui.Pintar(raiz, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(2600, 210), Color.clear, Ui.Sesgo);
        grande = Ui.Letra(raiz, "", 170, Ui.Hueso, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1900, 220), TextAnchor.MiddleCenter);
    }

    public void Grande(string texto, float segundos, float altura = 40f)
    {
        grande.rectTransform.anchoredPosition = new Vector2(0, altura);
        franja.rectTransform.anchoredPosition = new Vector2(0, altura);
        grande.text = texto;
        tGrande = 0;
        duraGrande = segundos;
    }

    public void Combo(int i, int golpes, int dano)
    {
        if (golpes < 2) return;
        combo[i].text = $"{golpes} GOLPES\n<size=36>{dano} DE DAÑO</size>";
        tCombo[i] = 1.6f;
    }

    public void Aviso(int i, string texto)
    {
        aviso[i].text = texto;
        tAviso[i] = 1.1f;
    }

    public void Visible(bool v) => raiz.gameObject.SetActive(v);

    void Update()
    {
        if (pelea == null || raiz == null) return;
        float dt = Time.deltaTime;
        for (int i = 0; i < 2; i++)
        {
            var f = pelea.p[i];
            float k = Mathf.Clamp01(f.vida / Peleador.VidaMaxima);
            estela[i] = k > estela[i] ? k : f.rival.combo == 0 ? Mathf.MoveTowards(estela[i], k, dt * 0.45f) : estela[i];
            vida[i].sizeDelta = new Vector2(Largo * k, 36);
            rastro[i].sizeDelta = new Vector2(Largo * estela[i], 36);
            vidaColor[i].color = f.Furia ? Color.Lerp(Ui.Rojo, Ui.Oro, Mathf.PingPong(Time.time * 3f, 1f)) : Ui.Oro;
            carga[i].sizeDelta = new Vector2(500 * f.barra / 100f, 28);
            bool listo = f.barra >= 100;
            cargaColor[i].color = listo ? Color.Lerp(Ui.Rojo, Ui.Oro, Mathf.PingPong(Time.time * 4f, 1f)) : Ui.Azul;
            lleno[i].text = (listo ? "¡ESPECIAL LISTO!" : "ESPECIAL") + (f.Furia ? "    FURIA" : "");
            for (int n = 0; n < puntos[i].Length; n++) puntos[i][n].color = n < pelea.marcador[i] ? Ui.Rojo : Ui.Tinta;
            tCombo[i] -= dt;
            tAviso[i] -= dt;
            combo[i].color = new Color(Ui.Oro.r, Ui.Oro.g, Ui.Oro.b, Mathf.Clamp01(tCombo[i] * 2.5f));
            aviso[i].color = new Color(1, 1, 1, Mathf.Clamp01(tAviso[i] * 3f));
        }
        if (lectura != null && pelea.mandos[0] != null)
        {
            var f = pelea.p[0];
            var d = pelea.mandos[0].Direccion();
            string teclas = (d.x < 0 ? "IZQ " : d.x > 0 ? "DER " : "") + (d.y > 0 ? "ARRIBA " : d.y < 0 ? "ABAJO " : "") + pelea.mandos[0].Pulsados;
            string hace = f.estado == Estado.Ataque && f.golpe != null ? f.golpe.nombre
                : f.estado == Estado.Corre ? "Corriendo" : f.estado == Estado.Salto ? "Salto" : f.estado == Estado.Agachado ? "Agachado"
                : f.estado == Estado.Paso ? "Paso lateral" : f.estado == Estado.Dash ? "Dash" : "En guardia";
            lectura.text = "BOTONES: " + (teclas.Length > 0 ? teclas : "-") + "\nACCIÓN: " + hace.ToUpperInvariant();
        }
        tiempo.text = pelea.modo == Modo.Practica ? "∞" : Mathf.CeilToInt(Mathf.Max(0, pelea.reloj)).ToString();

        tGrande += dt;
        float a = duraGrande <= 0 ? 0 : Mathf.Clamp01(tGrande * 9f) * Mathf.Clamp01((duraGrande - tGrande) * 5f);
        float escala = 1f + Mathf.Pow(Mathf.Clamp01(1f - tGrande * 5f), 2f) * 0.7f;
        grande.rectTransform.localScale = Vector3.one * escala;
        grande.color = new Color(Ui.Hueso.r, Ui.Hueso.g, Ui.Hueso.b, a);
        franja.color = new Color(Ui.Rojo.r, Ui.Rojo.g, Ui.Rojo.b, a * 0.78f);
    }
}
