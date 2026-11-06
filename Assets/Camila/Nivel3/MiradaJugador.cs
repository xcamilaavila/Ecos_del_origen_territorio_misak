using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Da vida al jugador (el nino de la camiseta UAO) en el museo: mira al guia, gira la cabeza para mirar
/// los trofeos y parpadea, cambiando entre varias imagenes con un fundido muy rapido.
///
/// COMO USARLO:
/// 1. Ponlo en el objeto "Jugador" (el que tiene la imagen base del nino).
/// 2. Dentro de "Jugador" crea un hijo "JugadorMirada" (UI -> Image) con las anclas ESTIRADAS
///    (Left, Right, Top y Bottom = 0), Preserve Aspect marcado y Raycast Target desmarcado.
///    Esa capa es la que aparece suavemente encima para hacer el cambio de mirada.
/// 3. TODAS las imagenes deben tener el mismo tamano de lienzo (mismas medidas en pixeles).
/// 4. No hace falta tocar nada del script MuseoFinal: el nino se sigue moviendo con el.
/// </summary>
public class MiradaJugador : MonoBehaviour
{
    [Header("Imagenes")]
    public Image main;                       // la imagen del nino ("Jugador")
    public Image layer;                      // la capa hija "JugadorMirada" (para el fundido)
    public Sprite baseSprite;                // mirando al guia, ojos abiertos
    public Sprite blinkSprite;               // la misma pose con los ojos cerrados
    public Sprite[] lookSprites;             // las miradas a los trofeos (se turnan en orden)

    [Header("Mirada")]
    public Vector2 baseHold = new Vector2(2f, 3.5f);   // cuanto mira al guia antes de mirar otra cosa
    public Vector2 lookHold = new Vector2(1.4f, 2.4f); // cuanto mira cada trofeo
    public float turnFade = 0.14f;                      // duracion del giro de cabeza

    [Header("Parpadeo")]
    public Vector2 blinkEvery = new Vector2(2.5f, 5f);
    public float blinkHold = 0.1f;
    public float blinkFade = 0.05f;

    private bool busy;
    private bool onBase = true;
    private float blinkTimer;
    private int lookIndex;

    private void OnEnable()
    {
        busy = false;
        onBase = true;
        lookIndex = 0;
        blinkTimer = Random.Range(blinkEvery.x, blinkEvery.y);

        if (main != null && baseSprite != null) main.sprite = baseSprite;
        if (layer != null)
        {
            layer.raycastTarget = false;
            SetAlpha(layer, 0f);
        }

        StartCoroutine(Loop());
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!onBase || busy || blinkSprite == null || main == null || layer == null) return;

        blinkTimer -= Time.deltaTime;
        if (blinkTimer <= 0f) StartCoroutine(Blink());
    }

    private IEnumerator Loop()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        while (true)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(Random.Range(baseHold.x, baseHold.y)));

            if (lookSprites == null || lookSprites.Length == 0 || baseSprite == null) continue;

            while (busy) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);

            // Gira la cabeza hacia un trofeo
            Sprite look = lookSprites[lookIndex % lookSprites.Length];
            lookIndex++;
            onBase = false;
            busy = true;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(Fade(look, turnFade)));
            busy = false;

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(Random.Range(lookHold.x, lookHold.y)));

            // Vuelve a mirar al guia
            while (busy) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            busy = true;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(Fade(baseSprite, turnFade)));
            busy = false;
            onBase = true;
            blinkTimer = Random.Range(blinkEvery.x, blinkEvery.y);
        }
    }

    private IEnumerator Blink()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        busy = true;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(Fade(blinkSprite, blinkFade)));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(blinkHold));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(Fade(baseSprite, blinkFade)));
        busy = false;
        blinkTimer = Random.Range(blinkEvery.x, blinkEvery.y);
    }

    // La nueva imagen aparece encima con un fundido rapido y luego pasa a ser la imagen principal
    private IEnumerator Fade(Sprite target, float seconds)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (main == null || layer == null || target == null) yield break;

        layer.sprite = target;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, seconds);
            SetAlpha(layer, Mathf.Clamp01(t));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        main.sprite = target;
        SetAlpha(layer, 0f);
    }

    private static void SetAlpha(Graphic g, float alpha)
    {
        Color c = g.color;
        c.a = alpha;
        g.color = c;
    }
}
