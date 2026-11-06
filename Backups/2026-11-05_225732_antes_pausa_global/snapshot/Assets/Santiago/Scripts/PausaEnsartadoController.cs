using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Santiago.Ensartado
{
    public sealed class PausaEnsartadoController : MonoBehaviour
    {
        [Header("Menú de pausa de esta escena")]
        [SerializeField] private EnsartadoRitmicoManager minijuego;
        [SerializeField] private CanvasGroup interaccionJuego;
        [SerializeField] private GameObject panelPausa;
        [SerializeField] private Button botonPausa, botonReanudar, botonMenuPrincipal;
        [Header("Destino de Volver al menú principal")]
        [Tooltip("Nombre o ruta de una escena incluida y habilitada en Build Settings.")]
        [SerializeField] private string escenaMenuPrincipal = "N1 - 1Juanfe";

        private bool configurado, poseePausa;
        private float escalaTiempoAnterior;
        private bool audioPausadoAnterior, interactuableAnterior, raycastsAnteriores;
        private GameObject seleccionAnterior;

        public bool EnPausa => poseePausa;

        private void Start()
        {
            if (minijuego == null || interaccionJuego == null || panelPausa == null ||
                botonPausa == null || botonReanudar == null || botonMenuPrincipal == null)
            {
                Debug.LogError("Pausa: asigna el minijuego, su CanvasGroup, el panel y los tres botones.", this);
                enabled = false;
                return;
            }
            panelPausa.SetActive(false);
            botonPausa.onClick.AddListener(Pausar);
            botonReanudar.onClick.AddListener(Reanudar);
            botonMenuPrincipal.onClick.AddListener(VolverAlMenuPrincipal);
            configurado = true;
        }

        private void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (configurado && Input.GetKeyDown(KeyCode.Escape))
            {
                if (poseePausa) Reanudar();
                else Pausar();
            }
#endif
        }

        public void Pausar()
        {
            if (!configurado || poseePausa) return;
            escalaTiempoAnterior = Time.timeScale;
            audioPausadoAnterior = AudioListener.pause;
            interactuableAnterior = interaccionJuego.interactable;
            raycastsAnteriores = interaccionJuego.blocksRaycasts;
            seleccionAnterior = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            poseePausa = true;

            // The game's unscaled timers, typewriter text and visual effects stop here.
            minijuego.EstablecerPausaManual(true);
            Time.timeScale = 0;
            AudioListener.pause = true;
            interaccionJuego.interactable = false;
            interaccionJuego.blocksRaycasts = false;
            panelPausa.transform.SetAsLastSibling();
            panelPausa.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(botonReanudar.gameObject);
        }

        public void Reanudar()
        {
            RestaurarEstado();
        }

        public void VolverAlMenuPrincipal()
        {
            if (!configurado || !poseePausa) return;
            string destino = escenaMenuPrincipal == null ? "" : escenaMenuPrincipal.Trim();
            if (string.IsNullOrEmpty(destino) || !Application.CanStreamedLevelBeLoaded(destino))
            {
                Debug.LogWarning("Pausa: asigna una escena válida y habilitada en Escena Menú Principal.", this);
                return;
            }

            // Restore global state before loading, so the destination does not start frozen or muted.
            RestaurarEstado();
            SceneManager.LoadScene(destino);
        }

        private void RestaurarEstado()
        {
            if (!poseePausa) return;
            poseePausa = false;
            Time.timeScale = escalaTiempoAnterior;
            AudioListener.pause = audioPausadoAnterior;
            if (minijuego != null) minijuego.EstablecerPausaManual(false);
            if (interaccionJuego != null)
            {
                interaccionJuego.interactable = interactuableAnterior;
                interaccionJuego.blocksRaycasts = raycastsAnteriores;
            }
            if (panelPausa != null) panelPausa.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(seleccionAnterior != null && seleccionAnterior.activeInHierarchy ? seleccionAnterior : null);
            seleccionAnterior = null;
        }

        private void OnDisable()
        {
            RestaurarEstado();
        }

        private void OnDestroy()
        {
            RestaurarEstado();
            if (!configurado) return;
            if (botonPausa != null) botonPausa.onClick.RemoveListener(Pausar);
            if (botonReanudar != null) botonReanudar.onClick.RemoveListener(Reanudar);
            if (botonMenuPrincipal != null) botonMenuPrincipal.onClick.RemoveListener(VolverAlMenuPrincipal);
        }
    }
}
