using System.Collections;
using UnityEngine;

/// <summary>
/// Hace que un audio suene de a poco: empieza en silencio y el volumen va subiendo suavemente (fade in).
///
/// COMO USARLO:
/// 1. Ponlo en el MISMO objeto que tiene el Audio Source.
/// 2. En el Audio Source, pon Volume = 0 (el volumen final se escribe aqui, en "Target Volume").
/// 3. Se ejecuta solo cada vez que ese objeto se enciende.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AudioFadeIn : MonoBehaviour
{
    [Header("Fade in")]
    public float fadeSeconds = 4f;           // cuanto tarda en llegar al volumen final
    [Range(0f, 1f)] public float targetVolume = 1f;   // volumen final
    public float startDelay = 0f;            // espera antes de empezar a subir (en silencio)

    [Header("Opciones")]
    public bool playOnEnable = true;         // si el audio no esta sonando, lo inicia al encender el objeto

    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        StartCoroutine(FadeRoutine());
    }

    private IEnumerator FadeRoutine()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        source.volume = 0f;

        if (playOnEnable && source.clip != null && !source.isPlaying) source.Play();

        if (startDelay > 0f) yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(startDelay));

        float t = 0f;
        while (t < 1f)
        {
            t += global::Santiago.Pausa.PausaGlobal.DeltaTime / Mathf.Max(0.05f, fadeSeconds);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            source.volume = Mathf.Lerp(0f, targetVolume, k);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        source.volume = targetVolume;
    }
}
