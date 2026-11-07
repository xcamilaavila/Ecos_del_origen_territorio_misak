using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

/// <summary>
/// Diálogo con voz y texto letra por letra.
///
/// Flujo de cada línea:
///   1. Arranca la voz y la escritura al mismo tiempo.
///   2. Espera a que terminen las dos.
///   3. Espera unos segundos (esperaFinal) y avanza si la línea tiene avance automático.
///
/// Saltar (llamar a Tocar(), por ejemplo desde un botón invisible a pantalla completa):
///   - Mientras se escribe: muestra todo el texto, detiene la voz y empieza la espera.
///   - Durante la espera, o si el texto ya terminó pero la voz sigue: avanza de inmediato.
///
/// Pausa: Pausar() / Reanudar(), o automáticamente si Time.timeScale es 0.
/// Al pausar se detienen voz, escritura y espera, y al reanudar todo sigue donde quedó.
/// </summary>
public class DialogoConVoz : MonoBehaviour
{
    /// <summary>Una línea de diálogo con su texto, su voz y lo que pasa al terminar.</summary>
    [Serializable]
    public class LineaDialogo
    {
        [TextArea(2, 6)] public string texto;

        [Tooltip("Audio de la voz. Si está vacío, la línea funciona solo con texto + espera final.")]
        public AudioClip voz;

        [Tooltip("Activo: al terminar voz y texto, espera y pasa sola a la siguiente línea.\n" +
                 "Inactivo: después de la espera se queda quieta hasta un toque o hasta que algo llame a Avanzar().")]
        public bool avanceAutomatico = true;

        [Tooltip("Se llama cuando esta línea termina, antes de pasar a la siguiente " +
                 "(por ejemplo, para hacer crecer las plantas o abrir un minijuego).")]
        public UnityEvent alTerminar;
    }

    [Header("Referencias")]
    [Tooltip("Panel del diálogo. Se muestra al iniciar y (opcional) se oculta al terminar.")]
    public GameObject panel;
    public TMP_Text textoUI;
    [Tooltip("AudioSource para la voz. Desactiva Play On Awake y Loop.")]
    public AudioSource fuenteVoz;

    [Header("Tiempos")]
    public float segundosPorLetra = 0.035f;
    public float esperaFinal = 2f;

    [Header("Comportamiento")]
    public bool iniciarAlActivar = false;
    public bool ocultarPanelAlTerminar = true;
    [Tooltip("Considera el juego en pausa cuando Time.timeScale es 0.")]
    public bool pausarConTimeScale = true;

    [Header("Contenido")]
    public LineaDialogo[] lineas;

    [Tooltip("Se llama cuando termina la última línea.")]
    public UnityEvent alTerminarDialogo;

    enum Estado { Inactivo, Escribiendo, EsperandoVoz, Espera, EsperandoToque }

    // Solo una voz suena a la vez en toda la escena.
    static DialogoConVoz dialogoActivo;

    Estado estado = Estado.Inactivo;
    int indice = -1;
    bool pausaManual;
    bool pausaAplicada;
    bool saltarEscritura;
    bool avanzarYa;
    Coroutine rutina;

    public bool EnCurso => estado != Estado.Inactivo;
    public int LineaActual => indice;

    bool EstaPausado => pausaManual || (pausarConTimeScale && Time.timeScale == 0f);

    void OnEnable()
    {
        if (iniciarAlActivar) Iniciar();
    }

    void OnDisable()
    {
        Detener();
    }

    void Update()
    {
        // Sincroniza el audio con el estado de pausa.
        bool pausado = EstaPausado;
        if (pausado != pausaAplicada)
        {
            pausaAplicada = pausado;
            if (fuenteVoz != null)
            {
                if (pausado) fuenteVoz.Pause();
                else fuenteVoz.UnPause();
            }
        }
    }

    // ------------------------------------------------------------
    // API pública (se puede llamar desde botones y eventos)
    // ------------------------------------------------------------

    public void Iniciar()
    {
        IniciarDesde(0);
    }

    public void IniciarDesde(int numeroLinea)
    {
        if (dialogoActivo != null && dialogoActivo != this)
            dialogoActivo.DetenerVoz();
        dialogoActivo = this;

        if (panel != null) panel.SetActive(true);
        MostrarLinea(numeroLinea);
    }

