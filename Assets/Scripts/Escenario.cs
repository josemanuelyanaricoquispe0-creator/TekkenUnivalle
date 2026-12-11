using UnityEngine;

/// <summary>Datos de un escenario: cielo, luz ambiental y sonda de reflejos.</summary>
public class Escenario : MonoBehaviour
{
    public string id;
    public Vector3 centro; // punto medio del area de pelea
    public string titulo;
    [TextArea] public string detalle;
    public Material cielo;
    public Color ambienteCielo;
    public Color ambienteSuelo;
    public Color niebla;
    public float densidadNiebla;
    public ReflectionProbe reflejos;
    public Texture2D miniatura;

    public void Activar()
    {
        gameObject.SetActive(true);
        RenderSettings.skybox = cielo;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ambienteCielo;
        RenderSettings.ambientEquatorColor = Color.Lerp(ambienteCielo, ambienteSuelo, 0.5f);
        RenderSettings.ambientGroundColor = ambienteSuelo;
        RenderSettings.fog = densidadNiebla > 0f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = niebla;
        RenderSettings.fogDensity = densidadNiebla;
        if (reflejos != null) reflejos.RenderProbe();
        if (Sonido.yo != null) Sonido.yo.Ambiente(id);
    }
}
