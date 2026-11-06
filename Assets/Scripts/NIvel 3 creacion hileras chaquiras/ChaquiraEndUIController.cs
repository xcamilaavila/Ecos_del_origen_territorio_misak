using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChaquiraEndUIController : MonoBehaviour
{
    [Header("PANELES")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject defeatPanel;


    [Header("VICTORIA")]
    [SerializeField]
    private TMP_Text victoryDialogueText;


    [Header("DERROTA")]
    [SerializeField]
    private TMP_Text defeatDialogueText;

    [SerializeField]
    private Button retryButton;


    [Header("CONFIGURACION")]
    [SerializeField]
    private float secondsPerCharacter = 0.035f;

    [SerializeField]
    private float victoryHoldDuration = 2.5f;


    [Header("REFERENCIAS")]
    [SerializeField]
    private ChaquiraGameManager gameManager;

    [SerializeField]
    private ChaquiraAudioManager audioManager;


    private Coroutine dialogueCoroutine;


    private const string VictoryDialogue =
        "¡tapik kor! lograste juntarlas antes que el tiempo acabara";


    private const string DefeatDialogue =
        "Vamos... intenta ser mas veloz y juntar las chaquiras antes que acabe el tiempo";


    public void HideAll()
    {
        if (dialogueCoroutine != null)
        {
            StopCoroutine(dialogueCoroutine);

            dialogueCoroutine = null;
        }


        if (victoryPanel != null)
            victoryPanel.SetActive(false);


        if (defeatPanel != null)
            defeatPanel.SetActive(false);
    }


    public IEnumerator PlayVictory()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        HideAll();


        victoryPanel.SetActive(true);


        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            TypeText(
                victoryDialogueText,
                VictoryDialogue
            )
        ));


        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(
            victoryHoldDuration
        ));


        victoryPanel.SetActive(false);
    }


    public void ShowDefeat()
    {
        HideAll();


        defeatPanel.SetActive(true);


        if (retryButton != null)
            retryButton.interactable = true;


        dialogueCoroutine =
            StartCoroutine(
                TypeText(
                    defeatDialogueText,
                    DefeatDialogue
                )
            );
    }


    public void OnRetryPressed()
    {
        if (retryButton != null)
            retryButton.interactable = false;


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
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(
                waitTime
            ));
        }


        if (gameManager != null)
        {
            gameManager.RetryCurrentPhase();
        }
    }


    private IEnumerator TypeText(
        TMP_Text textComponent,
        string completeText)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        textComponent.text = completeText;

        textComponent.maxVisibleCharacters = 0;

        textComponent.ForceMeshUpdate();


        int total =
            textComponent.textInfo.characterCount;


        for (int i = 0;
             i <= total;
             i++)
        {
            textComponent.maxVisibleCharacters = i;


            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(
                secondsPerCharacter
            ));
        }


        textComponent.maxVisibleCharacters =
            int.MaxValue;
    }
}
