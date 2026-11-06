using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class DialogueLineTutorial
{
    [TextArea(2, 4)] public string text;

    [Header("Guía")]
    public Sprite guiaSprite;

    [Header("Voz del Guía")]
    public AudioClip audioVoz;

    [Header("Fondo y música")]
    public Sprite fondoEscena;
    public AudioClip musicaEscena;

    [Header("Oveja")]
    public bool mostrarOveja = false;
    public Sprite spriteOveja;
}

public class GameManagerOveja : MonoBehaviour
{
    public static bool tutorialYaVisto = false;

    // ==================== GAMEPLAY ====================
    [Header("Oveja (gameplay)")]
    public SpriteRenderer ovejaRenderer;
    public Sprite ovejaConLana;
    public Sprite ovejaPelona;

    [Header("Líneas")]
    public LineaSegmentos[] lineas;

    [Header("HUD")]
    public HUDOveja hud;

    [Header("Sistema de Errores y Paneles")]
    public TextMeshProUGUI textoErrores;
    public GameObject panelDerrota;
    public int maxErrores = 3;

    private int erroresActuales = 0;
    private bool juegoPerdido = false;

    [Header("Panel de victoria")]
    public GameObject panelVictoria;
    public float delayPanel = 1.5f;

    [Header("Sonidos de Victoria y Derrota")]
    public AudioClip sonidoVictoria;
    [Range(0f, 1f)] public float volumenVictoria = 1f;

    [Header("Voces de los Paneles")]
    public AudioClip vozVictoria;
    public AudioClip vozDerrota;

    [Header("Siguiente escena")]
    public string nombreSiguienteEscena = "";

    // ==================== TUTORIAL ====================
    [Header("=== TUTORIAL ===")]
    public bool ejecutarTutorial = true;

    [Header("Tutorial - Objetos a ocultar durante el tutorial")]
    public GameObject[] objetosOcultosDuranteTutorial;

    [Header("Tutorial - Panel")]
    public GameObject panelTutorial;

    [Header("Tutorial - Guía")]
    public Image imagenGuiaTutorial;
    public TextMeshProUGUI textoGuiaTutorial;

    [Header("Tutorial - Fondo")]
    public Image imagenFondoTutorial;
    public float duracionFadeFondo = 0.25f;

    [Header("Tutorial - Tamaño guía")]
    public float guiaAlturaObjetivo = 700f;
    public float guiaAnchoMaximo = 700f;
    public bool guiaPreserveAspect = true;

    [Header("Tutorial - Música")]
    public AudioSource audioTutorialA;
    public AudioSource audioTutorialB;
    public AudioClip musicaInicialTutorial;
    public float duracionCrossfade = 1.5f;
    [Range(0f, 1f)] public float volumenMusica = 0.6f;

    [Header("Tutorial - Voz")]
    public AudioSource audioVozSource;

    [Header("Tutorial - Diálogos")]
    public DialogueLineTutorial[] dialogosTutorial;

    [Header("Tutorial - Tipeo")]
    public float velocidadTipeo = 0.03f;
    public float pausaPuntuacion = 0.25f;

    [Header("Tutorial - Oveja")]
    public Image ovejaTutorialRenderer;
    public SpriteRenderer spriteDefaultOvejaTutorial;

    // ==================== ESTADO INTERNO ====================
    private int lineasCompletadas = 0;
    private bool terminado = false;
    private bool juegoIniciado = false;

    private int indiceTutorial = -1;
    private bool tutorialActivo = false;
    private bool enTransicionFondo = false;
    private bool estaEscribiendo = false;
    private Coroutine corrutinaTipeo;
    private TextMeshProUGUI textoActualTMP;

    private AudioSource fuenteActiva, fuenteInactiva;
    private Coroutine corrutinaCrossfade;

    private bool audioReproduciendo = false;
    private bool esperandoAvanceAuto = false;
    private Coroutine corrutinaEsperaAuto;

    public bool TutorialActivo => tutorialActivo;
    public bool JuegoTerminado => terminado || juegoPerdido;

