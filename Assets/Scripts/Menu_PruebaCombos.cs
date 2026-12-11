using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Ejecuta cada combo y agarre cuadro a cuadro, comprueba que conecten y arma una lámina de fotos.</summary>
public partial class Menu
{
    IEnumerator ProbarCombos(string carpeta, Action<string, bool> anotar)
    {
        var a = pelea.p[0];
        var b = pelea.p[1];
        anotar($"DATO combos: fase {pelea.fase}, vida {a.vida}/{b.vida}, pantalla {pantalla}", true);
        string idOriginal = a.id;
        pelea.pausada = true; // el juego se detiene y la prueba mueve los dos peleadores
        var centro = escenarios[escenarioActivo].centro;
        var camFoto = new GameObject("camara_prueba").AddComponent<Camera>();
        camFoto.CopyFrom(cam);
        camFoto.enabled = false;
        camFoto.fieldOfView = 32f;
        const int W = 360, H = 360, Columnas = 6;
        var rt = new RenderTexture(W, H, 24);
        var fotos = new List<Texture2D>();

        void Colocados()
        {
            a.Reiniciar(centro + Vector3.left * 0.55f, Vector3.right);
            b.Reiniciar(centro + Vector3.right * 0.55f, Vector3.left);
        }
        void Foto()
        {
            pelea.LimpiarChispas();
            var medio = (a.pos + b.pos) * 0.5f + Vector3.up * 1.05f;
            camFoto.transform.position = medio + new Vector3(0, 0.15f, -4.2f);
            camFoto.transform.LookAt(medio);
            camFoto.targetTexture = rt;
            camFoto.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(W, H, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            fotos.Add(t);
        }
        void Lamina(string nombre)
        {
            int filas_ = (fotos.Count + Columnas - 1) / Columnas;
            var hoja = new Texture2D(W * Columnas, H * Mathf.Max(1, filas_), TextureFormat.RGB24, false);
            for (int i = 0; i < fotos.Count; i++)
                hoja.SetPixels(i % Columnas * W, (filas_ - 1 - i / Columnas) * H, W, H, fotos[i].GetPixels());
            File.WriteAllBytes(Path.Combine(carpeta, nombre + ".png"), hoja.EncodeToPNG());
            fotos.Clear();
        }

        var cuerpoOriginal = a.cuerpo;
        var modelos = new List<GameObject>();
        foreach (Transform hijo in a.transform) if (hijo.gameObject.activeSelf && hijo.GetComponentInChildren<SkinnedMeshRenderer>()) modelos.Add(hijo.gameObject);
        foreach (var m in modelos) m.SetActive(false);
        GameObject doble = null;

        foreach (var id in new[] { "erick", "german", "guido", "donramon" })
        {
            // cada peleador se prueba con su propio cuerpo
            a.id = id;
            if (doble != null) { doble.SetActive(false); Destroy(doble); }
            Ficha ficha = null;
            foreach (var x in fichas) if (x.id == id) ficha = x;
            doble = Instantiate(ficha.modelo, a.transform);
            doble.transform.localPosition = Vector3.zero;
            doble.transform.localRotation = Quaternion.identity;
            a.cuerpo = new Cuerpo(a.transform, doble);
            foreach (var c in Combo.De(id))
            {
                Colocados();
                int paso = 0, golpes = 0;
                Golpe ultimo = null;
                bool completo = false;
                string detalle = "";
                for (int cuadro = 0; cuadro < 220; cuadro++)
                {
                    var o = default(Orden);
                    bool pulsar = paso < c.pasos.Length && (paso == 0 ? cuadro == 2 : a.estado == Estado.Ataque && a.t == 3 && ultimo == a.golpe);
                    if (pulsar)
                    {
                        var s = c.pasos[paso++];
                        o = new Orden { b1 = s == "1", b2 = s.EndsWith("2"), b3 = s == "3", b4 = s == "4", adelante = s == "f2" || s == "df2", abajo = s == "df2" };
                    }
                    var antesEstado = a.estado;
                    int antesT = a.t;
                    a.Cuadro(o);
                    b.Cuadro(default);
                    if (a.estado == Estado.Ataque && (antesEstado != Estado.Ataque || a.t == 0 || a.t < antesT)) ultimo = a.golpe;
                    golpes = Mathf.Max(golpes, a.combo);
                    if (a.estado == Estado.Ataque && a.t == a.golpe.inicio + 1)
                        detalle += $" [{a.golpe.nombre}: dist {Vector3.Distance(a.pos, b.pos):0.00} alto {b.Alto:0.00} {b.estado}]";
                    completo |= a.Completado == c;
                    a.Colocar();
                    b.Colocar();
                    yield return null;
                    if (a.estado == Estado.Ataque && a.t == a.golpe.inicio + 2) Foto();
                    if (paso >= c.pasos.Length && a.estado == Estado.Libre) break;
                }
                anotar($"{id}: {c.nombre} ({golpes} de {c.pasos.Length} golpes)", golpes == c.pasos.Length);
                if (golpes < c.pasos.Length) anotar("detalle " + detalle, false);
            }

            // lo mismo apretando de corrido, un boton cada 6 cuadros
            foreach (var c in Combo.De(id))
            {
                Colocados();
                bool salio = false;
                for (int cuadro = 0; cuadro < 220 && !salio; cuadro++)
                {
                    var o = default(Orden);
                    int k = (cuadro - 2) / 6;
                    if (cuadro >= 2 && (cuadro - 2) % 6 == 0 && k < c.pasos.Length)
                    {
                        var s = c.pasos[k];
                        o = new Orden { b1 = s == "1", b2 = s.EndsWith("2"), b3 = s == "3", b4 = s == "4", adelante = s == "f2" || s == "df2", abajo = s == "df2" };
                    }
                    a.Cuadro(o);
                    b.Cuadro(default);
                    salio = a.Completado != null && a.Completado.nombre == c.nombre;
                }
                anotar($"{id}: {c.nombre} apretado rapido", salio);
            }

            Colocados();
            var ll = Llaveo.De(id);
            float vida = b.vida;
            for (int cuadro = 0; cuadro < ll.dura + 30; cuadro++)
            {
                a.Cuadro(cuadro == 2 ? new Orden { b1 = true, b3 = true } : default);
                b.Cuadro(default);
                a.Colocar();
                b.Colocar();
                yield return null;
                if (a.estado == Estado.Agarrando)
                    foreach (var i in ll.impactos) if (a.t == i.t + 1 || a.t == i.t - 8) Foto();
            }
            anotar($"{id}: {ll.nombre} quita {vida - b.vida}", vida - b.vida >= 28);
            Lamina("combos_" + id);

            Colocados();
            vida = b.vida;
            for (int cuadro = 0; cuadro < 50; cuadro++)
            {
                a.Cuadro(cuadro == 2 ? new Orden { b2 = true, b4 = true } : default);
                b.Cuadro(a.estado == Estado.Agarrando && a.t == 6 ? new Orden { b2 = true } : default);
            }
            anotar($"{id}: el rival se suelta con I", b.vida >= vida && a.estado != Estado.Agarrando);
        }

        a.id = idOriginal;
        doble.SetActive(false);
        Destroy(doble);
        foreach (var m in modelos) m.SetActive(true);
        a.cuerpo = cuerpoOriginal;
        pelea.LimpiarChispas();
        Destroy(camFoto.gameObject);
        Colocados();
        pelea.pausada = false;
        yield return new WaitForSeconds(0.5f);
    }
}
