using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using Santiago.Pausa;

namespace Santiago.Ensartado
{
    [DefaultExecutionOrder(-30000)]
    public sealed class PausaEnsartadoController : MonoBehaviour
    {
        [Header("Menú de pausa de esta escena")]
        [Tooltip("Opcional. Solo se asigna en N3 - 2Santiago; los demás niveles usan la pausa compartida.")]
        [SerializeField] private EnsartadoRitmicoManager minijuego;
        [Tooltip("Opcional. Se conserva la referencia del prototipo; los demás Canvas se bloquean automáticamente.")]
        [SerializeField] private CanvasGroup interaccionJuego;
        [SerializeField] private GameObject panelPausa;
        [SerializeField] private Button botonPausa, botonReanudar;
        [Tooltip("Opcional. En el video inicial se deja vacío para ofrecer únicamente Reanudar.")]
        [SerializeField] private Button botonMenuPrincipal;
        [Header("Destino de Volver al menú principal")]
        [Tooltip("Nombre o ruta de una escena incluida y habilitada en Build Settings.")]
        [SerializeField] private string escenaMenuPrincipal = "N1 - 1Juanfe";
        [Header("Solo para la escena del menú inicial")]
        [Tooltip("Mientras este panel esté activo, no se permite pausar. En los demás niveles se deja vacío.")]
        [SerializeField] private GameObject panelMenuPrincipal;

        private bool configurado, poseePausa;
        private float escalaTiempoAnterior;
        private bool audioPausadoAnterior, interactuableAnterior, raycastsAnteriores;
        private GameObject seleccionAnterior;
        private readonly List<BaseRaycaster> raycasters = new List<BaseRaycaster>();
        private readonly List<(Animator objeto, float velocidad)> animadores = new List<(Animator, float)>();
        private readonly List<(AudioSource objeto, bool ignorabaPausa)> fuentes = new List<(AudioSource, bool)>();
        private readonly List<VideoPlayer> videos = new List<VideoPlayer>();
        private readonly List<PlayableDirector> secuencias = new List<PlayableDirector>();
        private readonly List<ParticleSystem> particulas = new List<ParticleSystem>();

        public bool EnPausa => poseePausa;
        private bool PermitePausa => panelMenuPrincipal == null || !panelMenuPrincipal.activeInHierarchy;

        private void Awake()
        {
            if (panelPausa != null) panelPausa.SetActive(false);
            ActualizarBoton();
        }

        private void Start()
        {
            if (panelPausa == null ||
                botonPausa == null || botonReanudar == null)
            {
                Debug.LogError("Pausa: asigna el panel y los botones de pausa y reanudar.", this);
                enabled = false;
                return;
            }
            panelPausa.SetActive(false);
            botonPausa.onClick.AddListener(Pausar);
            botonReanudar.onClick.AddListener(Reanudar);
            if (botonMenuPrincipal != null) botonMenuPrincipal.onClick.AddListener(VolverAlMenuPrincipal);
            configurado = true;
        }

        private void Update()
        {
            if (!configurado) return;
            ActualizarBoton();
            if (!PermitePausa)
            {
                if (poseePausa) Reanudar();
                return;
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (poseePausa) Reanudar();
                else Pausar();
            }
            // Se atiende antes del Update del juego, para que este toque no avance
            // también un diálogo que lee directamente el ratón o la pantalla táctil.
            if (!poseePausa && botonPausa.isActiveAndEnabled && botonPausa.interactable)
            {
                if (Input.GetMouseButtonDown(0) && TocaPausa(Input.mousePosition)) Pausar();
                for (int i = 0; !poseePausa && i < Input.touchCount; i++)
                {
                    Touch toque = Input.GetTouch(i);
                    if (toque.phase == TouchPhase.Began && TocaPausa(toque.position)) Pausar();
                }
            }
#endif
            if (poseePausa) DetenerVideos();
        }

        private void ActualizarBoton()
        {
            if (botonPausa != null && botonPausa.gameObject.activeSelf != PermitePausa)
                botonPausa.gameObject.SetActive(PermitePausa);
        }

