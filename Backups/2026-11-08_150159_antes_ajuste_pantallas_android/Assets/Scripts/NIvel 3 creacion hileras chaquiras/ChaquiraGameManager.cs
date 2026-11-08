using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChaquiraGameManager : MonoBehaviour
{
    // =====================================================
    // AZULES
    // =====================================================

    [Header("CHAQUIRAS AZULES")]
    [SerializeField] private GameObject blueGroup;

    [SerializeField] private GameObject blueTopObject;
    [SerializeField] private GameObject blueCenterObject;
    [SerializeField] private GameObject blueBottomObject;

    [SerializeField] private RectTransform blueTop;
    [SerializeField] private RectTransform blueBottom;

    [SerializeField] private RectTransform blueTopTarget;
    [SerializeField] private RectTransform blueBottomTarget;

    [SerializeField]
    private GameObject blueCompletedImage;

    [SerializeField] private Button blueButton;
    [SerializeField] private GameObject blueGlow;


    // =====================================================
    // BLANCAS
    // =====================================================

    [Header("CHAQUIRAS BLANCAS")]
    [SerializeField] private GameObject whiteGroup;

    [SerializeField] private GameObject whiteTopObject;
    [SerializeField] private GameObject whiteCenterObject;
    [SerializeField] private GameObject whiteBottomObject;

    [SerializeField] private RectTransform whiteTop;
    [SerializeField] private RectTransform whiteBottom;

    [SerializeField] private RectTransform whiteTopTarget;
    [SerializeField] private RectTransform whiteBottomTarget;

    [SerializeField]
    private GameObject whiteCompletedImage;

    [SerializeField] private Button whiteButton;
    [SerializeField] private GameObject whiteGlow;


    // =====================================================
    // PROGRESO
    // =====================================================

    [Header("PROGRESO")]
    [SerializeField]
    private GameObject progressPanel;

    [SerializeField]
    private TMP_Text progressPercentText;


    [Tooltip("Cantidad de progreso que suma cada pulsación.")]
    [SerializeField]
    [Range(0.01f, 1f)]
    private float progressPerPress = 0.07f;


    [Tooltip("Cantidad de progreso que pierde por segundo.")]
    [SerializeField]
    private float progressDecayPerSecond = 0.12f;


    [Tooltip("Tiempo después de una pulsación antes de empezar a retroceder.")]
    [SerializeField]
    private float decayGraceTime = 0.20f;


    // =====================================================
    // TIEMPO
    // =====================================================

    [Header("TIEMPO")]
    [SerializeField]
    private GameObject timerPanel;

    [SerializeField]
    private Image timerFillImage;

    [SerializeField]
    private TMP_Text timerText;

    [SerializeField]
    [Min(1f)]
    private float roundDuration = 15f;


    // =====================================================
    // PANEL COMIENZA
    // =====================================================

    [Header("PANEL COMIENZA")]
    [SerializeField]
    private GameObject startPanel;

    [SerializeField]
    private float startPanelDuration = 2f;


    // =====================================================
    // EFECTO BOTON
    // =====================================================

    [Header("EFECTO BOTON")]
    [SerializeField]
    private float buttonGlowDuration = 0.10f;

    [Header("PAUSA AL COMPLETAR")]
    [SerializeField]
    [Min(0f)]
    private float completedPreviewDuration = 2f;

    [Header("DESTELLO AL COMPLETAR")]
    [SerializeField]
    private GameObject blueCompletionFlash;

    [SerializeField]
    private GameObject whiteCompletionFlash;

    [SerializeField]
    private float completionFlashGrowDuration = 0.25f;

    [SerializeField]
    [Range(0f, 0.3f)]
    private float completionFlashPulseAmount = 0.08f;

    [SerializeField]
    private float completionFlashPulseSpeed = 1.2f;


    // =====================================================
    // CONTROLADORES
    // =====================================================

    [Header("CONTROLADORES")]
    [SerializeField]
    private ChaquiraIntroController introController;

    [SerializeField]
    private ChaquiraEndUIController endUI;

    [SerializeField]
    private ChaquiraAudioManager audioManager;


    // =====================================================
    // ESCENA SIGUIENTE
    // =====================================================

    [Header("ESCENA FINAL")]
    [SerializeField]
    private string nextSceneName = "N3 - 4Juanfe";


    // =====================================================
    // VARIABLES INTERNAS
    // =====================================================

    private ChaquiraPhase currentPhase = ChaquiraPhase.Azul;


    private Vector2 blueTopStart;
    private Vector2 blueBottomStart;

    private Vector2 whiteTopStart;
    private Vector2 whiteBottomStart;


    private float currentProgress;

    private float remainingTime;

    private float timeSinceLastPress;


    private bool gameActive;


    private Coroutine flowCoroutine;

    private Coroutine glowCoroutine;

    private Coroutine completionEffectCoroutine;

    private Vector3 blueCompletionFlashBaseScale;
    private Vector3 whiteCompletionFlashBaseScale;


    // =====================================================
    // AWAKE
    // =====================================================

    private void Awake()
    {
        blueTopStart = blueTop.anchoredPosition;
        blueBottomStart = blueBottom.anchoredPosition;
        whiteTopStart = whiteTop.anchoredPosition;
        whiteBottomStart = whiteBottom.anchoredPosition;

        if (blueCompletionFlash != null)
        {
            blueCompletionFlashBaseScale = blueCompletionFlash.transform.localScale;
        }

        if (whiteCompletionFlash != null)
        {
            whiteCompletionFlashBaseScale = whiteCompletionFlash.transform.localScale;
        }
    }


    // =====================================================
    // START
    // =====================================================

    private void Start()
    {
        PrepareScene();
        flowCoroutine = StartCoroutine(InitialFlow());
    }


    // =====================================================
    // PREPARAR ESCENA
    // =====================================================

    private void PrepareScene()
    {
        gameActive = false;
        currentPhase = ChaquiraPhase.Azul;

        if (blueGroup != null)
            blueGroup.SetActive(false);


        if (whiteGroup != null)
            whiteGroup.SetActive(false);


        if (progressPanel != null)
            progressPanel.SetActive(false);


        if (timerPanel != null)
            timerPanel.SetActive(false);


        if (startPanel != null)
            startPanel.SetActive(false);


        if (introController != null)
            introController.HideAll();


        if (endUI != null)
            endUI.HideAll();


        if (audioManager != null)
            audioManager.StopMusic();


        ResetBothPhases();
    }


    // =====================================================
    // FLUJO INICIAL
    // =====================================================

    private IEnumerator InitialFlow()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // -----------------------------------------
        // PRIMER DIALOGO
        // -----------------------------------------

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            introController
                .PlayFirstIntro()
        ));


        // -----------------------------------------
        // PREVISUALIZAR AZUL
        // -----------------------------------------

        currentPhase =
            ChaquiraPhase.Azul;


        PreparePhasePreview();


        // -----------------------------------------
        // SEGUNDO DIALOGO
        // -----------------------------------------

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            introController
                .PlayInstruction()
        ));


        // -----------------------------------------
        // COMENZAR
        // -----------------------------------------

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            StartRoundSequence()
        ));


        flowCoroutine = null;
    }


    // =====================================================
    // PREVISUALIZAR RONDA
    // =====================================================

    private void PreparePhasePreview()
    {
        gameActive = false;


        currentProgress = 0f;

        timeSinceLastPress = 999f;


        ResetCurrentPhaseVisuals();


        if (currentPhase ==
            ChaquiraPhase.Azul)
        {
            blueGroup.SetActive(true);

            whiteGroup.SetActive(false);

            blueButton.interactable =
                false;
        }
        else
        {
            blueGroup.SetActive(false);

            whiteGroup.SetActive(true);

            whiteButton.interactable =
                false;
        }


        if (progressPanel != null)
            progressPanel.SetActive(true);


        if (timerPanel != null)
            timerPanel.SetActive(false);


        UpdateProgressUI();
    }


    // =====================================================
    // PANEL COMIENZA
    // =====================================================

    private IEnumerator StartRoundSequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        gameActive = false;


        if (audioManager != null)
            audioManager.StopMusic();


        if (endUI != null)
            endUI.HideAll();


        if (timerPanel != null)
            timerPanel.SetActive(false);


        SetCurrentButtonInteractable(
            false
        );


        if (startPanel != null)
        {
            startPanel.SetActive(true);

            if (audioManager != null)
            {
                audioManager.PlayStartPanelSound();
            }
        }


        if (startPanelDuration > 0f)
        {
            yield return
                global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(
                    startPanelDuration
                ));
        }


        if (startPanel != null)
            startPanel.SetActive(false);


        BeginGameplay();
    }


    // =====================================================
    // COMENZAR JUEGO
    // =====================================================

    private void BeginGameplay()
    {
        currentProgress = 0f;


        remainingTime =
            roundDuration;


        timeSinceLastPress =
            999f;


        ResetCurrentPhaseVisuals();


        UpdateProgressUI();

        UpdateTimerUI();


        if (progressPanel != null)
            progressPanel.SetActive(true);


        if (timerPanel != null)
            timerPanel.SetActive(true);


        SetCurrentButtonInteractable(
            true
        );


        gameActive = true;


        if (audioManager != null)
            audioManager.PlayMusic();
    }


    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!gameActive)
            return;


        // -----------------------------------------
        // TIEMPO
        // -----------------------------------------

        remainingTime -=
            Time.deltaTime;


        remainingTime =
            Mathf.Max(
                0f,
                remainingTime
            );


        UpdateTimerUI();


        if (remainingTime <= 0f)
        {
            LoseRound();

            return;
        }


        // -----------------------------------------
        // RETROCESO
        // -----------------------------------------

        timeSinceLastPress +=
            Time.deltaTime;


        if (timeSinceLastPress >=
            decayGraceTime)
        {
            if (currentProgress > 0f)
            {
                currentProgress -=
                    progressDecayPerSecond *
                    Time.deltaTime;


                currentProgress =
                    Mathf.Clamp01(
                        currentProgress
                    );


                ApplyProgress();
            }
        }
    }


    // =====================================================
    // BOTON PRESIONADO
    // =====================================================

    public void OnMashButtonPressed()
    {
        if (!gameActive)
            return;


        // Sonido
        if (audioManager != null)
        {
            audioManager
                .PlayMashButton();
        }


        // Brillo
        FlashCurrentButton();


        // Reiniciar tiempo antes
        // del retroceso
        timeSinceLastPress = 0f;


        // Sumar progreso
        currentProgress +=
            progressPerPress;


        currentProgress =
            Mathf.Clamp01(
                currentProgress
            );


        // Mover hileras
        ApplyProgress();


        // -----------------------------------------
        // 100 %
        // -----------------------------------------

        if (currentProgress >= 1f)
        {
            gameActive = false;


            SetCurrentButtonInteractable(
                false
            );


            // NUEVO:
            // reemplazar las tres hileras
            // por el sprite ya completo.
            ShowCompletedCurrentPhase();


            flowCoroutine =
                StartCoroutine(
                    HandleRoundWin()
                );
        }
    }


    // =====================================================
    // MOVER HILERAS
    // =====================================================

    private void ApplyProgress()
    {
        if (currentPhase ==
            ChaquiraPhase.Azul)
        {
            blueTop.anchoredPosition =
                Vector2.Lerp(
                    blueTopStart,
                    blueTopTarget
                        .anchoredPosition,
                    currentProgress
                );


            blueBottom.anchoredPosition =
                Vector2.Lerp(
                    blueBottomStart,
                    blueBottomTarget
                        .anchoredPosition,
                    currentProgress
                );
        }

        else
        {
            whiteTop.anchoredPosition =
                Vector2.Lerp(
                    whiteTopStart,
                    whiteTopTarget
                        .anchoredPosition,
                    currentProgress
                );


            whiteBottom.anchoredPosition =
                Vector2.Lerp(
                    whiteBottomStart,
                    whiteBottomTarget
                        .anchoredPosition,
                    currentProgress
                );
        }


        UpdateProgressUI();
    }

    // =====================================================
    // MOSTRAR CHAQUIRAS COMPLETAS
    // =====================================================

    private void ShowCompletedCurrentPhase()
    {
        if (currentPhase == ChaquiraPhase.Azul)
        {
            if (blueTopObject != null)
                blueTopObject.SetActive(false);

            if (blueCenterObject != null)
                blueCenterObject.SetActive(false);

            if (blueBottomObject != null)
                blueBottomObject.SetActive(false);


            if (blueCompletedImage != null)
                blueCompletedImage.SetActive(true);
        }

        else
        {
            if (whiteTopObject != null)
                whiteTopObject.SetActive(false);

            if (whiteCenterObject != null)
                whiteCenterObject.SetActive(false);

            if (whiteBottomObject != null)
                whiteBottomObject.SetActive(false);


            if (whiteCompletedImage != null)
                whiteCompletedImage.SetActive(true);
        }

        // Sonido + destello
        StartCompletionEffect();
    }

    // =====================================================
    // PROGRESO UI
    // =====================================================

    private void UpdateProgressUI()
    {
        if (progressPercentText == null)
            return;


        int percentage =
            Mathf.RoundToInt(
                currentProgress *
                100f
            );


        progressPercentText.text =
            percentage + "%";
    }

    // =====================================================
    // TIEMPO UI
    // =====================================================

    private void UpdateTimerUI()
    {
        float normalizedTime = roundDuration > 0f ? remainingTime / roundDuration : 0f;

        if (timerFillImage != null)
        {
            timerFillImage.fillAmount = Mathf.Clamp01(normalizedTime);
        }


        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(remainingTime);
            timerText.text = seconds + " SEC";
        }
    }

    // =====================================================
    // BRILLO BOTON
    // =====================================================

    private void FlashCurrentButton()
    {
        GameObject glow =
            currentPhase ==
            ChaquiraPhase.Azul
            ? blueGlow
            : whiteGlow;


        if (glow == null)
            return;


        if (glowCoroutine != null)
        {
            StopCoroutine(
                glowCoroutine
            );
        }


        glowCoroutine =
            StartCoroutine(
                GlowRoutine(
                    glow
                )
            );
    }


    private IEnumerator GlowRoutine(
        GameObject glow)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        glow.SetActive(true);


        yield return
            global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(
                buttonGlowDuration
            ));


        glow.SetActive(false);


        glowCoroutine = null;
    }


    // =====================================================
    // GANAR RONDA
    // =====================================================

    private IEnumerator HandleRoundWin()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // La ronda ya terminó, gameActive queda en false, por lo que el tiempo deja de bajar, la barra deja de bajar y el progreso deja de retroceder

        gameActive = false;

        SetCurrentButtonInteractable(false);

        // =================================================
        // MOSTRAR RESULTADO COMPLETO
        // =================================================

        // En este momento ShowCompletedCurrentPhase() ya fue ejecutado desde OnMashButtonPressed().
        // Por lo tanto ya tenemos:
        // 3 hileras separadas OFF
        // sprite completo ON
        // Se deja todo congelado para que el jugador pueda verlo.

        if (completedPreviewDuration > 0f)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(completedPreviewDuration));
        }

        StopCompletionEffect();
        // Después de esos 1.5 segundos ocultamos elementos de gameplay antes de mostrar Victoria.
        if (timerPanel != null)
        {
            timerPanel.SetActive(false);
        }

        if (progressPanel != null)
        {
            progressPanel.SetActive(false);
        }

        // Ahora sí termina la música y comienza el sonido de victoria.
        if (audioManager != null)
        {
            audioManager.StopMusic();
            audioManager.PlayVictory();
        }
        // Ahora aparece PanelVictoria
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(endUI.PlayVictory()));

        // =================================================
        // TERMINO RONDA AZUL
        // =================================================

        if (currentPhase == ChaquiraPhase.Azul)
        {
            HideRoundVisuals();
            // Diálogo: "Ahora pasemos a las blancas"
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(introController.PlayBlueToWhite()));

            currentPhase =ChaquiraPhase.Blanca;
            PreparePhasePreview();

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(StartRoundSequence()));
        }

        // =================================================
        // TERMINO RONDA BLANCA
        // =================================================

        else
        {
            HideRoundVisuals();
            // Pantalla final
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(introController.PlayFinal()));

            if (string.IsNullOrWhiteSpace(nextSceneName))
            {
                Debug.LogError("No se configuró la siguiente escena.");
                yield break;
            }
            SceneManager.LoadScene(nextSceneName);
        }
        flowCoroutine = null;
    }

    // =====================================================
    // PERDER
    // =====================================================

    private void LoseRound()
    {
        if (!gameActive)
            return;


        gameActive = false;


        SetCurrentButtonInteractable(
            false
        );


        if (audioManager != null)
        {
            audioManager.StopMusic();

            audioManager.PlayDefeat();
        }


        if (timerPanel != null)
            timerPanel.SetActive(false);


        if (endUI != null)
        {
            endUI.ShowDefeat();
        }
    }


    // =====================================================
    // REINTENTAR
    // =====================================================

    public void RetryCurrentPhase()
    {
        if (flowCoroutine != null)
        {
            StopCoroutine(
                flowCoroutine
            );


            flowCoroutine = null;
        }


        if (endUI != null)
            endUI.HideAll();


        PreparePhasePreview();


        flowCoroutine =
            StartCoroutine(
                StartRoundSequence()
            );
    }


    // =====================================================
    // RESET VISUAL ACTUAL
    // =====================================================

    private void ResetCurrentPhaseVisuals()
    {
        StopCompletionEffect();
        currentProgress = 0f;

        if (currentPhase == ChaquiraPhase.Azul)
        {
            blueTop.anchoredPosition = blueTopStart;
            blueBottom.anchoredPosition = blueBottomStart;

            if (blueTopObject != null)
                blueTopObject.SetActive(true);

            if (blueCenterObject != null)
                blueCenterObject.SetActive(true);

            if (blueBottomObject != null)
                blueBottomObject.SetActive(true);


            if (blueCompletedImage != null)
                blueCompletedImage.SetActive(false);


            if (blueGlow != null)
                blueGlow.SetActive(false);
        }

        else
        {
            whiteTop.anchoredPosition = whiteTopStart;
            whiteBottom.anchoredPosition = whiteBottomStart;


            if (whiteTopObject != null)
                whiteTopObject.SetActive(true);

            if (whiteCenterObject != null)
                whiteCenterObject.SetActive(true);

            if (whiteBottomObject != null)
                whiteBottomObject.SetActive(true);


            if (whiteCompletedImage != null)
                whiteCompletedImage.SetActive(false);


            if (whiteGlow != null)
                whiteGlow.SetActive(false);
        }

        UpdateProgressUI();
    }


    // =====================================================
    // RESET TODO
    // =====================================================

    private void ResetBothPhases()
    {
        StopCompletionEffect();
        blueTop.anchoredPosition = blueTopStart;
        blueBottom.anchoredPosition = blueBottomStart;
        whiteTop.anchoredPosition = whiteTopStart;
        whiteBottom.anchoredPosition = whiteBottomStart;

        if (blueTopObject != null)
            blueTopObject.SetActive(true);

        if (blueCenterObject != null)
            blueCenterObject.SetActive(true);

        if (blueBottomObject != null)
            blueBottomObject.SetActive(true);

        if (blueCompletedImage != null)
            blueCompletedImage.SetActive(false);


        if (whiteTopObject != null)
            whiteTopObject.SetActive(true);

        if (whiteCenterObject != null)
            whiteCenterObject.SetActive(true);

        if (whiteBottomObject != null)
            whiteBottomObject.SetActive(true);

        if (whiteCompletedImage != null)
            whiteCompletedImage.SetActive(false);
    }


    // =====================================================
    // BOTON
    // =====================================================

    private void SetCurrentButtonInteractable(bool value)
    {
        if (currentPhase == ChaquiraPhase.Azul)
        {
            if (blueButton != null)
                blueButton.interactable = value;
        }

        else
        {
            if (whiteButton != null)
                whiteButton.interactable = value;
        }
    }


    // =====================================================
    // OCULTAR VISUALES
    // =====================================================

    private void HideRoundVisuals()
    {
        if (blueGroup != null)
            blueGroup.SetActive(false);


        if (whiteGroup != null)
            whiteGroup.SetActive(false);


        if (progressPanel != null)
            progressPanel.SetActive(false);


        if (timerPanel != null)
            timerPanel.SetActive(false);


        if (blueGlow != null)
            blueGlow.SetActive(false);


        if (whiteGlow != null)
            whiteGlow.SetActive(false);
    }

    private void StartCompletionEffect()
    {
        GameObject flash;
        Vector3 baseScale;

        if (currentPhase == ChaquiraPhase.Azul)
        {
            flash = blueCompletionFlash;
            baseScale = blueCompletionFlashBaseScale;
        }
        else
        {
            flash = whiteCompletionFlash;
            baseScale = whiteCompletionFlashBaseScale;
        }

        // Sonido justo cuando aparecen las chaquiras completas
        if (audioManager != null)
        {
            audioManager.PlayCompletionSparkle();
        }

        if (flash == null)
            return;

        if (completionEffectCoroutine != null)
        {
            StopCoroutine(completionEffectCoroutine);
        }
        completionEffectCoroutine = StartCoroutine(CompletionFlashRoutine(flash, baseScale));
    }

    private IEnumerator CompletionFlashRoutine(GameObject flash, Vector3 baseScale)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        RectTransform flashRect = flash.GetComponent<RectTransform>();

        if (flashRect == null)
            yield break;

        flash.SetActive(true);

        // =============================================
        // APARECER CRECIENDO
        // =============================================

        flashRect.localScale = Vector3.zero;
        float elapsed = 0f;

        while (elapsed < completionFlashGrowDuration)
        {
            elapsed += global::Santiago.Pausa.PausaGlobal.DeltaTime;
            float progress = Mathf.Clamp01(elapsed / completionFlashGrowDuration);

            // Suavizar el crecimiento
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);
            flashRect.localScale = Vector3.Lerp(Vector3.zero, baseScale, smoothProgress);

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        flashRect.localScale = baseScale;

        // =============================================
        // EFECTO DE "RESPIRACION"
        // =============================================

        while (true)
        {
            float wave = Mathf.Sin(global::Santiago.Pausa.PausaGlobal.Tiempo * completionFlashPulseSpeed * Mathf.PI * 2f);
            float multiplier = 1f + wave * completionFlashPulseAmount;
            flashRect.localScale = baseScale * multiplier;

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }

    private void StopCompletionEffect()
    {
        if (completionEffectCoroutine != null)
        {
            StopCoroutine(completionEffectCoroutine);
            completionEffectCoroutine = null;
        }

        if (blueCompletionFlash != null)
        {
            blueCompletionFlash.transform.localScale = blueCompletionFlashBaseScale;
            blueCompletionFlash.SetActive(false);
        }

        if (whiteCompletionFlash != null)
        {
            whiteCompletionFlash.transform.localScale = whiteCompletionFlashBaseScale;
            whiteCompletionFlash.SetActive(false);
        }
    }
}
