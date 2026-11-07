using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SheepEndUIController : MonoBehaviour
{
    [Header("PANELES")]
    [SerializeField]
    private GameObject victoryPanel;

    [SerializeField]
    private GameObject defeatPanel;


    [Header("VICTORIA")]
    [SerializeField]
    private TMP_Text victoryDialogueText;


    [Header("DERROTA")]
    [SerializeField]
    private TMP_Text defeatDialogueText;

    [SerializeField]
    private Button retryButton;


    [Header("DIALOGOS")]
    [SerializeField]
    private float secondsPerCharacter = 0.035f;


    [Tooltip(
        "Tiempo después de terminar " +
        "el diálogo de victoria antes " +
        "de cambiar de escena."
    )]
    [SerializeField]
    private float victoryHoldDuration = 2.5f;


    [Header("SIGUIENTE ESCENA")]
    [SerializeField]
    private string nextSceneName =
        "3-Felipe";


    [Header("REFERENCIAS")]
    [SerializeField]
    private SheepGameManager gameManager;

    [SerializeField]
    private SheepAudioManager audioManager;


    private Coroutine dialogueCoroutine;


    private const string VictoryDialogue =
        "Felicidades, has recolectado todas las ovejas necesarias para seguir con el nivel, ahora pasemos al siguiente proceso";


    private const string DefeatDialogue =
        "Vaya... Intenta ser más veloz la próxima vez y recolecta todas las ovejas a tiempo";


    public void HideAll()
    {
        StopCurrentDialogue();


        if (victoryPanel != null)
            victoryPanel.SetActive(false);


        if (defeatPanel != null)
            defeatPanel.SetActive(false);
    }


    private void StopCurrentDialogue()
    {
        if (dialogueCoroutine != null)
        {
            StopCoroutine(
                dialogueCoroutine
            );

            dialogueCoroutine = null;
        }

        if (audioManager != null)
        {
            audioManager.StopVoice();
        }
    }


    // =====================================================
    // VICTORIA
    // =====================================================

    public void ShowVictory()
    {
        HideAll();


        victoryPanel.SetActive(
            true
        );


        dialogueCoroutine =
            StartCoroutine(
                VictorySequence()
            );
    }


    private IEnumerator VictorySequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;

        if (audioManager != null)
        {
            audioManager.PlayVictoryDialogueVoice();
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            TypeText(
                victoryDialogueText,
                VictoryDialogue
            )
        ));


        yield return global::Santiago.Pausa.PausaGlobal.Esperar(
            WaitForVoiceToFinish()
        );


        yield return
            global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(
                victoryHoldDuration
            ));


        if (string.IsNullOrWhiteSpace(
                nextSceneName))
        {
            Debug.LogError(
                "No se configuró " +
                "la siguiente escena."
            );

            yield break;
        }


        SceneManager.LoadScene(
            nextSceneName
        );
    }


    // =====================================================
    // DERROTA
    // =====================================================

    public void ShowDefeat()
    {
        HideAll();


        defeatPanel.SetActive(
            true
        );


        if (retryButton != null)
        {
            retryButton.interactable =
                true;
        }


        dialogueCoroutine = StartCoroutine(DefeatSequence());
    }


    private IEnumerator DefeatSequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;

        if (audioManager != null)
        {
            audioManager.PlayDefeatDialogueVoice();
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            TypeText(
                defeatDialogueText,
                DefeatDialogue
            )
        ));
    }


    // =====================================================
    // REINTENTAR
    // =====================================================

    public void OnRetryPressed()
    {
        StopCurrentDialogue();

        if (retryButton != null)
        {
            retryButton.interactable =
                false;
        }


        StartCoroutine(
            RetrySequence()
        );
    }


    private IEnumerator RetrySequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float waitTime = 0f;


        if (audioManager != null)
        {
            waitTime =
                audioManager.PlayRetry();
        }


        if (waitTime > 0f)
        {
            yield return
                global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(
                    waitTime
                ));
        }


        if (gameManager != null)
        {
            gameManager
                .RetryFromDefeat();
        }
    }


    // =====================================================
    // MAQUINA DE ESCRIBIR
    // =====================================================

    private IEnumerator TypeText(
        TMP_Text textComponent,
        string completeText)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        textComponent.text =
            completeText;


        textComponent
            .maxVisibleCharacters = 0;


        textComponent
            .ForceMeshUpdate();


        int totalCharacters =
            textComponent
            .textInfo
            .characterCount;


        for (int i = 0;
             i <= totalCharacters;
             i++)
        {
            textComponent
                .maxVisibleCharacters = i;


            yield return
                global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(
                    secondsPerCharacter
                ));
        }


        textComponent
            .maxVisibleCharacters =
            int.MaxValue;
    }


    private IEnumerator WaitForVoiceToFinish()
    {
        while (audioManager != null && audioManager.IsVoicePlaying)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }
}
