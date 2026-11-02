using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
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
    public Color colorResaltado = Color.yellow; // Cuando la máquina o el jugador presiona
    public Color colorNormal = Color.white;     // En reposo
    public Color colorError = Color.red;        // Si el jugador falla

    [Header("Configuración Simón Dice")]
    public int totalRondas = 3;
    public int longitudSecuenciaInicial = 4;
    public float tiempoEncendido = 0.5f;  // Cuánto dura iluminado
    public float tiempoApagado = 0.2f;    // Pausa entre luces

    [Header("Guía y Diálogos")]
    public Image imagenGuia;
    public TextMeshProUGUI textoGuia;
    public DialogueData[] dialogos;

    // Variables internas
    private int rondaActual = 0;
    private List<bool> secuenciaActual = new List<bool>(); // true = Izquierda, false = Derecha
    private int indiceJugador = 0;

    private bool aceptandoInput = false;
    private bool juegoTerminado = false;
    private Coroutine corrutinaTipeo;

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

        botonIzquierda.onClick.AddListener(() => PresionarBoton(true));
        botonDerecha.onClick.AddListener(() => PresionarBoton(false));

        // Iniciar el juego
        IniciarRonda();
    }

    // ==================== FLUJO DEL JUEGO ====================

    void IniciarRonda()
    {
        if (juegoTerminado) return;

        aceptandoInput = false;
        indiceJugador = 0;
        secuenciaActual.Clear();

        // Actualizar diálogo del guía según la ronda
        MostrarDialogo(rondaActual);

        // Generar nueva secuencia (aumenta en 1 cada ronda)
        int longitud = longitudSecuenciaInicial + rondaActual;
        for (int i = 0; i < longitud; i++)
        {
            secuenciaActual.Add(Random.value > 0.5f);
        }

        // Empezar a mostrar la secuencia
        StartCoroutine(ReproducirSecuencia());
    }

    IEnumerator ReproducirSecuencia()
    {
        // Pequeña pausa antes de empezar
        yield return new WaitForSeconds(0.5f);

        foreach (bool esIzquierda in secuenciaActual)
        {
            // Iluminar
            Image boton = esIzquierda ? fondoBotonIzquierda : fondoBotonDerecha;
            boton.color = colorResaltado;

            yield return new WaitForSeconds(tiempoEncendido);

            // Apagar
            boton.color = colorNormal;

            yield return new WaitForSeconds(tiempoApagado);
        }

        // Terminó la reproducción, ahora le toca al jugador
        aceptandoInput = true;
    }

    public void PresionarBoton(bool esIzquierda)
    {
        if (!aceptandoInput || juegoTerminado) return;

        // Efecto visual al presionar el jugador
        Image botonPresionado = esIzquierda ? fondoBotonIzquierda : fondoBotonDerecha;
        StartCoroutine(FeedbackVisualJugador(botonPresionado));

        // Comprobar si acertó
        if (esIzquierda == secuenciaActual[indiceJugador])
        {
            indiceJugador++;

            // Si completó toda la secuencia
            if (indiceJugador >= secuenciaActual.Count)
            {
                aceptandoInput = false;
                RondaCompletada();
            }
        }
        else
        {
            // Falló
            aceptandoInput = false;
            StartCoroutine(FalloRonda(botonPresionado));
        }
    }

    void RondaCompletada()
    {
        rondaActual++;

        // Mover los collares un poco más cerca
        MoverCollares();

        // Comprobar si ya ganó
        if (rondaActual >= totalRondas)
        {
            TerminarJuego();
        }
        else
        {
            // Preparar la siguiente ronda tras una pausa
            Invoke(nameof(IniciarRonda), 1.5f);
        }
    }

    IEnumerator FalloRonda(Image boton)
    {
        boton.color = colorError;
        yield return new WaitForSeconds(0.5f);
        boton.color = colorNormal;

        // Reiniciar la misma ronda (misma longitud)
        Invoke(nameof(IniciarRonda), 1f);
    }

    // ==================== VISUALES Y EXTRAS ====================

    void MoverCollares()
    {
        // Se mueven según el porcentaje de rondas completadas
        float porcentaje = (float)rondaActual / totalRondas;
        collarIzquierda.anchoredPosition = Vector2.Lerp(posOriginalIzq, posObjetivoIzq, porcentaje);
        collarDerecha.anchoredPosition = Vector2.Lerp(posOriginalDer, posObjetivoDer, porcentaje);
    }

    IEnumerator FeedbackVisualJugador(Image boton)
    {
        boton.color = colorResaltado;
        yield return new WaitForSeconds(0.15f);
        if (aceptandoInput) boton.color = colorNormal; // Solo apagar si no falló
    }

    void TerminarJuego()
    {
        juegoTerminado = true;

        collarIzquierda.gameObject.SetActive(false);
        collarDerecha.gameObject.SetActive(false);
        collarFinal.SetActive(true);

        // Forzar el último diálogo (el de la victoria)
        MostrarDialogo(dialogos.Length - 1);

        StartCoroutine(AnimacionAparicionFinal());
    }

    IEnumerator AnimacionAparicionFinal()
    {
        Vector3 escalaOriginal = collarFinal.transform.localScale;
        collarFinal.transform.localScale = Vector3.zero;
        float t = 0;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            collarFinal.transform.localScale = Vector3.Lerp(Vector3.zero, escalaOriginal * 1.2f, t / 0.3f);
            yield return null;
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
        textoGuia.text = texto;
        textoGuia.ForceMeshUpdate();
        textoGuia.maxVisibleCharacters = 0;

        int total = textoGuia.textInfo.characterCount;
        for (int i = 0; i <= total; i++)
        {
            textoGuia.maxVisibleCharacters = i;
            yield return new WaitForSeconds(0.03f);
        }
        corrutinaTipeo = null;
    }
}