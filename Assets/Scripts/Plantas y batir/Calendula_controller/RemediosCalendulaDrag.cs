using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EcosDelOrigen.Remedios
{
    // La bolsa permanece quieta: solo se mueve la imagen de la flor.
    public class RemediosCalendulaDrag : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RemediosCalendulaController controlador;
        private RectTransform flor;
        private RectTransform superficie;
        private Transform padre;
        private Vector3 posicion;
        private int orden;
        private int puntero;
        private bool tomada;
        private bool arrastrando;

        public void Inicializar(RemediosCalendulaController manager, Image imagen)
        {
            controlador = manager;
            flor = imagen.rectTransform;
            // La flor no debe interceptar el evento destinado al vaso.
            imagen.raycastTarget = false;
            var grupo = imagen.GetComponent<CanvasGroup>();
            if (grupo == null) grupo = imagen.gameObject.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
        }

        public void OnPointerDown(PointerEventData evento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (tomada || controlador == null || !controlador.PuedeTomarPlanta ||
                evento.button != PointerEventData.InputButton.Left) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            superficie = canvas.rootCanvas.transform as RectTransform;
            padre = flor.parent;
            posicion = flor.localPosition;
            orden = flor.GetSiblingIndex();
            puntero = evento.pointerId;
            tomada = true;
            controlador.TomarPlanta();
            flor.SetParent(superficie, true);
            flor.SetAsLastSibling();
            flor.gameObject.SetActive(true);
            Mover(evento);
        }

        public void OnBeginDrag(PointerEventData evento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (tomada && evento.pointerId == puntero) arrastrando = true;
        }

        public void OnDrag(PointerEventData evento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (tomada && arrastrando && evento.pointerId == puntero) Mover(evento);
        }

        private void Mover(PointerEventData evento)
        {
            // Conversion compatible con CanvasScaler y con raton o pantalla tactil.
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                superficie, evento.position, evento.pressEventCamera, out Vector3 punto))
                flor.position = punto;
        }

        public void OnPointerUp(PointerEventData evento)
        {
            // Durante un drag, Unity envia PointerUp antes de Drop: esperamos EndDrag.
            if (tomada && !arrastrando && evento.pointerId == puntero) Cancelar();
        }

        public void OnEndDrag(PointerEventData evento)
        {
            if (tomada && evento.pointerId == puntero) Cancelar();
        }

        // La llama el vaso donde se solto la flor, indicando su numero.
        public void Entregar(RemediosCalendulaController destino, int pointerId, int indiceVaso)
        {
            if (!tomada || !arrastrando || puntero != pointerId || controlador != destino) return;

            // Limpia antes de cambiar de panel: desactivarlo ejecuta OnDisable.
            Restaurar();
            controlador.ColocarPlanta(indiceVaso);
        }

        private void Restaurar()
        {
            tomada = false;
            arrastrando = false;
            if (flor == null) return;
            flor.gameObject.SetActive(false);
            if (padre != null)
            {
                flor.SetParent(padre, true);
                flor.SetSiblingIndex(orden);
                flor.localPosition = posicion;
            }
        }

        private void Cancelar()
        {
            if (!tomada) return;
            Restaurar();
            if (controlador != null) controlador.CancelarPlanta();
        }

        private void OnDisable() => Cancelar();
        private void OnApplicationFocus(bool foco) { if (!foco) Cancelar(); }
        private void OnApplicationPause(bool pausa) { if (pausa) Cancelar(); }
    }
}