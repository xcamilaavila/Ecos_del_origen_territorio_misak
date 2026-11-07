using System.Collections;
using UnityEngine;

public class PlantingGameManager : MonoBehaviour
{
    [Header("PUNTOS DE SIEMBRA")]
    [SerializeField]
    private Transform plantingSpotsContainer;


    [Header("MOCHILAS")]
    [SerializeField]
    private SeedBagButton[] seedBags;


    [Header("LUNA")]
    [SerializeField]
    private RectTransform moon;

    [SerializeField]
    private RectTransform moonPointA;

    [SerializeField]
    private RectTransform moonPointB;

    [SerializeField]
    private float roundDuration = 60f;


    [Header("PANEL DE INICIO")]
    [SerializeField]
    private GameObject startPanel;

    [SerializeField]
    [Min(0f)]
    private float startPanelDuration = 2f;


    [Header("VICTORIA Y DERROTA")]
    [SerializeField]
    private EndGameUIController endGameUI;


    [Header("AUDIO")]
    [SerializeField]
    private PlantingAudioManager audioManager;


    private PlantingSpot[] plantingSpots;

    private SeedType? selectedSeed;

    private int plantedCount;

    private bool gameActive;

    private Coroutine moonCoroutine;

    private Coroutine startRoundCoroutine;


    // ======================================================
    // AWAKE
    // ======================================================

    private void Awake()
    {
        if (plantingSpotsContainer != null)
        {
            plantingSpots = plantingSpotsContainer.GetComponentsInChildren<PlantingSpot>(true);
        }
    }


    // ======================================================
    // START
    // ======================================================

    private void Start()
    {
        StartRound();
    }


    // ======================================================
    // PREPARAR NUEVA PARTIDA
    // ======================================================

    public void StartRound()
    {
        // Detener corrutina de inicio anterior
        if (startRoundCoroutine != null)
        {
            StopCoroutine(startRoundCoroutine);

            startRoundCoroutine = null;
        }


        // Detener luna anterior
        if (moonCoroutine != null)
        {
            StopCoroutine(moonCoroutine);

            moonCoroutine = null;
        }


        // Todavía NO ha comenzado la partida
        gameActive = false;

        plantedCount = 0;

        selectedSeed = null;


        // -----------------------------------------
        // DETENER AUDIO ANTERIOR
        // -----------------------------------------

        if (audioManager != null)
        {
            audioManager.StopMusic();

            audioManager.StopSFX();
        }


        // -----------------------------------------
        // OCULTAR VICTORIA / DERROTA
        // -----------------------------------------

        if (endGameUI != null)
        {
            endGameUI.HideAll();
        }


        // -----------------------------------------
        // BLOQUEAR LOS PUNTOS
        // -----------------------------------------

        if (plantingSpots != null)
        {
            foreach (PlantingSpot spot in plantingSpots)
            {
                if (spot != null)
                {
                    spot.LockSpot();
                }
            }
        }


        // -----------------------------------------
        // BLOQUEAR MOCHILAS
        // -----------------------------------------

        foreach (SeedBagButton bag in seedBags)
        {
            if (bag == null)
                continue;


            bag.SetSelected(false);

            bag.SetInteractable(false);
        }


        // -----------------------------------------
        // REINICIAR LUNA
        // -----------------------------------------

        if (moon != null && moonPointA != null)
        {
            moon.position = moonPointA.position;
        }


        // -----------------------------------------
        // MOSTRAR PANEL COMIENZA
        // -----------------------------------------

        if (startPanel != null)
        {
            startPanel.SetActive(true);

            if (audioManager != null)
            {
                audioManager.PlayStartPanelSound();
            }
        }


        // Iniciar cuenta previa
        startRoundCoroutine = StartCoroutine(StartRoundSequence());
    }


    // ======================================================
    // PANEL "COMIENZA"
    // ======================================================

