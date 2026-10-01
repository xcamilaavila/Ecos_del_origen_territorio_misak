using UnityEngine;
using UnityEngine.UI;

namespace EcosDelOrigen.Remedios
{
    // Vive fuera de los paneles para que el audio continue al cambiar de momento.
    // La musica y los efectos usan fuentes distintas y pueden sonar a la vez.
    public class RemediosAudioController : MonoBehaviour
    {
        [Header("Fuentes de audio 2D (objetos activos fuera de los paneles)")]
        [SerializeField] private AudioSource fuenteMusica;
        [SerializeField] private AudioSource fuenteEfectos;

        [Header("Clips")]
        [SerializeField] private AudioClip musicaFondo;
        [SerializeField] private AudioClip sonidoBoton;

        [Header("Botones que reproducen el clic")]
        [Tooltip("Asigna Saltar, Reintentar y otros botones normales. No incluyas la jarra ni la bolsa arrastrable.")]
        [SerializeField] private Button[] botones = new Button[0];

        private void Awake()
        {
            if (fuenteMusica != null && fuenteMusica == fuenteEfectos)
            {
                Debug.LogError("Remedios audio: usa dos AudioSources distintos para musica y efectos.", this);
                enabled = false;
                return;
            }

            ConfigurarFuente(fuenteMusica, true);
            ConfigurarFuente(fuenteEfectos, false);
        }

        private static void ConfigurarFuente(AudioSource fuente, bool repetir)
        {
            if (fuente == null) return;
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
            fuente.loop = repetir;
        }

        private void OnEnable()
        {
            // RemoveListener evita duplicar el sonido si se repite un boton en la lista.
            if (botones == null) return;
            foreach (Button boton in botones)
            {
                if (boton == null) continue;
                boton.onClick.RemoveListener(SonarBoton);
                boton.onClick.AddListener(SonarBoton);
            }
        }

        private void Start()
        {
            if (fuenteMusica == null || musicaFondo == null) return;
            fuenteMusica.clip = musicaFondo;
            fuenteMusica.Play();
        }

        private void SonarBoton()
        {
            // Un clic aceptado por Button tambien funciona con toque o teclado.
            if (fuenteEfectos != null && sonidoBoton != null)
                fuenteEfectos.PlayOneShot(sonidoBoton);
        }

        private void OnDisable()
        {
            if (botones == null) return;
            foreach (Button boton in botones)
                if (boton != null) boton.onClick.RemoveListener(SonarBoton);
        }
    }
}
