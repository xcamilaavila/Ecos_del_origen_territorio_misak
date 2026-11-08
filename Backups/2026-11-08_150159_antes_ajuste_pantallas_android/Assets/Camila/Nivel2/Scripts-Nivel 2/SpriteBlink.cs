using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hace parpadear a un personaje cambiando entre imagenes (ojos abiertos / medio cerrados / cerrados).
/// Ponlo en el objeto Image del personaje (por ejemplo "Avatar").
/// Solo necesitas ojos abiertos y ojos cerrados; "medio cerrados" es opcional.
/// </summary>
[RequireComponent(typeof(Image))]
public class SpriteBlink : MonoBehaviour
{
    [Header("Imagenes del personaje")]
    public Sprite eyesOpen;                  // ojos abiertos (la imagen normal)
    public Sprite eyesHalf;                  // opcional: ojos medio cerrados
    public Sprite eyesClosed;                // ojos cerrados

    [Header("Tiempos")]
    public float minInterval = 2f;           // minimo de segundos entre parpadeos
    public float maxInterval = 5f;           // maximo de segundos entre parpadeos
    public float frameTime = 0.07f;          // cuanto dura cada imagen del parpadeo
    [Range(0f, 1f)]
    public float doubleBlinkChance = 0.15f;  // probabilidad de parpadear dos veces seguidas

    private Image img;
    private Coroutine routine;

    private void Awake()
    {
        img = GetComponent<Image>();
    }

    private void OnEnable()
    {
        if (eyesOpen != null) img.sprite = eyesOpen;
        routine = StartCoroutine(BlinkLoop());
    }

    private void OnDisable()
    {
        if (routine != null) StopCoroutine(routine);
        if (img != null && eyesOpen != null) img.sprite = eyesOpen;
    }

    private IEnumerator BlinkLoop()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        while (true)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(Random.Range(minInterval, maxInterval)));

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(Blink());

            // A veces parpadea dos veces seguidas, se ve mas natural
            if (Random.value < doubleBlinkChance)
            {
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.15f));
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(Blink());
            }
        }
    }

    private IEnumerator Blink()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (eyesHalf != null)
        {
            img.sprite = eyesHalf;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(frameTime));
        }

        if (eyesClosed != null)
        {
            img.sprite = eyesClosed;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(frameTime * 1.2f));
        }

        if (eyesHalf != null)
        {
            img.sprite = eyesHalf;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(frameTime));
        }

        if (eyesOpen != null) img.sprite = eyesOpen;
    }
}
