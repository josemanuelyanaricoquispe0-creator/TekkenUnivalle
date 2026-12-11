using System.Collections.Generic;
using UnityEngine;

public enum Modo { Arcade, Versus, Practica, Demostracion }

/// <summary>El combate: rondas, golpes, camara, efectos y super ataque.</summary>
public class Pelea : MonoBehaviour
{
    public enum Fase { Presentacion, Preparado, Combate, Ko, Celebra, Terminada }

    public Peleador[] p = new Peleador[2];
    public Mandos[] mandos = new Mandos[2];
    public Bot[] bots = new Bot[2];
    public Camera camara;
    public Material chispaMat;
    public Hud hud;
    public Modo modo;
    public Vector3 centro;
    public float radio = 6.2f;
    public int paraGanar = 3;
    public Fase fase;
    public int ronda = 1;
    public float reloj = 60f;
    public int[] marcador = new int[2];
    public int ganador = -1;
    public bool pausada;
    public System.Action alTerminar;

    float tFase, acumulado, temblor, parada, lento = 1f;
    bool ganadorSonado, perfecto;
    Peleador especial;
    bool especialConecta;
    int golpesEspecial;
    Vector3 camPos, camMira, lado = Vector3.forward;
    readonly List<Chispa> chispas = new List<Chispa>();
    readonly Light[] furia = new Light[2];
    Light luzFrente, luzContra;

    class Chispa
    {
        public Transform t;
        public Vector3 v;
        public float vida, total, tam;
    }

    public Vector3 FondoCamara => -lado;

    public void Empezar()
    {
        camPos = camara.transform.position;
        luzFrente = Luz("luz_frente", new Color(1f, 0.92f, 0.84f), 7f, 9f);
        luzContra = Luz("luz_contra", new Color(0.55f, 0.7f, 1f), 9f, 8f);
        for (int i = 0; i < 2; i++) furia[i] = Luz("furia" + i, new Color(1f, 0.15f, 0.1f), 0f, 3.5f);
        marcador[0] = marcador[1] = 0;
        ronda = 1;
        p[0].barra = p[1].barra = 0;
        ColocarEnSalida();
        Cambiar(Fase.Presentacion);
        p[0].Poner(Estado.Intro);
        p[1].Poner(Estado.Intro);
        Sonido.Voz(p[0].id);
    }

    Light Luz(string n, Color c, float fuerza, float rango)
    {
        var l = new GameObject(n).AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.type = LightType.Point;
        l.color = c;
        l.intensity = fuerza;
        l.range = rango;
        return l;
    }

    void ColocarEnSalida()
    {
        // la camara mira hacia -Z, asi que +X queda a la izquierda de la pantalla
        p[0].Reiniciar(centro + new Vector3(1.4f, 0, 0), Vector3.left);
        p[1].Reiniciar(centro + new Vector3(-1.4f, 0, 0), Vector3.right);
        lado = Vector3.forward;
        reloj = 60f;
        especial = null;
    }

    void Cambiar(Fase f)
    {
        fase = f;
        tFase = 0;
    }

