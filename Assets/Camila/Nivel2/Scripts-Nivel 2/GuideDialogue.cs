using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

/// <summary>
/// Reproduce una secuencia de dialogos de los guias Misak.
/// - Cada globo se escribe y se queda "readTime" segundos para que se pueda leer,
///   y luego pasa solo al siguiente (o termina).
/// - El boton "Saltar" termina todo el dialogo de una vez.
/// - Si quieres que el jugador avance tocando el globo, desmarca "autoAdvance"
///   y conecta "nextButton".
/// </summary>
public class GuideDialogue : MonoBehaviour
{
    [System.Serializable]
    public class Line
    {
        public Sprite speaker;               // cara del personaje (opcional)
        [TextArea(2, 6)] public string text; // lo que dice
    }

    [Header("UI")]
    public GameObject dialoguePanel;         // el panel completo del dialogo
    public TMP_Text dialogueText;            // el texto
    public Image speakerImage;               // el circulo con la cara (opcional)
    public Button nextButton;                // opcional: solo si NO usas avance automatico
    public Button skipButton;                // boton "Saltar"

    [Header("Escritura")]
    public bool typewriter = true;           // efecto maquina de escribir
    public float charsPerSecond = 45f;

    [Header("Boton Saltar")]
    public bool skipEndsAll = false;         // false = Saltar pasa solo al siguiente globo; true = termina todo el dialogo

    [Header("Avance automatico")]
    public bool autoAdvance = true;          // pasa solo al siguiente globo
    public float readTime = 3f;              // segundos que se queda el globo DESPUES de escribirse

    [Header("Dialogo")]
    public Line[] lines;
    public bool playOnStart = false;
    public float startDelay = 0f;            // espera antes de empezar

    [Header("Eventos")]
    public UnityEvent onFinished;            // que pasa cuando termina (o se salta)

    private int index;
    private bool isPlaying;
    private bool isTyping;
    private Coroutine lineRoutine;
    private Coroutine startRoutine;

    private void Awake()
    {
        if (nextButton != null) nextButton.onClick.AddListener(Next);
        if (skipButton != null) skipButton.onClick.AddListener(Skip);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    private void Start()
    {
        if (playOnStart) Play();
    }

    // Llamalo desde un evento (por ejemplo On Win del minijuego)
    public void Play()
    {
        if (isPlaying) return;
        if (startRoutine != null) StopCoroutine(startRoutine);
        startRoutine = StartCoroutine(PlayRoutine());
    }

    private IEnumerator PlayRoutine()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (startDelay > 0f) yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(startDelay));

        if (lines == null || lines.Length == 0)
        {
            Finish();
            yield break;
        }

        index = 0;
        isPlaying = true;
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        ShowLine();
    }

    private void ShowLine()
    {
        Line line = lines[index];

        if (speakerImage != null && line.speaker != null)
            speakerImage.sprite = line.speaker;

        if (lineRoutine != null) StopCoroutine(lineRoutine);

        if (dialogueText != null)
        {
            dialogueText.text = line.text;
            dialogueText.maxVisibleCharacters = typewriter ? 0 : int.MaxValue;
        }

        lineRoutine = StartCoroutine(LineRoutine());
    }

    // Escribe el texto y despues espera readTime segundos antes de pasar al siguiente
    private IEnumerator LineRoutine()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (typewriter && dialogueText != null)
        {
            isTyping = true;
            dialogueText.maxVisibleCharacters = 0;
            dialogueText.ForceMeshUpdate();
            int total = dialogueText.textInfo.characterCount;
            float shown = 0f;

            while (shown < total)
            {
                shown += charsPerSecond * Time.deltaTime;
                dialogueText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }

            dialogueText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
        }

        if (autoAdvance)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(readTime));
            Next();
        }
    }

    // Pasa al siguiente globo (automatico, o por toque si usas nextButton)
    public void Next()
    {
        if (!isPlaying) return;

        // Si todavia esta escribiendo, completa la linea de una vez
        if (isTyping)
        {
            if (lineRoutine != null) StopCoroutine(lineRoutine);
            dialogueText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
            if (autoAdvance) lineRoutine = StartCoroutine(WaitThenNext());
            return;
        }

        index++;
        if (index >= lines.Length) Finish();
        else ShowLine();
    }

    private IEnumerator WaitThenNext()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(readTime));
        Next();
    }

    // Salta el globo actual y pasa al siguiente.
    // Si era el ultimo globo, el dialogo termina (y se ejecuta On Finished).
    public void Skip()
    {
        if (!isPlaying) return;

        // Opcion antigua: terminar todo el dialogo de una vez
        if (skipEndsAll)
        {
            Finish();
            return;
        }

        if (lineRoutine != null) StopCoroutine(lineRoutine);
        isTyping = false;

        index++;
        if (index >= lines.Length) Finish();
        else ShowLine();
    }

    private void Finish()
    {
        if (lineRoutine != null) StopCoroutine(lineRoutine);
        isTyping = false;
        isPlaying = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        onFinished?.Invoke();
    }
}