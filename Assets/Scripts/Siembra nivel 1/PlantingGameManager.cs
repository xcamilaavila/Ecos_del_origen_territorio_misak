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

    [Header("Pantallas")]
    [SerializeField]
    private GameObject winPanel;

    [SerializeField]
    private GameObject losePanel;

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

    public void StartRound()
    {
        if (moonCoroutine != null)
        {
            StopCoroutine(moonCoroutine);
        }

        gameActive = true;

        plantedCount = 0;

        selectedSeed = null;

        if (winPanel != null)
            winPanel.SetActive(false);

        if (losePanel != null)
            losePanel.SetActive(false);

        // Deseleccionar mochilas
        foreach (SeedBagButton bag in seedBags)
        {
            if (bag == null)
                continue;

            bag.SetSelected(false);

            bag.SetInteractable(true);
        }

        // Asignar un color aleatorio
        // a cada punto de siembra
        foreach (PlantingSpot spot in plantingSpots)
        {
            int randomValue = Random.Range(0, 3);

            SeedType randomSeed = (SeedType)randomValue;

            spot.Initialize(this, randomSeed);
        }

        // Colocar la luna al inicio
        if (moon != null && moonPointA != null)
        {
            moon.position = moonPointA.position;
        }

        moonCoroutine = StartCoroutine(MoveMoon());
    }

    public void SelectSeed(SeedType seed)
    {
        if (!gameActive)
            return;

        selectedSeed = seed;

        foreach (SeedBagButton bag in seedBags)
        {
            if (bag == null)
                continue;

            bool isSelected = bag.Type == seed;

            bag.SetSelected(isSelected);
        }

        Debug.Log("Semilla seleccionada: " + seed);
    }

    public void TryPlant(PlantingSpot spot)
    {
        if (!gameActive)
            return;

        if (spot == null)
            return;

        if (spot.IsPlanted)
            return;

        // Si no ha seleccionado mochila, no hacemos nada
        if (!selectedSeed.HasValue)
        {
            Debug.Log("Primero selecciona una mochila.");

            return;
        }

        // Comprobar si coincide
        if (selectedSeed.Value == spot.RequiredSeed)
        {
            CorrectPlant(spot);
        }
        else
        {
            WrongPlant();
        }
    }

    private void CorrectPlant(PlantingSpot spot)
    {
        spot.Plant();

        plantedCount++;

        Debug.Log("Semilla correcta. " + plantedCount + "/" + plantingSpots.Length);

        // ¿Ya están plantadas todas?
        if (plantedCount >= plantingSpots.Length)
        {
            WinGame();
        }
    }

    private void WrongPlant()
    {
        Debug.Log("Semilla incorrecta. Perdiste.");

        LoseGame();
    }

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

            // Movimiento constante A a B
            moon.position = Vector3.Lerp(startPosition, endPosition, progress);

            yield return null;
        }

        if (gameActive)
        {
            moon.position = endPosition;

            Debug.Log("La luna llegó al final.");

            LoseGame();
        }
    }

    private void WinGame()
    {
        if (!gameActive)
            return;

        gameActive = false;

        Debug.Log("¡Ganaste! Plantaste todas " + "las semillas a tiempo.");

        LockGame();

        if (winPanel != null)
            winPanel.SetActive(true);
    }

    private void LoseGame()
    {
        if (!gameActive)
            return;

        gameActive = false;

        Debug.Log("Perdiste la mecánica.");

        LockGame();

        if (losePanel != null)
            losePanel.SetActive(true);
    }

    private void LockGame()
    {
        foreach (PlantingSpot spot in plantingSpots)
        {
            spot.LockSpot();
        }

        foreach (SeedBagButton bag in seedBags)
        {
            if (bag != null)
                bag.SetInteractable(false);
        }
    }

    public void RetryRound()
    {
        StartRound();
    }
}