    void Update()
    {
        if (pausada) return;
        for (int i = 0; i < 2; i++) mandos[i]?.Muestrear();
        tFase += Time.deltaTime;

        switch (fase)
        {
            case Fase.Presentacion:
                bool saltar = Entradas.Confirmar();
                if (tFase > 2.1f && tFase - Time.deltaTime <= 2.1f) Sonido.Voz(p[1].id);
                if (tFase > 4.2f || (saltar && tFase > 0.4f)) Preparar();
                break;
            case Fase.Preparado:
                if (tFase > 1.5f && tFase - Time.deltaTime <= 1.5f)
                {
                    Sonido.Voz("pelea");
                    hud.Grande("¡PELEA!", 0.8f);
                }
                if (tFase > 1.9f)
                {
                    foreach (var m in mandos) m?.Vaciar();
                    Cambiar(Fase.Combate);
                }
                break;
            case Fase.Combate:
                if (especial == null && modo != Modo.Practica) reloj -= Time.deltaTime;
                break;
            case Fase.Ko:
                lento = tFase < 1.4f ? 0.28f : 1f;
                if (tFase > 1.7f && !ganadorSonado)
                {
                    ganadorSonado = true;
                    if (perfecto) { hud.Grande("PERFECTO", 1.4f); Sonido.Voz("perfecto"); }
                }
                if (tFase > 3.0f) Celebrar();
                break;
            case Fase.Celebra:
                if (tFase > 3.2f) Siguiente();
                break;
        }

        // simulacion a 60 cuadros fijos
        if (parada > 0) parada -= Time.deltaTime;
        else acumulado += Time.deltaTime * lento;
        int tope = 0;
        while (acumulado >= 1f / 60f && tope++ < 5)
        {
            acumulado -= 1f / 60f;
            Paso();
        }
        foreach (var f in p) f.Colocar();
        Chispas();
        for (int i = 0; i < 2; i++)
        {
            furia[i].intensity = p[i].Furia && fase == Fase.Combate ? 5f + Mathf.Sin(Time.time * 9f) * 2f : 0f;
            furia[i].transform.position = p[i].pos + Vector3.up * 1.1f;
        }
    }

    void LateUpdate()
    {
        if (!pausada) Camara();
    }

    void Paso()
    {
        var o = new Orden[2];
        if (fase == Fase.Combate)
        {
            bool derecha0 = camara.WorldToViewportPoint(p[1].pos).x > camara.WorldToViewportPoint(p[0].pos).x;
            for (int i = 0; i < 2; i++)
            {
                if (bots[i] != null) o[i] = bots[i].Pensar(p[i], p[1 - i]);
                else if (mandos[i] != null) o[i] = mandos[i].Tomar(i == 0 ? derecha0 : !derecha0);
            }
        }
        p[0].Cuadro(o[0]);
        p[1].Cuadro(o[1]);
        Separar();
        Alinear();

        if (fase != Fase.Combate) return;
        if (modo == Modo.Practica)
        {
            foreach (var f in p)
            {
                if (f.Neutral && f.vida < Peleador.VidaMaxima) f.vida = Mathf.Min(Peleador.VidaMaxima, f.vida + 1);
                if (f.vida <= 0) f.vida = 1;
            }
            p[0].barra = 100;
            return;
        }
        if (p[0].vida <= 0 || p[1].vida <= 0) Noquear();
        else if (reloj <= 0) Tiempo();
    }

    void Separar()
    {
        if (p[0].estado == Estado.Victima || p[1].estado == Estado.Victima) return;
        if (p[0].estado == Estado.Agarrado || p[1].estado == Estado.Agarrado) return; // el agarre fija su distancia
        var d = p[1].pos - p[0].pos;
        d.y = 0;
        float min = 0.95f;
        if (p[0].estado == Estado.Tendido || p[1].estado == Estado.Tendido) min = 0.4f;
        if (d.magnitude < min)
        {
            var n = d.sqrMagnitude < 1e-4f ? Vector3.left : d.normalized;
            var empuje = n * (min - d.magnitude) * 0.5f;
            p[0].pos -= empuje;
            p[1].pos += empuje;
        }
    }

    /// <summary>Gira despacio a los dos para que el edificio quede siempre al fondo.</summary>
    void Alinear()
    {
        if (especial != null) return;
        var eje = p[0].pos - p[1].pos;
        eje.y = 0;
        float angulo = Vector3.SignedAngle(Vector3.right, eje, Vector3.up);
        if (angulo > 90) angulo -= 180;
        if (angulo < -90) angulo += 180;
        float sobra = Mathf.Abs(angulo) - 28f;
        if (sobra <= 0) return;
        var giro = Quaternion.Euler(0, -Mathf.Sign(angulo) * Mathf.Min(sobra, 0.7f), 0);
        var medio = (p[0].pos + p[1].pos) * 0.5f;
        foreach (var f in p)
        {
            f.pos = medio + giro * (f.pos - medio);
            f.mira = giro * f.mira;
        }
    }

