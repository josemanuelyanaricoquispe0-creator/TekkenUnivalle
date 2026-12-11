using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum Accion { Puno1, Puno2, Patada1, Patada2, Llave, Especial, Pausa }

/// <summary>
/// Cualquier mando: Xbox, PlayStation o genericos USB. Los que Unity reconoce como "Gamepad" ya traen su
/// distribucion; los demas se leen como palancas y se asignan con el asistente de Opciones.
/// </summary>
public static class Dispositivos
{
    static readonly List<InputDevice> lista = new List<InputDevice>();
    static int cuando = -1;
    /// <summary>Solo para pruebas automaticas: no hacer caso a los mandos de verdad.</summary>
    public static bool SinFisicos;

    public static readonly string[] Nombres =
    {
        "PUÑO IZQUIERDO", "PUÑO DERECHO", "PATADA", "PATADA ALTA", "LLAVE", "ESPECIAL", "PAUSA",
    };

    public static List<InputDevice> Lista()
    {
        if (cuando == Time.frameCount) return lista;
        cuando = Time.frameCount;
        lista.Clear();
        foreach (var g in Gamepad.all) if (!SinFisicos || !g.native) lista.Add(g);
        foreach (var j in Joystick.all)
            if (!lista.Contains(j) && (!SinFisicos || !j.native)) lista.Add(j);
        return lista;
    }

    public static string Nombre(InputDevice d)
    {
        if (d == null) return "ninguno";
        var n = d.description.product;
        return string.IsNullOrEmpty(n) ? d.displayName : n;
    }

    static string Llave(InputDevice d, Accion a) => $"mapa_{d.description.manufacturer}_{d.description.product}_{d.layout}_{(int)a}";

    /// <summary>Botones directos del dispositivo, en el orden en que los declara.</summary>
    public static List<ButtonControl> Botones(InputDevice d)
    {
        var r = new List<ButtonControl>();
        foreach (var c in d.allControls)
            if (c is ButtonControl b && c.parent == d && !c.synthetic && !c.noisy) r.Add(b);
        return r;
    }

    static ButtonControl Predeterminado(InputDevice d, Accion a)
    {
        if (d is Gamepad g)
            switch (a)
            {
                case Accion.Puno1: return g.buttonWest;
                case Accion.Puno2: return g.buttonNorth;
                case Accion.Patada1: return g.buttonSouth;
                case Accion.Patada2: return g.buttonEast;
                case Accion.Llave: return g.leftShoulder;
                case Accion.Especial: return g.rightShoulder;
                default: return g.startButton;
            }
        var b = Botones(d);
        int[] orden = { 2, 3, 0, 1, 4, 5, b.Count > 9 ? 9 : b.Count - 1 };
        int i = orden[(int)a];
        return i >= 0 && i < b.Count ? b[i] : null;
    }

    public static ButtonControl Boton(InputDevice d, Accion a)
    {
        if (d == null) return null;
        int guardado = PlayerPrefs.GetInt(Llave(d, a), -1);
        if (guardado >= 0)
        {
            var b = Botones(d);
            if (guardado < b.Count) return b[guardado];
        }
        return Predeterminado(d, a);
    }

    public static void Asignar(InputDevice d, Accion a, int indice)
    {
        PlayerPrefs.SetInt(Llave(d, a), indice);
        PlayerPrefs.Save();
    }

    public static void Olvidar(InputDevice d)
    {
        for (int a = 0; a < Nombres.Length; a++) PlayerPrefs.DeleteKey(Llave(d, (Accion)a));
    }

    public static bool Presionado(InputDevice d, Accion a)
    {
        var b = Boton(d, a);
        if (b != null && b.wasPressedThisFrame) return true;
        if (d is Gamepad g)
        {
            if (a == Accion.Especial && g.rightTrigger.wasPressedThisFrame) return true;
            if (a == Accion.Pausa && g.selectButton.wasPressedThisFrame) return false;
        }
        return false;
    }

    /// <summary>Direccion de la palanca o cruceta, de -1 a 1.</summary>
    public static Vector2 Direccion(InputDevice d)
    {
        var v = Vector2.zero;
        if (d is Gamepad g)
        {
            var s = g.leftStick.ReadValue();
            if (g.dpad.left.isPressed || s.x < -0.5f) v.x -= 1;
            if (g.dpad.right.isPressed || s.x > 0.5f) v.x += 1;
            if (g.dpad.up.isPressed || s.y > 0.55f) v.y += 1;
            if (g.dpad.down.isPressed || s.y < -0.55f) v.y -= 1;
        }
        else if (d is Joystick j)
        {
            var s = j.stick.ReadValue();
            if (s.x < -0.5f) v.x -= 1;
            if (s.x > 0.5f) v.x += 1;
            if (s.y > 0.55f) v.y += 1;
            if (s.y < -0.55f) v.y -= 1;
            // la cruceta de los mandos genericos suele ser un "hat"
            foreach (var c in j.allControls)
                if (c is DpadControl hat && c.parent == j)
                {
                    var h = hat.ReadValue();
                    if (h.x < -0.5f) v.x -= 1;
                    if (h.x > 0.5f) v.x += 1;
                    if (h.y > 0.5f) v.y += 1;
                    if (h.y < -0.5f) v.y -= 1;
                }
        }
        return new Vector2(Mathf.Clamp(v.x, -1, 1), Mathf.Clamp(v.y, -1, 1));
    }

    /// <summary>Devuelve cualquier boton recien pulsado, con su dispositivo, para el asistente.</summary>
    public static bool BotonNuevo(out InputDevice dispositivo, out int indice)
    {
        foreach (var d in Lista())
        {
            var b = Botones(d);
            for (int i = 0; i < b.Count; i++)
                if (b[i].wasPressedThisFrame) { dispositivo = d; indice = i; return true; }
        }
        dispositivo = null;
        indice = -1;
        return false;
    }

    // ---- para los menus: cualquier mando sirve
    public static bool Confirmar()
    {
        foreach (var d in Lista())
            if (Presionado(d, Accion.Patada1) || Presionado(d, Accion.Puno1) || Presionado(d, Accion.Pausa)) return true;
        return false;
    }

    public static bool Volver()
    {
        foreach (var d in Lista())
            if (Presionado(d, Accion.Patada2)) return true;
        return false;
    }

    public static bool Pausa()
    {
        foreach (var d in Lista())
            if (Presionado(d, Accion.Pausa)) return true;
        return false;
    }

    public static Vector2 DireccionMenus()
    {
        var v = Vector2.zero;
        foreach (var d in Lista())
        {
            var x = Direccion(d);
            if (x.x != 0) v.x = x.x;
            if (x.y != 0) v.y = x.y;
        }
        return v;
    }
}
