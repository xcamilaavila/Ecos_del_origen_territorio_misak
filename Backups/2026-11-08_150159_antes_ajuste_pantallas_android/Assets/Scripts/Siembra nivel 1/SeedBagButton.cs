using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class SeedBagButton : MonoBehaviour
{
    [Header("Tipo de semilla")]
    [SerializeField] private SeedType seedType;

    [Header("Referencias")]
    [SerializeField] private PlantingGameManager gameManager;

    [Header("Opcional")]
    [SerializeField] private GameObject selectedIndicator;

    private Button button;

    public SeedType Type => seedType;

    private void Awake()
    {
        button = GetComponent<Button>();

        button.onClick.AddListener(SelectBag);

        if (selectedIndicator != null)
            selectedIndicator.SetActive(false);
    }

    private void SelectBag()
    {
        if (gameManager != null)
            gameManager.SelectSeed(seedType);
    }

    public void SetSelected(bool selected)
    {
        if (selectedIndicator != null)
            selectedIndicator.SetActive(selected);
    }

    public void SetInteractable(bool value)
    {
        button.interactable = value;
    }
}