    // ---------------------------------------------------------------- golpes
    /// <summary>Devuelve true cuando el golpe ya toco (conecte o lo cubran).</summary>
    public bool Resolver(Peleador a, Golpe g)
    {
        if (fase != Fase.Combate) return false;
        var b = a.rival;
        var d = b.pos - a.pos;
        d.y = 0;
        float frente = Vector3.Dot(d, a.mira);
        float costado = Vector3.Cross(a.mira, d).magnitude;
        if (frente <= 0 || frente > g.alcance || costado > 0.48f) return false;
        if (!b.PuedeSerGolpeado(g.altura)) return false;

        var punto = (a.pos + b.pos) * 0.5f + Vector3.up * (g.altura == Altura.Alto ? 1.5f : g.altura == Altura.Medio ? 1.1f : 0.35f);
        punto = Vector3.Lerp(punto, b.pos + Vector3.up * punto.y, 0.4f);

        if (g.altura == Altura.Agarre)
        {
            if (b.estado == Estado.Golpeado || b.estado == Estado.Aire) return false;
            a.Agarrar(b);
            hud.Aviso(a.lado, a.Agarre.nombre.ToUpper());
            Sonido.Efecto("golpe_suave");
            return true;
        }
        if (b.IntentaCubrir(g.altura))
        {
            b.mira = -a.mira;
            b.CubrirGolpe(g);
            Chispazo(punto, new Color(0.5f, 0.75f, 1f), 8, 0.6f);
            Sonido.Efecto("bloqueo");
            parada = 0.045f;
            return true;
        }

        float dano = g.dano;
        if (b.estado == Estado.Ataque && b.golpe != null && b.t <= b.golpe.inicio) { dano *= 1.25f; hud.Aviso(a.lado, "CONTRA"); }
        if (b.estado == Estado.Aire) dano *= 0.6f;
        if (a.Furia) dano *= 1.15f;
        int total = Mathf.Max(1, Mathf.RoundToInt(dano));
        a.barra = Mathf.Min(100, a.barra + total * 0.55f);
        a.combo++;
        a.danoCombo += total;
        hud.Combo(a.lado, a.combo, a.danoCombo);
        b.Encajar(g, total);
        if (a.PuedeSeguir) b.Retener();
        var logrado = a.Completado;
        if (logrado != null) hud.Aviso(a.lado, logrado.nombre.ToUpper());
        Impacto(punto, g.fuerte);
        return true;
    }

    /// <summary>Golpe dentro de un agarre.</summary>
    public void Golpe3D(Peleador a, string hueso)
    {
        hud.Combo(a.lado, a.combo, a.danoCombo);
        Impacto(a.rival.cuerpo.Punto(hueso), true);
    }

    public void Soltado(Peleador quien)
    {
        hud.Aviso(quien.lado, "¡TE SOLTASTE!");
        Sonido.Efecto("bloqueo");
    }

    public void Impacto(Vector3 punto, bool fuerte)
    {
        Chispazo(punto, fuerte ? new Color(1f, 0.45f, 0.1f) : new Color(1f, 0.85f, 0.4f), fuerte ? 26 : 12, fuerte ? 1.3f : 0.8f);
        Sonido.Efecto(fuerte ? "golpe_fuerte" : "golpe_suave", 1f);
        parada = fuerte ? 0.13f : 0.065f;
        Publico.emocion = Mathf.Min(1f, Publico.emocion + (fuerte ? 0.55f : 0.2f));
        if (fuerte) Sonido.Efecto("ovacion", 0.35f);
        temblor = Mathf.Max(temblor, fuerte ? 0.14f : 0.05f);
    }

    public void Silbido() => Sonido.Efecto("aire", 0.5f);

    public void Polvo(Vector3 en)
    {
        Chispazo(en + Vector3.up * 0.1f, new Color(0.45f, 0.4f, 0.36f), 10, 0.7f);
        Sonido.Efecto("golpe_suave", 0.5f);
        temblor = Mathf.Max(temblor, 0.05f);
    }