    private IEnumerator StartRoundSequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // Esperar tiempo configurado
        if (startPanelDuration > 0f)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(startPanelDuration));
        }


        // Ocultar panel
        if (startPanel != null)
        {
            startPanel.SetActive(false);
        }


        // -----------------------------------------
        // GENERAR LOS 18 PUNTOS ALEATORIOS
        // -----------------------------------------

        foreach (PlantingSpot spot in plantingSpots)
        {
            int randomValue = Random.Range(0, 3);


            SeedType randomSeed = (SeedType)randomValue;


            spot.Initialize(this, randomSeed);
        }


        // -----------------------------------------
        // ACTIVAR MOCHILAS
        // -----------------------------------------

        foreach (SeedBagButton bag in seedBags)
        {
            if (bag == null)
                continue;


            bag.SetSelected(false);

            bag.SetInteractable(true);
        }


        // -----------------------------------------
        // AHORA SI COMIENZA LA MECANICA
        // -----------------------------------------

        gameActive = true;


        // Iniciar música
        if (audioManager != null)
        {
            audioManager.PlayMusic();
        }


        // Iniciar luna
        moonCoroutine = StartCoroutine(MoveMoon());


        startRoundCoroutine = null;
    }


    // ======================================================
    // SELECCIONAR MOCHILA
    // ======================================================

    public void SelectSeed(SeedType seed)
    {
        if (!gameActive)
            return;


        // Sonido de selección
        if (audioManager != null)
        {
            audioManager.PlayBagSelectSound();
        }


        selectedSeed = seed;


        foreach (SeedBagButton bag in seedBags)
        {
            if (bag == null)
                continue;


            bool selected = bag.Type == seed;


            bag.SetSelected(selected);
        }
    }


    // ======================================================
    // INTENTAR PLANTAR
    // ======================================================

    public void TryPlant(PlantingSpot spot)
    {
        if (!gameActive)
            return;


        if (spot == null)
            return;


        if (spot.IsPlanted)
            return;


        // No seleccionó mochila
        if (!selectedSeed.HasValue)
        {
            Debug.Log("Primero debes seleccionar una mochila.");

            return;
        }


        // -----------------------------------------
        // CORRECTO
        // -----------------------------------------

        if (selectedSeed.Value == spot.RequiredSeed)
        {
            CorrectPlant(spot);
        }

        // -----------------------------------------
        // INCORRECTO
        // -----------------------------------------

        else
        {
            LoseGame(DefeatReason.WrongSeed);
        }
    }


    // ======================================================
    // PLANTAR CORRECTAMENTE
    // ======================================================

    private void CorrectPlant(PlantingSpot spot)
    {
        spot.Plant();


        // Sonido de plantar
        if (audioManager != null)
        {
            audioManager.PlayPlantSound();
        }


        plantedCount++;


        Debug.Log(plantedCount + "/" + plantingSpots.Length);


        // ¿Ya terminó?
        if (plantedCount >= plantingSpots.Length)
        {
            WinGame();
        }
    }


    // ======================================================
    // MOVIMIENTO LUNA
    // ======================================================

    private IEnumerator MoveMoon()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (moon == null || moonPointA == null || moonPointB == null)
        {
            Debug.LogError("Faltan referencias de la luna.");

            yield break;
        }


        float elapsedTime = 0f;

        Vector3 startPosition = moonPointA.position;


        Vector3 endPosition = moonPointB.position;


        moon.position = startPosition;


        while (elapsedTime < roundDuration && gameActive)
        {
            elapsedTime += Time.deltaTime;
            
            float progress = Mathf.Clamp01(elapsedTime / roundDuration);

            moon.position = Vector3.Lerp(startPosition, endPosition, progress);

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        
        // La propia corrutina terminó
        moonCoroutine = null;

        // Si seguía jugando,
        // perdió por tiempo
        if (gameActive)
        {
            moon.position = endPosition;


            LoseGame(DefeatReason.TimeExpired);
        }
    }


    // ======================================================
    // GANAR
    // ======================================================

    private void WinGame()
    {
        if (!gameActive)
            return;


        gameActive = false;


        // Detener Luna inmediatamente
        StopMoon();


        // Bloquear interacción
        LockGame();


        // Detener música + sonido victoria
        if (audioManager != null)
        {
            audioManager.StopMusic();

            audioManager.PlayVictorySound();
        }


        // Mostrar UI victoria
        if (endGameUI != null)
        {
            endGameUI.ShowVictory();
        }


        Debug.Log(
            "¡Victoria!"
        );
    }


    // ======================================================
    // PERDER
    // ======================================================

    private void LoseGame(DefeatReason reason)
    {
        if (!gameActive)
            return;

        gameActive = false;

        // Detener Luna
        StopMoon();

        // Bloquear interacción
        LockGame();

        // Detener música + sonido derrota
        if (audioManager != null)
        {
            audioManager.StopMusic();

            audioManager.PlayDefeatSound();
        }


        // Mostrar panel correspondiente
        if (endGameUI != null)
        {
            endGameUI.ShowDefeat(reason);
        }


        Debug.Log("Derrota: " + reason);
    }


    // ======================================================
    // DETENER LUNA
    // ======================================================

    private void StopMoon()
    {
        if (moonCoroutine != null)
        {
            StopCoroutine(moonCoroutine);

            moonCoroutine = null;
        }
    }


    // ======================================================
    // BLOQUEAR MECANICA
    // ======================================================

    private void LockGame()
    {
        if (plantingSpots != null)
        {
            foreach (PlantingSpot spot in plantingSpots)
            {
                if (spot != null)
                {
                    spot.LockSpot();
                }
            }
        }


        foreach (SeedBagButton bag in seedBags)
        {
            if (bag != null)
            {
                bag.SetInteractable(false);
            }
        }
    }


    // ======================================================
    // REINTENTAR
    // ======================================================

    public void RetryRound()
    {
        // La voz se corta en el mismo instante en que se pulsa Reintentar.
        // El sonido del botón conserva la espera que ya tenía la mecánica.
        if (audioManager != null)
        {
            audioManager.StopVoice();
        }

        StartCoroutine(RetryRoundSequence());
    }

    private IEnumerator RetryRoundSequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float waitTime = 0f;

        if (audioManager != null)
        {
            waitTime = audioManager.PlayRetryButtonSound();
        }

        if (waitTime > 0f)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(waitTime));
        }

        StartRound();
    }
}