    // ==================== START ====================
    void Start()
    {
        lineasCompletadas = 0;
        terminado = false;
        juegoIniciado = false;

        erroresActuales = 0;
        juegoPerdido = false;

        if (panelDerrota != null) panelDerrota.SetActive(false);
        if (panelVictoria != null) panelVictoria.SetActive(false);
        ActualizarTextoErrores();

        if (ovejaRenderer != null) ovejaRenderer.gameObject.SetActive(false);

        OcultarObjetosGameplay();

        if (audioVozSource != null)
        {
            audioVozSource.loop = false;
            audioVozSource.playOnAwake = false;
        }

        // --- ¡AQUÍ ESTÁ LA SOLUCIÓN! ---
        // Iniciamos la música siempre, sin importar si hay tutorial o no
        IniciarMusicaTutorial();

        if (tutorialYaVisto)
            ejecutarTutorial = false;

        if (ejecutarTutorial && dialogosTutorial != null && dialogosTutorial.Length > 0)
            IniciarTutorial();
        else
            IniciarJuego();
    }

    void OcultarObjetosGameplay()
    {
        if (objetosOcultosDuranteTutorial == null) return;
        foreach (var obj in objetosOcultosDuranteTutorial)
            if (obj != null) obj.SetActive(false);
    }

    void MostrarObjetosGameplay()
    {
        if (objetosOcultosDuranteTutorial == null) return;
        foreach (var obj in objetosOcultosDuranteTutorial)
            if (obj != null) obj.SetActive(true);
    }

    void OcultarLineasDeJuego()
    {
        if (lineas == null) return;
        foreach (var l in lineas)
            if (l != null) l.gameObject.SetActive(false);
    }

    // ==================== TUTORIAL ====================
    void IniciarTutorial()
    {
        tutorialActivo = true;
        indiceTutorial = -1;

        if (panelTutorial != null) panelTutorial.SetActive(true);
        if (ovejaTutorialRenderer != null) ovejaTutorialRenderer.gameObject.SetActive(false);

        // Eliminamos la llamada a IniciarMusicaTutorial() de aquí porque ya se llama en el Start()
        SiguienteDialogoTutorial();
    }

    void SiguienteDialogoTutorial()
    {
        if (dialogosTutorial == null || dialogosTutorial.Length == 0) { TerminarTutorial(); return; }

        indiceTutorial++;
        if (indiceTutorial >= dialogosTutorial.Length) { TerminarTutorial(); return; }

        MostrarLineaTutorial(dialogosTutorial[indiceTutorial]);
    }

    void MostrarLineaTutorial(DialogueLineTutorial linea)
    {
        DetenerTipeo();
        DetenerVoz();
        CancelarEsperaAuto();

        if (linea.fondoEscena != null && imagenFondoTutorial != null)
            StartCoroutine(CambiarFondoConFade(linea.fondoEscena));

        if (linea.musicaEscena != null)
            CambiarMusica(linea.musicaEscena);

        if (ovejaTutorialRenderer != null)
        {
            if (linea.mostrarOveja)
            {
                ovejaTutorialRenderer.gameObject.SetActive(true);
                if (linea.spriteOveja != null)
                    ovejaTutorialRenderer.sprite = linea.spriteOveja;
                else if (spriteDefaultOvejaTutorial != null && spriteDefaultOvejaTutorial.sprite != null)
                    ovejaTutorialRenderer.sprite = spriteDefaultOvejaTutorial.sprite;
            }
            else
            {
                ovejaTutorialRenderer.gameObject.SetActive(false);
            }
        }

        if (linea.guiaSprite != null && imagenGuiaTutorial != null)
        {
            imagenGuiaTutorial.sprite = linea.guiaSprite;
            AplicarTamañoGuia();
        }

        if (linea.audioVoz != null && audioVozSource != null)
        {
            audioVozSource.clip = linea.audioVoz;
            audioVozSource.Play();
            audioReproduciendo = true;
        }

        if (textoGuiaTutorial != null)
            IniciarTipeo(textoGuiaTutorial, linea.text);

        StartCoroutine(EsperarFinVozYTexto());
    }

