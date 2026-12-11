using System;
using UnityEngine;

public enum Altura { Alto, Medio, Bajo, Agarre }

public enum Estado { Corre, Libre, Agachado, Salto, Paso, Dash, Ataque, Bloqueo, Golpeado, Aire, Tendido, Levanta, Agarrando, Agarrado, Especial, Victima, Gana, Pierde, Intro }

/// <summary>Un golpe, con tiempos en cuadros de 60 por segundo.</summary>
public class Golpe
{
    public string nombre, id;
    public int inicio, activo, recupera, dano, aturde, bloqueado;
    public Altura altura;
    public float alcance, avance, empuje, salto;
    public bool lanza, derriba, fuerte;
    public Pose carga, impacto;
    public string clip;              // animacion de Tripo
    public int antes, despues;       // cuadros del clip antes y despues del impacto
    public int Total => inicio + activo + recupera;

    static Golpe G(string n, Pose carga, Pose impacto, int ini, int act, int rec, int dano, Altura alt, float alcance)
        => new Golpe
        {
            nombre = n, carga = carga, impacto = impacto, inicio = ini, activo = act, recupera = rec, dano = dano,
            altura = alt, alcance = alcance, aturde = 20, bloqueado = 11, empuje = 0.22f,
        };

    public static readonly Golpe Jab = G("Jab", Pose.Guardia, Pose.Jab, 10, 3, 13, 8, Altura.Alto, 1.15f);
    public static readonly Golpe Recto = Hacer(G("Recto", Pose.RectoCarga, Pose.Recto, 13, 3, 19, 13, Altura.Alto, 1.25f), g => { g.avance = 0.25f; g.aturde = 24; g.empuje = 0.35f; });
    public static readonly Golpe Patada = Hacer(G("Patada", Pose.PatadaCarga, Pose.Patada, 15, 4, 22, 16, Altura.Medio, 1.4f), g => { g.aturde = 24; g.empuje = 0.4f; g.avance = 0.2f; });
    public static readonly Golpe Alta = Hacer(G("Patada alta", Pose.AltaCarga, Pose.Alta, 18, 4, 28, 24, Altura.Alto, 1.5f), g => { g.derriba = true; g.fuerte = true; g.empuje = 0.7f; g.avance = 0.25f; });
    public static readonly Golpe Gancho = Hacer(G("Gancho al cuerpo", Pose.GanchoCarga, Pose.Gancho, 14, 3, 21, 14, Altura.Medio, 1.2f), g => { g.avance = 0.55f; g.aturde = 26; });
    public static readonly Golpe Uppercut = Hacer(G("Gancho elevador", Pose.GanchoCarga, Pose.Uppercut, 16, 4, 30, 17, Altura.Medio, 1.15f), g => { g.lanza = true; g.fuerte = true; g.avance = 0.35f; });
    public static readonly Golpe Rodillazo = Hacer(G("Rodillazo volador", Pose.Agachado, Pose.Rodillazo, 17, 6, 27, 19, Altura.Medio, 1.25f), g => { g.lanza = true; g.fuerte = true; g.avance = 0.8f; g.salto = 0.45f; });
    public static readonly Golpe Barrido = Hacer(G("Barrido", Pose.Agachado, Pose.Barrido, 18, 4, 28, 13, Altura.Bajo, 1.4f), g => { g.derriba = true; g.avance = 0.15f; });
    public static readonly Golpe JabBajo = Hacer(G("Jab bajo", Pose.Agachado, Pose.JabAgachado, 11, 3, 15, 7, Altura.Medio, 1.05f), g => { g.aturde = 17; });
    public static readonly Golpe Llave = Hacer(G("Llave", Pose.Guardia, Pose.Agarre, 12, 3, 26, 30, Altura.Agarre, 1.0f), g => { g.avance = 0.35f; });

    static Golpe Hacer(Golpe g, Action<Golpe> f) { f(g); return g; }

    static Golpe()
    {
        Con(Jab, "box1", 9, 12);
        Con(Recto, "box2", 14, 12);
        Con(Patada, "front_kick", 13, 24);
        Con(Alta, "alta", 15, 22);
        Con(Uppercut, "gancho", 9, 18);
        Con(Rodillazo, "rodillazo", 16, 18);
    }

