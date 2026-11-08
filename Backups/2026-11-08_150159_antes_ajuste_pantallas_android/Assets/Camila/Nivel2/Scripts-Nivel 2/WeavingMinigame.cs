using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Minijuego de tejer la wasr (mochila) Misak - Nivel 2.
/// Los botones se turnan: solo el que esta "prendido" se puede tocar.
/// Al tocarlo, se apaga y se prende el otro.
/// La barra de progreso baja sola si el jugador se demora, y el reloj corre.
/// Gana al llegar a 100% antes de que el tiempo llegue a 0.
/// Pierde si se acaba el tiempo o si la barra se vacia despues de haber avanzado.
///
/// CONTROLES:
/// - En PC (editor o ejecutable): teclas flecha izquierda / derecha.
/// - En celular (APK): se tocan los botones verdes en la pantalla.
/// </summary>
public class WeavingMinigame : MonoBehaviour
{
    private enum Side { Left, Right }
    private enum State { Idle, Playing, Won, Lost }

    [Header("Reglas (ajustables en el Inspector)")]
    public float timeLimit = 40f;            // segundos totales
    public float gainPerPress = 3f;          // % que suma cada toque correcto
    public float decayPerSecond = 6f;        // % que baja la barra por segundo
    public float decayDelay = 0.5f;          // segundos sin bajar despues de cada toque
    public float emptyLoseArmedAt = 15f;     // la barra solo puede hacerte perder despues de pasar este %
    public bool autoStart = true;
    public bool randomOrder = true;          // true = la flecha que se prende es al azar (Simon dice)
    public int maxSameInRow = 3;             // maximo de veces seguidas que puede salir el mismo lado

    [Header("Controles")]
    public bool useKeyboardOnPC = true;      // en PC se juega con las flechas del teclado
    [Tooltip("Si esta marcado, la tecla coincide con la flecha dibujada en el boton " +
             "(el boton de la izquierda muestra una flecha hacia la derecha, asi que se usa la flecha derecha).")]
    public bool keyMatchesButtonIcon = true;

    [Header("Botones laterales")]
    public Button leftButton;
    public Button rightButton;
    public Color activeColor = Color.white;                       // boton prendido
    public Color inactiveColor = new Color(0.45f, 0.45f, 0.45f, 1f); // boton apagado

    [Header("UI de progreso y tiempo")]
    public Image progressBarFill;            // Image tipo Filled (Horizontal)
    public Image timeBarFill;                // Image tipo Filled (Horizontal)
    public TMP_Text percentText;             // "COMPLETADO 50%"
    public TMP_Text timeText;                // "40 SEG"

    [Header("Animacion de manos (cambio de sprites)")]
    public Image handsImage;
    public Sprite handsIdle;
    public Sprite handsLeft;                 // mano izquierda adelante
    public Sprite handsRight;                // mano derecha adelante
    public Sprite handsWin;
    public Sprite handsFail;
    public float returnToIdleAfter = 0.5f;   // si deja de tejer, vuelven a reposo

    [Header("Mochila que va creciendo")]
    public Image mochilaImage;               // si es tipo Filled, se va revelando
    public Sprite[] mochilaStages;           // opcional: etapas por imagen

    [Header("Paneles de resultado")]
    public GameObject winPanel;              // banner "¡tapik kor! (¡BIEN HECHO!)"
    public GameObject losePanel;             // boton Reintentar + mensaje de la guia
    public TMP_Text loseMessageText;
    [TextArea] public string loseMessage = "Te has demorado mucho a la hora de tejer el chal, ¡inténtalo de nuevo!";

    [Header("Sonidos")]
    public AudioSource audioSource;
    public AudioClip clickClip;
    public AudioClip winClip;
    public AudioClip loseClip;

    [Header("Eventos")]
    public UnityEvent onWin;                 // aqui conectas el dialogo final
    public UnityEvent onLose;

    private State state = State.Idle;
    private Side expectedSide = Side.Left;   // el boton que esta prendido
    private float progress;                  // 0 a 100
    private float timeLeft;
    private bool hasStarted;                 // true despues del primer toque
    private bool barArmed;                   // true cuando ya paso emptyLoseArmedAt
    private float timeSinceLastPress;
    private int sameSideStreak;              // cuantas veces seguidas ha salido el mismo lado

    // El teclado solo se usa en PC; en celular se desactiva solo
    private bool KeyboardEnabled
    {
        get { return useKeyboardOnPC && !Application.isMobilePlatform; }
    }

    private void Awake()
    {
        if (leftButton != null) leftButton.onClick.AddListener(() => Press(Side.Left));
        if (rightButton != null) rightButton.onClick.AddListener(() => Press(Side.Right));
    }

    private void Start()
    {
        if (autoStart) StartGame();
        else
        {
            ResetVisuals();
            SetBothButtons(false);
        }
    }

    // Se llama cuando termina el dialogo de la guia
    public void StartGame()
    {
        progress = 0f;
        timeLeft = timeLimit;
        hasStarted = false;
        barArmed = false;
        // El primer boton que se prende tambien es al azar
        expectedSide = (randomOrder && Random.value < 0.5f) ? Side.Right : Side.Left;
        sameSideStreak = 1;
        timeSinceLastPress = 0f;
        state = State.Playing;

        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
        SetHands(handsIdle);
        UpdateButtons();
        UpdateUI();
    }

    // Conectalo al boton "Reintentar" (On Click)
    public void Retry()
    {
        StartGame();
    }