    void Chispazo(Vector3 en, Color c, int n, float fuerza)
    {
        for (int i = 0; i <= n; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(q.GetComponent<Collider>());
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = chispaMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bloque = new MaterialPropertyBlock();
            bloque.SetColor("_BaseColor", i == 0 ? Color.white * 5f : c * 3.5f);
            r.SetPropertyBlock(bloque);
            q.transform.position = en;
            var v = Random.onUnitSphere * Random.Range(1.5f, 5f) * fuerza;
            float vida = i == 0 ? 0.09f : Random.Range(0.14f, 0.34f);
            chispas.Add(new Chispa { t = q.transform, v = i == 0 ? Vector3.zero : v, vida = vida, total = vida, tam = i == 0 ? 0.26f * fuerza : 0.035f });
        }
    }

    public void LimpiarChispas()
    {
        foreach (var c in chispas) if (c.t != null) DestroyImmediate(c.t.gameObject);
        chispas.Clear();
    }

    void Chispas()
    {
        for (int i = chispas.Count - 1; i >= 0; i--)
        {
            var c = chispas[i];
            c.vida -= Time.deltaTime;
            if (c.vida <= 0) { Destroy(c.t.gameObject); chispas.RemoveAt(i); continue; }
            c.v += Vector3.down * 7f * Time.deltaTime;
            c.t.position += c.v * Time.deltaTime;
            float s = c.vida / c.total;
            if (c.v.sqrMagnitude > 0.5f)
            {
                c.t.rotation = Quaternion.LookRotation(c.v);
                c.t.localScale = new Vector3(c.tam * s, c.tam * s, c.tam * 6f * s);
            }
            else c.t.localScale = Vector3.one * c.tam * s;
        }
    }

    // ---------------------------------------------------------------- super ataque
    public void EmpezarEspecial(Peleador a)
    {
        especial = a;
        especialConecta = false;
        golpesEspecial = 0;
        a.Poner(Estado.Especial);
        a.mira = (a.rival.pos - a.pos).normalized;
        Sonido.Voz("super");
        Sonido.Efecto("carga");
        hud.Aviso(a.lado, "¡ATAQUE ESPECIAL!");
    }

    static readonly int[] Impactos = { 48, 60, 72, 86, 104 };

    public void CuadroEspecial(Peleador a)
    {
        var b = a.rival;
        if (!especialConecta)
        {
            if (a.t > 26 && a.t <= 46)
            {
                var d = b.pos - a.pos;
                d.y = 0;
                if (d.magnitude > 0.85f) a.pos += a.mira * 0.17f;
                d = b.pos - a.pos;
                if (Vector3.Dot(d, a.mira) > 0 && d.magnitude < 1.15f && Vector3.Cross(a.mira, d).magnitude < 0.6f && b.PuedeSerGolpeado(Altura.Medio))
                {
                    if (b.IntentaCubrir(Altura.Medio))
                    {
                        b.CubrirGolpe(Golpe.Alta);
                        Sonido.Efecto("bloqueo");
                        a.Poner(Estado.Golpeado, 40);
                        especial = null;
                    }
                    else
                    {
                        especialConecta = true;
                        b.Poner(Estado.Victima);
                        b.mira = -a.mira;
                        a.t = 46;
                    }
                }
            }
            else if (a.t > 70) { a.Poner(Estado.Libre); especial = null; }
            return;
        }
        if (golpesEspecial < Impactos.Length && a.t >= Impactos[golpesEspecial])
        {
            bool ultimo = golpesEspecial == Impactos.Length - 1;
            int dano = ultimo ? 23 : 8;
            b.Recibir(dano, false);
            a.combo = golpesEspecial + 1;
            a.danoCombo = golpesEspecial * 8 + dano;
            hud.Combo(a.lado, a.combo, a.danoCombo);
            Impacto(b.cuerpo.Punto(golpesEspecial % 2 == 0 ? "Head" : "Spine01"), true);
            if (ultimo)
            {
                Sonido.Efecto("estallido");
                b.Lanzar(4.8f, 3.4f);
                temblor = 0.3f;
            }
            golpesEspecial++;
        }
        if (a.t > 134) { a.Poner(Estado.Libre); a.CerrarCombo(); especial = null; }
    }

