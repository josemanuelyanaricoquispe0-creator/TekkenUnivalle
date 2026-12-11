using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

[Serializable]
public class Ficha
{
    public string id, nombre, estilo, detalle;
    public GameObject modelo;
    public Texture2D retrato;
}

/// <summary>Todas las pantallas: inicio, menus, seleccion, VS, pausa y resultados.</summary>
public partial class Menu : MonoBehaviour
{
    enum Pantalla { Inicio, Principal, Personaje, Dificultad, Escenarios, Versus, Pelea, Pausa, Golpes, Fin, Opciones, Controles, Mando }

    public Escenario[] escenarios;
    public Director director;
    public Texture2D logo;
    public Ficha[] fichas;
    public Material chispa;

    Pantalla pantalla;
    RectTransform raiz, panel;
    Image fundido, destello;
    Text presiona, titulo, detalle;
    Camera cam;
    int sel, selEscenario, escenarioActivo = -1, dificultad = 1, rondas = 3;
    Modo modo = Modo.Versus;
    int calidad = 2; // 0 baja, 1 media, 2 alta
    static readonly string[] NombreCalidad = { "baja", "media", "alta" };
    float repetir, tPantalla;
    readonly List<RectTransform> filas = new List<RectTransform>();
    readonly List<Image> fondos = new List<Image>();

    // seleccion de personaje
    readonly int[] cursor = { 0, 1 };
    readonly bool[] listo = new bool[2];
    readonly int[] elegido = { 0, 1 };
    readonly Mandos[] mandos = new Mandos[2];
    readonly float[] antesX = new float[2];
    bool cambiados;
    readonly Text[] rotulo = new Text[2], estiloTxt = new Text[2], listoTxt = new Text[2];
    readonly List<Image> marcos = new List<Image>();
    readonly GameObject[] vitrina = new GameObject[2];
    readonly Cuerpo[] cuerpoVitrina = new Cuerpo[2];
    readonly int[] enVitrina = { -1, -1 };

    // combate
    Pelea pelea;
    Hud hud;
    int etapa;

    static readonly string[] Opciones = { "Arcade", "Versus", "Práctica", "Opciones", "Salir" };
    static readonly string[] Explica =
    {
        "Gana tres combates seguidos y corona al campeón.",
        "Dos jugadores en la misma computadora.",
        "Prueba golpes sin reloj y con especial siempre listo.",
        "Calidad, rondas, música y controles.",
        "Cerrar el juego.",
    };