    /// <summary>Conéctalo al botón de saltar o a un botón invisible que cubra el panel.</summary>
    public void Tocar()
    {
        if (EstaPausado) return;

        switch (estado)
        {
            case Estado.Escribiendo:
                saltarEscritura = true;
                break;
            case Estado.EsperandoVoz:
            case Estado.Espera:
            case Estado.EsperandoToque:
                avanzarYa = true;
                break;
        }
    }

    /// <summary>Avanza de inmediato a la siguiente línea, sin importar en qué paso esté.</summary>
    public void Avanzar()
    {
        if (estado != Estado.Inactivo) avanzarYa = true;
    }

    public void Pausar() { pausaManual = true; }
    public void Reanudar() { pausaManual = false; }

    public void Detener()
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        DetenerVoz();
        estado = Estado.Inactivo;
        if (dialogoActivo == this) dialogoActivo = null;
    }

    // ------------------------------------------------------------
    // Lógica interna
    // ------------------------------------------------------------

    void MostrarLinea(int i)
    {
        if (rutina != null) StopCoroutine(rutina);
        DetenerVoz();

        indice = i;
        if (lineas == null || indice < 0 || indice >= lineas.Length)
        {
            Terminar();
            return;
        }

        rutina = StartCoroutine(RutinaLinea(lineas[indice]));
    }

    IEnumerator RutinaLinea(LineaDialogo linea)
    {
        saltarEscritura = false;
        avanzarYa = false;

        // Preparar texto
        textoUI.text = linea.texto;
        textoUI.maxVisibleCharacters = 0;
        textoUI.ForceMeshUpdate();
        int total = textoUI.textInfo.characterCount;

        // Arrancar voz al mismo tiempo que la escritura
        bool hayVoz = linea.voz != null && fuenteVoz != null;
        if (hayVoz)
        {
            fuenteVoz.clip = linea.voz;
            fuenteVoz.Play();
            if (EstaPausado) fuenteVoz.Pause();
        }

        // 1. Escritura letra por letra
        estado = Estado.Escribiendo;
        float acumulado = 0f;
        int visibles = 0;
        while (visibles < total && !saltarEscritura && !avanzarYa)
        {
            if (!EstaPausado)
            {
                acumulado += Time.unscaledDeltaTime;
                while (acumulado >= segundosPorLetra && visibles < total)
                {
                    acumulado -= segundosPorLetra;
                    visibles++;
                }
                textoUI.maxVisibleCharacters = visibles;
            }
            yield return null;
        }
        textoUI.maxVisibleCharacters = 99999;

        // Primer toque mientras se escribía: texto completo y voz detenida.
        if (saltarEscritura || avanzarYa) DetenerVoz();

        // 2. Esperar a que termine la voz (si el texto terminó primero)
        if (hayVoz && !saltarEscritura && !avanzarYa)
        {
            estado = Estado.EsperandoVoz;
            // Si está en pausa, isPlaying es falso, así que también se espera mientras dure la pausa.
            while (!avanzarYa && (EstaPausado || fuenteVoz.isPlaying))
                yield return null;

            if (avanzarYa) DetenerVoz();
        }

        // 3. Espera final (se salta con otro toque)
        if (!avanzarYa)
        {
            estado = Estado.Espera;
            float t = 0f;
            while (t < esperaFinal && !avanzarYa)
            {
                if (!EstaPausado) t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        bool avanzoPorToque = avanzarYa;
        avanzarYa = false;

        linea.alTerminar?.Invoke();

        // Si la línea no avanza sola, se queda esperando un toque o Avanzar().
        if (!linea.avanceAutomatico && !avanzoPorToque)
        {
            estado = Estado.EsperandoToque;
            while (!avanzarYa) yield return null;
        }

        MostrarLinea(indice + 1);
    }

    void DetenerVoz()
    {
        if (fuenteVoz != null) fuenteVoz.Stop();
    }

    void Terminar()
    {
        rutina = null;
        estado = Estado.Inactivo;
        DetenerVoz();
        if (dialogoActivo == this) dialogoActivo = null;

        alTerminarDialogo?.Invoke();

        if (ocultarPanelAlTerminar && panel != null && panel != gameObject)
            panel.SetActive(false);
    }
}
