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
    public TextMeshProUGUI textoErrores; // El texto en pantalla
    public GameObject panelDerrota;      // Panel cuando pierde
    public GameObject panelVictoria;     // Panel cuando gana
    public float delayPanelVictoria = 2.5f; // Segundos de espera antes de mostrar el panel de victoria

    private int erroresActuales = 0;
    private int maxErrores = 3;

    [Header("Guía y Diálogos")]
    public Image imagenGuia;
    public TextMeshProUGUI textoGuia;
    public DialogueData[] dialogos;

    [Header("Música de Fondo")]
    public AudioSource fuenteMusica;
    public AudioClip clipMusicaFondo;

    [Header("Sonidos")]
    public AudioSource audioSource;
    public AudioClip sonidoSecuencia;
    public AudioClip sonidoAcierto;
    public AudioClip sonidoError;
    public AudioClip sonidoRondaCompletada;

    // Variables internas
    private int rondaActual = 0;
    private List<bool> secuenciaActual = new List<bool>();
    private int indiceJugador = 0;

    private bool aceptandoInput = false;
    private bool juegoTerminado = false;
    private Coroutine corrutinaTipeo;
    private Coroutine delayedStartCoroutine;

    private bool esperandoInicio = true;

    private Vector2 posOriginalIzq;
    private Vector2 posOriginalDer;
    private Vector2 posObjetivoIzq;
    private Vector2 posObjetivoDer;

    [System.Serializable]
    public class DialogueData
    {
        public Sprite spriteGuia;
        [TextArea(2, 4)] public string texto;
    }

    void Start()
    {
        posOriginalIzq = collarIzquierda.anchoredPosition;
        posOriginalDer = collarDerecha.anchoredPosition;
        posObjetivoIzq = new Vector2(0, posOriginalIzq.y);
        posObjetivoDer = new Vector2(0, posOriginalDer.y);

        collarFinal.SetActive(false);

        // Aseguramos que los paneles estén ocultos al inicio
        if (panelDerrota != null) panelDerrota.SetActive(false);
        if (panelVictoria != null) panelVictoria.SetActive(false);

        // Inicializar contador de errores
        erroresActuales = 0;
        ActualizarTextoErrores();

        botonIzquierda.onClick.AddListener(() => PresionarBoton(true));
        botonDerecha.onClick.AddListener(() => PresionarBoton(false));

        esperandoInicio = true;
        MostrarDialogo(0);

                // Iniciar música de fondo
        if (fuenteMusica != null && clipMusicaFondo != null)
        {
            fuenteMusica.clip = clipMusicaFondo;
            fuenteMusica.loop = true; // Para que se repita infinitamente
            fuenteMusica.Play();
        }
    }

    void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!esperandoInicio || juegoTerminado) return;

        bool tap = Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        if (tap)
        {
            if (corrutinaTipeo != null)
            {
                StopCoroutine(corrutinaTipeo);
                corrutinaTipeo = null;
                textoGuia.maxVisibleCharacters = textoGuia.textInfo.characterCount;

                if (delayedStartCoroutine == null)
                    delayedStartCoroutine = StartCoroutine(IniciarSecuenciaConDelay(0.5f));
            }
            else
            {
                if (delayedStartCoroutine != null) StopCoroutine(delayedStartCoroutine);
                EmpezarJuego();
            }
        }
    }

    // ==================== FLUJO DEL JUEGO ====================

    void EmpezarJuego()
    {
        esperandoInicio = false;
        IniciarRonda();
    }

    IEnumerator IniciarSecuenciaConDelay(float delay)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(delay));
        if (esperandoInicio)
        {
            EmpezarJuego();
        }
    }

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

            // AUMENTAR CONTADOR DE ERRORES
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
            MostrarDialogo(rondaActual);
            Invoke(nameof(IniciarRonda), 1.5f);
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
        Image boton = fondoBotonIzquierda; // No importa cuál, usaremos ambos
        fondoBotonIzquierda.color = colorError;
        fondoBotonDerecha.color = colorError;

        juegoTerminado = true;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(1f)); // Pequeña pausa para que se asimile el error

        if (panelDerrota != null) panelDerrota.SetActive(true);

        // --- DETENER MÚSICA ---
        StartCoroutine(FadeOutMusica(1f)); // Un poco más rápido porque es derrota

        fondoBotonIzquierda.color = colorError;
        fondoBotonDerecha.color = colorError;

        juegoTerminado = true;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(1f));

        if (panelDerrota != null) panelDerrota.SetActive(true);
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
        fuenteMusica.volume = volumenInicial; // Restaurar el volumen por si reinician el nivel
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

        MostrarDialogo(dialogos.Length - 1);
        StartCoroutine(AnimacionAparicionFinal());

        // Invocar el panel de victoria con delay
        Invoke(nameof(MostrarPanelVictoria), delayPanelVictoria);

        // --- DETENER MÚSICA ---
        StartCoroutine(FadeOutMusica(1.5f)); // Se desvanece en 1.5 segundos

        collarIzquierda.gameObject.SetActive(false);
        collarDerecha.gameObject.SetActive(false);
        collarFinal.SetActive(true);

        MostrarDialogo(dialogos.Length - 1);
        StartCoroutine(AnimacionAparicionFinal());

        Invoke(nameof(MostrarPanelVictoria), delayPanelVictoria);


    }

    void MostrarPanelVictoria()
    {
        if (panelVictoria != null) panelVictoria.SetActive(true);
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
            collarFinal.transform.localScale = Vector3.Lerp(Vector3.zero, escalaOriginal * 1.2f, t / 0.3f);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        collarFinal.transform.localScale = escalaOriginal;
    }

    // ==================== SISTEMA DE DIÁLOGOS ====================

    void MostrarDialogo(int indice)
    {
        if (dialogos == null || indice >= dialogos.Length || indice < 0) return;

        if (imagenGuia != null && dialogos[indice].spriteGuia != null)
            imagenGuia.sprite = dialogos[indice].spriteGuia;

        if (textoGuia != null)
        {
            if (corrutinaTipeo != null) StopCoroutine(corrutinaTipeo);
            corrutinaTipeo = StartCoroutine(EfectoTipeo(dialogos[indice].texto));
        }
    }

    IEnumerator EfectoTipeo(string texto)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        textoGuia.text = texto;
        textoGuia.ForceMeshUpdate();
        textoGuia.maxVisibleCharacters = 0;

        int total = textoGuia.textInfo.characterCount;
        for (int i = 0; i <= total; i++)
        {
            textoGuia.maxVisibleCharacters = i;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.03f));
        }

        corrutinaTipeo = null;

        if (esperandoInicio)
        {
            if (delayedStartCoroutine == null)
                delayedStartCoroutine = StartCoroutine(IniciarSecuenciaConDelay(1f));
        }
    }

    public void ReintentarNivel()
    {
        // Recarga la escena actual usando su índice en el Build Settings
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        // Opcional: Si usas un sistema de pausa en tu juego, reiniciamos el tiempo
        Time.timeScale = 1f;
    }
}