using UnityEngine;
using UnityEngine.UI;

namespace Santiago.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class BotonPuntuacionMenu : MonoBehaviour
    {
        [SerializeField] private string escenaPuntuacion = "Puntuacion";
        private Button boton;
        private bool cargando;

        private void OnEnable()
        {
            boton = GetComponent<Button>();
            boton.onClick.AddListener(Abrir);
        }

        private void OnDisable()
        {
            if (boton != null) boton.onClick.RemoveListener(Abrir);
        }

        public void Abrir()
        {
            if (cargando) return;
            cargando = true;
            if (!CierreExperiencia.AbrirClasificacionDesdeMenu(escenaPuntuacion)) cargando = false;
        }
    }
}
