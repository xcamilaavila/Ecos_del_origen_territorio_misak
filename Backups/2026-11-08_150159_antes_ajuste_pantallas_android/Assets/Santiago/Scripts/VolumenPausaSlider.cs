using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Santiago.Audio
{
    [RequireComponent(typeof(Slider))]
    [DisallowMultipleComponent]
    public sealed class VolumenPausaSlider : MonoBehaviour, IEndDragHandler, IPointerUpHandler
    {
        [SerializeField] private Slider slider;

        private void OnEnable()
        {
            if (slider == null) slider = GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.SetValueWithoutNotify(VolumenExperiencia.Valor);
            slider.onValueChanged.AddListener(VolumenExperiencia.Establecer);
        }

        // El slider funciona con el juego pausado. Solo cambia la salida del audio.
        public void OnEndDrag(PointerEventData evento) => VolumenExperiencia.Guardar();
        public void OnPointerUp(PointerEventData evento) => VolumenExperiencia.Guardar();

        private void OnDisable()
        {
            if (slider != null) slider.onValueChanged.RemoveListener(VolumenExperiencia.Establecer);
            VolumenExperiencia.Guardar();
        }

        private void OnApplicationPause(bool pausada) { if (pausada) VolumenExperiencia.Guardar(); }
        private void OnApplicationFocus(bool conFoco) { if (!conFoco) VolumenExperiencia.Guardar(); }
        private void OnApplicationQuit() => VolumenExperiencia.Guardar();
    }
}
