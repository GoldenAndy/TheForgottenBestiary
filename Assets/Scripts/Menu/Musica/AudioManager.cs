using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Music")]
    public AudioClip musicaMenu;
    public AudioClip musicaJuego;

    [Header("Sonidos UI")]
    public AudioClip sonidoMover;
    public AudioClip sonidoSeleccionar;
    public AudioClip sonidoVolver;

    [SerializeField, Min(0f)] private float duracionFadeMusica = 0.6f;

    private AudioGeneralCatalog catalogo;
    private Coroutine rutinaCambioMusica;
    private readonly HashSet<Object> combatesJefe = new HashSet<Object>();

    public AudioGeneralCatalog Sonidos => catalogo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarInstancia() => Instance = null;

    // Antes de cargar la primera escena, para que sus Start y sus botones ya tengan audio.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CrearSiHaceFalta()
    {
        if (Instance != null || FindObjectOfType<AudioManager>() != null) return;
        new GameObject("AudioManager").AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        catalogo = Resources.Load<AudioGeneralCatalog>("Audio/AudioGeneralCatalog");
        if (catalogo == null)
            Debug.LogError("No se encontró Resources/Audio/AudioGeneralCatalog.", this);

        if (musicSource == null) musicSource = CrearFuente("Musica", true);
        if (sfxSource == null) sfxSource = CrearFuente("Efectos", false);
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        if (catalogo != null)
        {
            if (musicaMenu == null) musicaMenu = catalogo.musicaMenu;
            if (musicaJuego == null) musicaJuego = catalogo.musicaNivel1;
            if (sonidoMover == null) sonidoMover = catalogo.seleccionarMenu;
            if (sonidoSeleccionar == null) sonidoSeleccionar = catalogo.seleccionarMenu;
            if (sonidoVolver == null) sonidoVolver = catalogo.seleccionarMenu;
        }

        CargarVolumenes();
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    private AudioSource CrearFuente(string nombre, bool repetir)
    {
        var objeto = new GameObject(nombre);
        objeto.transform.SetParent(transform, false);
        var fuente = objeto.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = repetir;
        fuente.spatialBlend = 0f;
        return fuente;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= AlCargarEscena;
        Instance = null;
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        combatesJefe.Clear();
        if (escena.name == "MainMenu") ReproducirMusicaMenu();
        else if (escena.name == "Nivel_1" || escena.name == "Nivel_2") ReproducirMusicaJuego();
        else DetenerMusica();
    }

    public void ReproducirMusicaMenu() => ReproducirMusica(musicaMenu);

    public void ReproducirMusicaJuego()
    {
        if (combatesJefe.Count > 0) return;
        string escena = SceneManager.GetActiveScene().name;
        AudioClip clip = escena == "Nivel_2" ? catalogo?.musicaNivel2 : musicaJuego;
        ReproducirMusica(clip);
    }

    public void ComenzarMusicaJefe(Object combate)
    {
        if (combate == null) return;
        combatesJefe.Add(combate);
        ReproducirMusica(catalogo?.musicaJefe);
    }

    public void FinalizarMusicaJefe(Object combate)
    {
        if (combate == null) return;
        combatesJefe.Remove(combate);
        if (combatesJefe.Count == 0) ReproducirMusicaJuego();
    }

    public void ReproducirMusica(AudioClip clip, bool usarFade = true)
    {
        if (clip == null || musicSource == null) return;
        if (rutinaCambioMusica != null)
        {
            StopCoroutine(rutinaCambioMusica);
            rutinaCambioMusica = null;
        }
        if (musicSource.clip == clip && musicSource.isPlaying)
        {
            musicSource.volume = ObtenerVolumenMusica();
            return;
        }

        if (usarFade && duracionFadeMusica > 0f && musicSource.isPlaying)
            rutinaCambioMusica = StartCoroutine(CambiarMusicaConFade(clip));
        else
        {
            musicSource.Stop();
            musicSource.clip = clip;
            musicSource.volume = ObtenerVolumenMusica();
            musicSource.Play();
        }
    }

    private IEnumerator CambiarMusicaConFade(AudioClip nuevaMusica)
    {
        float inicial = musicSource.isPlaying ? musicSource.volume : 0f;
        float tiempo = 0f;
        while (musicSource.isPlaying && tiempo < duracionFadeMusica)
        {
            tiempo += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(inicial, 0f, Mathf.Clamp01(tiempo / duracionFadeMusica));
            yield return null;
        }

        musicSource.Stop();
        musicSource.clip = nuevaMusica;
        musicSource.volume = 0f;
        musicSource.Play();

        tiempo = 0f;
        while (tiempo < duracionFadeMusica)
        {
            tiempo += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(0f, ObtenerVolumenMusica(), Mathf.Clamp01(tiempo / duracionFadeMusica));
            yield return null;
        }
        musicSource.volume = ObtenerVolumenMusica();
        rutinaCambioMusica = null;
    }

    public void DetenerMusica()
    {
        if (rutinaCambioMusica != null)
        {
            StopCoroutine(rutinaCambioMusica);
            rutinaCambioMusica = null;
        }
        if (musicSource != null) musicSource.Stop();
    }

    public void SonidoMover() => ReproducirSFX(sonidoMover, 0.35f);
    public void SonidoSeleccionar() => ReproducirSFX(sonidoSeleccionar, 0.7f);
    public void SonidoVolver() => ReproducirSFX(sonidoVolver, 0.55f);
    public void SonidoSalto(AudioClip alternativo = null) => ReproducirSFX(catalogo != null && catalogo.jugadorSalto != null ? catalogo.jugadorSalto : alternativo);
    public void SonidoEspada(AudioClip alternativo = null) => ReproducirSFX(catalogo != null && catalogo.espadaAire != null ? catalogo.espadaAire : alternativo);
    public void SonidoImpactoEspada() => ReproducirSFX(catalogo?.espadaImpacto, 0.8f);
    public void SonidoJugadorDano(AudioClip alternativo = null) => ReproducirSFX(catalogo != null && catalogo.jugadorDano != null ? catalogo.jugadorDano : alternativo);
    public void SonidoJugadorMuerte(AudioClip alternativo = null) => ReproducirSFX(catalogo != null && catalogo.jugadorMuerte != null ? catalogo.jugadorMuerte : alternativo);
    public void SonidoEnemigoDano() => ReproducirSFX(catalogo?.enemigoDano, 0.75f);
    public void SonidoEnemigoMuerte() => ReproducirSFX(catalogo?.enemigoMuerte, 0.8f);
    public void SonidoGema(AudioClip alternativo = null) => ReproducirSFX(catalogo != null && catalogo.recogerGema != null ? catalogo.recogerGema : alternativo);
    public void SonidoCereza(AudioClip alternativo = null) => ReproducirSFX(catalogo != null && catalogo.recogerCereza != null ? catalogo.recogerCereza : alternativo);
    public void SonidoBestiario() => ReproducirSFX(catalogo?.abrirBestiario, 0.7f);
    public void SonidoVictoria() => ReproducirSFX(catalogo?.victoria);

    public void ReproducirSFX(AudioClip clip, float multiplicadorVolumen = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(multiplicadorVolumen));
    }

    public void CambiarVolumenMusica(float volumen)
    {
        volumen = Mathf.Clamp01(volumen);
        PlayerPrefs.SetFloat("VolumenMusica", volumen);
        PlayerPrefs.Save();
        if (musicSource != null && rutinaCambioMusica == null) musicSource.volume = volumen;
    }

    public void CambiarVolumenSFX(float volumen)
    {
        volumen = Mathf.Clamp01(volumen);
        PlayerPrefs.SetFloat("VolumenSFX", volumen);
        PlayerPrefs.Save();
        if (sfxSource != null) sfxSource.volume = volumen;
    }

    private void CargarVolumenes()
    {
        musicSource.volume = ObtenerVolumenMusica();
        sfxSource.volume = ObtenerVolumenSFX();
    }

    public float ObtenerVolumenMusica() => PlayerPrefs.GetFloat("VolumenMusica", 0.7f);
    public float ObtenerVolumenSFX() => PlayerPrefs.GetFloat("VolumenSFX", 1f);
}
