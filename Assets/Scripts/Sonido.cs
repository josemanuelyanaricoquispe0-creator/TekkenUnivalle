using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Musica elegible (propia o de la carpeta Musica), efectos y voz del locutor.</summary>
public class Sonido : MonoBehaviour
{
    public static Sonido yo;
    AudioSource musica, efectos, voz;
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly List<string> nombres = new List<string>();
    readonly List<AudioClip> pistas = new List<AudioClip>();
    int actual;
    bool navidad;   // el mapa de Navidad pone sus villancicos

    public static string CarpetaMusica => Path.Combine(Application.streamingAssetsPath, "Musica");
    public string PistaActual => actual >= pistas.Count ? "sin música" : navidad ? "Jingle Bells y villancicos" : nombres[actual];

    public void Ambiente(string escenario)
    {
        navidad = escenario == "navidad";
        Tocar();
    }

    void Awake()
    {
        yo = this;
        musica = gameObject.AddComponent<AudioSource>();
        musica.loop = true;
        musica.volume = 0.3f;
        efectos = gameObject.AddComponent<AudioSource>();
        voz = gameObject.AddComponent<AudioSource>();
        Agregar("Rock", Clip("musica_rock"));
        Agregar("Electrónica", Clip("musica_electro"));
        Agregar("Barrio", Clip("musica_barrio"));
        actual = PlayerPrefs.GetInt("musica", 0);
        Tocar();
        StartCoroutine(Propias());
    }

    void Agregar(string n, AudioClip c)
    {
        if (c == null) return;
        nombres.Add(n);
        pistas.Add(c);
    }

    /// <summary>Carga los mp3, ogg o wav que el usuario deje en la carpeta Musica.</summary>
    IEnumerator Propias()
    {
        if (!Directory.Exists(CarpetaMusica)) yield break;
        foreach (var ruta in Directory.GetFiles(CarpetaMusica))
        {
            var ext = Path.GetExtension(ruta).ToLowerInvariant();
            var tipo = ext == ".mp3" ? AudioType.MPEG : ext == ".ogg" ? AudioType.OGGVORBIS : ext == ".wav" ? AudioType.WAV : AudioType.UNKNOWN;
            if (tipo == AudioType.UNKNOWN) continue;
            using var pedido = UnityWebRequestMultimedia.GetAudioClip(new System.Uri(ruta).AbsoluteUri, tipo);
            yield return pedido.SendWebRequest();
            if (pedido.result == UnityWebRequest.Result.Success)
                Agregar(Path.GetFileNameWithoutExtension(ruta), DownloadHandlerAudioClip.GetContent(pedido));
        }
        // la primera vez con canciones propias, se usa la primera de ellas
        if (!PlayerPrefs.HasKey("musica") && pistas.Count > 3) actual = 3;
        Tocar();
    }

    void Tocar()
    {
        if (actual >= pistas.Count) { if (actual > pistas.Count) actual = pistas.Count; musica.Stop(); return; }
        var pista = (navidad ? Clip("musica_navidad") : null) ?? pistas[actual];
        if (musica.clip == pista && musica.isPlaying) return;
        musica.clip = pista;
        musica.Play();
    }

    public void SiguientePista()
    {
        navidad = false;   // si elige otra cancion, manda su eleccion
        actual = (actual + 1) % (pistas.Count + 1);
        PlayerPrefs.SetInt("musica", actual);
        Tocar();
    }

    AudioClip Clip(string n)
    {
        if (!clips.TryGetValue(n, out var c)) clips[n] = c = Resources.Load<AudioClip>("Audio/" + n);
        return c;
    }

    public static void Efecto(string n, float volumen = 0.8f)
    {
        if (yo == null) return;
        var c = yo.Clip(n);
        if (c != null) yo.efectos.PlayOneShot(c, volumen);
    }

    public static void Voz(string n)
    {
        if (yo == null) return;
        var c = yo.Clip(n);
        if (c == null) return;
        yo.voz.Stop();
        yo.voz.clip = c;
        yo.voz.Play();
    }
}
