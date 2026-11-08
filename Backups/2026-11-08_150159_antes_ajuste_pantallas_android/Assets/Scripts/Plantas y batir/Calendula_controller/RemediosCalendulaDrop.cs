using UnityEngine;
using UnityEngine.EventSystems;

namespace EcosDelOrigen.Remedios
{
    // Va en CADA vaso de Momento3. Cada vaso sabe su numero (0, 1 o 2).
    public class RemediosCalendulaDrop : MonoBehaviour, IDropHandler
    {
        private RemediosCalendulaController controlador;
        private int indiceVaso;

        public void Inicializar(RemediosCalendulaController manager, int indice)
        {
            controlador = manager;
            indiceVaso = indice;
        }

        public void OnDrop(PointerEventData evento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (controlador == null || evento.pointerDrag == null) return;
            var flor = evento.pointerDrag.GetComponent<RemediosCalendulaDrag>();
            if (flor != null) flor.Entregar(controlador, evento.pointerId, indiceVaso);
        }
    }
}