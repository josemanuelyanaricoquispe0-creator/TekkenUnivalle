using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Lee un dispositivo: teclado izquierdo, teclado numerico o un mando.</summary>
public class Mandos
{
    public enum Tipo { Teclado, Numerico, Mando, Cualquiera }

    public Tipo tipo;
    public int mando;
    Orden acumulado;
    float ultimoAdelante = -9, ultimoAtras = -9;
    bool antesAdelante, antesAtras;

    public Mandos(Tipo t, int m = 0) { tipo = t; mando = m; }

    public string Nombre => tipo == Tipo.Teclado ? "Teclado (WASD y U I J K)"
        : tipo == Tipo.Numerico ? "Teclado (flechas y numerico)"
        : tipo == Tipo.Mando ? "Mando " + (mando + 1) + " (" + Dispositivos.Nombre(Pad) + ")" : "Teclado o mando";

    InputDevice Pad { get { var l = Dispositivos.Lista(); return l.Count > mando ? l[mando] : null; } }
    bool UsaTeclado => tipo == Tipo.Teclado || tipo == Tipo.Cualquiera;
    bool UsaNumerico => tipo == Tipo.Numerico;
    bool UsaPad => tipo == Tipo.Mando || tipo == Tipo.Cualquiera;

    public Vector2 Direccion()
    {
        var v = Vector2.zero;
        var k = Keyboard.current;
        if (k != null && UsaTeclado)
        {
            if (k.aKey.isPressed) v.x -= 1;
            if (k.dKey.isPressed) v.x += 1;
            if (k.wKey.isPressed) v.y += 1;
            if (k.sKey.isPressed) v.y -= 1;
        }
        if (k != null && (UsaNumerico || tipo == Tipo.Cualquiera))
        {
            if (k.leftArrowKey.isPressed) v.x -= 1;
            if (k.rightArrowKey.isPressed) v.x += 1;
            if (k.upArrowKey.isPressed) v.y += 1;
            if (k.downArrowKey.isPressed) v.y -= 1;
        }
        var d = Pad;
        if (d != null && UsaPad)
        {
            var p = Dispositivos.Direccion(d);
            v += p;
        }
        return new Vector2(Mathf.Clamp(v.x, -1, 1), Mathf.Clamp(v.y, -1, 1));
    }

    /// <summary>Guarda las pulsaciones de cada cuadro de pantalla hasta que la pelea las use.</summary>
    public void Muestrear()
    {
        var k = Keyboard.current;
        if (k != null && UsaTeclado)
        {
            acumulado.b1 |= k.uKey.wasPressedThisFrame;
            acumulado.b2 |= k.iKey.wasPressedThisFrame;
            acumulado.b3 |= k.jKey.wasPressedThisFrame;
            acumulado.b4 |= k.kKey.wasPressedThisFrame;
            acumulado.llave |= k.lKey.wasPressedThisFrame;
            acumulado.especial |= k.oKey.wasPressedThisFrame;
            acumulado.saltar |= k.spaceKey.wasPressedThisFrame;
            acumulado.pasoFondo |= k.qKey.wasPressedThisFrame;
            acumulado.pasoFrente |= k.eKey.wasPressedThisFrame;
        }
        if (k != null && UsaNumerico)
        {
            acumulado.b1 |= k.numpad4Key.wasPressedThisFrame;
            acumulado.b2 |= k.numpad5Key.wasPressedThisFrame;
            acumulado.b3 |= k.numpad1Key.wasPressedThisFrame;
            acumulado.b4 |= k.numpad2Key.wasPressedThisFrame;
            acumulado.llave |= k.numpad6Key.wasPressedThisFrame;
            acumulado.especial |= k.numpad3Key.wasPressedThisFrame;
        }
        var d = Pad;
        if (d != null && UsaPad)
        {
            acumulado.b1 |= Dispositivos.Presionado(d, Accion.Puno1);
            acumulado.b2 |= Dispositivos.Presionado(d, Accion.Puno2);
            acumulado.b3 |= Dispositivos.Presionado(d, Accion.Patada1);
            acumulado.b4 |= Dispositivos.Presionado(d, Accion.Patada2);
            acumulado.llave |= Dispositivos.Presionado(d, Accion.Llave);
            acumulado.especial |= Dispositivos.Presionado(d, Accion.Especial);
            if (d is Gamepad g)
            {
                acumulado.especial |= g.rightTrigger.wasPressedThisFrame;
                acumulado.pasoFondo |= g.rightStick.up.wasPressedThisFrame;
                acumulado.pasoFrente |= g.leftTrigger.wasPressedThisFrame || g.rightStick.down.wasPressedThisFrame;
            }
        }
    }