    void AplicarTamañoGuia()
    {
        if (imagenGuiaTutorial == null || imagenGuiaTutorial.sprite == null) return;
        Sprite sprite = imagenGuiaTutorial.sprite;
        float aspectSprite = sprite.rect.width / sprite.rect.height;
        float alto = guiaAlturaObjetivo;
        float ancho = alto * aspectSprite;
        if (ancho > guiaAnchoMaximo) { ancho = guiaAnchoMaximo; alto = ancho / aspectSprite; }
        imagenGuiaTutorial.preserveAspect = guiaPreserveAspect;
        imagenGuiaTutorial.rectTransform.sizeDelta = new Vector2(ancho, alto);
    }

    void Update()
    {
        if (tutorialActivo)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido)
            {
                if (audioVozSource != null && audioVozSource.isPlaying) audioVozSource.Pause();
                return;
            }
            else
            {
                if (audioVozSource != null && audioReproduciendo && !audioVozSource.isPlaying) audioVozSource.UnPause();
            }

            ActualizarTutorial();
        }
        else if (terminado && panelVictoria != null && panelVictoria.activeSelf)
        {
            bool tap = Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

            if (tap)
            {
                panelVictoria.SetActive(false);
                IrASiguienteEscena();
            }
        }
    }

    void ActualizarTutorial()
    {
        if (enTransicionFondo) return;
        bool tap = Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
        if (!tap) return;

        if (estaEscribiendo)
        {
            CompletarTipeo();
            DetenerVoz();
            if (!esperandoAvanceAuto) IniciarEsperaAuto();
        }
        else if (audioReproduciendo)
        {
            DetenerVoz();
            CancelarEsperaAuto();
            SiguienteDialogoTutorial();
        }
        else if (esperandoAvanceAuto)
        {
            CancelarEsperaAuto();
            SiguienteDialogoTutorial();
        }
        else
        {
            SiguienteDialogoTutorial();
        }
    }

    // ==================== LÓGICA DE VOZ Y ESPERA ====================

    void DetenerVoz()
    {
        if (audioVozSource != null) audioVozSource.Stop();
        audioReproduciendo = false;
    }

    void IniciarEsperaAuto()
    {
        CancelarEsperaAuto();
        corrutinaEsperaAuto = StartCoroutine(EsperarYAvanzar());
    }

    void CancelarEsperaAuto()
    {
        esperandoAvanceAuto = false;
        if (corrutinaEsperaAuto != null)
        {
            StopCoroutine(corrutinaEsperaAuto);
            corrutinaEsperaAuto = null;
        }
    }

    IEnumerator EsperarFinVozYTexto()
    {
        float tiempoSeguridad = 30f;
        float tiempoTranscurrido = 0f;

        while ((estaEscribiendo || audioReproduciendo) && tiempoTranscurrido < tiempoSeguridad)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido)
            {
                yield return null;
                continue;
            }

            if (audioReproduciendo)
            {
                if (audioVozSource == null || !audioVozSource.isPlaying)
                {
                    audioReproduciendo = false;
                }
            }

            tiempoTranscurrido += Time.deltaTime;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        audioReproduciendo = false;
        estaEscribiendo = false;

        if (!esperandoAvanceAuto && tutorialActivo)
        {
            IniciarEsperaAuto();
        }
    }

    IEnumerator EsperarYAvanzar()
    {
        esperandoAvanceAuto = true;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(2f));

        if (esperandoAvanceAuto)
        {
            esperandoAvanceAuto = false;
            SiguienteDialogoTutorial();
        }
    }

    // ==================== MÚSICA TUTORIAL ====================
    void IniciarMusicaTutorial()
    {
        if (audioTutorialA == null || audioTutorialB == null) return;
        audioTutorialA.volume = 0f;
        audioTutorialB.volume = 0f;
        fuenteActiva = audioTutorialA;
        fuenteInactiva = audioTutorialB;

        if (musicaInicialTutorial != null)
        {
            fuenteActiva.clip = musicaInicialTutorial;
            fuenteActiva.loop = true;
            fuenteActiva.Play();
            StartCoroutine(FadeVolumen(fuenteActiva, 0f, volumenMusica, duracionCrossfade));
        }
    }

    void CambiarMusica(AudioClip nuevoClip)
    {
        if (audioTutorialA == null || audioTutorialB == null) return;
        if (fuenteActiva != null && fuenteActiva.clip == nuevoClip && fuenteActiva.isPlaying) return;
        if (corrutinaCrossfade != null) { StopCoroutine(corrutinaCrossfade); corrutinaCrossfade = null; }
        corrutinaCrossfade = StartCoroutine(CrossfadeMusica(nuevoClip));
    }

    IEnumerator CrossfadeMusica(AudioClip nuevoClip)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;

        AudioSource saliente = fuenteActiva;
        AudioSource entrante = fuenteInactiva;
        if (entrante == null) yield break;

        entrante.clip = nuevoClip;
        entrante.loop = true;
        entrante.volume = 0f;
        entrante.Play();

        float volumenSaliente = saliente != null ? saliente.volume : 0f;
        float t = 0f;
        while (t < duracionCrossfade)
        {
            t += Time.deltaTime;
            float p = t / duracionCrossfade;
            if (saliente != null) saliente.volume = Mathf.Lerp(volumenSaliente, 0f, p);
            entrante.volume = Mathf.Lerp(0f, volumenMusica, p);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        if (saliente != null) { saliente.volume = 0f; saliente.Stop(); }
        entrante.volume = volumenMusica;
        fuenteActiva = entrante;
        fuenteInactiva = saliente;
        corrutinaCrossfade = null;
    }

    IEnumerator FadeVolumen(AudioSource fuente, float desde, float hasta, float duracion)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (fuente == null) yield break;
        float t = 0f;
        fuente.volume = desde;
        while (t < duracion) { t += Time.deltaTime; fuente.volume = Mathf.Lerp(desde, hasta, t / duracion); yield return global::Santiago.Pausa.PausaGlobal.Esperar(null); }
        fuente.volume = hasta;
    }

    // ==================== TIPEO ====================
    void IniciarTipeo(TextMeshProUGUI tmp, string texto)
    {
        if (tmp == null) return;
        textoActualTMP = tmp;
        tmp.text = texto;
        tmp.ForceMeshUpdate();
        tmp.maxVisibleCharacters = 0;
        estaEscribiendo = true;
        corrutinaTipeo = StartCoroutine(EfectoTipeo(tmp));
    }

    IEnumerator EfectoTipeo(TextMeshProUGUI tmp)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (tmp == null) yield break;

        tmp.ForceMeshUpdate();
        int totalCaracteres = tmp.textInfo.characterCount;

        for (int i = 0; i <= totalCaracteres; i++)
        {
            tmp.maxVisibleCharacters = i;
            tmp.ForceMeshUpdate();

            if (i < totalCaracteres)
            {
                char c = tmp.textInfo.characterInfo[i].character;
                if (c == '.' || c == '!' || c == '?' || c == '…')
                {
                    yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(velocidadTipeo + pausaPuntuacion));
                    continue;
                }
            }
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(velocidadTipeo));
        }

        tmp.maxVisibleCharacters = totalCaracteres;
        estaEscribiendo = false;
        corrutinaTipeo = null;
    }

    void CompletarTipeo()
    {
        if (corrutinaTipeo != null) { StopCoroutine(corrutinaTipeo); corrutinaTipeo = null; }
        if (textoActualTMP != null) { textoActualTMP.ForceMeshUpdate(); textoActualTMP.maxVisibleCharacters = textoActualTMP.textInfo.characterCount; }
        estaEscribiendo = false;
    }

    void DetenerTipeo()
    {
        if (corrutinaTipeo != null) { StopCoroutine(corrutinaTipeo); corrutinaTipeo = null; }
        estaEscribiendo = false;
    }

    // ==================== FONDO ====================
    IEnumerator CambiarFondoConFade(Sprite nuevoFondo)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (imagenFondoTutorial == null) yield break;
        enTransicionFondo = true;

        float t = 0f;
        Color c = imagenFondoTutorial.color;
        while (t < duracionFadeFondo) { t += Time.deltaTime; c.a = Mathf.Lerp(1f, 0f, t / duracionFadeFondo); imagenFondoTutorial.color = c; yield return global::Santiago.Pausa.PausaGlobal.Esperar(null); }
        c.a = 0f; imagenFondoTutorial.color = c;
        imagenFondoTutorial.sprite = nuevoFondo;

        t = 0f;
        while (t < duracionFadeFondo) { t += Time.deltaTime; c.a = Mathf.Lerp(0f, 1f, t / duracionFadeFondo); imagenFondoTutorial.color = c; yield return global::Santiago.Pausa.PausaGlobal.Esperar(null); }
        c.a = 1f; imagenFondoTutorial.color = c;
        enTransicionFondo = false;
    }

    // ==================== FIN DEL TUTORIAL ====================
    void TerminarTutorial()
    {
        tutorialActivo = false;
        DetenerTipeo();
        DetenerVoz();
        if (panelTutorial != null) panelTutorial.SetActive(false);
        if (ovejaTutorialRenderer != null) ovejaTutorialRenderer.gameObject.SetActive(false);

        tutorialYaVisto = true;

        IniciarJuego();
    }

    public void SaltarTutorial()
    {
        if (!tutorialActivo) return;
        StopAllCoroutines();
        TerminarTutorial();
    }

    // ==================== INICIAR JUEGO ====================
    void IniciarJuego()
    {
        if (juegoIniciado) return;
        juegoIniciado = true;

        lineasCompletadas = 0;
        terminado = false;
        juegoPerdido = false;

        if (panelTutorial != null) panelTutorial.SetActive(false);
        if (panelDerrota != null) panelDerrota.SetActive(false);
        if (panelVictoria != null) panelVictoria.SetActive(false);

        MostrarObjetosGameplay();

        if (ovejaRenderer != null)
        {
            ovejaRenderer.gameObject.SetActive(true);
            if (ovejaConLana) ovejaRenderer.sprite = ovejaConLana;
        }

        if (hud) hud.Actualizar(0);
        ActualizarTextoErrores();
    }

    // ==================== GAMEPLAY Y ERRORES ====================
    public void LineaCompletada(LineaSegmentos l)
    {
        if (!juegoIniciado || JuegoTerminado) return;

        lineasCompletadas++;
        if (hud) hud.Actualizar(lineasCompletadas);

        if (lineasCompletadas >= lineas.Length)
        {
            terminado = true;
            if (ovejaRenderer && ovejaPelona) ovejaRenderer.sprite = ovejaPelona;
            Invoke(nameof(MostrarPanel), delayPanel);
        }
    }

    void MostrarPanel()
    {
        if (panelVictoria) panelVictoria.SetActive(true);
        if (sonidoVictoria) AudioSource.PlayClipAtPoint(sonidoVictoria, Camera.main.transform.position, volumenVictoria);

        if (ovejaRenderer != null) ovejaRenderer.sortingOrder = -1;

        OcultarLineasDeJuego();

        if (vozVictoria != null && audioVozSource != null)
        {
            audioVozSource.clip = vozVictoria;
            audioVozSource.loop = false;
            audioVozSource.Play();
        }
    }

    public void RegistrarError()
    {
        if (JuegoTerminado) return;

        erroresActuales++;
        ActualizarTextoErrores();

        if (erroresActuales >= maxErrores)
        {
            juegoPerdido = true;
            if (panelDerrota != null) panelDerrota.SetActive(true);

            if (ovejaRenderer != null) ovejaRenderer.sortingOrder = -1;

            OcultarLineasDeJuego();

            if (vozDerrota != null && audioVozSource != null)
            {
                audioVozSource.clip = vozDerrota;
                audioVozSource.loop = false;
                audioVozSource.Play();
            }
        }
    }

    void ActualizarTextoErrores()
    {
        if (textoErrores != null)
            textoErrores.text = $"Errores: {erroresActuales}/{maxErrores}";
    }

    public void ReintentarNivel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void IrASiguienteEscena()
    {
        if (string.IsNullOrEmpty(nombreSiguienteEscena)) return;
        SceneManager.LoadScene(nombreSiguienteEscena);
    }
}