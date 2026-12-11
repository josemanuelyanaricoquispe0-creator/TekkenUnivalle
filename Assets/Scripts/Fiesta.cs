using UnityEngine;

/// <summary>Luces de colores que parpadean en el mapa de Navidad.</summary>
public class Fiesta : MonoBehaviour
{
    public Material[] colores;
    Material[] copias;
    Color[] base_;

    void OnEnable()
    {
        if (colores == null || copias != null) return;
        copias = new Material[colores.Length];
        base_ = new Color[colores.Length];
        for (int i = 0; i < colores.Length; i++)
        {
            copias[i] = new Material(colores[i]);
            base_[i] = colores[i].GetColor("_EmissionColor");
        }
        foreach (var r in GetComponentsInChildren<MeshRenderer>())
        {
            int i = System.Array.IndexOf(colores, r.sharedMaterial);
            if (i >= 0) r.sharedMaterial = copias[i];
        }
    }

    void Update()
    {
        if (copias == null) return;
        for (int i = 0; i < copias.Length; i++)
        {
            float s = Mathf.SmoothStep(0.25f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * 3f + i * Mathf.PI * 0.5f));
            copias[i].SetColor("_EmissionColor", base_[i] * s);
        }
    }
}