    static void Con(Golpe g, string clip, int antes, int despues)
    {
        g.clip = clip;
        g.antes = antes;
        g.despues = despues;
    }
}

/// <summary>Lo que un jugador o un bot pide en un cuadro.</summary>
public struct Orden
{
    public bool adelante, atras, arriba, abajo;
    public bool b1, b2, b3, b4, llave, especial; // pulsados en este cuadro
    public bool saltar, pasoFondo, pasoFrente;
    public bool dashAdelante, dashAtras;
}

public class Peleador : MonoBehaviour
{
    public const int VidaMaxima = 220;
    public string nombre, id;
    public int indice;               // que personaje es
    public int lado;                 // jugador 0 o 1
    public Cuerpo cuerpo;
    public Peleador rival;
    public Pelea pelea;

    public Estado estado = Estado.Libre;
    public int t;                    // cuadros en el estado actual
    public Golpe golpe;
    public float vida = VidaMaxima, barra;
    public Vector3 pos, mira = Vector3.right;
    public int combo, danoCombo;
    public bool agachadoAhora, cubre;
    bool yaImpacto, esLevantado;
    readonly System.Collections.Generic.Queue<Orden> pedidos = new System.Collections.Generic.Queue<Orden>();
    readonly System.Collections.Generic.List<string> historia = new System.Collections.Generic.List<string>();
    int duracion, pulsadoArriba, pulsadoAbajo, golpesAire, impulso;
    float alturaY, velY, velAtras, pasoSigno, altoInicio;
    Pose actual = Pose.Guardia, reaccion = Pose.GolpeCabeza;
    bool reaccionCabeza;
    Orden orden;
    public bool Furia => vida > 0 && vida <= VidaMaxima * 0.25f;
    public bool Neutral => estado == Estado.Corre || estado == Estado.Libre || estado == Estado.Agachado || estado == Estado.Bloqueo || estado == Estado.Dash;
    public float Alto => alturaY;

    public void Reiniciar(Vector3 p, Vector3 haciaDonde)
    {
        pos = p;
        mira = haciaDonde;
        vida = VidaMaxima;
        estado = Estado.Libre;
        t = 0;
        golpe = null;
        combo = danoCombo = golpesAire = 0;
        alturaY = velY = velAtras = 0;
        actual = Pose.Guardia;
        Colocar();
    }

    public void Poner(Estado e, int dura = 0)
    {
        estado = e;
        t = 0;
        duracion = dura;
        if (e != Estado.Ataque) golpe = null;
    }

    void Atacar(Golpe g)
    {
        Poner(Estado.Ataque);
        golpe = g;
        altoInicio = alturaY;
        yaImpacto = false;
        mira = Hacia(rival.pos);
    }

    Vector3 Hacia(Vector3 p)
    {
        var d = p - pos;
        d.y = 0;
        return d.sqrMagnitude < 1e-4f ? mira : d.normalized;
    }

