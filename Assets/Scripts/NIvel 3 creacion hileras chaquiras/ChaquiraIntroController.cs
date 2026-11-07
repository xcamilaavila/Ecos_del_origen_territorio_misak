using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChaquiraIntroController : MonoBehaviour
{
    private enum GuideVoice
    {
        FirstInstruction,
        SecondInstruction,
        BlueToWhite
    }

    // =====================================================
    // INTRO INICIAL
    // =====================================================

    [Header("INTRO INICIAL")]
    [SerializeField]
    private GameObject firstIntroGroup;

    [SerializeField]
    private TMP_Text firstIntroText;

    // =====================================================
    // INSTRUCCION
    // =====================================================

    [Header("INSTRUCCION")]
    [SerializeField]
    private GameObject instructionGroup;

    [SerializeField]
    private TMP_Text instructionText;

    // =====================================================
    // TRANSICION AZUL A BLANCO
    // =====================================================

    [Header("TRANSICION AZUL A BLANCO")]
    [SerializeField]
    private GameObject blueToWhiteGroup;

    [SerializeField]
    private TMP_Text blueToWhiteText;

    // =====================================================
    // FINAL
    // =====================================================

    [Header("FINAL")]
    [SerializeField]
    private GameObject finalGroup;

    [SerializeField]
    private TMP_Text finalText;

    [SerializeField]
    private RectTransform finalBlueChaquiras;

    [SerializeField]
    private RectTransform finalWhiteChaquiras;

    [Header("ANIMACION FINAL")]
    [SerializeField]
    [Range(0f, 0.3f)]
    private float finalPulseAmount = 0.06f;

    [SerializeField]
    private float finalPulseSpeed = 1.0f;

    // =====================================================
    // BOTON SALTAR
    // =====================================================

    [Header("BOTON SALTAR")]
    [SerializeField]
    private Button skipButton;

    [SerializeField]
    private ChaquiraAudioManager audioManager;

    // =====================================================
    // CONFIGURACION
    // =====================================================

    [Header("CONFIGURACION")]

    [SerializeField]
    private float secondsPerCharacter = 0.035f;

    [SerializeField]
    private float dialogueHoldDuration = 2.5f;

    // =====================================================
    // VARIABLES INTERNAS
    // =====================================================

    private bool skipEnabled;
    private bool isTyping;
    private bool completeTypingRequested;
    private bool advanceRequested;

    private Coroutine finalBluePulseCoroutine;
    private Coroutine finalWhitePulseCoroutine;

    private Vector3 finalBlueBaseScale;
    private Vector3 finalWhiteBaseScale;

    // =====================================================
    // TEXTOS
    // =====================================================

    private const string FirstDialogue = "Ahora continuemos con la fase de la construcción de las hileras de las chaquiras";
    private const string InstructionDialogue = "Debes oprimir el botón constantemente para lograr juntar las hileras de chaquiras, ¡hazlo antes que el tiempo termine!";
    private const string BlueToWhiteDialogue = "Muy bien, ya juntamos las chaquiras azules, ¡ahora pasemos a juntar las blancas!";
    private const string FinalDialogue = "¡Lo hiciste super! pudiste juntar todas las chaquiras con su color respectivo, ahora vamos a juntarlo todo";

    private void Awake()
    {
        if (finalBlueChaquiras != null)
        {
            finalBlueBaseScale = finalBlueChaquiras.localScale;
        }

        if (finalWhiteChaquiras != null)
        {
            finalWhiteBaseScale = finalWhiteChaquiras.localScale;
        }
    }

    // =====================================================
    // OCULTAR TODO
    // =====================================================

    public void HideAll()
    {
        StopFinalPulse();

        if (audioManager != null)
        {
            audioManager.StopVoice();
        }

        if (firstIntroGroup != null)
            firstIntroGroup.SetActive(false);


        if (instructionGroup != null)
            instructionGroup.SetActive(false);


        if (blueToWhiteGroup != null)
            blueToWhiteGroup.SetActive(false);


        if (finalGroup != null)
            finalGroup.SetActive(false);

        // Saltar solamente existe durante
        // los diálogos permitidos.
        if (skipButton != null)
        {
            skipButton.interactable = false;
            skipButton.gameObject.SetActive(false);
        }

        skipEnabled = false;
        isTyping = false;
        completeTypingRequested = false;
        advanceRequested = false;
    }

    // =====================================================
    // PRIMER DIALOGO
    // =====================================================

    public IEnumerator PlayFirstIntro()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        HideAll();
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            PlaySkippableDialogue(
                firstIntroGroup,
                firstIntroText,
                FirstDialogue,
                GuideVoice.FirstInstruction
            )
        ));
    }


    // =====================================================
    // DIALOGO DE INSTRUCCION
    // =====================================================

    public IEnumerator PlayInstruction()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        HideAll();
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            PlaySkippableDialogue(
                instructionGroup,
                instructionText,
                InstructionDialogue,
                GuideVoice.SecondInstruction
            )
        ));
    }

    // =====================================================
    // TRANSICION AZUL -> BLANCO
    // =====================================================

    public IEnumerator PlayBlueToWhite()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        HideAll();
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            PlaySkippableDialogue(
                blueToWhiteGroup,
                blueToWhiteText,
                BlueToWhiteDialogue,
                GuideVoice.BlueToWhite
            )
        ));
    }

    // =====================================================
    // DIALOGO FINAL
    // =====================================================
    //
    // Este NO tiene botón Saltar,
    // tal como pediste.
    // =====================================================

    public IEnumerator PlayFinal()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        HideAll();
        if (finalGroup != null)
        {
            finalGroup.SetActive(true);
        }

        // Sonido de confirmación justo cuando aparece la pantalla final.
        if (audioManager != null)
        {
            audioManager.PlayFinalConfirmation();
            audioManager.PlayFinalDialogueVoice();
        }

        // Empezar respiración de ambas chaquiras.
        StartFinalPulse();

        // Texto progresivo
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(TypeText(finalText, FinalDialogue)));

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(
            WaitForVoiceToFinish()
        );

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(dialogueHoldDuration));
        StopFinalPulse();

        if (finalGroup != null)
        {
            finalGroup.SetActive(false);
        }
    }

    // =====================================================
    // DIALOGO QUE SE PUEDE SALTAR
    // =====================================================

    private IEnumerator PlaySkippableDialogue(
        GameObject group,
        TMP_Text textComponent,
        string dialogue,
        GuideVoice voice)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        skipEnabled = true;
        completeTypingRequested = false;
        advanceRequested = false;

        if (group != null)
        {
            group.SetActive(true);
        }

        // Mostrar botón Saltar
        if (skipButton != null)
        {
            skipButton.gameObject.SetActive(true);
            skipButton.interactable = true;
        }

        // -----------------------------------------
        // ESCRIBIR TEXTO
        // -----------------------------------------

        PlayGuideVoice(voice);

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(TypeText(textComponent, dialogue)));

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(
            WaitForVoiceToFinish()
        );

        // -----------------------------------------
        // TEXTO COMPLETO
        // -----------------------------------------
        //
        // Si ya se solicitó avanzar,
        // no esperamos los 2.5 segundos.
        // -----------------------------------------

        if (!advanceRequested)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(WaitForAdvanceOrTimeout(dialogueHoldDuration)));
        }

        advanceRequested = false;

        completeTypingRequested = false;

        if (group != null)
        {
            group.SetActive(false);
        }

        // Ocultar botón
        if (skipButton != null)
        {
            skipButton.interactable = false;
            skipButton.gameObject.SetActive(false);
        }

        skipEnabled = false;
    }

    // =====================================================
    // BOTON SALTAR
    // =====================================================

    public void OnSkipPressed()
    {
        if (!skipEnabled)
            return;

        if (audioManager != null)
        {
            audioManager.PlaySkipButton();
        }

        // -----------------------------------------
        // TEXTO TODAVIA ESCRIBIENDOSE
        // -----------------------------------------

        if (isTyping)
        {
            // Primera pulsación: completar el texto.
            if (!completeTypingRequested)
            {
                completeTypingRequested = true;

                if (audioManager != null)
                {
                    audioManager.StopVoice();
                }
            }

            // Si se pulsa nuevamente muy rápido, además solicitamos avanzar.
            else
            {
                advanceRequested = true;
            }

            return;
        }

        // -----------------------------------------
        // TEXTO YA COMPLETO
        // -----------------------------------------

        // Segunda pulsación, pasar inmediatamente a lo siguiente
        if (audioManager != null)
        {
            audioManager.StopVoice();
        }

        advanceRequested = true;
    }


    // =====================================================
    // ESPERA DESPUES DEL TEXTO
    // =====================================================

    private IEnumerator WaitForAdvanceOrTimeout(float duration)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float elapsed = 0f;

        while (elapsed < duration && !advanceRequested)
        {
            elapsed += global::Santiago.Pausa.PausaGlobal.DeltaTime;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }


    private void PlayGuideVoice(GuideVoice voice)
    {
        if (audioManager == null)
            return;

        switch (voice)
        {
            case GuideVoice.FirstInstruction:
                audioManager.PlayFirstInstructionVoice();
                break;

            case GuideVoice.SecondInstruction:
                audioManager.PlaySecondInstructionVoice();
                break;

            case GuideVoice.BlueToWhite:
                audioManager.PlayBlueToWhiteDialogueVoice();
                break;
        }
    }


    private IEnumerator WaitForVoiceToFinish()
    {
        while (audioManager != null && audioManager.IsVoicePlaying)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }


    // =====================================================
    // MAQUINA DE ESCRIBIR
    // =====================================================

    private IEnumerator TypeText(TMP_Text textComponent, string completeText)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (textComponent == null)
            yield break;

        isTyping = true;

        completeTypingRequested = false;
        textComponent.text = completeText;
        textComponent.maxVisibleCharacters = 0;
        textComponent.ForceMeshUpdate();
        int totalCharacters = textComponent.textInfo.characterCount;

        for (int i = 0; i <= totalCharacters; i++)
        {
            // -------------------------------------
            // SALTAR ESCRITURA
            // -------------------------------------

            if (completeTypingRequested)
            {
                textComponent.maxVisibleCharacters = int.MaxValue;
                isTyping = false;
                completeTypingRequested = false;

                yield break;
            }

            textComponent.maxVisibleCharacters = i;

            // En lugar de esperar directamente WaitForSeconds, comprobamos cada frame si el usuario pulsó Saltar.
            float elapsed = 0f;

            while (elapsed < secondsPerCharacter)
            {
                if (completeTypingRequested)
                {
                    textComponent.maxVisibleCharacters = int.MaxValue;
                    isTyping = false;
                    completeTypingRequested = false;
                    yield break;
                }
                elapsed += global::Santiago.Pausa.PausaGlobal.DeltaTime;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
        }

        textComponent.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        completeTypingRequested = false;
    }

    private IEnumerator PulseFinalObject(RectTransform target, Vector3 baseScale)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        while (true)
        {
            float wave = Mathf.Sin(global::Santiago.Pausa.PausaGlobal.Tiempo * finalPulseSpeed * Mathf.PI * 2f);
            float multiplier = 1f + wave * finalPulseAmount;
            target.localScale = baseScale * multiplier;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }

    private void StartFinalPulse()
    {
        if (finalBlueChaquiras != null)
        {
            finalBluePulseCoroutine = StartCoroutine(PulseFinalObject(finalBlueChaquiras, finalBlueBaseScale));
        }

        if (finalWhiteChaquiras != null)
        {
            finalWhitePulseCoroutine =StartCoroutine(PulseFinalObject(finalWhiteChaquiras, finalWhiteBaseScale));
        }
    }

    private void StopFinalPulse()
    {
        if (finalBluePulseCoroutine != null)
        {
            StopCoroutine(finalBluePulseCoroutine);
            finalBluePulseCoroutine = null;
        }

        if (finalWhitePulseCoroutine != null)
        {
            StopCoroutine(finalWhitePulseCoroutine);
            finalWhitePulseCoroutine = null;
        }

        if (finalBlueChaquiras != null)
        {
            finalBlueChaquiras.localScale = finalBlueBaseScale;
        }

        if (finalWhiteChaquiras != null)
        {
            finalWhiteChaquiras.localScale = finalWhiteBaseScale;
        }
    }
}
