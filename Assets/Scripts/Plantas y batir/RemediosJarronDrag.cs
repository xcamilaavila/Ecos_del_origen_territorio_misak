using UnityEngine;
using UnityEngine.EventSystems;

namespace EcosDelOrigen.Remedios
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class RemediosJarronDrag : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RemediosAguaController controlador;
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

        public void Inicializar(RemediosAguaController manager)
        {
            controlador = manager;
            rect = GetComponent<RectTransform>();
            grupo = GetComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData evento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (arrastrando || controlador == null || !controlador.PuedeServir ||
                evento.button != PointerEventData.InputButton.Left) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            superficie = canvas.rootCanvas.transform as RectTransform;

            // Convierte la posicion del dedo al espacio del Canvas, respetando su escala.
            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
                superficie, evento.position, evento.pressEventCamera, out Vector3 punto)) return;

            padreOriginal = rect.parent;
            posicionOriginal = rect.localPosition;
            ordenOriginal = rect.GetSiblingIndex();
            desplazamiento = rect.position - punto;
            puntero = evento.pointerId;
            arrastrando = true;
            bloqueabaRaycasts = grupo.blocksRaycasts;

            // Dibuja el jarron por encima de la UI y deja que el vaso reciba el drop.
            rect.SetParent(superficie, true);
            rect.SetAsLastSibling();
            grupo.blocksRaycasts = false;
            OnDrag(evento);
        }

        public void OnDrag(PointerEventData evento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (!arrastrando || evento.pointerId != puntero) return;
            if (controlador == null || !controlador.PuedeServir)
            {
                Restaurar();
                return;
            }
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                superficie, evento.position, evento.pressEventCamera, out Vector3 punto))
                rect.position = punto + desplazamiento;
        }

        // Solo admite el jarron de esta fase y el dedo que inicio el arrastre.
        public bool PuedeEntregar(RemediosAguaController manager, int pointerId)
        {
            return arrastrando && puntero == pointerId && controlador == manager &&
                   controlador != null && controlador.PuedeServir;
        }

        public void OnEndDrag(PointerEventData evento)
        {
            if (arrastrando && evento.pointerId == puntero) Restaurar();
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
