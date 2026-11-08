using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class PlantingSpot : MonoBehaviour
{
    [Header("Imágenes")]
    [SerializeField] private Image glowImage;
    [SerializeField] private Image plantedImage;

    [Header("Brillos")]
    [SerializeField] private Sprite calendulaGlow;
    [SerializeField] private Sprite mentaGlow;
    [SerializeField] private Sprite siemprevivaGlow;

    [Header("Semillas plantadas")]
    [SerializeField] private Sprite calendulaPlanted;
    [SerializeField] private Sprite mentaPlanted;
    [SerializeField] private Sprite siemprevivaPlanted;

    private Button button;
    private PlantingGameManager gameManager;

    public SeedType RequiredSeed { get; private set; }

    public bool IsPlanted { get; private set; }

    private void Awake()
    {
        button = GetComponent<Button>();

        button.onClick.AddListener(OnPressed);
    }

    public void Initialize(PlantingGameManager manager, SeedType requiredSeed)
    {
        gameManager = manager;

        RequiredSeed = requiredSeed;

        IsPlanted = false;

        button.interactable = true;

        if (glowImage != null)
        {
            glowImage.gameObject.SetActive(true);

            glowImage.sprite = GetGlowSprite(requiredSeed);
        }

        if (plantedImage != null)
        {
            plantedImage.gameObject.SetActive(false);
        }
    }

    private void OnPressed()
    {
        if (gameManager == null)
            return;

        if (IsPlanted)
            return;

        gameManager.TryPlant(this);
    }

    public void Plant()
    {
        IsPlanted = true;

        if (glowImage != null)
        {
            glowImage.gameObject.SetActive(false);
        }

        if (plantedImage != null)
        {
            plantedImage.sprite = GetPlantedSprite(RequiredSeed);

            plantedImage.gameObject.SetActive(true);
        }

        button.interactable = false;
    }

    public void LockSpot()
    {
        button.interactable = false;
    }

    private Sprite GetGlowSprite(SeedType type)
    {
        switch (type)
        {
            case SeedType.Calendula:
                return calendulaGlow;

            case SeedType.Menta:
                return mentaGlow;

            case SeedType.Siempreviva:
                return siemprevivaGlow;

            default:
                return null;
        }
    }

    private Sprite GetPlantedSprite(SeedType type)
    {
        switch (type)
        {
            case SeedType.Calendula:
                return calendulaPlanted;

            case SeedType.Menta:
                return mentaPlanted;

            case SeedType.Siempreviva:
                return siemprevivaPlanted;

            default:
                return null;
        }
    }
}