    /// <summary>derechaEsAdelante: si el rival esta a la derecha en la pantalla.</summary>
    public Orden Tomar(bool derechaEsAdelante)
    {
        Recordar();
        var o = acumulado;
        acumulado = default;
        var d = Direccion();
        float f = derechaEsAdelante ? d.x : -d.x;
        o.adelante = f > 0.5f;
        o.atras = f < -0.5f;
        o.arriba = d.y > 0.5f;
        o.abajo = d.y < -0.5f;
        float ahora = Time.unscaledTime;
        if (o.adelante && !antesAdelante) { o.dashAdelante = ahora - ultimoAdelante < 0.25f; ultimoAdelante = ahora; }
        if (o.atras && !antesAtras) { o.dashAtras = ahora - ultimoAtras < 0.25f; ultimoAtras = ahora; }
        antesAdelante = o.adelante;
        antesAtras = o.atras;
        return o;
    }

    public void Vaciar() => acumulado = default;

    float hasta;
    string ultimos = "";
    /// <summary>Botones pulsados hace poco, para la pantalla de practica.</summary>
    public string Pulsados => Time.unscaledTime < hasta ? ultimos : "";

    void Recordar()
    {
        var s = (acumulado.b1 ? "[1] " : "") + (acumulado.b2 ? "[2] " : "") + (acumulado.b3 ? "[3] " : "") + (acumulado.b4 ? "[4] " : "")
                + (acumulado.llave ? "[LLAVE] " : "") + (acumulado.especial ? "[ESPECIAL] " : "") + (acumulado.saltar ? "[SALTO] " : "");
        if (s.Length == 0) return;
        ultimos = s;
        hasta = Time.unscaledTime + 0.7f;
    }
}

/// <summary>Rival controlado por la computadora.</summary>
public class Bot
{
    readonly float nivel; // 0 facil .. 1 dificil
    Orden mantener;
    int espera, mantenerCuadros;
    int visto;

    public Bot(float nivel) { this.nivel = nivel; }

    public Orden Pensar(Peleador yo, Peleador el)
    {
        var o = mantener;
        o.b1 = o.b2 = o.b3 = o.b4 = o.llave = o.especial = o.dashAdelante = o.dashAtras = false;
        if (mantenerCuadros > 0) mantenerCuadros--;
        else mantener = default;

        float d = Vector3.Distance(yo.pos, el.pos);

        // intentar soltarse de un agarre
        if (yo.estado == Estado.Agarrado && yo.t == 9 && Random.value < nivel * 0.8f)
            return Random.value < 0.5f ? new Orden { b1 = true } : new Orden { b2 = true };

        // reaccionar a un ataque
        if (el.estado == Estado.Ataque && el.golpe != null && d < el.golpe.alcance + 0.6f && el.t >= Mathf.Lerp(11, 4, nivel))
        {
            int id = el.golpe.GetHashCode() + el.t / 1000;
            if (visto != id)
            {
                visto = id;
                float azar = Random.value;
                if (azar < 0.2f + nivel * 0.55f)
                {
                    mantener = new Orden { atras = true, abajo = el.golpe.altura == Altura.Bajo && Random.value < nivel };
                    mantenerCuadros = 26;
                    return mantener;
                }
                if (azar > 0.93f - nivel * 0.05f) return new Orden { arriba = true };
            }
        }
        if (el.estado != Estado.Ataque) visto = 0;

        // seguir el combo en el aire
        if (el.estado == Estado.Aire && el.Alto > 0.3f && d < 1.5f && yo.Neutral && Random.value < 0.1f + nivel * 0.25f)
            return new Orden { b3 = Random.value < 0.5f, b1 = true };

        if (yo.estado == Estado.Ataque && Random.value < nivel * 0.14f)
            return yo.PedirSiguiente();

        if (espera > 0) { espera--; return o; }
        if (!yo.Neutral) return o;

        if (yo.barra >= 100 && d < 3f && Random.value < 0.04f + nivel * 0.1f) return new Orden { especial = true };

        if (d > 1.45f)
        {
            mantener = new Orden { adelante = true };
            mantenerCuadros = 10 + Random.Range(0, 14);
            if (d > 3f && Random.value < 0.03f + nivel * 0.05f) return new Orden { dashAdelante = true, adelante = true };
            return mantener;
        }

        float r = Random.value;
        espera = Mathf.RoundToInt(Mathf.Lerp(40, 9, nivel) * Random.Range(0.6f, 1.4f));
        float atacar = Mathf.Lerp(0.5f, 0.82f, nivel);
        if (r < atacar)
        {
            float g = Random.value;
            if (g < 0.22f) return new Orden { b1 = true };
            if (g < 0.36f) return new Orden { b2 = true };
            if (g < 0.50f) return new Orden { b3 = true };
            if (g < 0.60f) return new Orden { b4 = true };
            if (g < 0.70f) return new Orden { adelante = true, b2 = true };
            if (g < 0.78f) return new Orden { abajo = true, b4 = true };
            if (g < 0.86f) return new Orden { abajo = true, adelante = true, b2 = true };
            if (g < 0.92f) return new Orden { arriba = true, b4 = true };
            return new Orden { llave = true };
        }
        if (r < atacar + 0.14f) { mantener = new Orden { atras = true }; mantenerCuadros = 18; return mantener; }
        if (Random.value < 0.4f) return new Orden { arriba = true };
        return o;
    }
}
