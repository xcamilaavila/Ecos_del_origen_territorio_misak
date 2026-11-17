using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Video;

// HU7.1.2 y HU7.1.3: cinemática final (un solo video) con textos explicativos y voz del guía.
// Reproduce el video y, en los segundos definidos, muestra un panel en la parte inferior
// con el texto explicativo (aparece suave, se escribe letra por letra y se oculta solo).
// Cada texto puede tener su propia voz: suena cuando aparece el texto y el panel sigue
// visible hasta que la voz termina, aunque eso pase del segundo "fin".
// Al terminar, el video se queda quieto en su último cuadro (el letrero FIN).
public class CinematicaFinal : MonoBehaviour
{
    [Serializable]
    public class TextoExplicativo
    {
        [Tooltip("Segundo del video en que aparece el texto.")]
        public float inicio;
        [Tooltip("Segundo del video en que se oculta (si la voz dura más, se espera a que termine).")]
        public float fin;
        [TextArea(2, 5)] public string texto;
        [Tooltip("Voz del guía que lee este texto. Puede quedar vacía.")]
        public AudioClip voz;
    }

    [Header("Video")]
    [SerializeField] private VideoPlayer reproductor;

    [Header("Voz del guía")]
    [Tooltip("Si se deja vacío, se crea un AudioSource en este mismo objeto.")]
    [SerializeField] private AudioSource fuenteVoz;
    [SerializeField, Range(0f, 1f)] private float volumenVoz = 1f;

    [Header("Panel de texto explicativo")]
    [SerializeField] private CanvasGroup panelTexto;
    [SerializeField] private TMP_Text textoPanel;
    [SerializeField] private float caracteresPorSegundo = 40f;
    [SerializeField] private float duracionFundido = 0.4f;

    [Header("Textos (en orden)")]
    [SerializeField] private List<TextoExplicativo> textos = new List<TextoExplicativo>
    {
        new TextoExplicativo { inicio = 0.5f, fin = 7.5f, texto =
            "Al terminar la cosecha, la comunidad Misak se reúne en la plaza para agradecer a la tierra y a la pil (luna) por los alimentos recibidos." },
        new TextoExplicativo { inicio = 8.5f, fin = 15.5f, texto =
            "Alrededor del fuego se comparten la palabra, los tejidos y los alimentos. El encuentro une a la comunidad y mantiene viva la memoria de los mayores." },
        new TextoExplicativo { inicio = 16.5f, fin = 23.5f, texto =
            "El mayor ofrece un trueque, una práctica tradicional basada en la reciprocidad: dar y recibir para mantener el equilibrio entre las personas y con el territorio." },
        new TextoExplicativo { inicio = 24.5f, fin = 31.5f, texto =
            "Con este regalo termina tu recorrido por el territorio Misak. Lo que aprendiste aquí ahora también hace parte de ti." }
    };

    private TextoExplicativo textoActual;
    private Coroutine rutinaTexto;
    private bool vozPausadaPorPausa;

    private void Awake()
    {
        if (panelTexto != null) panelTexto.alpha = 0f;
        if (reproductor != null)
        {
            reproductor.playOnAwake = false;
            reproductor.isLooping = false;
        }

        if (fuenteVoz == null) fuenteVoz = GetComponent<AudioSource>();
        if (fuenteVoz == null) fuenteVoz = gameObject.AddComponent<AudioSource>();
        fuenteVoz.playOnAwake = false;
        fuenteVoz.loop = false;
        fuenteVoz.spatialBlend = 0f;
        fuenteVoz.ignoreListenerPause = false;
        fuenteVoz.volume = volumenVoz;
        fuenteVoz.Stop();

        // Cargar las voces antes de que empiece el video para que no haya retraso al hablar
        foreach (TextoExplicativo t in textos)
            if (t != null && t.voz != null) t.voz.LoadAudioData();
    }

    private IEnumerator Start()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (reproductor == null || reproductor.clip == null)
        {
            Debug.LogError("[Cinemática] Falta el Video Player o el video en su campo Video Clip.");
            yield break;
        }

