using System.Collections;
using UnityEngine;

public class PlantingGameManager : MonoBehaviour
{
    [Header("Puntos de siembra")]
    [SerializeField]
    private Transform plantingSpotsContainer;


    [Header("Mochilas")]
    [SerializeField]
    private SeedBagButton[] seedBags;


    [Header("Luna")]
    [SerializeField]
    private RectTransform moon;

    [SerializeField]
    private RectTransform moonPointA;

    [SerializeField]
    private RectTransform moonPointB;

    [SerializeField]
    private float roundDuration = 60f;


    [Header("Interfaz de victoria y derrota")]
    [SerializeField]
    private EndGameUIController endGameUI;


    private PlantingSpot[] plantingSpots;

    private SeedType? selectedSeed;

    private int plantedCount;

    private bool gameActive;

    private Coroutine moonCoroutine;


    private void Awake()
    {
        if (plantingSpotsContainer != null)
        {
            plantingSpots = plantingSpotsContainer.GetComponentsInChildren<PlantingSpot>(true);
        }
    }


    private void Start()
    {
        StartRound();
    }


    // ======================================================
    // INICIAR PARTIDA
    // ======================================================

    public void StartRound()
    {
        if (moonCoroutine != null)
        {
            StopCoroutine(moonCoroutine);

            moonCoroutine = null;
        }


        gameActive = true;

        plantedCount = 0;

        selectedSeed = null;


        // Ocultar victoria / derrota
        if (endGameUI != null)
        {
            endGameUI.HideAll();
        }


        // Reactivar mochilas
        foreach (SeedBagButton bag in seedBags)
        {
            if (bag == null)
                continue;

            bag.SetSelected(false);

            bag.SetInteractable(true);
        }


        // Asignar aleatoriamente
        // un tipo de semilla a cada punto
        foreach (PlantingSpot spot in plantingSpots)
        {
            int randomValue = Random.Range(0, 3);

            SeedType randomSeed = (SeedType)randomValue;

            spot.Initialize(this, randomSeed);
        }


        // Luna al punto inicial
        if (moon != null && moonPointA != null)
        {
            moon.position = moonPointA.position;
        }


        // Iniciar movimiento
        moonCoroutine = StartCoroutine(MoveMoon());
    }


    // ======================================================
    // SELECCIONAR SEMILLA
    // ======================================================

    public void SelectSeed(SeedType seed)
    {
        if (!gameActive)
            return;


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


        // Correcto
        if (selectedSeed.Value == spot.RequiredSeed)
        {
            CorrectPlant(spot);
        }

        // Incorrecto
        else
        {
            LoseGame(DefeatReason.WrongSeed);
        }
    }


    // ======================================================
    // SEMILLA CORRECTA
    // ======================================================

    private void CorrectPlant(PlantingSpot spot)
    {
        spot.Plant();

        plantedCount++;


        Debug.Log(plantedCount + "/" + plantingSpots.Length);


        // Ya plantó todas
        if (plantedCount >= plantingSpots.Length)
        {
            WinGame();
        }
    }


    // ======================================================
    // MOVIMIENTO DE LA LUNA
    // ======================================================

    private IEnumerator MoveMoon()
    {
        float elapsedTime = 0f;


        Vector3 startPosition = moonPointA.position;


        Vector3 endPosition = moonPointB.position;


        moon.position = startPosition;


        while (elapsedTime < roundDuration && gameActive)
        {
            elapsedTime += Time.deltaTime;


            float progress = Mathf.Clamp01(elapsedTime / roundDuration);


            moon.position = Vector3.Lerp(startPosition, endPosition, progress);


            yield return null;
        }


        // Si todavía seguía jugando
        // cuando terminó el tiempo, entonces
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


        LockGame();


        if (endGameUI != null)
        {
            endGameUI.ShowVictory();
        }


        Debug.Log("¡Victoria!");
    }


    // ======================================================
    // PERDER
    // ======================================================

    private void LoseGame(
        DefeatReason reason)
    {
        if (!gameActive)
            return;


        gameActive = false;


        LockGame();


        if (endGameUI != null)
        {
            endGameUI.ShowDefeat(reason);
        }


        Debug.Log("Derrota: " + reason);
    }


    // ======================================================
    // BLOQUEAR JUEGO
    // ======================================================

    private void LockGame()
    {
        foreach (PlantingSpot spot in plantingSpots)
        {
            spot.LockSpot();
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
        StartRound();
    }
}