    public Pose PoseEspecial(Peleador a)
    {
        if (a.t < 26) return Pose.Agachado;
        if (!especialConecta) return a.t < 46 ? Pose.Gancho : Pose.Guardia;
        if (a.t < 54) return Pose.Jab;
        if (a.t < 66) return Pose.Recto;
        if (a.t < 78) return Pose.Patada;
        if (a.t < 94) return a.indice == 0 ? Pose.Alta : Pose.Gancho;
        if (a.t < 102) return Pose.GanchoCarga;
        if (a.t < 120) return a.indice == 0 ? Pose.Rodillazo : Pose.Uppercut;
        return Pose.Guardia;
    }

    // ---------------------------------------------------------------- rondas
    void Preparar()
    {
        if (p[0].estado == Estado.Intro) { p[0].Poner(Estado.Libre); p[1].Poner(Estado.Libre); }
        ColocarEnSalida();
        Cambiar(Fase.Preparado);
        bool ultima = marcador[0] == paraGanar - 1 && marcador[1] == paraGanar - 1;
        if (modo == Modo.Practica) { hud.Grande("PRÁCTICA", 1.2f); return; }
        hud.Grande(ultima ? "RONDA FINAL" : "RONDA " + ronda, 1.3f);
        Sonido.Voz(ultima ? "final" : "ronda" + Mathf.Min(ronda, 4));
    }

    void Noquear()
    {
        int g = p[0].vida <= 0 && p[1].vida <= 0 ? -1 : p[0].vida > 0 ? 0 : 1;
        perfecto = g >= 0 && p[g].vida >= Peleador.VidaMaxima;
        ganadorSonado = false;
        foreach (var f in p)
            if (f.vida <= 0 && f.estado != Estado.Aire) f.Lanzar(3.4f, 2.2f);
        Anotar(g);
        hud.Grande("K.O.", 1.6f);
        Sonido.Voz("ko");
        Sonido.Efecto("ovacion", 0.9f);
        Publico.emocion = 1f;
        Sonido.Efecto("estallido");
        temblor = 0.28f;
        Cambiar(Fase.Ko);
    }

    void Tiempo()
    {
        int g = Mathf.Approximately(p[0].vida, p[1].vida) ? -1 : p[0].vida > p[1].vida ? 0 : 1;
        perfecto = false;
        ganadorSonado = true;
        Anotar(g);
        hud.Grande(g < 0 ? "EMPATE" : "TIEMPO", 1.6f);
        Sonido.Voz(g < 0 ? "empate" : "tiempo");
        Cambiar(Fase.Ko);
    }

    void Anotar(int g)
    {
        ganador = g;
        especial = null;
        if (g >= 0) marcador[g]++;
    }

    void Celebrar()
    {
        lento = 1f;
        Cambiar(Fase.Celebra);
        if (ganador < 0) return;
        var w = p[ganador];
        w.pos.y = centro.y;
        w.Poner(Estado.Gana);
        var perdedor = p[1 - ganador];
        if (perdedor.vida <= 0) perdedor.Poner(Estado.Pierde);
        w.mira = (camPos - w.pos).normalized;
        Sonido.Voz("gana_" + w.id);
        hud.Grande("GANA " + w.nombre.ToUpperInvariant(), 2.6f, -330f);
    }

    void Siguiente()
    {
        if (marcador[0] >= paraGanar || marcador[1] >= paraGanar)
        {
            ganador = marcador[0] > marcador[1] ? 0 : 1;
            Cambiar(Fase.Terminada);
            alTerminar?.Invoke();
            return;
        }
        ronda++;
        Preparar();
    }

