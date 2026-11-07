using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum DefeatReason
{
    TimeExpired,
    WrongSeed
}

public class EndGameUIController : MonoBehaviour
{
    [Header("PANELES")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject defeatPanel;

    [Header("GUIA PRINCIPAL")]
    [SerializeField] private GameObject mainGuide;


    [Header("VICTORIA - GUIA")]
    [SerializeField] private Image victoryGuideImage;

    [SerializeField] private Sprite victoryGuideFirstSprite;
    [SerializeField] private Sprite victoryGuideSecondSprite;

    [SerializeField] private TMP_Text victoryDialogueText;

    [SerializeField] private GameObject vamosButton;


    [Header("DERROTA - GUIA")]
    [SerializeField] private Image defeatGuideImage;

    [Tooltip("Sprite cuando se acaba el tiempo")]
    [SerializeField] private Sprite defeatTimeSprite;

    [Tooltip("Sprite cuando planta una semilla incorrecta")]
    [SerializeField] private Sprite defeatWrongSeedSprite;

    [SerializeField] private TMP_Text defeatDialogueText;


    [Header("EFECTO DE ESCRITURA")]
    [SerializeField] private float secondsPerCharacter = 0.035f;

    [SerializeField] private float delayBetweenVictoryDialogues = 3f;

    [Header("AUDIO")]
    [SerializeField] private PlantingAudioManager audioManager;


    [Header("SIGUIENTE ESCENA")]
    [SerializeField] private string nextSceneName;


    private Coroutine dialogueCoroutine;


    // ------------------------------------------------
    // TEXTOS
    // ------------------------------------------------

    private const string VictoryDialogue1 = "¡Lo lograste!, lo hiciste antes de que el ciclo de la noche terminara, ahora sigue la cosecha...";

    private const string VictoryDialogue2 = "Vamos, pasemos a la siguiente mecánica";

    private const string DefeatTimeDialogue = "La luna llegó al final, el ciclo de la noche terminó y no lograste cultivar todas las semillas a tiempo, inténtalo otra vez.";

    private const string DefeatWrongSeedDialogue = "Intentaste sembrar una semilla en el lugar incorrecto. Asegúrate de sembrarlas en los lugares indicados marcados por el mismo color de sus mochilas.";


    private void Awake()
    {
        HideAll();
    }


    // =========================================================
    // VICTORIA
    // =========================================================

    public void ShowVictory()
    {
        StopCurrentDialogue();

        //Ocultar al guía de cuerpo completo
        if (mainGuide != null)
            mainGuide.SetActive(false);

        defeatPanel.SetActive(false);
        victoryPanel.SetActive(true);

        victoryDialogueText.text = "";

        if (victoryGuideImage != null)
        {
            victoryGuideImage.sprite = victoryGuideFirstSprite;
        }

        if (vamosButton != null)
        {
            vamosButton.SetActive(false);
        }

        dialogueCoroutine = StartCoroutine(VictorySequence());
    }


    private IEnumerator VictorySequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;

        // PRIMER DIALOGO
        if (audioManager != null)
        {
            audioManager.PlayVictoryFirstDialogueVoice();
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(TypeText(victoryDialogueText, VictoryDialogue1)));


        // El cambio de diálogo solo ocurre cuando terminaron tanto
        // la escritura como la voz. Si no hay clip asignado, continúa enseguida.
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(WaitForVoiceToFinish());


        // Esperar exactamente 3 segundos
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(delayBetweenVictoryDialogues));


        // Cambiar expresión del guía
        if (victoryGuideImage != null)
        {
            victoryGuideImage.sprite = victoryGuideSecondSprite;
        }


        // Limpiar diálogo anterior
        victoryDialogueText.text = "";


        // Mostrar botón ¡Vamos!
        // justo cuando comienza el segundo diálogo
        if (vamosButton != null)
        {
            vamosButton.SetActive(true);
        }


        // SEGUNDO DIALOGO
        if (audioManager != null)
        {
            audioManager.PlayVictorySecondDialogueVoice();
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(TypeText(victoryDialogueText, VictoryDialogue2)));
    }


    // =========================================================
    // DERROTA
    // =========================================================

    public void ShowDefeat(DefeatReason reason)
    {
        StopCurrentDialogue();

        //Ocultar al guía de cuerpo completo
        if (mainGuide != null)
            mainGuide.SetActive(false);

        victoryPanel.SetActive(false);
        defeatPanel.SetActive(true);

        defeatDialogueText.text = "";

        string dialogue = "";


        switch (reason)
        {
            // -----------------------------------------
            // LA LUNA LLEGO AL FINAL
            // -----------------------------------------

            case DefeatReason.TimeExpired:

                dialogue = DefeatTimeDialogue;

                if (defeatGuideImage != null && defeatTimeSprite != null)
                {
                    defeatGuideImage.sprite = defeatTimeSprite;
                }

                break;


            // -----------------------------------------
            // SEMILLA INCORRECTA
            // -----------------------------------------

            case DefeatReason.WrongSeed:

                dialogue = DefeatWrongSeedDialogue;

                if (defeatGuideImage != null && defeatWrongSeedSprite != null)
                {
                    defeatGuideImage.sprite = defeatWrongSeedSprite;
                }

                break;
        }


        dialogueCoroutine = StartCoroutine(DefeatSequence(reason, dialogue));
    }


    private IEnumerator DefeatSequence(DefeatReason reason, string dialogue)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;

        if (audioManager != null)
        {
            audioManager.PlayDefeatDialogueVoice(reason);
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(
            StartCoroutine(TypeText(defeatDialogueText, dialogue))
        );
    }


    // =========================================================
    // EFECTO MAQUINA DE ESCRIBIR
    // =========================================================

    private IEnumerator TypeText(TMP_Text textComponent, string completeText)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        textComponent.text = completeText;

        textComponent.maxVisibleCharacters = 0;

        // Obligamos a TMP a calcular
        // la cantidad de caracteres.
        textComponent.ForceMeshUpdate();

        int totalCharacters = textComponent.textInfo.characterCount;


        for (int i = 0; i <= totalCharacters; i++)
        {
            textComponent.maxVisibleCharacters = i;

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(secondsPerCharacter));
        }


        textComponent.maxVisibleCharacters = int.MaxValue;
    }


    private IEnumerator WaitForVoiceToFinish()
    {
        while (audioManager != null && audioManager.IsVoicePlaying)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }


    // =========================================================
    // OCULTAR UI
    // =========================================================

    public void HideAll()
    {
        StopCurrentDialogue();

        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        if (defeatPanel != null)
            defeatPanel.SetActive(false);

        if (vamosButton != null)
            vamosButton.SetActive(false);

        //Mostrar nuevamente el guía principal
        if (mainGuide != null)
            mainGuide.SetActive(true);
    }


    private void StopCurrentDialogue()
    {
        if (dialogueCoroutine != null)
        {
            StopCoroutine(dialogueCoroutine);

            dialogueCoroutine = null;
        }

        if (audioManager != null)
        {
            audioManager.StopVoice();
        }
    }


    // =========================================================
    // CAMBIO DE ESCENA
    // =========================================================

    public void GoToNextScene()
    {
        StopCurrentDialogue();

        StartCoroutine(
        GoToNextSceneSequence());
    }

    private IEnumerator GoToNextSceneSequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float waitTime = 0f;

        if (audioManager != null)
        {
            waitTime = audioManager.PlayVamosButtonSound();
        }

        if (waitTime > 0f)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(waitTime));
        }

        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogError("No has configurado la siguiente escena.");
            yield break;
        }

        SceneManager.LoadScene(nextSceneName);
    }
}
