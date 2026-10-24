using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChaquiraIntroController : MonoBehaviour
{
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

    // =====================================================
    // TEXTOS
    // =====================================================

    private const string FirstDialogue = "Ahora continuemos con la fase de la construcción de las hileras de las chaquiras";

    private const string InstructionDialogue = "Debes oprimir el botón constantemente para lograr juntar las hileras de chaquiras, ¡hazlo antes que el tiempo termine!";

    private const string BlueToWhiteDialogue = "Muy bien, ya juntamos las chaquiras azules, ¡ahora pasemos a juntar las blancas!";

    private const string FinalDialogue = "¡Lo hiciste super! pudiste juntar todas las chaquiras con su color respectivo, ahora vamos a juntarlo todo";

    // =====================================================
    // OCULTAR TODO
    // =====================================================

    public void HideAll()
    {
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
        HideAll();
        yield return StartCoroutine(PlaySkippableDialogue(firstIntroGroup, firstIntroText, FirstDialogue));
    }


    // =====================================================
    // DIALOGO DE INSTRUCCION
    // =====================================================

    public IEnumerator PlayInstruction()
    {
        HideAll();
        yield return StartCoroutine(PlaySkippableDialogue(instructionGroup, instructionText, InstructionDialogue));
    }

    // =====================================================
    // TRANSICION AZUL -> BLANCO
    // =====================================================

    public IEnumerator PlayBlueToWhite()
    {
        HideAll();
        yield return StartCoroutine(PlaySkippableDialogue(blueToWhiteGroup, blueToWhiteText, BlueToWhiteDialogue));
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
        HideAll();
        if (finalGroup != null)
        {
            finalGroup.SetActive(true);
        }

        yield return StartCoroutine(TypeText(finalText,FinalDialogue));
        yield return new WaitForSecondsRealtime(dialogueHoldDuration);

        if (finalGroup != null)
        {
            finalGroup.SetActive(false);
        }
    }


    // =====================================================
    // DIALOGO QUE SE PUEDE SALTAR
    // =====================================================

    private IEnumerator PlaySkippableDialogue(GameObject group, TMP_Text textComponent, string dialogue)
    {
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

        yield return StartCoroutine(TypeText(textComponent, dialogue));

        // -----------------------------------------
        // TEXTO COMPLETO
        // -----------------------------------------
        //
        // Si ya se solicitó avanzar,
        // no esperamos los 2.5 segundos.
        // -----------------------------------------

        if (!advanceRequested)
        {
            yield return StartCoroutine(WaitForAdvanceOrTimeout(dialogueHoldDuration));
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
        advanceRequested = true;
    }


    // =====================================================
    // ESPERA DESPUES DEL TEXTO
    // =====================================================

    private IEnumerator WaitForAdvanceOrTimeout(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration && !advanceRequested)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }


    // =====================================================
    // MAQUINA DE ESCRIBIR
    // =====================================================

    private IEnumerator TypeText(TMP_Text textComponent, string completeText)
    {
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
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        textComponent.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        completeTypingRequested = false;
    }
}
