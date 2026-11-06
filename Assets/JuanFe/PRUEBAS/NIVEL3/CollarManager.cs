using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using TMPro;

public class CollarManager : MonoBehaviour
{
    [Header("Collares")]
    public RectTransform collarIzquierda;
    public RectTransform collarDerecha;
    public GameObject collarFinal;

    [Header("Botones")]
    public Button botonIzquierda;
    public Button botonDerecha;
    public Image fondoBotonIzquierda;
    public Image fondoBotonDerecha;

    [Header("Colores de los Botones")]
    public Color colorResaltado = Color.yellow;
    public Color colorNormal = Color.white;
    public Color colorError = Color.red;

    [Header("Configuración Simón Dice")]
    public int totalRondas = 3;
    public int longitudSecuenciaInicial = 4;
    public float tiempoEncendido = 0.5f;
    public float tiempoApagado = 0.2f;

    [Header("Sistema de Errores y Paneles")]
    public TextMeshProUGUI textoErrores;
    public GameObject panelDerrota;
    public GameObject panelVictoria;
    public float delayPanelVictoria = 2.5f;

    private int erroresActuales = 0;
    private int maxErrores = 3;

    [Header("Siguiente Escena")]
    public string nombreSiguienteEscena = "";
    public float delaySiguienteEscena = 3f;

    [Header("Guía y Diálogos")]
    public Image imagenGuia;
    public TextMeshProUGUI textoGuia;
    public DialogueData[] dialogos;

    [Header("Música de Fondo")]
    public AudioSource fuenteMusica;
    public AudioClip clipMusicaFondo;

    [Header("Sonidos de Interfaz")]
    public AudioSource audioSource; // Para los sonidos de los botones
    public AudioClip sonidoSecuencia;
    public AudioClip sonidoAcierto;
    public AudioClip sonidoError;
    public AudioClip sonidoRondaCompletada;

    [Header("Voz de los Diálogos y Paneles")]
    [Tooltip("AudioSource exclusivo para las voces. No poner en Loop.")]
    public AudioSource audioVozSource;

    [Header("Voces de Fin de Juego")]
    public AudioClip vozVictoria;
    public AudioClip vozDerrota;

    // Variables internas
    private int rondaActual = 0;
    private List<bool> secuenciaActual = new List<bool>();
    private int indiceJugador = 0;

    private bool aceptandoInput = false;
    private bool juegoTerminado = false;

    // Control de diálogos y voces
    private enum EstadoDialogo { Ninguno, Intro, Ronda, Final }
    private EstadoDialogo estadoActualDialogo = EstadoDialogo.Ninguno;
    private bool mostrandoDialogo = false;
    private bool audioReproduciendo = false;
    private bool esperandoAvanceAuto = false;

    private Coroutine corrutinaTipeo;
    private Coroutine corrutinaEsperaAuto;
    private TextMeshProUGUI textoActualTMP;

    private bool estaEscribiendo = false;

    private Vector2 posOriginalIzq;
    private Vector2 posOriginalDer;
    private Vector2 posObjetivoIzq;
    private Vector2 posObjetivoDer;

    [System.Serializable]
    public class DialogueData
    {
        public Sprite spriteGuia;
        [TextArea(2, 4)] public string texto;

        [Header("Voz del Guía")]
        public AudioClip audioVoz;
    }

    void Start()
    {
        posOriginalIzq = collarIzquierda.anchoredPosition;
        posOriginalDer = collarDerecha.anchoredPosition;
        posObjetivoIzq = new Vector2(0, posOriginalIzq.y);
        posObjetivoDer = new Vector2(0, posOriginalDer.y);

        collarFinal.SetActive(false);

        if (panelDerrota != null) panelDerrota.SetActive(false);
        if (panelVictoria != null) panelVictoria.SetActive(false);

        erroresActuales = 0;
        ActualizarTextoErrores();

        botonIzquierda.onClick.AddListener(() => PresionarBoton(true));
        botonDerecha.onClick.AddListener(() => PresionarBoton(false));

        if (fuenteMusica != null && clipMusicaFondo != null)
        {
            fuenteMusica.clip = clipMusicaFondo;
            fuenteMusica.loop = true;
            fuenteMusica.Play();
        }

        if (audioVozSource != null)
        {
            audioVozSource.loop = false;
            audioVozSource.playOnAwake = false;
        }

        MostrarDialogo(0, EstadoDialogo.Intro);
    }

