using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Dialogo del guia con efecto de maquina de escribir (el dato curioso del final).
///
/// - El texto aparece letra por letra y, al terminar, espera unos segundos y pasa a la siguiente linea.
/// - El boton Saltar: si el texto aun se esta escribiendo, lo completa; si ya termino, pasa a la siguiente linea.
/// - Tocar el globo o la caja de texto NO avanza (solo el boton Saltar o el tiempo).
/// - El retrato del guia da un saltito al empezar cada linea y "habla" (late suavemente) mientras escribe.
/// - Al terminar la ultima linea ejecuta "On Finished".
///
/// COMO USARLO:
/// 1. Ponlo en el panel del dialogo (el panel se enciende desde afuera; arranca solo al encenderse).
/// 2. Arrastra los elementos a los campos. Los que no uses, dejalos vacios.
/// 3. En "Portraits" puedes poner una cara del guia por cada linea (opcional).
/// </summary>
public class DatoCuriosoDialogo : MonoBehaviour
{
    [Header("Elementos")]
    public TMP_Text text;                    // el texto de la caja
    public Image portrait;                   // la cara del guia dentro del circulo
    public Button skipButton;                // el boton "Saltar"

    [Header("Lineas del dialogo")]
    [TextArea(2, 8)]
    public string[] lines = new string[]
    {
        "Un último dato curioso antes de terminar esta aventura. ¿Sabías que tradicionalmente las piezas tejidas con chaquira hacen parte de la vestimenta y, según sus colores e imágenes, son energía para las personas que las llevan? También sirven como protección, abundancia y sanación.",
        "Bastante curioso, ¿no es así? Vamos, sabes que lo es. Ahora ya puedes desbloquear tu último trofeo."
    };
    public Sprite[] portraits;               // una cara por linea (opcional)

    [Header("Tiempos")]
    public float startDelay = 0.4f;
    public float charsPerSecond = 45f;       // velocidad de la maquina de escribir
    public float secondsAfterTyping = 2.5f;  // pausa al terminar de escribir, antes de pasar a la siguiente

    [Header("Animacion del retrato")]
    public float talkPulse = 0.03f;          // cuanto late mientras habla (0.03 = 3%)
    public float talkSpeed = 12f;
    public float popOnLine = 0.08f;          // saltito al empezar cada linea

    [Header("Al terminar")]
    public UnityEvent onFinished;

    private Vector3 portraitBaseScale = Vector3.one;
    private bool baseCaptured;
    private bool typing;
    private bool skipFlag;
    private float popScale = 1f;
    private float clock;

    private void OnEnable()
    {
        if (portrait != null)
        {
            if (!baseCaptured)
            {
                portraitBaseScale = portrait.rectTransform.localScale;
                baseCaptured = true;
            }
            portrait.rectTransform.localScale = portraitBaseScale;
        }

        if (skipButton != null) skipButton.onClick.AddListener(OnSkipPressed);

        skipFlag = false;
        typing = false;
        popScale = 1f;
        if (text != null) text.text = "";

        StartCoroutine(Run());
    }

    private void OnDisable()
    {
        if (skipButton != null) skipButton.onClick.RemoveListener(OnSkipPressed);
        if (portrait != null && baseCaptured) portrait.rectTransform.localScale = portraitBaseScale;
    }

    public void OnSkipPressed()
    {
        skipFlag = true;
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (portrait == null) return;

        clock += Time.deltaTime;
        float talk = typing ? 1f + Mathf.Sin(clock * talkSpeed) * talkPulse : 1f;
        portrait.rectTransform.localScale = portraitBaseScale * (popScale * talk);
    }

    private IEnumerator Run()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(startDelay));

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];

            if (portrait != null && portraits != null && i < portraits.Length && portraits[i] != null)
                portrait.sprite = portraits[i];

            StartCoroutine(Pop());

            // El texto completo se pone desde el inicio y solo se van mostrando letras.
            // Asi el tamano de letra automatico (Auto Size) no cambia mientras se escribe.
            if (text != null)
            {
                text.text = line;
                text.maxVisibleCharacters = 0;
            }
            typing = true;
            skipFlag = false;

            // Maquina de escribir
            float acc = 0f;
            int shown = 0;
            while (shown < line.Length)
            {
                if (skipFlag) { skipFlag = false; break; }   // el boton completa la linea
                acc += Time.deltaTime * charsPerSecond;
                int n = Mathf.Min(line.Length, Mathf.FloorToInt(acc));
                if (n != shown)
                {
                    shown = n;
                    if (text != null) text.maxVisibleCharacters = shown;
                }
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }

            if (text != null) text.maxVisibleCharacters = 99999;
            typing = false;

            // Pausa para leer; el boton pasa a la siguiente linea
            float t = 0f;
            while (t < secondsAfterTyping)
            {
                if (skipFlag) { skipFlag = false; break; }
                t += Time.deltaTime;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
        }

        onFinished.Invoke();
    }

    private IEnumerator Pop()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.3f;
            popScale = 1f + popOnLine * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        popScale = 1f;
    }
}