        // Preparar antes de reproducir para que no haya pantallazo negro
        reproductor.Prepare();
        while (!reproductor.isPrepared) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        reproductor.Play();

        double duracion = reproductor.clip.length;
        while (reproductor.time < duracion - 0.05)
        {
            ActualizarTexto((float)reproductor.time);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        // Fin: se queda quieto en el último cuadro (FIN)
        reproductor.Pause();
        textoActual = null;
        OcultarTexto();
        Debug.Log("[Cinemática] Terminó");
    }

    // La voz se detiene con la pausa global y continúa donde iba al reanudar.
    private void Update()
    {
        if (fuenteVoz == null) return;
        bool suspendido = global::Santiago.Pausa.PausaGlobal.Suspendido;
        if (suspendido && fuenteVoz.isPlaying)
        {
            fuenteVoz.Pause();
            vozPausadaPorPausa = true;
        }
        else if (!suspendido && vozPausadaPorPausa)
        {
            fuenteVoz.UnPause();
            vozPausadaPorPausa = false;
        }
    }

    // Si la voz dura más que la ventana del texto, el texto espera a que termine.
    private static float FinEfectivo(TextoExplicativo t)
    {
        if (t.voz == null) return t.fin;
        return Mathf.Max(t.fin, t.inicio + t.voz.length + 0.3f);
    }

    private void ActualizarTexto(float tiempo)
    {
        // Se recorre desde el último: si dos ventanas se cruzan, manda el texto más reciente
        TextoExplicativo activo = null;
        for (int i = textos.Count - 1; i >= 0; i--)
        {
            TextoExplicativo t = textos[i];
            if (t == null) continue;
            if (tiempo >= t.inicio && tiempo < FinEfectivo(t))
            {
                activo = t;
                break;
            }
        }

        if (activo == textoActual) return;
        textoActual = activo;

        if (activo == null) OcultarTexto();
        else
        {
            MostrarTexto(activo.texto);
            ReproducirVoz(activo.voz);
        }
    }

    private void ReproducirVoz(AudioClip clip)
    {
        if (fuenteVoz == null) return;
        fuenteVoz.Stop();
        vozPausadaPorPausa = false;
        if (clip == null) return;
        fuenteVoz.clip = clip;
        fuenteVoz.volume = volumenVoz;
        fuenteVoz.Play();
    }

    private void MostrarTexto(string texto)
    {
        if (panelTexto == null || textoPanel == null) return;
        if (rutinaTexto != null) StopCoroutine(rutinaTexto);
        rutinaTexto = StartCoroutine(RutinaMostrar(texto));
    }

    private void OcultarTexto()
    {
        if (fuenteVoz != null)
        {
            fuenteVoz.Stop();
            vozPausadaPorPausa = false;
        }
        if (panelTexto == null) return;
        if (rutinaTexto != null) StopCoroutine(rutinaTexto);
        rutinaTexto = StartCoroutine(Fundir(0f));
    }

    private IEnumerator RutinaMostrar(string texto)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (panelTexto.alpha > 0f) yield return global::Santiago.Pausa.PausaGlobal.Esperar(Fundir(0f));

        textoPanel.text = texto;
        textoPanel.maxVisibleCharacters = 0;
        textoPanel.ForceMeshUpdate();

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Fundir(1f));

        int total = textoPanel.textInfo.characterCount;
        float contador = 0f;
        while (textoPanel.maxVisibleCharacters < total)
        {
            contador += Time.deltaTime * caracteresPorSegundo;
            textoPanel.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(contador));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        rutinaTexto = null;
    }

    private IEnumerator Fundir(float destino)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float inicio = panelTexto.alpha;
        float t = 0f;
        while (t < duracionFundido)
        {
            t += Time.deltaTime;
            panelTexto.alpha = Mathf.Lerp(inicio, destino, t / duracionFundido);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        panelTexto.alpha = destino;
    }
}