    private void ResetVisuals()
    {
        progress = 0f;
        timeLeft = timeLimit;
        SetHands(handsIdle);
        UpdateUI();
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (state != State.Playing) return;

        if (KeyboardEnabled) ReadKeyboard();
        if (state != State.Playing) return;

        // Reloj
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            UpdateUI();
            Lose();
            return;
        }

        timeSinceLastPress += Time.deltaTime;

        // La barra baja sola, pero solo despues del primer toque y de una pequena pausa
        if (hasStarted && timeSinceLastPress > decayDelay)
        {
            progress -= decayPerSecond * Time.deltaTime;

            if (progress <= 0f)
            {
                progress = 0f;
                // Solo pierde si ya habia avanzado lo suficiente
                if (barArmed)
                {
                    UpdateUI();
                    Lose();
                    return;
                }
            }
        }

        // Si deja de tejer, las manos vuelven a reposo
        if (timeSinceLastPress >= returnToIdleAfter) SetHands(handsIdle);

        UpdateUI();
    }

    // Lee las flechas del teclado (funciona con el Input System nuevo y con el viejo)
    private void ReadKeyboard()
    {
        bool leftKey = false;
        bool rightKey = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            leftKey = Keyboard.current.leftArrowKey.wasPressedThisFrame;
            rightKey = Keyboard.current.rightArrowKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        leftKey = Input.GetKeyDown(KeyCode.LeftArrow);
        rightKey = Input.GetKeyDown(KeyCode.RightArrow);
#endif

        // Si la tecla coincide con el icono, el boton de la izquierda (flecha hacia la derecha)
        // se activa con la flecha derecha, y viceversa.
        if (keyMatchesButtonIcon)
        {
            bool tmp = leftKey;
            leftKey = rightKey;
            rightKey = tmp;
        }

        if (leftKey) Press(Side.Left);
        if (rightKey) Press(Side.Right);
    }

    private void Press(Side side)
    {
        if (state != State.Playing) return;

        // Solo cuenta el boton que esta prendido
        if (side != expectedSide) return;

        hasStarted = true;
        timeSinceLastPress = 0f;

        progress = Mathf.Min(100f, progress + gainPerPress);
        if (progress >= emptyLoseArmedAt) barArmed = true;

        SetHands(side == Side.Left ? handsLeft : handsRight);
        if (audioSource != null && clickClip != null) audioSource.PlayOneShot(clickClip);

        // Se apaga este boton y se prende el siguiente (al azar)
        expectedSide = PickNextSide(side);
        UpdateButtons();

        UpdateUI();

        if (progress >= 100f) Win();
    }

    // Elige cual boton se prende despues
    private Side PickNextSide(Side current)
    {
        Side other = (current == Side.Left) ? Side.Right : Side.Left;

        // Si el orden no es al azar, simplemente se alterna
        if (!randomOrder) return other;

        Side next = (Random.value < 0.5f) ? Side.Left : Side.Right;

        // Evita que salga el mismo lado demasiadas veces seguidas
        if (next == current && sameSideStreak >= maxSameInRow) next = other;

        sameSideStreak = (next == current) ? sameSideStreak + 1 : 1;
        return next;
    }

    private void Win()
    {
        state = State.Won;
        SetBothButtons(false);
        SetHands(handsWin);
        UpdateUI();
        if (winPanel != null) winPanel.SetActive(true);
        if (audioSource != null && winClip != null) audioSource.PlayOneShot(winClip);
        onWin?.Invoke();
    }

    private void Lose()
    {
        if (state != State.Playing) return;
        state = State.Lost;
        SetBothButtons(false);
        SetHands(handsFail);
        if (loseMessageText != null) loseMessageText.text = loseMessage;
        if (losePanel != null) losePanel.SetActive(true);
        if (audioSource != null && loseClip != null) audioSource.PlayOneShot(loseClip);
        onLose?.Invoke();
    }

    // Prende el boton que toca y apaga el otro
    private void UpdateButtons()
    {
        bool leftOn = (expectedSide == Side.Left);
        SetButton(leftButton, leftOn);
        SetButton(rightButton, !leftOn);
    }

    private void SetButton(Button b, bool on)
    {
        if (b == null) return;
        b.interactable = on;
        if (b.targetGraphic != null) b.targetGraphic.color = on ? activeColor : inactiveColor;
    }

    private void SetBothButtons(bool on)
    {
        SetButton(leftButton, on);
        SetButton(rightButton, on);
    }

    private void UpdateUI()
    {
        if (progressBarFill != null) progressBarFill.fillAmount = progress / 100f;
        if (timeBarFill != null) timeBarFill.fillAmount = timeLeft / timeLimit;
        if (percentText != null) percentText.text = "COMPLETADO " + Mathf.RoundToInt(progress) + "%";
        if (timeText != null) timeText.text = Mathf.CeilToInt(timeLeft) + " SEG";

        if (mochilaImage != null)
        {
            if (mochilaStages != null && mochilaStages.Length > 0)
            {
                // Modo etapas: cambia de imagen segun el porcentaje
                int index = Mathf.Min(mochilaStages.Length - 1,
                                      Mathf.FloorToInt(progress / 100f * mochilaStages.Length));
                mochilaImage.sprite = mochilaStages[index];
            }
            else
            {
                // Modo Fill: la mochila se va "revelando" con el porcentaje
                mochilaImage.fillAmount = progress / 100f;
            }
        }
    }

    private void SetHands(Sprite s)
    {
        if (handsImage != null && s != null) handsImage.sprite = s;
    }
}