using UnityEngine;
using UnityEngine.EventSystems;

namespace EcosDelOrigen.Remedios
{
    // Solo el primer vaso recibe este componente; los otros no aceptan la flor.
    public class RemediosCalendulaDrop : MonoBehaviour, IDropHandler
    {
        private RemediosCalendulaController controlador;

        public void Inicializar(RemediosCalendulaController manager) => controlador = manager;

        public void OnDrop(PointerEventData evento)
        {
            if (controlador == null || evento.pointerDrag == null) return;
            var flor = evento.pointerDrag.GetComponent<RemediosCalendulaDrag>();
            if (flor != null) flor.Entregar(controlador, evento.pointerId);
        }
    }
}
