using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EcosDelOrigen.Remedios
{
    [RequireComponent(typeof(Image))]
    public class RemediosVasoDrop : MonoBehaviour, IDropHandler
    {
        private RemediosAguaController controlador;
        private Image vaso;

        public void Inicializar(RemediosAguaController manager, Image imagen)
        {
            controlador = manager;
            vaso = imagen;
        }

        public void OnDrop(PointerEventData evento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            // Unity llama este metodo al soltar el dedo o raton sobre el vaso.
            if (controlador == null || evento.pointerDrag == null) return;
            var jarron = evento.pointerDrag.GetComponent<RemediosJarronDrag>();
            if (jarron != null && jarron.PuedeEntregar(controlador, evento.pointerId))
                controlador.ServirAgua(vaso);
        }
    }
}