    float Distancia => Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(rival.pos.x, 0, rival.pos.z));

    // ---------------------------------------------------------------- un cuadro
    public void Cuadro(Orden o)
    {
        orden = o;
        t++;
        agachadoAhora = false;
        cubre = false;
        const float dt = 1f / 60f;
        if (impulso > 0) impulso--;

        switch (estado)
        {
            case Estado.Libre:
            case Estado.Agachado:
            case Estado.Bloqueo:
                Libre(o, dt);
                break;
            case Estado.Dash:
                pos += mira * pasoSigno * 4.8f * dt * (1f - t / (float)duracion);
                if (o.b1 || o.b2 || o.b3 || o.b4) Elegir(o);
                else if (t >= duracion) Poner(pasoSigno > 0 && o.adelante ? Estado.Corre : Estado.Libre);
                break;
            case Estado.Corre:
                mira = Hacia(rival.pos);
                if (o.b3 || o.b4) Atacar(Golpe.Rodillazo);
                else if (o.b1 || o.b2) Atacar(Golpe.Gancho);
                else if (!o.adelante || Distancia < 1.1f) Poner(Estado.Libre);
                else pos += mira * 4.4f * dt;
                break;
            case Estado.Paso:
                var lado = Vector3.Cross(Vector3.up, Hacia(rival.pos));
                // pasoSigno: +1 al fondo de la pantalla, -1 hacia la camara
                if (Vector3.Dot(lado, pelea.FondoCamara) < 0) lado = -lado;
                pos += lado * pasoSigno * 3.6f * dt * Mathf.Sin(Mathf.PI * t / duracion) * 1.4f;
                mira = Vector3.Slerp(mira, Hacia(rival.pos), 0.25f);
                if (t >= duracion) Poner(Estado.Libre);
                break;
            case Estado.Salto:
                CuadroSalto(o, dt);
                break;
            case Estado.Ataque:
                Ataque(o, dt);
                break;
            case Estado.Golpeado:
                pos -= mira * velAtras * dt;
                velAtras *= 0.86f;
                if (t >= duracion) { Poner(Estado.Libre); rival.CerrarCombo(); }
                break;
            case Estado.Aire:
                velY -= 13f * dt;
                alturaY += velY * dt;
                pos -= mira * velAtras * dt;
                if (alturaY <= 0 && velY < 0)
                {
                    alturaY = 0;
                    pelea.Polvo(pos);
                    Poner(Estado.Tendido, 36);
                    rival.CerrarCombo();
                }
                break;
            case Estado.Tendido:
                bool pide = o.arriba || o.atras || o.adelante || o.b1 || o.b2 || o.b3 || o.b4;
                if (vida > 0 && (t >= duracion || (t > 14 && pide))) Poner(Estado.Levanta, 36);
                break;
            case Estado.Levanta:
                if (t >= duracion) { Poner(Estado.Libre); golpesAire = 0; }
                break;
            case Estado.Agarrando:
                CuadroAgarre();
                break;
            case Estado.Agarrado:
                CuadroAgarrado(o);
                break;
            case Estado.Especial:
                pelea.CuadroEspecial(this);
                break;
        }
        Limitar();
    }

    // ---------------------------------------------------------------- salto
    // impulso en el piso, vuelo (corto o largo) y caida que amortigua
    public const int Impulso = 5, Caida = 9;
    int vuelo = 26;
    float altoSalto = 0.3f, sentidoSalto;
    public int Vuelo => vuelo;
    public bool EnVuelo => estado == Estado.Salto && t > Impulso && t <= Impulso + vuelo;

    void CuadroSalto(Orden o, float dt)
    {
        if (t == Impulso)
        {
            // si arriba sigue apretado al despegar, el salto es largo
            bool largo = o.arriba;
            vuelo = largo ? 38 : 27;
            altoSalto = largo ? 0.62f : 0.3f;
            sentidoSalto = o.adelante ? 1f : o.atras ? -1f : 0f;
            duracion = Impulso + vuelo + Caida;
        }
        if (t <= Impulso) return;
        float u = Mathf.Clamp01((t - Impulso) / (float)vuelo);
        alturaY = 4f * u * (1f - u) * altoSalto; // parabola
        if ((o.b3 || o.b4) && t < Impulso + vuelo - 12) { Atacar(Golpe.Rodillazo); return; }
        if (u < 1f)
        {
            float v = sentidoSalto > 0 ? (Distancia > 0.9f ? 2.8f : 0f) : sentidoSalto < 0 ? -2.4f : 0f;
            pos += mira * v * dt;
        }
        if (t == Impulso + vuelo) pelea.Polvo(pos);
        if (t >= duracion) { alturaY = 0; Poner(Estado.Libre); }
    }

    void Libre(Orden o, float dt)
    {
        mira = Vector3.Slerp(mira, Hacia(rival.pos), 0.3f);
        pulsadoArriba = o.arriba ? pulsadoArriba + 1 : pulsadoArriba;
        pulsadoAbajo = o.abajo ? pulsadoAbajo + 1 : pulsadoAbajo;

        if (o.especial && barra >= 100f) { barra = 0; pelea.EmpezarEspecial(this); return; }
        if (o.b1 || o.b2 || o.b3 || o.b4 || o.llave) { Elegir(o); pulsadoArriba = pulsadoAbajo = 0; return; }
        if (o.dashAdelante) { pasoSigno = 1; Poner(Estado.Dash, 20); return; }
        if (o.dashAtras) { pasoSigno = -1; Poner(Estado.Dash, 20); return; }

        if (o.saltar || (o.arriba && pulsadoArriba > 6)) { pulsadoArriba = 0; Poner(Estado.Salto, 60); return; }
        if (o.pasoFondo) { pasoSigno = 1; Poner(Estado.Paso, 19); return; }
        if (o.pasoFrente) { pasoSigno = -1; Poner(Estado.Paso, 19); return; }
        if (!o.arriba && pulsadoArriba > 0) { pulsadoArriba = 0; pasoSigno = 1; Poner(Estado.Paso, 19); return; }
        if (!o.abajo && pulsadoAbajo > 0)
        {
            bool toque = pulsadoAbajo <= 6;
            pulsadoAbajo = 0;
            if (toque) { pasoSigno = -1; Poner(Estado.Paso, 19); return; }
        }

        cubre = o.atras;
        if (o.abajo)
        {
            if (estado != Estado.Agachado) { estado = Estado.Agachado; t = 0; }
            agachadoAhora = true;
            return;
        }
        if (estado != Estado.Libre) { estado = Estado.Libre; t = 0; }
        if (o.adelante) pos += mira * 1.75f * dt;
        else if (o.atras) pos -= mira * 1.35f * dt;
    }

    void Elegir(Orden o)
    {
        Golpe g;
        ladoAgarre = o.b1 && o.b3 ? 1 : o.b2 && o.b4 ? 2 : 0;
        if (o.llave || ladoAgarre > 0) g = Golpe.Llave;
        else if (o.abajo && o.adelante && (o.b1 || o.b2)) g = Golpe.Uppercut;
        else if (o.abajo && (o.b3 || o.b4)) g = Golpe.Barrido;
        else if (o.abajo) g = Golpe.JabBajo;
        else if (o.arriba && (o.b3 || o.b4)) g = Golpe.Rodillazo;
        else if (o.adelante && o.b2) g = Golpe.Gancho;
        else if (o.b1) g = Golpe.Jab;
        else if (o.b2) g = Golpe.Recto;
        else if (o.b3) g = Golpe.Patada;
        else g = Golpe.Alta;
        historia.Clear();
        string paso = g == Golpe.Jab ? "1" : g == Golpe.Recto ? "2" : g == Golpe.Patada ? "3" : g == Golpe.Alta ? "4"
                      : g == Golpe.Gancho ? "f2" : g == Golpe.Uppercut ? "df2" : null;
        if (paso != null) historia.Add(paso);
        pedidos.Clear();
        Atacar(g);
    }

    void Ataque(Orden o, float dt)
    {
        var g = golpe;
        // en una cadena cada golpe persigue un poco al rival
        float avance = historia.Count > 1 ? Mathf.Max(g.avance, 0.45f) : g.avance;
        if (t <= g.inicio && avance > 0 && Distancia > 1.0f) pos += mira * avance / g.inicio;
        // si sale desde un salto, baja suave en vez de aparecer en el piso
        if (g.salto > 0 || altoInicio > 0)
            alturaY = Mathf.Max(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / (float)g.Total)) * g.salto, altoInicio * Mathf.Clamp01(1f - t / 16f));
        if (t == Mathf.Max(1, g.inicio - 4)) pelea.Silbido();
        if (!yaImpacto && t > g.inicio && t <= g.inicio + g.activo) yaImpacto = pelea.Resolver(this, g);
        if (estado != Estado.Ataque || golpe != g) return;

        // U+J o I+K: el segundo boton puede llegar un instante despues
        if (historia.Count == 1 && t <= 4 && ((g == Golpe.Jab && o.b3) || (g == Golpe.Patada && o.b1) || (g == Golpe.Recto && o.b4) || (g == Golpe.Alta && o.b2)))
        {
            ladoAgarre = g == Golpe.Jab || g == Golpe.Patada ? 1 : 2;
            historia.Clear();
            Atacar(Golpe.Llave);
            return;
        }
        // cadenas: las pulsaciones se guardan en orden, asi se puede apretar el combo de corrido
        if ((o.b1 || o.b2 || o.b3 || o.b4) && pedidos.Count < 3) pedidos.Enqueue(o);
        if (pedidos.Count > 0 && t > g.inicio + g.activo && Enlazar(pedidos.Dequeue())) return;
        if (t >= g.Total) { alturaY = 0; Poner(Estado.Libre); }
    }

    bool Enlazar(Orden o)
    {
        var posibles = Combo.Siguen(id, historia);
        if (posibles.Count == 0) return false;
        string numero = o.b1 ? "1" : o.b2 ? "2" : o.b3 ? "3" : "4";
        string conDireccion = o.abajo && o.adelante && (o.b1 || o.b2) ? "df2" : o.adelante && o.b2 ? "f2" : numero;
        int n = historia.Count;
        foreach (var paso in new[] { conDireccion, numero })
            foreach (var c in posibles)
                if (c.pasos[n] == paso)
                {
                    historia.Add(paso);
                    Atacar(c.golpes[n]);
                    return true;
                }
        return false;
    }

    /// <summary>Hay otro golpe que puede venir despues del actual.</summary>
    public bool PuedeSeguir => Combo.Siguen(id, historia).Count > 0;
    public Combo Completado => Combo.Completo(id, historia);

    /// <summary>Para la computadora: botones del siguiente paso de uno de sus combos.</summary>
    public Orden PedirSiguiente()
    {
        var posibles = Combo.Siguen(id, historia);
        if (posibles.Count == 0) return default;
        var paso = posibles[UnityEngine.Random.Range(0, posibles.Count)].pasos[historia.Count];
        return new Orden { b1 = paso == "1", b2 = paso.EndsWith("2"), b3 = paso == "3", b4 = paso == "4", adelante = paso == "f2" };
    }

    /// <summary>El golpe forma parte de una cadena: el rival queda quieto lo suficiente para el siguiente.</summary>
    public void Retener()
    {
        if (estado != Estado.Golpeado || cubre) return;
        duracion = Mathf.Max(duracion, 32);
        velAtras *= 0.4f;
    }

    // ---------------------------------------------------------------- agarres
    public int ladoAgarre;      // 1: U+J, 2: I+K, 0: tecla de llave
    bool intentoSoltarse;
    public Llaveo Agarre => Llaveo.De(id);

    public void Agarrar(Peleador victima)
    {
        Poner(Estado.Agarrando);
        victima.Poner(Estado.Agarrado);
        victima.intentoSoltarse = false;
        victima.mira = -mira;
        victima.alturaY = 0;
        victima.pos = pos + mira * Agarre.distancia;
    }

    void CuadroAgarre()
    {
        var a = Agarre;
        if (a.altura > 0 && rival.estado == Estado.Agarrado)
            rival.alturaY = a.altura * Mathf.SmoothStep(0, 1, (t - a.alza) / 10f) * (t < a.baja ? 1f : 0f);
        foreach (var i in a.impactos)
        {
            if (t != i.t || (rival.estado != Estado.Agarrado && rival.estado != Estado.Aire)) continue;
            rival.Recibir(i.dano, false);
            combo++;
            danoCombo += i.dano;
            pelea.Golpe3D(this, i.hueso);
            if (i.lanza)
            {
                if (a.altura > 0) rival.alturaY = a.altura;
                rival.Lanzar(i.arriba, i.atras);
            }
        }
        if (t >= a.dura) Poner(Estado.Libre);
    }

    void CuadroAgarrado(Orden o)
    {
        // se puede soltar al principio, con un solo intento: U contra U+J, I contra I+K
        if (t > 16 || intentoSoltarse || !(o.b1 || o.b2)) return;
        intentoSoltarse = true;
        bool acierta = rival.ladoAgarre == 0 || (rival.ladoAgarre == 1 && o.b1) || (rival.ladoAgarre == 2 && o.b2);
        if (!acierta) return;
        rival.Rechazado();
        Rechazado();
        pelea.Soltado(this);
    }

    void Rechazado()
    {
        Poner(Estado.Golpeado, 22);
        cubre = true;
        velAtras = 3f;
        alturaY = 0;
    }

    public bool IntentaCubrir(Altura a)
    {
        if (!Neutral || estado == Estado.Dash || !orden.atras) return false;
        bool bajo = orden.abajo;
        return a == Altura.Bajo ? bajo : a != Altura.Agarre && !bajo;
    }

    public void CubrirGolpe(Golpe g)
    {
        // el bloqueo dura lo que el golpe deja aturdido
        reaccion = orden.abajo ? Pose.BloqueoBajo : Pose.Bloqueo;
        esLevantado = false;
        Poner(Estado.Golpeado, g.bloqueado);
        cubre = true;
        velAtras = g.empuje * 9f;
        barra = Mathf.Min(100, barra + g.dano * 0.15f);
    }

    public bool Bloqueando => estado == Estado.Golpeado && cubre;

    public void Recibir(int dano, bool derriba)
    {
        vida = Mathf.Max(0, vida - dano);
        barra = Mathf.Min(100, barra + dano * 0.45f);
        if (derriba) Lanzar(2.6f, 1.6f);
    }

    public void Lanzar(float arriba, float atras)
    {
        Poner(Estado.Aire);
        velY = arriba;
        velAtras = atras;
        alturaY = Mathf.Max(alturaY, 0.05f);
    }

    /// <summary>Reaccion a un golpe que conecto.</summary>
    public void Encajar(Golpe g, int dano)
    {
        bool enAire = estado == Estado.Aire;
        Recibir(dano, false);
        mira = Hacia(rival.pos);
        if (vida <= 0) { Lanzar(3.4f, 2.4f); return; }
        if (enAire)
        {
            golpesAire++;
            Lanzar(Mathf.Max(1.4f, 2.8f - golpesAire * 0.35f), 0.55f + golpesAire * 0.15f);
        }
        else if (g.lanza) Lanzar(3.5f, 0.45f);
        else if (alturaY > 0.08f) Lanzar(1.6f, 1.4f); // golpeado en pleno salto: se cae
        else if (g.derriba) Lanzar(2.4f, 2.0f);
        else
        {
            reaccionCabeza = g.altura == Altura.Alto;
            reaccion = reaccionCabeza ? Pose.GolpeCabeza : Pose.GolpeCuerpo;
            Poner(Estado.Golpeado, g.aturde);
            cubre = false;
            velAtras = g.empuje * 9f;
        }
    }

    public bool PuedeSerGolpeado(Altura a)
    {
        if (estado == Estado.Levanta || estado == Estado.Agarrado || estado == Estado.Victima || estado == Estado.Especial) return false;
        if (estado == Estado.Tendido) return a == Altura.Bajo;
        if (estado == Estado.Aire) return alturaY > 0.1f && golpesAire < 4 && a != Altura.Agarre;
        bool agachado = estado == Estado.Agachado || (estado == Estado.Ataque && (golpe == Golpe.Barrido || golpe == Golpe.JabBajo))
                        || (estado == Estado.Golpeado && cubre && orden.abajo);
        if ((a == Altura.Alto || a == Altura.Agarre) && agachado) return false;
        // en el aire se esquivan los golpes bajos y las llaves
        if (EnVuelo && (a == Altura.Bajo || a == Altura.Agarre)) return false;
        if (a == Altura.Bajo && alturaY > 0.2f) return false;
        return true;
    }

    public void CerrarCombo()
    {
        combo = 0;
        danoCombo = 0;
    }

    void Limitar()
    {
        var c = pelea.centro;
        var d = pos - c;
        d.y = 0;
        if (d.magnitude > pelea.radio) pos = c + d.normalized * pelea.radio + Vector3.up * 0;
        pos.y = c.y;
    }

    // ---------------------------------------------------------------- dibujo
    public void Colocar()
    {
        transform.position = pos + Vector3.up * alturaY;
        var f = mira;
        f.y = 0;
        if (f.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(f, Vector3.up);
        float reloj = Time.time + indice * 0.37f;
        float suavidad = 0.4f;
        bool apoyar = true, mirar = false;
        float boca = 0.05f, ojos = 0f, ceno = 0.45f;
        float respira = Mathf.Sin(reloj * 3.6f);

        void Clip(string nombre, float cuadro, Pose respaldo)
        {
            if (!cuerpo.Muestrear(nombre, cuadro)) cuerpo.Aplicar(respaldo, false);
        }
        void Poses(Pose p) => cuerpo.Aplicar(p, false);
        float Ciclo(string nombre, float velocidad) => Mathf.Repeat(reloj * velocidad, Mathf.Max(1f, cuerpo.Cuadros(nombre) - 1f));

        switch (estado)
        {
            case Estado.Libre:
            case Estado.Dash:
            case Estado.Paso:
                mirar = true;
                bool anda = estado != Estado.Libre || orden.adelante || orden.atras;
                if (anda && cuerpo.Tiene("caminar"))
                    cuerpo.PiernasDe("caminar", Ciclo("caminar", orden.atras ? -30f : estado == Estado.Libre ? 34f : 60f), "box1", 0);
                else Clip("box1", 0.5f + respira * 0.5f, Pose.Guardia);
                suavidad = 0.28f;
                break;
            case Estado.Corre:
                Clip("run", Ciclo("run", 34f), Pose.Guardia);
                mirar = true;
                boca = 0.4f;
                break;
            case Estado.Agachado:
                if (orden.atras) Poses(Pose.BloqueoBajo);
                else Clip("agachado", cuerpo.Cuadros("agachado") * 0.55f + respira * 0.5f, Pose.Agachado);
                mirar = true;
                suavidad = 0.45f;
                break;
            case Estado.Salto:
                Clip("box1", 0, Pose.Guardia);
                cuerpo.PosarSalto(t, Impulso, vuelo, Caida);
                apoyar = !EnVuelo || alturaY < 0.08f;
                mirar = true;
                suavidad = 0.6f;
                break;
            case Estado.Ataque:
                var g = golpe;
                var datos = g.clip != null ? Anim.Buscar(g.clip) : null;
                boca = t > g.inicio - 5 && t < g.inicio + 14 ? 0.85f : 0.2f;
                ceno = 1f;
                suavidad = 0.75f;
                apoyar = g.salto <= 0;
                if (datos != null && cuerpo.Tiene(g.clip))
                {
                    float c;
                    if (t <= g.inicio) c = datos.impacto - g.antes * (1f - Mathf.Pow(t / (float)g.inicio, 1.4f));
                    else if (t <= g.inicio + g.activo) c = datos.impacto;
                    else c = datos.impacto + g.despues * ((t - g.inicio - g.activo) / (float)g.recupera);
                    if (g.Total - t < 7) { Clip("box1", 0, Pose.Guardia); suavidad = 0.35f; }
                    else { cuerpo.Muestrear(g.clip, c); if (t < 4) suavidad = 0.45f; }
                }
                else
                {
                    Pose meta;
                    if (t < g.inicio * 0.55f) meta = g.carga;
                    else if (t <= g.inicio) meta = Pose.Mezcla(g.carga, g.impacto, Mathf.Pow((t - g.inicio * 0.55f) / (g.inicio * 0.45f), 2f));
                    else if (t <= g.inicio + g.activo + 3) meta = g.impacto;
                    else meta = Pose.Mezcla(g.impacto, Pose.Guardia, Mathf.SmoothStep(0, 1, (t - g.inicio - g.activo - 3f) / Mathf.Max(1, g.recupera - 3)));
                    Poses(meta);
                    suavidad = 0.5f;
                }
                break;
            case Estado.Golpeado:
                if (cubre)
                {
                    if (orden.abajo) Poses(Pose.BloqueoBajo);
                    else Clip("bloqueo", cuerpo.Cuadros("bloqueo") * 0.7f, Pose.Bloqueo);
                    boca = 0.2f; ojos = 0.5f; ceno = 1f;
                }
                else
                {
                    var dolor = reaccionCabeza ? "golpe_cabeza" : "golpe_cuerpo";
                    Clip(dolor, Mathf.Lerp(3f, cuerpo.Cuadros(dolor) - 4f, t / (float)Mathf.Max(1, duracion)), reaccion);
                    boca = 1f; ojos = 1f; ceno = 0.8f;
                }
                suavidad = 0.55f;
                break;
            case Estado.Aire:
                var enElAire = Pose.Aire;
                enElAire.cadera.y *= Mathf.Clamp01(alturaY / 0.4f); // cerca del piso no se hunden los pies
                Poses(enElAire); apoyar = false; suavidad = 0.2f; boca = 1f; ojos = 0.8f; break;
            case Estado.Tendido:
            case Estado.Pierde:
                var tirado = Pose.Tendido;
                tirado.cadera = new Vector3(0, -transform.InverseTransformPoint(transform.position).y - 0.78f, 0);
                Poses(tirado);
                apoyar = false;
                suavidad = estado == Estado.Pierde ? 0.2f : 0.35f;
                ojos = 1f; boca = 0.5f; ceno = 0.2f;
                break;
            case Estado.Levanta:
                Clip("levantar", Mathf.Lerp(14f, cuerpo.Cuadros("levantar") - 2f, t / (float)duracion), Pose.Agachado);
                if (t > duracion - 7) Clip("box1", 0, Pose.Guardia);
                suavidad = 0.3f;
                break;
            case Estado.Agarrando:
                Poses(Agarre.En(t));
                ceno = 1f; boca = t > 18 ? 0.9f : 0.2f;
                suavidad = 0.5f;
                break;
            case Estado.Agarrado: Poses(rival.Agarre.victimaDoblada ? Pose.GolpeCuerpo : Pose.GolpeCabeza); boca = 0.8f; ojos = 0.6f; break;
            case Estado.Victima:
                var v = (t / 14) % 2 == 0 ? "golpe_cabeza" : "golpe_cuerpo";
                Clip(v, 4f + t % 14, Pose.GolpeCabeza);
                boca = 1f; ojos = 1f;
                suavidad = 0.5f;
                break;
            case Estado.Especial:
                Poses(pelea.PoseEspecial(this));
                suavidad = 0.5f;
                boca = (t / 12) % 2 == 0 ? 0.9f : 0.3f; ceno = 1f;
                break;
            case Estado.Gana:
                var festejo = indice == 0 ? Pose.Victoria : Pose.Brazos;
                festejo.inclina += respira * 2f;
                Poses(festejo);
                suavidad = 0.1f;
                boca = 0.45f + respira * 0.2f; ceno = 0f;
                break;
            case Estado.Intro:
                if (indice == 0) Clip("box1", 0.5f + respira * 0.5f, Pose.Guardia);
                else { var q = Pose.Brazos; q.inclina += respira * 1.8f; Poses(q); }
                mirar = true;
                boca = Mathf.Max(0f, Mathf.Sin(reloj * 9f)) * 0.5f; ceno = 0.3f;
                suavidad = 0.15f;
                break;
        }
        float manos = 1f, sonrisa = 0f, cejas = 0f;
        switch (estado)
        {
            case Estado.Golpeado: case Estado.Aire: case Estado.Victima: case Estado.Agarrado: case Estado.Tendido: case Estado.Pierde:
                manos = 0.2f; cejas = 1f; break;
            case Estado.Agarrando: manos = 0.65f; break;
            case Estado.Gana: manos = 0f; sonrisa = 1f; cejas = 0.7f; break;
            case Estado.Intro: manos = 0.3f; sonrisa = 0.6f; break;
        }
        cuerpo.Mezclar(suavidad, apoyar);
        float ritmo = 1.6f, fuerza = 1f;
        switch (id)
        {
            case "erick": ritmo = 1.9f; fuerza = 1.1f; break;
            case "german": ritmo = 1.25f; fuerza = 0.8f; break;
            case "guido": ritmo = 1.45f; fuerza = 0.95f; break;
            case "donramon": ritmo = 2.3f; fuerza = 1.35f; break;
        }
        bool quieto = estado == Estado.Intro || (estado == Estado.Libre && !orden.adelante && !orden.atras);
        cuerpo.Vivo(quieto, ritmo, estado == Estado.Intro ? fuerza * 0.6f : fuerza, indice * 0.31f, Time.deltaTime);
        cuerpo.Manos(manos);
        cuerpo.Munecas();
        cuerpo.Despejar();
        if (mirar && rival != null && rival.cuerpo != null) cuerpo.MirarA(rival.cuerpo.Punto("Head"), 0.8f);
        cuerpo.Cara(boca, ojos, ceno, sonrisa, cejas);
    }
}
