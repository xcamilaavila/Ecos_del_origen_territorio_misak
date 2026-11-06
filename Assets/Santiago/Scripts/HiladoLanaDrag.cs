using UnityEngine;
using UnityEngine.EventSystems;

namespace EcosDelOrigen.Santiago.Hilado
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class HiladoLanaDrag : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private HiladoTutorialManager manager;
        private RectTransform rect;
        private RectTransform superficie;
        private CanvasGroup grupo;
        private Transform padreOriginal;
        private Vector3 posicionOriginal;
        private Vector3 desplazamiento;
        private int ordenOriginal;
        private int puntero;
        private bool bloqueabaRaycasts;
        private bool arrastrando;
        private TemblorInteractuable temblor;

        public void Inicializar(HiladoTutorialManager controlador)
        {
            manager = controlador;
            rect = GetComponent<RectTransform>();
            grupo = GetComponent<CanvasGroup>();
            temblor = GetComponent<TemblorInteractuable>();
            if (temblor == null) temblor = gameObject.AddComponent<TemblorInteractuable>();
            temblor.Inicializar(() => !arrastrando && manager != null && manager.PuedeArrastrarLana);
        }

        public void OnBeginDrag(PointerEventData evento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (arrastrando || manager == null || !manager.PuedeArrastrarLana ||
                evento.button != PointerEventData.InputButton.Left) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            superficie = canvas.rootCanvas.transform as RectTransform;
            if (superficie == null || !RectTransformUtility.ScreenPointToWorldPointInRectangle(
                superficie, evento.position, evento.pressEventCamera, out Vector3 punto)) return;

            temblor.Detener();
            padreOriginal = rect.parent;
            posicionOriginal = rect.localPosition;
            ordenOriginal = rect.GetSiblingIndex();
            desplazamiento = rect.position - punto;
            puntero = evento.pointerId;
            bloqueabaRaycasts = grupo.blocksRaycasts;
            arrastrando = true;
            manager.SonarTomarLana();

            rect.SetParent(superficie, true);
            rect.SetAsLastSibling();
            grupo.blocksRaycasts = false;
            OnDrag(evento);
        }

        public void OnDrag(PointerEventData evento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (!arrastrando || evento.pointerId != puntero) return;
            if (manager == null || !manager.PuedeArrastrarLana)
            {
                Restaurar();
                return;
            }

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                superficie, evento.position, evento.pressEventCamera, out Vector3 punto))
                rect.position = punto + desplazamiento;
        }

        public void OnEndDrag(PointerEventData evento)
        {
            if (!arrastrando || evento.pointerId != puntero) return;

            // Recupera la jerarquia antes de validar la entrega. Si falla, queda en la mesa.
            Restaurar();
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (manager != null)
                manager.IntentarEntregarLana(evento.position, evento.pressEventCamera);
        }

        private void Restaurar()
        {
            if (!arrastrando) return;
            arrastrando = false;
            grupo.blocksRaycasts = bloqueabaRaycasts;
            if (padreOriginal != null)
            {
                rect.SetParent(padreOriginal, true);
                rect.SetSiblingIndex(ordenOriginal);
                rect.localPosition = posicionOriginal;
            }
        }

        private void OnDisable() => Restaurar();
        private void OnApplicationFocus(bool foco) { if (!foco) Restaurar(); }
        private void OnApplicationPause(bool pausa) { if (pausa) Restaurar(); }
    }
}
