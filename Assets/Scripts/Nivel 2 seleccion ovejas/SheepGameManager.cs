using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SheepGameManager : MonoBehaviour
{
    [Header("OVEJAS")]
    [SerializeField]
    private RectTransform movementArea;

    [SerializeField]
    private RectTransform bagDropZone;


    [Header("CANTIDADES")]
    [SerializeField]
    private int requiredWhiteSheep = 5;

    [SerializeField]
    private int requiredBrownSheep = 4;


    [Header("CONTADORES")]
    [SerializeField]
    private GameObject counterPanel;

    [SerializeField]
    private TMP_Text whiteCounterText;

    [SerializeField]
    private TMP_Text brownCounterText;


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


    [Header("PANEL COMIENZA")]
    [SerializeField]
    private GameObject startPanel;

    [SerializeField]
    [Min(0f)]
    private float startPanelDuration = 2f;


    [Header("CONTROLADORES")]
    [SerializeField]
    private SheepIntroController introController;

    [SerializeField]
    private SheepEndUIController endUI;

    [SerializeField]
    private SheepAudioManager audioManager;


    private SheepController[] sheep;

    private int collectedWhite;
    private int collectedBrown;

    private float remainingTime;

    private bool gameActive;

    private Coroutine timerCoroutine;
    private Coroutine startSequenceCoroutine;


    public bool GameActive =>
        gameActive;


    // =====================================================
    // AWAKE
    // =====================================================

    private void Awake()
    {
        if (movementArea != null)
        {
            sheep =
                movementArea
                .GetComponentsInChildren
                <SheepController>(
                    true
                );
        }


        if (sheep == null)
            return;


        foreach (SheepController s
                 in sheep)
        {
            s.Configure(
                this,
                movementArea,
                bagDropZone
            );
        }
    }


    // =====================================================
    // START
    // =====================================================

    private void Start()
    {
        PrepareScene();


        StartCoroutine(
            InitialSequence()
        );
    }


    private void PrepareScene()
    {
        gameActive = false;


        if (startPanel != null)
            startPanel.SetActive(false);


        if (counterPanel != null)
            counterPanel.SetActive(false);


        if (timerPanel != null)
            timerPanel.SetActive(false);


        if (endUI != null)
            endUI.HideAll();


        ResetAllSheep();


        DisableAllSheepInteraction();
    }


    // =====================================================
    // INTRODUCCION
    // =====================================================

    private IEnumerator InitialSequence()
    {
        if (introController != null)
        {
            yield return StartCoroutine(
                introController
                    .PlayIntro()
            );


            introController
                .HideIntro();
        }


        yield return StartCoroutine(
            StartPanelSequence()
        );
    }


    // =====================================================
    // PANEL COMIENZA
    // =====================================================

    private IEnumerator StartPanelSequence()
    {
        gameActive = false;


        if (audioManager != null)
        {
            audioManager.StopMusic();
        }


        if (endUI != null)
        {
            endUI.HideAll();
        }


        if (counterPanel != null)
            counterPanel.SetActive(false);


        if (timerPanel != null)
            timerPanel.SetActive(false);


        // Restaurar todas las ovejas
        // detrás del panel.
        ResetAllSheep();

        DisableAllSheepInteraction();


        if (startPanel != null)
        {
            startPanel.SetActive(true);
        }


        if (startPanelDuration > 0f)
        {
            yield return
                new WaitForSecondsRealtime(
                    startPanelDuration
                );
        }


        if (startPanel != null)
        {
            startPanel.SetActive(false);
        }


        BeginGameplay();
    }


    // =====================================================
    // COMENZAR MECANICA
    // =====================================================

    private void BeginGameplay()
    {
        collectedWhite = 0;
        collectedBrown = 0;


        UpdateCounterUI();


        if (counterPanel != null)
            counterPanel.SetActive(true);


        if (timerPanel != null)
            timerPanel.SetActive(true);


        remainingTime =
            roundDuration;


        UpdateTimerUI();


        gameActive = true;


        foreach (SheepController s
                 in sheep)
        {
            s.SetGameplayEnabled(
                true
            );
        }


        if (audioManager != null)
        {
            audioManager.PlayMusic();
        }


        timerCoroutine =
            StartCoroutine(
                TimerRoutine()
            );
    }


    // =====================================================
    // RECOLECTAR OVEJA
    // =====================================================

    public void TryCollectSheep(
        SheepController selectedSheep)
    {
        if (!gameActive ||
            selectedSheep == null ||
            selectedSheep.IsCollected)
            return;


        selectedSheep.Collect();


        if (selectedSheep.Type ==
            SheepType.Blanca)
        {
            collectedWhite++;
        }
        else
        {
            collectedBrown++;
        }


        UpdateCounterUI();


        bool collectedEverything =
            collectedWhite >=
            requiredWhiteSheep
            &&
            collectedBrown >=
            requiredBrownSheep;


        if (collectedEverything)
        {
            WinGame();
        }
    }


    // =====================================================
    // CONTADORES
    // =====================================================

    private void UpdateCounterUI()
    {
        if (whiteCounterText != null)
        {
            whiteCounterText.text =
                "BLANCAS: " +
                collectedWhite +
                "/" +
                requiredWhiteSheep;
        }


        if (brownCounterText != null)
        {
            brownCounterText.text =
                "CAFÉS: " +
                collectedBrown +
                "/" +
                requiredBrownSheep;
        }
    }


    // =====================================================
    // TEMPORIZADOR
    // =====================================================

    private IEnumerator TimerRoutine()
    {
        remainingTime =
            roundDuration;


        while (remainingTime > 0f &&
               gameActive)
        {
            remainingTime -=
                Time.deltaTime;


            remainingTime =
                Mathf.Max(
                    0f,
                    remainingTime
                );


            UpdateTimerUI();


            yield return null;
        }


        timerCoroutine = null;


        if (gameActive)
        {
            LoseGame();
        }
    }


    private void UpdateTimerUI()
    {
        if (timerFillImage != null)
        {
            float progress =
                roundDuration > 0f
                ? remainingTime /
                  roundDuration
                : 0f;


            timerFillImage.fillAmount =
                Mathf.Clamp01(
                    progress
                );
        }


        if (timerText != null)
        {
            int seconds =
                Mathf.CeilToInt(
                    remainingTime
                );


            timerText.text =
                seconds + " SEC";
        }
    }


    // =====================================================
    // VICTORIA
    // =====================================================

    private void WinGame()
    {
        if (!gameActive)
            return;


        gameActive = false;


        StopTimer();

        DisableAllSheepInteraction();


        if (audioManager != null)
        {
            audioManager.StopMusic();

            audioManager.PlayVictory();
        }


        if (counterPanel != null)
            counterPanel.SetActive(false);


        if (timerPanel != null)
            timerPanel.SetActive(false);


        if (endUI != null)
        {
            endUI.ShowVictory();
        }
    }


    // =====================================================
    // DERROTA
    // =====================================================

    private void LoseGame()
    {
        if (!gameActive)
            return;


        gameActive = false;


        StopTimer();

        DisableAllSheepInteraction();


        if (audioManager != null)
        {
            audioManager.StopMusic();

            audioManager.PlayDefeat();
        }


        if (counterPanel != null)
            counterPanel.SetActive(false);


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

    public void RetryFromDefeat()
    {
        if (startSequenceCoroutine != null)
        {
            StopCoroutine(
                startSequenceCoroutine
            );
        }


        startSequenceCoroutine =
            StartCoroutine(
                RetrySequence()
            );
    }


    private IEnumerator RetrySequence()
    {
        if (endUI != null)
        {
            endUI.HideAll();
        }


        ResetAllSheep();


        yield return StartCoroutine(
            StartPanelSequence()
        );


        startSequenceCoroutine = null;
    }


    // =====================================================
    // RESET OVEJAS
    // =====================================================

    private void ResetAllSheep()
    {
        if (sheep == null)
            return;


        foreach (SheepController s
                 in sheep)
        {
            if (s == null)
                continue;


            if (!s.gameObject.activeSelf)
            {
                s.gameObject
                    .SetActive(true);
            }


            s.ResetSheep();
        }
    }


    private void DisableAllSheepInteraction()
    {
        if (sheep == null)
            return;


        foreach (SheepController s
                 in sheep)
        {
            if (s != null)
            {
                s.SetGameplayEnabled(
                    false
                );
            }
        }
    }


    private void StopTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(
                timerCoroutine
            );


            timerCoroutine = null;
        }
    }


    // =====================================================
    // EVITAR SUPERPOSICION
    // =====================================================

    public bool IsPositionFree(
        Vector2 candidate,
        SheepController requester,
        float minimumDistance)
    {
        if (sheep == null)
            return true;


        foreach (SheepController other
                 in sheep)
        {
            if (other == null ||
                other == requester ||
                other.IsCollected ||
                !other.gameObject.activeInHierarchy)
            {
                continue;
            }


            float distance =
                Vector2.Distance(
                    candidate,
                    other
                        .RectTransform
                        .anchoredPosition
                );


            if (distance <
                minimumDistance)
            {
                return false;
            }
        }


        return true;
    }


    public Vector2 GetSeparationVector(
        SheepController requester,
        float separationRadius)
    {
        Vector2 separation =
            Vector2.zero;


        if (sheep == null)
            return separation;


        Vector2 ownPosition =
            requester
                .RectTransform
                .anchoredPosition;


        foreach (SheepController other
                 in sheep)
        {
            if (other == null ||
                other == requester ||
                other.IsCollected ||
                !other.gameObject.activeInHierarchy)
            {
                continue;
            }


            Vector2 difference =
                ownPosition -
                other
                    .RectTransform
                    .anchoredPosition;


            float distance =
                difference.magnitude;


            if (distance > 0f &&
                distance <
                separationRadius)
            {
                float strength =
                    1f -
                    (
                        distance /
                        separationRadius
                    );


                separation +=
                    difference.normalized *
                    strength;
            }
        }


        return separation;
    }
}