    void Update()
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

        bool tap = Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
        if (!tap) return;

        if (mostrandoDialogo)
        {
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
                FinalizarDialogoActual();
            }
            else if (esperandoAvanceAuto)
            {
                CancelarEsperaAuto();
                FinalizarDialogoActual();
            }
            else
            {
                FinalizarDialogoActual();
            }
            return;
        }

        if (juegoTerminado && panelVictoria != null && panelVictoria.activeSelf)
        {
            panelVictoria.SetActive(false);
            IrASiguienteEscena();
        }
    }

    // ==================== FLUJO DEL JUEGO ====================

    void IniciarRonda()
    {
        if (juegoTerminado) return;

        aceptandoInput = false;
        indiceJugador = 0;
        secuenciaActual.Clear();

        int longitud = longitudSecuenciaInicial + rondaActual;
        for (int i = 0; i < longitud; i++)
        {
            secuenciaActual.Add(Random.value > 0.5f);
        }

        StartCoroutine(ReproducirSecuencia());
    }

    IEnumerator ReproducirSecuencia()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.5f));

        foreach (bool esIzquierda in secuenciaActual)
        {
            Image boton = esIzquierda ? fondoBotonIzquierda : fondoBotonDerecha;

            if (audioSource != null && sonidoSecuencia != null)
                audioSource.PlayOneShot(sonidoSecuencia);

            boton.color = colorResaltado;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(tiempoEncendido));

            boton.color = colorNormal;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(tiempoApagado));
        }

        aceptandoInput = true;
    }

    public void PresionarBoton(bool esIzquierda)
    {
        if (!aceptandoInput || juegoTerminado) return;

        Image botonPresionado = esIzquierda ? fondoBotonIzquierda : fondoBotonDerecha;

        if (esIzquierda == secuenciaActual[indiceJugador])
        {
            if (audioSource != null && sonidoAcierto != null)
                audioSource.PlayOneShot(sonidoAcierto);

            StartCoroutine(FeedbackBotonExitoso(botonPresionado));

            indiceJugador++;

            if (indiceJugador >= secuenciaActual.Count)
            {
                aceptandoInput = false;
                RondaCompletada();
            }
        }
        else
        {
            if (audioSource != null && sonidoError != null)
                audioSource.PlayOneShot(sonidoError);

            aceptandoInput = false;

            erroresActuales++;
            ActualizarTextoErrores();

            if (erroresActuales >= maxErrores)
            {
                StartCoroutine(GameOver());
            }
            else
            {
                StartCoroutine(FalloRonda(botonPresionado));
            }
        }
    }

    void RondaCompletada()
    {
        if (audioSource != null && sonidoRondaCompletada != null)
            audioSource.PlayOneShot(sonidoRondaCompletada);

        rondaActual++;
        MoverCollares();

        if (rondaActual >= totalRondas)
        {
            TerminarJuego();
        }
        else
        {
            MostrarDialogo(rondaActual, EstadoDialogo.Ronda);
        }
    }

    IEnumerator FalloRonda(Image boton)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        boton.color = colorError;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.5f));
        boton.color = colorNormal;

        Invoke(nameof(IniciarRonda), 1f);
    }

    IEnumerator GameOver()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;

        fondoBotonIzquierda.color = colorError;
        fondoBotonDerecha.color = colorError;

        juegoTerminado = true;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(1f));

        if (panelDerrota != null) panelDerrota.SetActive(true);

        StartCoroutine(FadeOutMusica(1f));

        // --- VOZ DE DERROTA ---
        if (vozDerrota != null && audioVozSource != null)
        {
            audioVozSource.clip = vozDerrota;
            audioVozSource.Play();
        }
    }

    // ==================== SISTEMA DE DIÁLOGOS ====================

    void MostrarDialogo(int indice, EstadoDialogo nuevoEstado)
    {
        if (dialogos == null || indice >= dialogos.Length || indice < 0) return;

        estadoActualDialogo = nuevoEstado;
        mostrandoDialogo = true;

        DetenerTipeo();
        DetenerVoz();
        CancelarEsperaAuto();

        if (imagenGuia != null && dialogos[indice].spriteGuia != null)
            imagenGuia.sprite = dialogos[indice].spriteGuia;

        if (dialogos[indice].audioVoz != null && audioVozSource != null)
        {
            audioVozSource.clip = dialogos[indice].audioVoz;
            audioVozSource.Play();
            audioReproduciendo = true;
        }

        if (textoGuia != null)
            IniciarTipeo(textoGuia, dialogos[indice].texto);

        StartCoroutine(EsperarFinVozYTexto());
    }

    void FinalizarDialogoActual()
    {
        mostrandoDialogo = false;
        EstadoDialogo estadoTemp = estadoActualDialogo;
        estadoActualDialogo = EstadoDialogo.Ninguno;

        if (estadoTemp == EstadoDialogo.Intro || estadoTemp == EstadoDialogo.Ronda)
        {
            IniciarRonda();
        }
        else if (estadoTemp == EstadoDialogo.Final)
        {
            // Cuando termina el último diálogo, esperamos el delay y mostramos el panel
            Invoke(nameof(MostrarPanelVictoria), delayPanelVictoria);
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

        if (!esperandoAvanceAuto && mostrandoDialogo)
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
            FinalizarDialogoActual();
        }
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
                    yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.03f + 0.25f));
                    continue;
                }
            }
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.03f));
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

    // ==================== VISUALES Y EXTRAS ====================

    IEnumerator FadeOutMusica(float duracion)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (fuenteMusica == null) yield break;

        float volumenInicial = fuenteMusica.volume;
        float t = 0;

        while (t < duracion)
        {
            t += Time.deltaTime;
            fuenteMusica.volume = Mathf.Lerp(volumenInicial, 0f, t / duracion);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        fuenteMusica.Stop();
        fuenteMusica.volume = volumenInicial;
    }

    void ActualizarTextoErrores()
    {
        if (textoErrores != null)
            textoErrores.text = $"Movimientos erróneos: {erroresActuales}/{maxErrores}";
    }

    void MoverCollares()
    {
        float porcentaje = (float)rondaActual / totalRondas;
        collarIzquierda.anchoredPosition = Vector2.Lerp(posOriginalIzq, posObjetivoIzq, porcentaje);
        collarDerecha.anchoredPosition = Vector2.Lerp(posOriginalDer, posObjetivoDer, porcentaje);
    }

    IEnumerator FeedbackBotonExitoso(Image boton)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        boton.color = colorResaltado;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.15f));
        boton.color = colorNormal;
    }

    void TerminarJuego()
    {
        juegoTerminado = true;

        collarIzquierda.gameObject.SetActive(false);
        collarDerecha.gameObject.SetActive(false);
        collarFinal.SetActive(true);

        // 1. Mostramos el último diálogo. 
        // (El panel NO se muestra aquí, se muestra cuando este diálogo termine)
        MostrarDialogo(dialogos.Length - 1, EstadoDialogo.Final);

        StartCoroutine(AnimacionAparicionFinal());
        StartCoroutine(FadeOutMusica(1.5f));
    }

    void MostrarPanelVictoria()
    {
        if (panelVictoria != null) panelVictoria.SetActive(true);

        // 2. Aquí suena la voz de victoria, justo cuando aparece el panel
        if (vozVictoria != null && audioVozSource != null)
        {
            audioVozSource.clip = vozVictoria;
            audioVozSource.Play();
        }
    }

    IEnumerator AnimacionAparicionFinal()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Vector3 escalaOriginal = collarFinal.transform.localScale;
        collarFinal.transform.localScale = Vector3.zero;
        float t = 0;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            collarFinal.transform.localScale = Mathf.Lerp(0f, escalaOriginal.x * 1.2f, t / 0.3f) * Vector3.one; // Ajuste para escalar uniformemente
            collarFinal.transform.localScale = Vector3.Lerp(Vector3.zero, escalaOriginal * 1.2f, t / 0.3f);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        collarFinal.transform.localScale = escalaOriginal;
    }

    public void ReintentarNivel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        Time.timeScale = 1f;
    }

    public void IrASiguienteEscena()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (string.IsNullOrEmpty(nombreSiguienteEscena)) return;
        SceneManager.LoadScene(nombreSiguienteEscena);
    }
}