using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Va en cada collar (rojo, blanco, verde, azul) que sea una Image.
/// Detecta el clic sin necesidad de un componente Button.
/// </summary>
public class CollarClickable : MonoBehaviour, IPointerClickHandler
{
    [Header("Configuración")]
    [Tooltip("Marcar en el blanco y el azul")]
    public bool esCorrecto;

    [Tooltip("Opcional: brillo que se enciende al elegir este collar")]
    public GameObject brillo;

    [Tooltip("Si se deja vacío, lo busca solo en el padre (Intro 3)")]
    public SeleccionCollaresN3 selector;

    [HideInInspector] public bool interactuable = true;

    private void Awake()
    {
        if (selector == null)
            selector = GetComponentInParent<SeleccionCollaresN3>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!interactuable || selector == null) return;
        selector.AlTocarCollar(this);
    }

    public void MostrarBrillo(bool valor)
    {
        if (brillo != null) brillo.SetActive(valor);
    }
}