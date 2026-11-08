using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class TrophyUnlockPanel : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private GameObject panelTrofeo;

    [Header("Fondo (fuera del panel, visible desde el inicio)")]
    [SerializeField] private Image fondo;

    [Header("Elementos visuales")]
    [Tooltip("Arrastra aquí todas las decoraciones (confeti, serpentinas, etc.) en orden de aparición")]
    [SerializeField] private RectTransform[] decoraciones;
    [SerializeField] private RectTransform textoTrofeo;
    [SerializeField] private Image trofeoBloqueado;
    [SerializeField] private Image trofeoDesbloqueado;

    [Header("Botón")]
    [SerializeField] private GameObject botonContinuar;

    [Header("Escena siguiente (al pulsar Continuar)")]
    [SerializeField] private string nombreEscenaSiguiente = "Menu";

    [Header("Inicio automático")]
    [Tooltip("Si está activo, la secuencia arranca sola al cargar la escena")]
    [SerializeField] private bool iniciarAutomaticamente = true;
    [Tooltip("Retraso antes de empezar la secuencia (segundos)")]
    [SerializeField] private float retrasoAntesDeIniciar = 0.2f;

    [Header("Fade-in de entrada (opcional)")]
    [Tooltip("Overlay negro a pantalla completa encima de todo. Se desvanece al entrar")]
    [SerializeField] private Image overlayNegro;
    [SerializeField] private float duracionFadeEntrada = 0.5f;

    [Header("Input")]
    [Tooltip("Permitir que un tap en cualquier parte continúe, además del botón")]
    [SerializeField] private bool tapEnCualquierParteContinua = true;

    [Header("Decoraciones")]
    [SerializeField] private float retrasoDecoraciones = 0.2f;
    [SerializeField] private float duracionPopDecoraciones = 0.4f;
    [Tooltip("Tiempo entre la aparición de cada decoración (0 = todas a la vez)")]
    [SerializeField] private float staggerDecoraciones = 0.12f;

    [Header("Texto")]
    [SerializeField] private float retrasoTexto = 0.2f;
    [SerializeField] private float duracionPopTexto = 0.4f;
    [Tooltip("Marcar si quieres que el texto también haga fade además del pop")]
    [SerializeField] private bool textoConFade = false;

    [Header("Trofeo")]
    [SerializeField] private float retrasoBloqueado = 0.3f;
    [SerializeField] private float duracionFadeBloqueado = 0.3f;
    [SerializeField] private float retrasoDesbloqueado = 0.4f;
    [SerializeField] private float duracionPopTrofeo = 0.5f;

    [Header("Audio")]
    [SerializeField] private AudioSource musicaSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip musicaFondo;
    [SerializeField] private AudioClip sonidoPop;
    [Tooltip("Sonido extra para el trofeo (opcional, dejar vacío para reutilizar el pop)")]
    [SerializeField] private AudioClip sonidoTrofeo;
    [Tooltip("Volumen de la música (0-1)")]
    [Range(0f, 1f)]
    [SerializeField] private float volumenMusica = 0.5f;
    [Tooltip("Volumen del sonido pop (0-1)")]
    [Range(0f, 1f)]
    [SerializeField] private float volumenPop = 0.8f;
    [Tooltip("Variación aleatoria del pitch del pop (0 = sin variación)")]
    [Range(0f, 0.5f)]
    [SerializeField] private float variacionPitchPop = 0.1f;
    [Tooltip("Duración del fade in de la música al arrancar (segundos)")]
    [SerializeField] private float duracionFadeInMusica = 1f;
    [Tooltip("Duración del fade out de la música al continuar (segundos)")]
    [SerializeField] private float duracionFadeOutMusica = 0.5f;

    // Estados internos
    private bool secuenciaIniciada = false;
    private bool secuenciaTerminada = false;

    // Diccionario con las escalas originales de cada objeto
    private Dictionary<RectTransform, Vector3> escalasOriginales
        = new Dictionary<RectTransform, Vector3>();

    private void Awake()
    {
        // Guardar escala original de cada decoración
        foreach (var deco in decoraciones)
        {
            if (deco != null && !escalasOriginales.ContainsKey(deco))
                escalasOriginales[deco] = deco.localScale;
        }

        if (textoTrofeo != null && !escalasOriginales.ContainsKey(textoTrofeo))
            escalasOriginales[textoTrofeo] = textoTrofeo.localScale;

        if (trofeoDesbloqueado != null)
        {
            var rt = trofeoDesbloqueado.rectTransform;
            if (!escalasOriginales.ContainsKey(rt))
                escalasOriginales[rt] = rt.localScale;
        }

        // Solo el panel se desactiva; el fondo queda siempre visible
        panelTrofeo.SetActive(false);
    }

    private void Start()
    {
        IniciarMusica();

        if (iniciarAutomaticamente)
            StartCoroutine(ArranqueAutomatico());
    }

    // --------- MÚSICA ----------
    void IniciarMusica()
    {
        if (musicaSource == null || musicaFondo == null) return;

        musicaSource.clip = musicaFondo;
        musicaSource.loop = true;
        musicaSource.volume = 0f;
        musicaSource.Play();

        StartCoroutine(FadeInMusica(volumenMusica, duracionFadeInMusica));
    }

    IEnumerator FadeInMusica(float volumenFinal, float duracion)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (musicaSource == null) yield break;

        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            musicaSource.volume = Mathf.Lerp(0f, volumenFinal, t / duracion);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        musicaSource.volume = volumenFinal;
    }

    IEnumerator FadeOutMusica(float duracion)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (musicaSource == null) yield break;

        float volInicial = musicaSource.volume;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            musicaSource.volume = Mathf.Lerp(volInicial, 0f, t / duracion);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        musicaSource.volume = 0f;
    }

    // --------- ARRANQUE ----------
    IEnumerator ArranqueAutomatico()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // Fade-in desde negro si hay overlay
        if (overlayNegro != null)
        {
            float t = 0f;
            Color c = overlayNegro.color;
            c.a = 1f;
            overlayNegro.color = c;

            while (t < duracionFadeEntrada)
            {
                t += Time.deltaTime;
                c.a = Mathf.Lerp(1f, 0f, t / duracionFadeEntrada);
                overlayNegro.color = c;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
            c.a = 0f;
            overlayNegro.color = c;
            overlayNegro.gameObject.SetActive(false);
        }
        else
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retrasoAntesDeIniciar));
        }

        IniciarSecuencia();
    }

    // --------- INPUT ----------
    void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!secuenciaTerminada) return;
        if (!tapEnCualquierParteContinua) return;

        bool tap =
            Input.GetMouseButtonDown(0) ||
            (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        if (tap)
            Continuar();
    }

    // --------- INICIO DE SECUENCIA ----------
    void IniciarSecuencia()
    {
        if (secuenciaIniciada) return;
        secuenciaIniciada = true;

        panelTrofeo.SetActive(true);
        StartCoroutine(SecuenciaAparicion());
    }

    public void MostrarPanel()
    {
        IniciarSecuencia();
    }

    IEnumerator SecuenciaAparicion()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // El fondo ya está visible, aseguramos alpha 1
        SetAlpha(fondo, 1f);

        foreach (var deco in decoraciones)
        {
            if (deco != null) deco.localScale = Vector3.zero;
        }

        if (textoTrofeo != null)
            textoTrofeo.localScale = Vector3.zero;

        if (textoConFade && textoTrofeo != null)
            SetAlphaTMP(textoTrofeo.GetComponent<TextMeshProUGUI>(), 0f);

        SetAlpha(trofeoBloqueado, 0f);
        trofeoDesbloqueado.transform.localScale = Vector3.zero;
        SetAlpha(trofeoDesbloqueado, 1f);
        botonContinuar.SetActive(false);

        // --- 1. Decoraciones con pop (en cascada) ---
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retrasoDecoraciones));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(PopDecoracionesEnCascada()));

        // --- 2. Texto con pop ---
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retrasoTexto));
        ReproducirPop();   // sonido del texto
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(PopTexto()));

        // --- 3. Silueta bloqueada con fade ---
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retrasoBloqueado));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(FadeIn(trofeoBloqueado, duracionFadeBloqueado)));

        // --- 4. Trofeo dorado con pop ---
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retrasoDesbloqueado));
        // Sonido del trofeo: si asignaste uno distinto, lo usa, si no, el pop
        if (sonidoTrofeo != null)
            ReproducirSonido(sonidoTrofeo, 1f);
        else
            ReproducirPop();

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(PopScaleConRebote(
            trofeoDesbloqueado.rectTransform,
            duracionPopTrofeo
        )));

        // --- 5. Mostrar botón ---
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.3f));
        botonContinuar.SetActive(true);

        secuenciaTerminada = true;
    }

    // -------- Decoraciones en cascada --------
    IEnumerator PopDecoracionesEnCascada()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (decoraciones.Length == 0) yield break;

        for (int i = 0; i < decoraciones.Length; i++)
        {
            if (decoraciones[i] != null)
            {
                ReproducirPop();   // sonido de cada decoración
                StartCoroutine(PopScale(decoraciones[i], duracionPopDecoraciones));
            }

            if (i < decoraciones.Length - 1 && staggerDecoraciones > 0f)
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(staggerDecoraciones));
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(duracionPopDecoraciones));
    }

    // -------- Texto --------
    IEnumerator PopTexto()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (textoTrofeo == null) yield break;

        if (textoConFade)
        {
            StartCoroutine(PopScale(textoTrofeo, duracionPopTexto));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(FadeInTMP(
                textoTrofeo.GetComponent<TextMeshProUGUI>(),
                duracionPopTexto
            )));
        }
        else
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(PopScale(textoTrofeo, duracionPopTexto)));
        }
    }

    // -------- AUDIO SFX --------
    void ReproducirPop()
    {
        ReproducirSonido(sonidoPop, volumenPop);
    }

    void ReproducirSonido(AudioClip clip, float volumen)
    {
        if (sfxSource == null || clip == null) return;

        // Variación de pitch para que no suene idéntico cada vez
        sfxSource.pitch = 1f + Random.Range(-variacionPitchPop, variacionPitchPop);
        sfxSource.PlayOneShot(clip, volumen);
    }

    // -------- Helpers Fade (Image) --------
    IEnumerator FadeIn(Image img, float duracion)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;
        Color c = img.color;
        while (t < duracion)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, t / duracion);
            img.color = c;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        c.a = 1f;
        img.color = c;
    }

    // -------- Helpers Fade (TMP) --------
    IEnumerator FadeInTMP(TextMeshProUGUI tmp, float duracion)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (tmp == null) yield break;
        float t = 0f;
        Color c = tmp.color;
        while (t < duracion)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, t / duracion);
            tmp.color = c;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        c.a = 1f;
        tmp.color = c;
    }

    void SetAlphaTMP(TextMeshProUGUI tmp, float a)
    {
        if (tmp == null) return;
        Color c = tmp.color;
        c.a = a;
        tmp.color = c;
    }

    // -------- Helpers Escala (respetan escala original) --------
    IEnumerator PopScale(RectTransform rt, float duracion)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Vector3 escalaFinal = escalasOriginales.ContainsKey(rt)
            ? escalasOriginales[rt]
            : Vector3.one;

        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float p = t / duracion;
            float factor = EaseOutBack(p);
            rt.localScale = escalaFinal * factor;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        rt.localScale = escalaFinal;
    }

    IEnumerator PopScaleConRebote(RectTransform rt, float duracion)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Vector3 escalaFinal = escalasOriginales.ContainsKey(rt)
            ? escalasOriginales[rt]
            : Vector3.one;

        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float p = t / duracion;
            float factor = EaseOutBackConSobre(p);
            rt.localScale = escalaFinal * factor;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        rt.localScale = escalaFinal;
    }

    float EaseOutBack(float p)
    {
        float c1 = 1.70158f;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
    }

    float EaseOutBackConSobre(float p)
    {
        float c1 = 2.5f;
        float c3 = c1 + 1f;
        float v = 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
        return Mathf.Min(v, 1.15f);
    }

    void SetAlpha(Image img, float a)
    {
        Color c = img.color;
        c.a = a;
        img.color = c;
    }

    // -------- Continuar --------
    public void Continuar()
    {
        StartCoroutine(FadeOutYContinuar());
    }

    IEnumerator FadeOutYContinuar()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(FadeOutMusica(duracionFadeOutMusica)));
        SceneManager.LoadScene(nombreEscenaSiguiente);
    }
}