    // ---------------------------------------------------------------- camara
    void Camara()
    {
        float dt = Time.deltaTime;
        Vector3 pos, mira;
        float fov = 40f, suave = 9f;
        var medio = (p[0].pos + p[1].pos) * 0.5f;

        if (fase == Fase.Presentacion)
        {
            var f = tFase < 2.1f ? p[0] : p[1];
            float k = (tFase % 2.1f) / 2.1f;
            var frente = f.transform.forward;
            var costado = f.transform.right * (f.lado == 0 ? 1 : -1);
            pos = f.pos + frente * Mathf.Lerp(1.6f, 2.6f, k) + costado * Mathf.Lerp(1.3f, 0.2f, k) + Vector3.up * Mathf.Lerp(0.5f, 1.55f, k);
            mira = f.pos + Vector3.up * Mathf.Lerp(1.0f, 1.45f, k);
            suave = 100f;
        }
        else if (fase == Fase.Celebra || fase == Fase.Terminada)
        {
            var w = ganador >= 0 ? p[ganador] : p[0];
            float k = Mathf.Min(1f, tFase / 3f);
            pos = w.pos + w.transform.forward * Mathf.Lerp(3.2f, 2.1f, k) + w.transform.right * Mathf.Lerp(1.2f, -0.5f, k) + Vector3.up * 1.05f;
            mira = w.pos + Vector3.up * 1.3f;
            suave = 5f;
        }
        else
        {
            var eje = p[1].pos - p[0].pos;
            eje.y = 0;
            var s = eje.sqrMagnitude < 0.01f ? lado : Vector3.Cross(eje.normalized, Vector3.up);
            if (s.z < 0) s = -s;
            // la camara no se aleja mas de 40 grados de la vista que muestra el edificio
            float desvio = Vector3.SignedAngle(Vector3.forward, s, Vector3.up);
            s = Quaternion.Euler(0, Mathf.Clamp(desvio, -40f, 40f), 0) * Vector3.forward;
            lado = Vector3.Slerp(lado, s, 1f - Mathf.Exp(-5f * dt)).normalized;
            float sep = eje.magnitude;
            float dist = Mathf.Clamp(2.5f + sep * 0.95f, 3.5f, 8.5f);
            pos = medio + lado * dist + Vector3.up * 1.35f;
            mira = medio + Vector3.up * 1.02f;
            if (especial != null)
            {
                var a = especial;
                float ang = (a.t - 26) * 0.9f;
                if (!especialConecta && a.t <= 26)
                {
                    pos = a.pos + Quaternion.Euler(0, 30 - a.t * 2.4f, 0) * a.transform.forward * 1.9f + Vector3.up * 1.4f;
                    mira = a.pos + Vector3.up * 1.4f;
                    suave = 14f;
                }
                else if (especialConecta)
                {
                    var c = (a.pos + a.rival.pos) * 0.5f;
                    pos = c + Quaternion.Euler(0, ang - 35, 0) * lado * 2.9f + Vector3.up * (0.7f + (a.t % 28) * 0.025f);
                    mira = c + Vector3.up * 1.1f;
                    fov = 38f;
                    suave = 12f;
                }
            }
            if (fase == Fase.Ko && tFase < 1.4f)
            {
                var caido = p[0].vida <= 0 ? p[0] : p[1];
                pos = Vector3.Lerp(pos, caido.pos + lado * 2.6f + Vector3.up * 0.8f, 0.7f);
                mira = Vector3.Lerp(mira, caido.pos + Vector3.up * 0.8f, 0.7f);
            }
        }
        camPos = Vector3.Lerp(camPos, pos, 1f - Mathf.Exp(-suave * dt));
        camMira = Vector3.Lerp(camMira == default ? mira : camMira, mira, 1f - Mathf.Exp(-suave * dt));
        temblor = Mathf.MoveTowards(temblor, 0, dt * 0.6f);
        camara.transform.position = camPos + Random.insideUnitSphere * temblor;
        camara.transform.rotation = Quaternion.LookRotation(camMira - camPos, Vector3.up);
        camara.fieldOfView = Mathf.Min(75f, fov * Mathf.Max(1f, (16f / 9f) / camara.aspect));

        var hacia = (camPos - medio).normalized;
        luzFrente.transform.position = medio + hacia * 2.6f + Vector3.up * 2.4f;
        luzContra.transform.position = medio - hacia * 2.2f + Vector3.up * 2.6f;
    }

    public void Limpiar()
    {
        foreach (var c in chispas) if (c.t != null) Destroy(c.t.gameObject);
        chispas.Clear();
        Destroy(gameObject);
    }
}