    void Start()
    {
        cam = director.camara;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        gameObject.AddComponent<Sonido>();
        raiz = Ui.Lienzo("menu", 10);
        fundido = Ui.Pintar(raiz, Vector2.zero, Vector2.zero, Vector2.zero, Color.black);
        Ui.Estirar(fundido.rectTransform);
        panel = Ui.Caja(raiz, Vector2.zero, Vector2.zero, Vector2.zero, "panel");
        Ui.Estirar(panel);
        destello = Ui.Pintar(raiz, Vector2.zero, Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0));
        Ui.Estirar(destello.rectTransform);
        // sin tope de cuadros la tarjeta grafica trabaja al maximo todo el tiempo y la maquina se calienta
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Calidad(CalidadSugerida());
        ActivarEscenario(0, false);
        Ir(Pantalla.Inicio);
        Sonido.Voz("titulo");

        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
        {
            if (a[i] == "-demo") StartCoroutine(Demo(a[i + 1]));
            if (a[i] == "-pruebas") StartCoroutine(Pruebas(a[i + 1]));
            if (a[i] == "-pruebas" || a[i] == "-demo") Application.runInBackground = true; // las pruebas corren sin que nadie mire la ventana
        }
    }

    // ---------------------------------------------------------------- pantallas
    void Ir(Pantalla nueva)
    {
        pantalla = nueva;
        tPantalla = 0;
        foreach (Transform h in panel) Destroy(h.gameObject);
        filas.Clear();
        fondos.Clear();
        marcos.Clear();
        presiona = titulo = detalle = null;
        if (nueva != Pantalla.Pausa && nueva != Pantalla.Golpes && nueva != Pantalla.Fin) sel = nueva == Pantalla.Dificultad ? dificultad : 0;
        director.subir = nueva == Pantalla.Escenarios ? 1f : 0f;
        bool conVitrina = nueva == Pantalla.Principal || nueva == Pantalla.Personaje || nueva == Pantalla.Dificultad || nueva == Pantalla.Opciones || nueva == Pantalla.Controles;
        for (int i = 0; i < 2; i++) if (vitrina[i] != null) vitrina[i].SetActive(conVitrina && (nueva == Pantalla.Personaje || (i == 1 && nueva == Pantalla.Principal)));
        director.enabled = nueva == Pantalla.Escenarios;
        Ambiente(nueva);
        switch (nueva)
        {
            case Pantalla.Inicio: PantallaInicio(); break;
            case Pantalla.Principal: PantallaPrincipal(); break;
            case Pantalla.Personaje: PantallaPersonaje(); break;
            case Pantalla.Dificultad:
                Encabezado("DIFICULTAD");
                Lista(new[] { "Fácil", "Normal", "Difícil" }, -250);
                Ayuda("Enter / A confirmar     Esc / B volver");
                break;
            case Pantalla.Escenarios: PantallaEscenarios(); break;
            case Pantalla.Versus: PantallaVersus(); break;
            case Pantalla.Pausa:
                Velo();
                Encabezado("PAUSA");
                Lista(new[] { "Continuar", "Lista de golpes", "Música: " + Sonido.yo.PistaActual, "Elegir personaje", "Menú principal" }, -250);
                break;
            case Pantalla.Golpes: PantallaGolpes("LISTA DE GOLPES"); break;
            case Pantalla.Controles: PantallaGolpes("CONTROLES"); break;
            case Pantalla.Mando:
                Velo();
                Encabezado("CONFIGURAR MANDO");
                mandoTexto = Ui.Letra(panel, "", 44, Ui.Hueso, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1500, 560), TextAnchor.MiddleCenter, FontStyle.Bold);
                Ayuda("Esc cancelar     Borrar: volver a los botones de fábrica");
                pasoMando = 0;
                dispMando = null;
                break;
            case Pantalla.Fin: PantallaFin(); break;
            case Pantalla.Opciones:
                Franja(true, 300, 0.9f);
                Encabezado("OPCIONES");
                Lista(new[]
                {
                    "Calidad: " + NombreCalidad[calidad], "Pantalla: " + (Screen.fullScreen ? "completa" : "ventana"),
                    "Rondas para ganar: " + rondas, "Música: " + Sonido.yo.PistaActual, "Configurar mando", "Controles", "Volver",
                }, -230);
                Ayuda("Enter / A cambiar     Esc / B volver");
                break;
        }
        Marcar();
    }

    void Franja(bool abajo, float alto, float alfa)
    {
        var i = Ui.Pintar(panel, new Vector2(0.5f, abajo ? 0 : 1), Vector2.zero, new Vector2(0, alto), new Color(0, 0, 0, alfa), Ui.Degradado(false));
        var r = i.rectTransform;
        r.anchorMin = new Vector2(0, abajo ? 0 : 1);
        r.anchorMax = new Vector2(1, abajo ? 0 : 1);
        if (!abajo)
        {
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(0, -alto / 2f);
            r.localScale = new Vector3(1, -1, 1);
        }
    }

    void Velo()
    {
        var v = Ui.Pintar(panel, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.05f, 0.72f));
        Ui.Estirar(v.rectTransform);
    }

    void Ayuda(string texto) => Ui.Letra(panel, texto, 28, Ui.Hueso, new Vector2(1, 0), new Vector2(-70, 16), new Vector2(1100, 34), TextAnchor.MiddleRight, FontStyle.Normal);

    void Marcar()
    {
        if (pantalla == Pantalla.Escenarios || pantalla == Pantalla.Personaje) return;
        for (int i = 0; i < fondos.Count; i++) fondos[i].color = i == sel ? (Color)Ui.Rojo : Color.clear;
        if (pantalla == Pantalla.Principal && titulo != null) MarcarPrincipal();
    }

    // ---------------------------------------------------------------- vitrina 3D
    void PonerVitrina(int lado, int ficha, Vector3 pos, float giro)
    {
        if (enVitrina[lado] != ficha)
        {
            if (vitrina[lado] != null) Destroy(vitrina[lado]);
            vitrina[lado] = CrearFigura(ficha, "vitrina" + lado, out cuerpoVitrina[lado]);
            enVitrina[lado] = ficha;
        }
        vitrina[lado].SetActive(true);
        vitrina[lado].transform.SetPositionAndRotation(pos, Quaternion.Euler(0, giro, 0));
    }

    GameObject CrearFigura(int ficha, string nombre, out Cuerpo cuerpo)
    {
        var go = new GameObject(nombre);
        var m = Instantiate(fichas[ficha].modelo, go.transform);
        m.transform.localPosition = Vector3.zero;
        m.transform.localRotation = Quaternion.identity;
        cuerpo = new Cuerpo(go.transform, m);
        return go;
    }

    void LateUpdate()
    {
        GirarCopa();
        for (int i = 0; i < 2; i++)
        {
            if (vitrina[i] == null || !vitrina[i].activeSelf) continue;
            var p = listo[i] && pantalla == Pantalla.Personaje ? Pose.Victoria : enVitrina[i] == 0 ? Pose.Guardia : Pose.Brazos;
            p.inclina += Mathf.Sin(Time.time * 2.6f + i) * 1.6f;
            cuerpoVitrina[i].Aplicar(p, true);
            bool festeja = listo[i] && pantalla == Pantalla.Personaje;
            cuerpoVitrina[i].Vivo(!festeja, 1.5f, 0.7f, i * 0.4f, Time.deltaTime);
            cuerpoVitrina[i].Manos(festeja ? 0f : 1f);
            cuerpoVitrina[i].Munecas();
            cuerpoVitrina[i].Despejar();
            float habla = listo[i] ? 0.5f : Mathf.Max(0f, Mathf.Sin(Time.time * 0.7f + i * 2f) - 0.9f) * 4f;
            cuerpoVitrina[i].Cara(habla, 0f, enVitrina[i] == 0 ? 0.4f : 0f);
        }
        if (vitrina[0] != null || vitrina[1] != null) LuzVitrina();
    }

    Light luzMenu;
    void LuzVitrina()
    {
        if (luzMenu == null)
        {
            luzMenu = new GameObject("luz_menu").AddComponent<Light>();
            luzMenu.type = LightType.Point;
            luzMenu.range = 8f;
            luzMenu.color = new Color(1f, 0.92f, 0.86f);
        }
        bool ver = (vitrina[0] != null && vitrina[0].activeSelf) || (vitrina[1] != null && vitrina[1].activeSelf);
        luzMenu.intensity = ver ? 8f : 0f;
        luzMenu.transform.position = cam.transform.position + cam.transform.forward * 1.6f + Vector3.up * 0.8f;
    }

    // ---------------------------------------------------------------- personaje
    void AsignarMandos()
    {
        if (modo != Modo.Versus)
        {
            mandos[0] = new Mandos(Mandos.Tipo.Cualquiera);
            mandos[1] = null;
            return;
        }
        int n = Dispositivos.Lista().Count;
        Mandos a = n >= 2 ? new Mandos(Mandos.Tipo.Mando, 0) : new Mandos(Mandos.Tipo.Teclado);
        Mandos b = n >= 2 ? new Mandos(Mandos.Tipo.Mando, 1) : n == 1 ? new Mandos(Mandos.Tipo.Mando, 0) : new Mandos(Mandos.Tipo.Numerico);
        mandos[0] = cambiados ? b : a;
        mandos[1] = cambiados ? a : b;
    }

    void PantallaPersonaje()
    {
        listo[0] = listo[1] = false;
        cursor[0] = elegido[0];
        cursor[1] = elegido[1];
        AsignarMandos();
        Franja(true, 380, 0.92f);
        Encabezado("ELIGE TU PELEADOR");
        for (int i = 0; i < 2; i++)
        {
            var a = new Vector2(i, 0);
            float s = i == 0 ? 1 : -1;
            var al = i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            rotulo[i] = Ui.Letra(panel, "", 88, Ui.Hueso, a, new Vector2(s * 80, 190), new Vector2(760, 100), al);
            estiloTxt[i] = Ui.Letra(panel, "", 30, Ui.Hueso, a, new Vector2(s * 84, 92), new Vector2(620, 90), al, FontStyle.Normal);
            string quien = i == 0 ? "JUGADOR 1" : modo == Modo.Versus ? "JUGADOR 2" : "RIVAL";
            string con = mandos[i] != null ? mandos[i].Nombre : "Computadora";
            var chapa = Ui.Pintar(panel, a, new Vector2(s * 80, 300), new Vector2(560, 46), i == 0 ? Ui.Rojo : Ui.Azul, Ui.Sesgo);
            Ui.Letra(chapa.transform, quien + "  |  " + con, 24, Ui.Hueso, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540, 40), TextAnchor.MiddleCenter);
            listoTxt[i] = Ui.Letra(panel, "", 44, Ui.Oro, a, new Vector2(s * 80, 352), new Vector2(400, 50), al);
        }
        int n = fichas.Length;
        for (int i = 0; i < n; i++)
        {
            var m = Ui.Pintar(panel, new Vector2(0.5f, 0), new Vector2((i - (n - 1) / 2f) * 170, 90), new Vector2(160, 200), Ui.Hueso);
            Ui.Pintar(m.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(144, 184), Ui.Tinta);
            Ui.Foto(m.transform, fichas[i].retrato, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(144, 184));
            var pie = Ui.Pintar(m.transform, new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(144, 36), new Color(0, 0, 0, 0.78f));
            Ui.Letra(pie.transform, fichas[i].nombre.Replace("Ing. ", "").ToUpperInvariant(), 20, Ui.Hueso, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(144, 32), TextAnchor.MiddleCenter);
            Entrar(m.rectTransform, new Vector2(0, -70), i * 0.04f);
            marcos.Add(m);
        }
        Ayuda(modo == Modo.Versus ? "Cada uno elige y confirma     Tab / Select cambia controles     Esc volver"
                                  : "← → elegir     Enter / A confirmar     Esc / B volver");
        RefrescarPersonaje();
    }

    void RefrescarPersonaje()
    {
        var c = escenarios[escenarioActivo].centro;
        cam.transform.position = c + new Vector3(0, 1.2f, 4.9f);
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(0, -0.32f, -4.9f), Vector3.up);
        cam.fieldOfView = 36f;
        for (int i = 0; i < 2; i++)
        {
            var f = fichas[cursor[i]];
            bool visible = i == 0 || modo == Modo.Versus || listo[0];
            rotulo[i].text = visible ? f.nombre.ToUpperInvariant() : "?";
            estiloTxt[i].text = visible ? f.estilo + "\n" + f.detalle : "";
            listoTxt[i].text = listo[i] ? "¡LISTO!" : "";
            if (visible) PonerVitrina(i, cursor[i], c + new Vector3(i == 0 ? 1.45f : -1.45f, 0, 0.3f), i == 0 ? -20f : 20f);
            else if (vitrina[i] != null) vitrina[i].SetActive(false);
        }
        for (int k = 0; k < marcos.Count; k++)
        {
            bool uno = cursor[0] == k, dos = cursor[1] == k && (modo == Modo.Versus || listo[0]);
            marcos[k].color = uno && dos ? new Color(0.75f, 0.2f, 0.85f) : uno ? Ui.Rojo : dos ? Ui.Azul : Ui.Hueso;
        }
    }

    void LeerPersonaje()
    {
        var k = Keyboard.current;
        bool cambiar = k != null && k.tabKey.wasPressedThisFrame;
        foreach (var g in Gamepad.all) cambiar |= g.selectButton.wasPressedThisFrame;
        if (cambiar && modo == Modo.Versus) { cambiados = !cambiados; Ir(Pantalla.Personaje); return; }
        if (Entradas.Volver())
        {
            if (listo[0] && modo != Modo.Versus) { listo[0] = false; RefrescarPersonaje(); }
            else Ir(Pantalla.Principal);
            return;
        }

        for (int i = 0; i < 2; i++)
        {
            // en un jugador, el mismo control elige primero lo suyo y luego el rival
            int turno = modo == Modo.Versus ? i : listo[0] ? 1 : 0;
            if (modo != Modo.Versus && i != turno) continue;
            var m = modo == Modo.Versus ? mandos[i] : mandos[0];
            m.Muestrear();
            float x = m.Direccion().x;
            var o = m.Tomar(true);
            bool ok = o.b1 || o.b3;
            if (k != null)
            {
                if ((m.tipo == Mandos.Tipo.Teclado || m.tipo == Mandos.Tipo.Cualquiera) && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) ok = true;
                if (m.tipo == Mandos.Tipo.Numerico && k.numpadEnterKey.wasPressedThisFrame) ok = true;
            }
            if (Mathf.Abs(x) > 0.5f && Mathf.Abs(antesX[i]) <= 0.5f && !listo[i])
            {
                cursor[i] = (cursor[i] + (x > 0 ? 1 : -1) + fichas.Length) % fichas.Length;
                Sonido.Efecto("mover");
                RefrescarPersonaje();
            }
            antesX[i] = x;
            if (ok && !listo[i] && tPantalla > 0.35f) Elegir(i);
        }
    }

    void Elegir(int i)
    {
        listo[i] = true;
        elegido[i] = cursor[i];
        Sonido.Efecto("aceptar");
        Sonido.Voz(fichas[cursor[i]].id);
        destello.color = new Color(1, 1, 1, 0.35f);
        tPantalla = 0;
        RefrescarPersonaje();
        if (modo == Modo.Arcade && i == 0) StartCoroutine(Despues(0.9f, () => Ir(Pantalla.Dificultad)));
        else if (listo[0] && listo[1]) StartCoroutine(Despues(0.9f, () => Ir(Pantalla.Escenarios)));
    }

    IEnumerator Despues(float s, Action a)
    {
        var desde = pantalla;
        yield return new WaitForSeconds(s);
        if (pantalla == desde) a();
    }

    // ---------------------------------------------------------------- escenarios
    void PantallaEscenarios()
    {
        Franja(true, 430, 0.95f);
        Encabezado("ELIGE EL ESCENARIO");
        titulo = Ui.Letra(panel, "", 72, Ui.Hueso, new Vector2(0, 0), new Vector2(90, 300), new Vector2(1500, 90), TextAnchor.MiddleLeft);
        detalle = Ui.Letra(panel, "", 34, Ui.Hueso, new Vector2(0, 0), new Vector2(92, 254), new Vector2(1500, 40), TextAnchor.MiddleLeft, FontStyle.Normal);
        int n = escenarios.Length + 1;
        for (int i = 0; i < n; i++)
        {
            var marco = Ui.Pintar(panel, new Vector2(0.5f, 0), new Vector2((i - (n - 1) / 2f) * 270, 88), new Vector2(250, 146), Ui.Hueso);
            if (i < escenarios.Length && escenarios[i].miniatura != null)
                Ui.Foto(marco.transform, escenarios[i].miniatura, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 136));
            else
            {
                Ui.Pintar(marco.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 136), Ui.Tinta);
                Ui.Letra(marco.transform, "?", 96, Ui.Hueso, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 130), TextAnchor.MiddleCenter);
            }
            filas.Add(marco.rectTransform);
            fondos.Add(marco);
        }
        Ayuda("← → elegir     Enter / A confirmar     Esc / B volver");
        MarcarEscenario();
    }

    void MarcarEscenario()
    {
        for (int i = 0; i < fondos.Count; i++) fondos[i].color = i == selEscenario ? (Color)Ui.Rojo : (Color)Ui.Hueso;
        bool azar = selEscenario == escenarios.Length;
        titulo.text = azar ? "AL AZAR" : escenarios[selEscenario].titulo.ToUpperInvariant();
        detalle.text = azar ? "Que decida la suerte." : escenarios[selEscenario].detalle;
        if (!azar) ActivarEscenario(selEscenario, false);
    }

    void ActivarEscenario(int i, bool quieto)
    {
        if (escenarioActivo != i)
        {
            for (int k = 0; k < escenarios.Length; k++)
                if (k != i) escenarios[k].gameObject.SetActive(false);
            escenarios[i].Activar();
            escenarioActivo = i;
        }
        director.Mostrar(i, quieto);
    }

    // ---------------------------------------------------------------- VS y pelea
    void PrepararArcade()
    {
        int yo = elegido[0];
        int jefe = Array.FindIndex(fichas, x => x.id == "german");
        int otro = (yo + 1) % fichas.Length;
        elegido[1] = etapa == 0 ? yo : etapa == 1 ? otro : jefe;
        selEscenario = etapa == 0 ? 0 : etapa == 1 ? 2 : 1;
        ActivarEscenario(selEscenario, false);
    }

    void EmpezarPelea()
    {
        TerminarPelea();
        for (int i = 0; i < 2; i++) if (vitrina[i] != null) vitrina[i].SetActive(false);
        director.enabled = false;
        destello.color = new Color(1, 1, 1, 0.9f);
        Ir(Pantalla.Pelea);

        var go = new GameObject("pelea");
        pelea = go.AddComponent<Pelea>();
        pelea.camara = cam;
        pelea.chispaMat = chispa;
        pelea.modo = modo;
        pelea.centro = escenarios[escenarioActivo].centro;
        pelea.paraGanar = rondas;
        for (int i = 0; i < 2; i++)
        {
            var figura = CrearFigura(elegido[i], "peleador" + i, out var cuerpo);
            figura.transform.SetParent(go.transform);
            var p = figura.AddComponent<Peleador>();
            p.nombre = fichas[elegido[i]].nombre;
            p.id = fichas[elegido[i]].id;
            p.indice = elegido[i];
            p.lado = i;
            p.cuerpo = cuerpo;
            p.pelea = pelea;
            pelea.p[i] = p;
            if (i == 1 && elegido[0] == elegido[1]) Tintar(figura, new Color(0.62f, 0.75f, 1f));
        }
        pelea.p[0].rival = pelea.p[1];
        pelea.p[1].rival = pelea.p[0];

        float nivel = dificultad == 0 ? 0.15f : dificultad == 1 ? 0.45f : 0.8f;
        if (modo == Modo.Arcade) nivel = Mathf.Clamp01(nivel + (etapa - 1) * 0.14f);
        if (modo == Modo.Versus) { pelea.mandos[0] = mandos[0]; pelea.mandos[1] = mandos[1]; }
        else if (modo == Modo.Demostracion) { pelea.bots[0] = new Bot(0.75f); pelea.bots[1] = new Bot(0.75f); }
        else
        {
            pelea.mandos[0] = mandos[0];
            pelea.bots[1] = new Bot(modo == Modo.Practica ? 0f : nivel);
            if (modo == Modo.Practica) pelea.bots[1] = null;
        }

        hud = go.AddComponent<Hud>();
        hud.pelea = pelea;
        hud.retratos[0] = fichas[elegido[0]].retrato;
        hud.retratos[1] = fichas[elegido[1]].retrato;
        hud.Armar();
        pelea.hud = hud;
        pelea.alTerminar = () => { sel = 0; Ir(Pantalla.Fin); };
        pelea.Empezar();
    }

    static void Tintar(GameObject figura, Color c)
    {
        foreach (var r in figura.GetComponentsInChildren<Renderer>())
        {
            var b = new MaterialPropertyBlock();
            b.SetColor("baseColorFactor", c);
            r.SetPropertyBlock(b);
        }
    }

    void TerminarPelea()
    {
        if (pelea != null) pelea.Limpiar();
        pelea = null;
        hud = null;
    }

    bool GanoJugador => pelea != null && pelea.ganador == 0;

    string[] OpcionesFin()
    {
        if (modo == Modo.Arcade)
        {
            if (GanoJugador && etapa < 2) return new[] { "Siguiente combate", "Elegir personaje", "Menú principal" };
            if (GanoJugador) return new[] { "Jugar otra vez", "Elegir personaje", "Menú principal" };
            return new[] { "Continuar", "Elegir personaje", "Menú principal" };
        }
        return new[] { "Revancha", "Elegir personaje", "Elegir escenario", "Menú principal" };
    }

    void PantallaFin()
    {
        Franja(true, 300, 0.85f);
        if (modo == Modo.Arcade && GanoJugador && etapa == 2)
        {
            var b = Ui.Pintar(panel, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1500, 150), Ui.Rojo, Ui.Sesgo);
            Ui.Letra(b.transform, "CAMPEÓN DE UNIVALLE", 90, Ui.Hueso, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 140), TextAnchor.MiddleCenter);
            Sonido.Voz("ganaste");
        }
        Lista(OpcionesFin(), -520);
    }

    void PantallaGolpes(string cabecera)
    {
        Velo();
        Encabezado(cabecera);
        const string izquierda =
            "<color=#ffc428>CONTROLES</color>        Teclado / Mando\n" +
            "Moverse              WASD / cruceta\n" +
            "Saltar                 Espacio o mantener W\n" +
            "Paso lateral        Q / E\n" +
            "Puño izquierdo     U / X\n" +
            "Puño derecho       I / Y\n" +
            "Patada               J / A\n" +
            "Patada alta          K / B\n" +
            "Llave                  L / LB\n" +
            "Especial              O / RB\n" +
            "Pausa                  Esc / Start\n\n" +
            "<color=#ffc428>JUGADOR 2 SIN MANDO</color>\n" +
            "Flechas, numpad 4 5 1 2,\nllave 6, especial 3";
        const string derecha =
            "<color=#ffc428>MOVIMIENTO</color>\n" +
            "Dos toques adelante o atrás: dash\n" +
            "Dos toques adelante y mantener: correr\n" +
            "Toque arriba o abajo: paso lateral\n" +
            "Mantener arriba: salto.  Abajo: agacharse\n" +
            "Atrás: cubrir.  Abajo y atrás: cubrir bajo\n\n" +
            "<color=#ffc428>GOLPES</color>\n" +
            "Combos propios: míralos en la pausa\n" +
            "Agarrar: U+J, I+K o LB.  Soltarse: U/X o I/Y\n" +
            "Adelante + puño derecho: gancho al cuerpo\n" +
            "Abajo y adelante + puño: gancho elevador\n" +
            "Abajo + patada: barrido\n" +
            "Arriba + patada: rodillazo volador";
        Ui.Letra(panel, izquierda, 34, Ui.Hueso, new Vector2(0, 1), new Vector2(110, -220), new Vector2(760, 700), TextAnchor.UpperLeft, FontStyle.Normal);
        string columna = derecha;
        if (pantalla == Pantalla.Golpes && pelea != null)
        {
            columna = "";
            foreach (var f in pelea.p)
            {
                columna += "<color=#ffc428>" + f.nombre.ToUpper() + "</color>\n";
                foreach (var c in Combo.De(f.id)) columna += c.nombre + ":  " + c.Teclas() + "  |  " + c.Botones() + "\n";
                columna += "Agarre, " + f.Agarre.nombre + ":  U+J  |  LB\n\n";
            }
            columna += "Teclado  |  mando. Ad: adelante. Diag: abajo-adelante\nSoltarse de un agarre: U o I  |  X o Y";
        }
        Ui.Letra(panel, columna, pantalla == Pantalla.Golpes ? 28 : 34, Ui.Hueso, new Vector2(1, 1), new Vector2(-90, -220), new Vector2(860, 760), TextAnchor.UpperLeft, FontStyle.Normal);
        Ayuda("Enter / Esc volver");
    }

    // ---------------------------------------------------------------- control
    void Update()
    {
        tPantalla += Time.deltaTime;
        bool cine = director.enabled;
        fundido.color = new Color(0, 0, 0, cine ? director.negro : 0);
        destello.color = new Color(1, 1, 1, Mathf.MoveTowards(destello.color.a, 0, Time.deltaTime * 3f));
        if (presiona != null) presiona.color = new Color(Ui.Hueso.r, Ui.Hueso.g, Ui.Hueso.b, 0.55f + 0.45f * Mathf.Sin(Time.time * 4f));
        for (int i = 0; i < filas.Count; i++)
        {
            bool activa = i == (pantalla == Pantalla.Escenarios ? selEscenario : sel);
            float s = activa ? (pantalla == Pantalla.Escenarios ? 1.09f : 1.05f) : 1f;
            filas[i].localScale = Vector3.Lerp(filas[i].localScale, Vector3.one * s, 1f - Mathf.Exp(-18f * Time.deltaTime));
        }
        if (Entradas.bloqueadas) return;
        if (pantalla == Pantalla.Pelea)
        {
            if (Entradas.Pausa() && pelea != null && pelea.fase != Pelea.Fase.Presentacion)
            {
                pelea.pausada = true;
                sel = 0;
                Ir(Pantalla.Pausa);
            }
            return;
        }
        if (pantalla == Pantalla.Versus) return;
        if (pantalla == Pantalla.Personaje) { LeerPersonaje(); return; }
        if (pantalla == Pantalla.Mando) { LeerMando(); return; }
        Navegar();
    }

    // ---------------------------------------------------------------- asistente de mando
    Text mandoTexto;
    int pasoMando;
    InputDevice dispMando;
    float finMando;

    /// <summary>Pide cada boton y lo guarda para ese mando; sirve para cualquier mando USB.</summary>
    void LeerMando()
    {
        var k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame) { Ir(Pantalla.Opciones); sel = 4; Marcar(); return; }
        var lista = Dispositivos.Lista();
        string equipos = lista.Count == 0 ? "NO DETECTO NINGÚN MANDO\nConéctalo por USB y presiona cualquier botón."
            : string.Join("\n", lista.ConvertAll(d => "Mando detectado: " + Dispositivos.Nombre(d)));
        if (lista.Count > 0 && k != null && k.backspaceKey.wasPressedThisFrame)
        {
            foreach (var d in lista) Dispositivos.Olvidar(d);
            mandoTexto.text = equipos + "\n\nBotones de fábrica restaurados.";
            return;
        }
        if (Time.unscaledTime < finMando) return;
        if (pasoMando >= Dispositivos.Nombres.Length)
        {
            mandoTexto.text = "¡LISTO!\nTu mando quedó configurado.";
            if (Time.unscaledTime > finMando + 1.2f) { Ir(Pantalla.Opciones); sel = 4; Marcar(); }
            return;
        }
        var dir = dispMando != null ? Dispositivos.Direccion(dispMando) : lista.Count > 0 ? Dispositivos.Direccion(lista[0]) : Vector2.zero;
        string mueve = (dir.x < 0 ? "IZQ " : dir.x > 0 ? "DER " : "") + (dir.y > 0 ? "ARRIBA" : dir.y < 0 ? "ABAJO" : "");
        mandoTexto.text = equipos + "\n\nPresiona el botón para:\n<size=70><color=#ffc428>" + Dispositivos.Nombres[pasoMando]
                          + "</color></size>\n\nPaso " + (pasoMando + 1) + " de " + Dispositivos.Nombres.Length
                          + "\nPalanca o cruceta: " + (mueve.Length > 0 ? mueve : "-");
        if (Dispositivos.BotonNuevo(out var disp, out int indice))
        {
            if (dispMando != null && disp != dispMando) return;
            dispMando = disp;
            Dispositivos.Asignar(disp, (Accion)pasoMando, indice);
            Sonido.Efecto("aceptar");
            pasoMando++;
            finMando = Time.unscaledTime + 0.35f;
        }
    }

    void Navegar()
    {
        var k = Keyboard.current;
        Vector2 d = Vector2.zero;
        if (k != null)
        {
            if (k.upArrowKey.isPressed || k.wKey.isPressed) d.y = 1;
            if (k.downArrowKey.isPressed || k.sKey.isPressed) d.y = -1;
            if (k.leftArrowKey.isPressed || k.aKey.isPressed) d.x = -1;
            if (k.rightArrowKey.isPressed || k.dKey.isPressed) d.x = 1;
        }
        var pad = Dispositivos.DireccionMenus();
        if (pad.x != 0) d.x = pad.x;
        if (pad.y != 0) d.y = pad.y;
        int paso = 0;
        if (d == Vector2.zero) repetir = 0f;
        else if (Time.unscaledTime >= repetir)
        {
            paso = pantalla == Pantalla.Escenarios || pantalla == Pantalla.Principal && d.x != 0 ? (int)d.x : -(int)d.y;
            repetir = Time.unscaledTime + (repetir == 0f ? 0.34f : 0.13f);
        }
        if (paso != 0) Mover(paso);
        if (Entradas.Confirmar() && tPantalla > 0.2f) Confirmar();
        else if (Entradas.Volver()) Volver();
    }

    void Mover(int paso)
    {
        if (pantalla == Pantalla.Escenarios)
        {
            int n = escenarios.Length + 1;
            selEscenario = (selEscenario + paso + n) % n;
            MarcarEscenario();
        }
        else if (filas.Count > 0)
        {
            sel = (sel + paso + filas.Count) % filas.Count;
            Marcar();
        }
        else return;
        Sonido.Efecto("mover");
    }

    void Confirmar()
    {
        Sonido.Efecto("aceptar");
        switch (pantalla)
        {
            case Pantalla.Inicio:
                destello.color = new Color(1, 1, 1, 0.7f);
                Ir(Pantalla.Principal);
                break;
            case Pantalla.Principal:
                if (sel <= 2)
                {
                    modo = sel == 0 ? Modo.Arcade : sel == 1 ? Modo.Versus : Modo.Practica;
                    etapa = 0;
                    Sonido.Voz("elige");
                    Ir(Pantalla.Personaje);
                }
                else if (sel == 3) Ir(Pantalla.Opciones);
                else Application.Quit();
                break;
            case Pantalla.Dificultad:
                dificultad = sel;
                etapa = 0;
                PrepararArcade();
                Ir(Pantalla.Versus);
                break;
            case Pantalla.Escenarios:
                if (selEscenario == escenarios.Length) { selEscenario = UnityEngine.Random.Range(0, escenarios.Length); MarcarEscenario(); }
                Ir(Pantalla.Versus);
                break;
            case Pantalla.Opciones:
                int fila = sel;
                if (fila == 0) Calidad((calidad + 2) % 3);
                else if (fila == 1) Screen.fullScreen = !Screen.fullScreen;
                else if (fila == 2) rondas = rondas == 3 ? 2 : rondas == 2 ? 1 : 3;
                else if (fila == 3) Sonido.yo.SiguientePista();
                else if (fila == 4) { Ir(Pantalla.Mando); break; }
                else if (fila == 5) { Ir(Pantalla.Controles); break; }
                else { Ir(Pantalla.Principal); break; }
                Ir(Pantalla.Opciones);
                sel = fila;
                Marcar();
                break;
            case Pantalla.Controles: Ir(Pantalla.Opciones); break;
            case Pantalla.Golpes: sel = 1; Ir(Pantalla.Pausa); break;
            case Pantalla.Pausa:
                if (sel == 0) Continuar();
                else if (sel == 1) Ir(Pantalla.Golpes);
                else if (sel == 2) { Sonido.yo.SiguientePista(); Ir(Pantalla.Pausa); sel = 2; Marcar(); }
                else if (sel == 3) Salir(Pantalla.Personaje);
                else Salir(Pantalla.Principal);
                break;
            case Pantalla.Fin: ElegirFin(); break;
        }
    }

    void Continuar()
    {
        foreach (var m in pelea.mandos) m?.Vaciar();
        pelea.pausada = false;
        Ir(Pantalla.Pelea);
    }

    void Salir(Pantalla a)
    {
        TerminarPelea();
        ActivarEscenario(escenarioActivo, false);
        Ir(a);
    }

    void ElegirFin()
    {
        string o = OpcionesFin()[sel];
        if (o == "Revancha" || o == "Continuar") EmpezarPelea();
        else if (o == "Siguiente combate" || o == "Jugar otra vez")
        {
            etapa = o == "Jugar otra vez" ? 0 : etapa + 1;
            TerminarPelea();
            PrepararArcade();
            Ir(Pantalla.Versus);
        }
        else if (o == "Elegir personaje") { etapa = 0; Salir(Pantalla.Personaje); }
        else if (o == "Elegir escenario") Salir(Pantalla.Escenarios);
        else Salir(Pantalla.Principal);
    }

    void Volver()
    {
        if (pantalla == Pantalla.Principal) Ir(Pantalla.Inicio);
        else if (pantalla == Pantalla.Opciones) Ir(Pantalla.Principal);
        else if (pantalla == Pantalla.Controles) Ir(Pantalla.Opciones);
        else if (pantalla == Pantalla.Dificultad || pantalla == Pantalla.Escenarios) Ir(Pantalla.Personaje);
        else if (pantalla == Pantalla.Golpes) { sel = 1; Ir(Pantalla.Pausa); }
        else if (pantalla == Pantalla.Pausa) Continuar();
    }

    /// <summary>Las tarjetas integradas (Intel, AMD Vega...) y las de poca memoria arrancan en calidad media o baja.</summary>
    static int CalidadSugerida()
    {
        string gpu = SystemInfo.graphicsDeviceName.ToLowerInvariant();
        bool integrada = gpu.Contains("intel") || gpu.Contains("uhd") || gpu.Contains("vega") || gpu.Contains("radeon(tm) graphics");
        if (SystemInfo.graphicsMemorySize < 1500 && !gpu.Contains("nvidia")) return integrada ? 0 : 1;
        return integrada ? 1 : 2;
    }

    void Calidad(int nivel)
    {
        calidad = nivel;
        var urp = (UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
        urp.renderScale = nivel == 0 ? 0.75f : 1f; // media y alta se ven casi igual: cambia solo la distancia de las sombras
        urp.shadowDistance = nivel == 0 ? 0f : nivel == 1 ? 28f : 40f;
        foreach (var v in FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
            if (v.profile.TryGet(out UnityEngine.Rendering.Universal.Bloom b)) b.active = nivel > 0;
    }

    // ---------------------------------------------------------------- comprobaciones automaticas
    /// <summary>Pulsa teclas simuladas en un versus y anota que respondio.</summary>
    IEnumerator Pruebas(string archivo)
    {
        var informe = new List<string>();
        Dispositivos.SinFisicos = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var teclado = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        IEnumerator Teclas(float s, params Key[] t)
        {
            InputSystem.QueueStateEvent(teclado, new KeyboardState(t));
            yield return new WaitForSeconds(s);
        }
        void Anotar(string n, bool bien) => informe.Add((bien ? "OK    " : "FALLA ") + n);

        yield return new WaitForSeconds(1f);
        yield return Teclas(0.1f, Key.Enter); yield return Teclas(0.4f);
        Anotar("Enter pasa del inicio al menu", pantalla == Pantalla.Principal);
        yield return Teclas(0.1f, Key.DownArrow); yield return Teclas(0.3f);
        Anotar("flecha abajo elige Versus", sel == 1);
        yield return Teclas(0.1f, Key.Enter); yield return Teclas(0.6f);
        Anotar("Versus abre seleccion de peleador", pantalla == Pantalla.Personaje);
        yield return Teclas(0.1f, Key.U); yield return Teclas(0.5f);
        yield return Teclas(0.1f, Key.NumpadEnter); yield return Teclas(1.4f);
        Anotar("los dos jugadores confirman", pantalla == Pantalla.Escenarios);
        int antesEscenario = selEscenario;
        if (pantalla != Pantalla.Escenarios) { informe.Add("FALLA no llego a escenarios, quedo en " + pantalla); File.WriteAllLines(archivo, informe); Application.Quit(); yield break; }
        selEscenario = escenarios.Length - 1;
        MarcarEscenario();
        yield return new WaitForSeconds(1f);
        Directory.CreateDirectory(archivo + "_fotos");
        ScreenCapture.CaptureScreenshot(Path.Combine(archivo + "_fotos", "menu_navidad.png"));
        yield return new WaitForSeconds(0.3f);
        Anotar("Navidad suena con villancicos (" + Sonido.yo.PistaActual + ")", Sonido.yo.PistaActual.Contains("Jingle") || Sonido.yo.PistaActual == "sin música");
        selEscenario = antesEscenario;
        MarcarEscenario();
        yield return Teclas(0.1f, Key.Enter); yield return Teclas(3.2f);
        Anotar("empieza la pelea", pantalla == Pantalla.Pelea && pelea != null);
        Directory.CreateDirectory(archivo + "_fotos");
        yield return new WaitForSeconds(0.2f);
        ScreenCapture.CaptureScreenshot(Path.Combine(archivo + "_fotos", "intro_erick.png"));
        yield return new WaitForSeconds(0.3f);
        yield return Teclas(0.1f, Key.Enter); yield return Teclas(3f);
        Anotar("la ronda queda en combate", pelea.fase == Pelea.Fase.Combate);

        var a = pelea.p[0];
        var b = pelea.p[1];
        float d0 = Vector3.Distance(a.pos, b.pos);
        yield return Teclas(0.5f, Key.D);
        Anotar("D acerca al jugador 1", Vector3.Distance(a.pos, b.pos) < d0 - 0.2f);
        yield return Teclas(0.3f);
        yield return Teclas(0.4f, Key.S);
        Anotar("S agacha al jugador 1", a.estado == Estado.Agachado);
        yield return Teclas(0.4f);
        yield return Teclas(0.12f, Key.Space);
        Anotar("Espacio salta", a.estado == Estado.Salto);
        yield return new WaitForSeconds(0.1f);
        Anotar("el salto corto esquiva el barrido", !a.PuedeSerGolpeado(Altura.Bajo) && a.Vuelo < 30);
        yield return Teclas(0.9f);
        yield return Teclas(0.3f, Key.W);
        Anotar("mantener W salta", a.estado == Estado.Salto);
        Anotar("mantener W da el salto largo", a.Vuelo > 30);
        yield return Teclas(0.9f);
        yield return Teclas(0.06f, Key.Q);
        Anotar("Q da paso lateral", a.estado == Estado.Paso);
        yield return Teclas(0.7f);
        yield return Teclas(1.2f, Key.A);
        yield return Teclas(0.2f);
        yield return Teclas(0.07f, Key.D);
        yield return Teclas(0.07f);
        yield return Teclas(0.3f, Key.D);
        Anotar("dos toques y mantener D corre", a.estado == Estado.Corre || a.estado == Estado.Dash);
        yield return Teclas(0.9f);
        var fotos = archivo + "_fotos";
        Directory.CreateDirectory(fotos);
        foreach (var (nombre, teclas, espera) in new[]
        {
            ("guardia", new Key[0], 0.5f), ("jab", new[] { Key.U }, 0.17f), ("recto", new[] { Key.I }, 0.22f), ("patada", new[] { Key.J }, 0.26f),
            ("alta", new[] { Key.K }, 0.31f), ("agachado", new[] { Key.S }, 0.4f), ("salto", new[] { Key.Space }, 0.33f), ("barrido", new[] { Key.S, Key.K }, 0.31f),
        })
        {
            yield return Teclas(1.1f);
            if (Vector3.Distance(a.pos, b.pos) < 1.8f) yield return Teclas(0.4f, Key.A);
            yield return Teclas(0.8f);
            InputSystem.QueueStateEvent(teclado, new KeyboardState(teclas));
            yield return new WaitForSeconds(espera);
            ScreenCapture.CaptureScreenshot(Path.Combine(fotos, nombre + ".png"));
            yield return null;
            yield return null;
        }
        // vistas para revisar el entorno: de costado, de frente y con otra camara
        pelea.pausada = true;
        var centro = escenarios[escenarioActivo].centro;
        foreach (var (nombre, desde, hacia) in new[]
        {
            ("vista_lado", new Vector3(5.5f, 1.8f, 1f), new Vector3(-6f, 1.2f, -2f)),
            ("vista_otro_lado", new Vector3(-5.5f, 1.8f, 1f), new Vector3(6f, 1.2f, -2f)),
            ("vista_cara", a.pos - centro + a.transform.forward * 1.0f + Vector3.up * 1.62f, a.pos - centro + Vector3.up * 1.56f),
        })
        {
            cam.transform.position = centro + desde;
            cam.transform.rotation = Quaternion.LookRotation(hacia - desde);
            cam.fieldOfView = 45f;
            ScreenCapture.CaptureScreenshot(Path.Combine(fotos, nombre + ".png"));
            yield return null;
            yield return null;
        }
        pelea.pausada = false;
        yield return Teclas(1.2f);
        yield return Teclas(0.06f, Key.U);
        Anotar("U lanza un jab", a.estado == Estado.Ataque);
        yield return Teclas(0.8f);
        yield return Teclas(0.06f, Key.Numpad4);
        Anotar("numpad 4 hace atacar al jugador 2", b.estado == Estado.Ataque);
        yield return Teclas(0.8f);
        float vidaB = b.vida;
        for (int i = 0; i < 14 && b.vida >= vidaB; i++)
        {
            if (Vector3.Distance(a.pos, b.pos) > 1.1f) yield return Teclas(0.2f, Key.D);
            yield return Teclas(0.06f, Key.J);
            yield return Teclas(0.7f);
        }
        Anotar("una patada quita vida", b.vida < vidaB);
        yield return Teclas(0.8f);
        yield return Teclas(0.1f, Key.Escape); yield return Teclas(0.5f);
        Anotar("Esc pausa", pantalla == Pantalla.Pausa);
        yield return Teclas(0.1f, Key.Escape); yield return Teclas(0.5f);
        Anotar("Esc continua", pantalla == Pantalla.Pelea);

        yield return ProbarCombos(archivo + "_fotos", Anotar);

        // un combate entero entre bots para ver que termina
        TerminarPelea();
        modo = Modo.Demostracion;
        rondas = 2;
        Time.timeScale = 4f;
        EmpezarPelea();
        float limite = Time.realtimeSinceStartup + 150f;
        int especiales = 0;
        var antes = new Estado[2];
        while (pantalla != Pantalla.Fin && Time.realtimeSinceStartup < limite)
        {
            for (int i = 0; i < 2; i++)
            {
                if (pelea.p[i].estado == Estado.Especial && antes[i] != Estado.Especial) especiales++;
                antes[i] = pelea.p[i].estado;
            }
            yield return null;
        }
        Anotar($"combate de bots termina (marcador {pelea.marcador[0]}-{pelea.marcador[1]}, especiales {especiales})", pantalla == Pantalla.Fin);

        // arcade completo: se vence al rival a la fuerza en cada combate
        Salir(Pantalla.Principal);
        modo = Modo.Arcade;
        rondas = 1;
        etapa = 0;
        elegido[0] = 0;
        AsignarMandos();
        PrepararArcade();
        Ir(Pantalla.Versus);
        var rivales = new List<string>();
        for (int combate = 0; combate < 3; combate++)
        {
            limite = Time.realtimeSinceStartup + 40f;
            while ((pelea == null || pantalla != Pantalla.Pelea || pelea.fase != Pelea.Fase.Combate) && Time.realtimeSinceStartup < limite) yield return null;
            rivales.Add(pelea.p[1].nombre);
            pelea.p[1].vida = 0;
            while (pantalla != Pantalla.Fin && Time.realtimeSinceStartup < limite) yield return null;
            sel = 0;
            if (combate < 2) ElegirFin();
        }
        Anotar("arcade: tres combates (" + string.Join(", ", rivales) + ") y campeon", pantalla == Pantalla.Fin && etapa == 2 && OpcionesFin()[0] == "Jugar otra vez");

        Salir(Pantalla.Principal);
        modo = Modo.Practica;
        elegido[1] = 1;
        AsignarMandos();
        EmpezarPelea();
        yield return new WaitForSeconds(30f);
        Anotar("practica: no gasta reloj ni termina", pelea.reloj >= 59.9f && pantalla == Pantalla.Pelea);
        Time.timeScale = 1f;
        yield return FotografiarMenus(archivo + "_fotos");
        // un mando virtual: debe moverse con la cruceta y pegar con los botones
        TerminarPelea();
        var mandoPrueba = InputSystem.AddDevice<Gamepad>();
        yield return new WaitForSeconds(0.3f);
        modo = Modo.Versus;
        rondas = 2;
        elegido[0] = 0;
        elegido[1] = 1;
        AsignarMandos();
        Anotar("el mando virtual se detecta (" + Dispositivos.Lista().Count + " dispositivo)", Dispositivos.Lista().Contains(mandoPrueba));
        EmpezarPelea();
        limite = Time.realtimeSinceStartup + 20f;
        while (pelea.fase != Pelea.Fase.Combate && Time.realtimeSinceStartup < limite)
        {
            if (pelea.fase == Pelea.Fase.Presentacion) InputSystem.QueueStateEvent(teclado, new KeyboardState(Key.Enter));
            yield return null;
        }
        InputSystem.QueueStateEvent(teclado, new KeyboardState());
        var pa = pelea.p[0];
        var pb = pelea.p[1];
        float lejos = Vector3.Distance(pa.pos, pb.pos);
        InputSystem.QueueStateEvent(mandoPrueba, new GamepadState(GamepadButton.DpadLeft));
        yield return new WaitForSeconds(0.5f);
        Anotar("la cruceta mueve al jugador con mando", Vector3.Distance(pa.pos, pb.pos) < lejos - 0.2f);
        InputSystem.QueueStateEvent(mandoPrueba, new GamepadState());
        yield return new WaitForSeconds(0.3f);
        InputSystem.QueueStateEvent(mandoPrueba, new GamepadState(GamepadButton.West));
        yield return new WaitForSeconds(0.08f);
        Anotar("el boton X da un jab", pb.estado == Estado.Ataque);
        InputSystem.QueueStateEvent(mandoPrueba, new GamepadState());
        yield return new WaitForSeconds(0.9f);
        InputSystem.QueueStateEvent(mandoPrueba, new GamepadState(GamepadButton.South));
        yield return new WaitForSeconds(0.08f);
        Anotar("el boton A da una patada", pb.estado == Estado.Ataque && pb.golpe == Golpe.Patada);
        InputSystem.QueueStateEvent(mandoPrueba, new GamepadState());
        yield return new WaitForSeconds(0.9f);
        InputSystem.QueueStateEvent(mandoPrueba, new GamepadState(GamepadButton.DpadUp));
        yield return new WaitForSeconds(0.35f);
        Anotar("arriba en el mando salta", pb.estado == Estado.Salto);
        InputSystem.QueueStateEvent(mandoPrueba, new GamepadState());
        yield return new WaitForSeconds(0.9f);
        // combo de German apretado de corrido en el mando: X X Y
        foreach (var boton in new[] { GamepadButton.West, GamepadButton.West, GamepadButton.North })
        {
            InputSystem.QueueStateEvent(mandoPrueba, new GamepadState(boton));
            yield return new WaitForSeconds(0.05f);
            InputSystem.QueueStateEvent(mandoPrueba, new GamepadState());
            yield return new WaitForSeconds(0.05f);
        }
        float tope = Time.realtimeSinceStartup + 2f;
        while (pb.Completado == null && Time.realtimeSinceStartup < tope) yield return null;
        Anotar("en el mando X X Y rapido hace el combo", pb.Completado != null && pb.golpe == Golpe.Recto);
        yield return new WaitForSeconds(0.9f);
        InputSystem.RemoveDevice(mandoPrueba);
        pelea.pausada = true;
        Ir(Pantalla.Golpes);
        yield return new WaitForSecondsRealtime(0.6f);
        ScreenCapture.CaptureScreenshot(Path.Combine(archivo + "_fotos", "lista_golpes.png"));
        yield return new WaitForSecondsRealtime(0.6f);
        pelea.pausada = false;
        Ir(Pantalla.Pelea);

        // Guido contra Erick: presentacion, pelea y festejo
        Salir(Pantalla.Principal);
        ActivarEscenario(2, false);
        modo = Modo.Demostracion;
        rondas = 1;
        elegido[0] = 2;
        elegido[1] = 0;
        EmpezarPelea();
        yield return new WaitForSeconds(0.9f);
        ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "guido_intro.png"));
        yield return new WaitForSeconds(5.5f);
        ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "guido_pelea.png"));
        yield return new WaitForSeconds(4f);
        ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "guido_pelea2.png"));
        pelea.p[1].vida = 0;
        limite = Time.realtimeSinceStartup + 25f;
        while (pelea.fase != Pelea.Fase.Celebra && Time.realtimeSinceStartup < limite) yield return null;
        yield return new WaitForSeconds(1.2f);
        ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "guido_gana.png"));
        yield return new WaitForSeconds(0.3f);
        Anotar("Guido pelea y gana (" + pelea.p[0].nombre + ")", pelea.ganador == 0 && pelea.p[0].nombre == "Ing. Guido Pérez");

        // Don Ramon contra Erick: presentacion, pelea y festejo
        Salir(Pantalla.Principal);
        ActivarEscenario(2, false);
        modo = Modo.Demostracion;
        rondas = 1;
        elegido[0] = 3;
        elegido[1] = 0;
        EmpezarPelea();
        yield return new WaitForSeconds(0.9f);
        ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "donramon_intro.png"));
        yield return new WaitForSeconds(5.5f);
        ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "donramon_pelea.png"));
        yield return new WaitForSeconds(4f);
        ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "donramon_pelea2.png"));
        pelea.p[1].vida = 0;
        limite = Time.realtimeSinceStartup + 25f;
        while (pelea.fase != Pelea.Fase.Celebra && Time.realtimeSinceStartup < limite) yield return null;
        yield return new WaitForSeconds(1.2f);
        ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "donramon_gana.png"));
        yield return new WaitForSeconds(0.3f);
        Anotar("Don Ramón pelea y gana (" + pelea.p[0].nombre + ")", pelea.ganador == 0 && pelea.p[0].nombre == "Don Ramón");

        // cada escenario: foto abierta y cuadros por segundo dentro del editor
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        for (int e = 0; e < escenarios.Length; e++)
        {
            Salir(Pantalla.Principal);
            ActivarEscenario(e, false);
            modo = Modo.Demostracion;
            rondas = 3;
            elegido[0] = 0;
            elegido[1] = 1;
            EmpezarPelea();
            yield return new WaitForSeconds(2.9f);
            ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "intro_" + e + ".png"));
            yield return new WaitForSeconds(5f);
            int n = 0;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f) { n++; yield return null; }
            informe.Add($"DATO  {escenarios[e].id}: {n / (Time.realtimeSinceStartup - t0):F0} FPS en el editor ({Screen.width}x{Screen.height})");
            ScreenCapture.CaptureScreenshot(Path.Combine(fotos, "pelea_" + e + ".png"));
            yield return null;
            yield return null;
        }
        File.WriteAllLines(archivo, informe);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#endif
        Application.Quit();
    }

    /// <summary>Graba un recorrido por las pantallas y un combate entre bots, y mide FPS.</summary>
    IEnumerator Demo(string carpeta)
    {
        Entradas.bloqueadas = true;
        Directory.CreateDirectory(Path.Combine(carpeta, "cuadros"));
        QualitySettings.vSyncCount = 0;
        var informe = new List<string> { $"gpu={SystemInfo.graphicsDeviceName} res={Screen.width}x{Screen.height}" };

        // medicion de FPS con dos peleadores, sin grabar
        modo = Modo.Demostracion;
        rondas = 3;
        for (int e = 0; e < escenarios.Length; e++)
        {
            ActivarEscenario(e, false);
            elegido[0] = 0;
            elegido[1] = 1;
            EmpezarPelea();
            yield return new WaitForSeconds(7.5f);
            int n0 = 0;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 6f) { n0++; yield return null; }
            informe.Add($"pelea {escenarios[e].id} fps={n0 / (Time.realtimeSinceStartup - t0):F1}");
            ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, "pelea_" + escenarios[e].id + ".png"));
            yield return null;
            yield return null;
            TerminarPelea();
        }
        File.WriteAllLines(Path.Combine(carpeta, "fps.txt"), informe);

        Time.captureFramerate = 30;
        int cuadro = 0;
        IEnumerator Grabar(float s, Func<bool> hasta = null)
        {
            for (int i = 0; i < s * 30; i++)
            {
                yield return new WaitForEndOfFrame();
                var t = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(carpeta, "cuadros", $"{cuadro++:D5}.jpg"), t.EncodeToJPG(90));
                Destroy(t);
                if (hasta != null && hasta()) break;
            }
        }
        ActivarEscenario(0, false);
        Ir(Pantalla.Principal);
        yield return Grabar(2.5f);
        modo = Modo.Versus;
        elegido[0] = 0;
        elegido[1] = 1;
        Ir(Pantalla.Personaje);
        yield return Grabar(2.5f);
        Elegir(0);
        Elegir(1);
        yield return Grabar(1.6f);
        selEscenario = 1;
        Ir(Pantalla.Escenarios);
        yield return Grabar(2.5f);
        Ir(Pantalla.Versus);
        yield return Grabar(2.2f);
        modo = Modo.Demostracion;
        rondas = 1;
        EmpezarPelea();
        yield return Grabar(6f);
        pelea.p[0].barra = 100;
        yield return Grabar(80f, () => pantalla == Pantalla.Fin);
        yield return Grabar(2.5f);
        Application.Quit();
    }
}
