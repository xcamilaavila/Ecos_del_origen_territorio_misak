using UnityEngine;
using UnityEngine.EventSystems;

namespace Santiago.Ensartado
{
    // PointerDown supports mouse and independent Android touches, without an extra onClick.
    public sealed class EnsartadoCarril : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private EnsartadoRitmicoManager manager;
        [SerializeField, Range(0, 3)] private int carril;
        public void OnPointerDown(PointerEventData eventData)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (eventData.button == PointerEventData.InputButton.Left && manager != null)
                manager.Oprimir(carril);
        }
    }
}
