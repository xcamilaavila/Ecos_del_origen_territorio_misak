using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Muestra un panel de "¡COMENZAR!" durante unos segundos y luego ejecuta lo que le pongas en "On Finished"
/// (por ejemplo: empezar la mecanica y mostrar el panel de progreso y los botones).
///
/// Ponlo en un objeto vacio que SIEMPRE este activo (por ejemplo "ComenzarManager"),
/// NO en el panel que se va a mostrar.
/// </summary>
public class StartBanner : MonoBehaviour
{
    [Header("Panel")]
    public GameObject bannerPanel;           // el panel "¡COMENZAR!" (empieza apagado)
    public float showSeconds = 2f;           // cuanto tiempo se ve en total
    public float popDuration = 0.35f;        // cuanto dura el efecto de aparecer

    [Header("Sonido (opcional)")]
    public AudioSource audioSource;
    public AudioClip showClip;

    [Header("Cuando termina")]
    public UnityEvent onFinished;            // aqui conectas StartGame, el panel de progreso, los botones...

    private Vector3 originalScale = Vector3.one;
    private bool scaleSaved;
    private Coroutine routine;

    private void Awake()
    {
        if (bannerPanel != null)
        {
            originalScale = bannerPanel.transform.localScale;
            scaleSaved = true;
            bannerPanel.SetActive(false);
        }
    }

    // Conectalo en el dialogo de la guia -> On Finished ()
    public void Show()
    {
        if (routine != null) return;     // evita que se muestre dos veces
        routine = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (bannerPanel != null)
        {
            if (!scaleSaved)
            {
                originalScale = bannerPanel.transform.localScale;
                scaleSaved = true;
            }

            bannerPanel.transform.localScale = Vector3.zero;
            bannerPanel.SetActive(true);

            if (audioSource != null && showClip != null) audioSource.PlayOneShot(showClip);

            // El panel "salta" hasta su tamano normal
            float t = 0f;
            while (t < popDuration)
            {
                t += Time.deltaTime;
                float k = EaseOutBack(Mathf.Clamp01(t / popDuration), 1.8f);
                bannerPanel.transform.localScale = originalScale * Mathf.Max(0f, k);
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
            bannerPanel.transform.localScale = originalScale;
        }

        // Se queda visible el resto del tiempo (en total showSeconds)
        float wait = Mathf.Max(0f, showSeconds - popDuration);
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(wait));

        if (bannerPanel != null) bannerPanel.SetActive(false);

        routine = null;
        onFinished?.Invoke();
    }

    private static float EaseOutBack(float t, float s)
    {
        t -= 1f;
        return t * t * ((s + 1f) * t + s) + 1f;
    }
}