        private bool TocaPausa(Vector2 posicion)
        {
            Canvas canvas = botonPausa.GetComponentInParent<Canvas>();
            Camera camara = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(botonPausa.transform as RectTransform, posicion, camara);
        }

        public void Pausar()
        {
            if (!configurado || poseePausa || !PermitePausa || !PausaGlobal.Pausar(this)) return;
            escalaTiempoAnterior = Time.timeScale;
            audioPausadoAnterior = AudioListener.pause;
            if (interaccionJuego != null)
            {
                interactuableAnterior = interaccionJuego.interactable;
                raycastsAnteriores = interaccionJuego.blocksRaycasts;
            }
            seleccionAnterior = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            poseePausa = true;

            // The game's unscaled timers, typewriter text and visual effects stop here.
            if (minijuego != null) minijuego.EstablecerPausaManual(true);
            Time.timeScale = 0;
            AudioListener.pause = true;
            if (interaccionJuego != null)
            {
                interaccionJuego.interactable = false;
                interaccionJuego.blocksRaycasts = false;
            }
            DetenerComponentes();
            panelPausa.transform.SetAsLastSibling();
            panelPausa.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(botonReanudar.gameObject);
        }

        private void DetenerComponentes()
        {
            // Se bloquea toda la UI de juego sin desactivar sus objetos ni sus scripts:
            // desactivarlos cancelaría corrutinas y podría reiniciar las mecánicas.
            foreach (BaseRaycaster raycaster in FindObjectsByType<BaseRaycaster>(FindObjectsInactive.Include))
                if (raycaster.enabled && !raycaster.transform.IsChildOf(transform))
                {
                    raycasters.Add(raycaster);
                    raycaster.enabled = false;
                }
            foreach (Animator animador in FindObjectsByType<Animator>(FindObjectsInactive.Include))
            {
                animadores.Add((animador, animador.speed));
                animador.speed = 0f;
            }
            foreach (AudioSource fuente in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
            {
                fuentes.Add((fuente, fuente.ignoreListenerPause));
                fuente.ignoreListenerPause = false;
            }
            foreach (PlayableDirector secuencia in FindObjectsByType<PlayableDirector>(FindObjectsInactive.Include))
                if (secuencia.state == PlayState.Playing)
                {
                    secuencias.Add(secuencia);
                    secuencia.Pause();
                }
            foreach (ParticleSystem sistema in FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include))
                if (sistema.isPlaying)
                {
                    particulas.Add(sistema);
                    sistema.Pause(false);
                }
            DetenerVideos();
        }

        private void DetenerVideos()
        {
            // También cubre un VideoPlayer que terminó de prepararse estando pausado.
            foreach (VideoPlayer video in FindObjectsByType<VideoPlayer>(FindObjectsInactive.Include))
                if (video.isPlaying)
                {
                    if (!videos.Contains(video)) videos.Add(video);
                    video.Pause();
                }
        }

        public void Reanudar()
        {
            RestaurarEstado();
        }

        public void VolverAlMenuPrincipal()
        {
            if (!configurado || !poseePausa || botonMenuPrincipal == null) return;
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
            PausaGlobal.Reanudar(this);
            Time.timeScale = escalaTiempoAnterior;
            AudioListener.pause = audioPausadoAnterior;
            if (minijuego != null) minijuego.EstablecerPausaManual(false);
            if (interaccionJuego != null)
            {
                interaccionJuego.interactable = interactuableAnterior;
                interaccionJuego.blocksRaycasts = raycastsAnteriores;
            }
            foreach (BaseRaycaster raycaster in raycasters) if (raycaster != null) raycaster.enabled = true;
            foreach (var estado in animadores) if (estado.objeto != null) estado.objeto.speed = estado.velocidad;
            foreach (var estado in fuentes) if (estado.objeto != null) estado.objeto.ignoreListenerPause = estado.ignorabaPausa;
            foreach (VideoPlayer video in videos) if (video != null) video.Play();
            foreach (PlayableDirector secuencia in secuencias) if (secuencia != null) secuencia.Resume();
            foreach (ParticleSystem sistema in particulas) if (sistema != null) sistema.Play(false);
            raycasters.Clear(); animadores.Clear(); fuentes.Clear();
            videos.Clear(); secuencias.Clear(); particulas.Clear();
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
