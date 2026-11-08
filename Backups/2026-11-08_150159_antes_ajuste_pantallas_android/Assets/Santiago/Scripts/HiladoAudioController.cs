using UnityEngine;
using UnityEngine.UI;

namespace EcosDelOrigen.Santiago.Hilado
{
    // Fuera de los paneles: la musica continua entre las dos rondas y sus carteles.
    public class HiladoAudioController : MonoBehaviour
    {
        [Header("Fuentes 2D independientes")]
        [SerializeField] private AudioSource fuenteMusica;
        [SerializeField] private AudioSource fuenteEfectos;
        [SerializeField] private AudioSource fuenteResultados;
        [SerializeField] private AudioSource fuenteFriccion;
        [SerializeField] private AudioSource fuenteCampanilla;
        [Header("Sonidos existentes")]
        [SerializeField] private AudioClip musicaFondo;
        [SerializeField] private AudioClip sonidoBoton;
        [SerializeField] private AudioClip sonidoComienza;
        [SerializeField] private AudioClip sonidoGanar;
        [SerializeField] private AudioClip sonidoPerder;
        [SerializeField] private Button[] botones = new Button[0];
        [Header("Efectos opcionales para incorporar despues")]
        [SerializeField] private AudioClip sonidoTomarLana;
        [SerializeField] private AudioClip sonidoColocarLana;
        [SerializeField] private AudioClip sonidoAcierto;
        [SerializeField] private AudioClip sonidoBotonAparecer;
        [SerializeField] private AudioClip sonidoBotonPerdido;
        [SerializeField] private AudioClip sonidoTomarTinte;
        [SerializeField] private AudioClip sonidoPintarLana;
        [Header("Hilado y avance del huso")]
        [SerializeField] private AudioClip sonidoFriccion;
        [SerializeField] private AudioClip sonidoCampanilla;
        [SerializeField, Min(0f)] private float inicioFriccion = 1f;
        [SerializeField, Min(0f)] private float inicioCampanilla = 1.5f;
        [Header("Friccion por cada boton acertado")]
        [SerializeField, Min(0.01f)] private float duracionFriccionPorPulsacion = 0.35f;
        private bool hilando;
        private float finFriccion;
        private HiladoGananciaAudio amplificadorFriccion;

        private void Awake()
        {
            if (fuenteMusica == null || fuenteEfectos == null || fuenteResultados == null ||
                fuenteMusica == fuenteEfectos || fuenteMusica == fuenteResultados || fuenteEfectos == fuenteResultados)
            {
                Debug.LogError("Hilado audio: asigna tres fuentes diferentes para musica, efectos y resultados.", this);
                enabled = false;
                return;
            }
            Configurar(fuenteMusica, true);
            Configurar(fuenteEfectos, false);
            Configurar(fuenteResultados, false);
            if (fuenteFriccion != null) Configurar(fuenteFriccion, false);
            if (fuenteCampanilla != null) Configurar(fuenteCampanilla, false);
        }

        private static void Configurar(AudioSource fuente, bool repetir)
        {
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
            fuente.loop = repetir;
        }

        private void OnEnable()
        {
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

        private void SonarBoton() => Efecto(sonidoBoton, 0.85f);
        public void Comienza() => Resultado(sonidoComienza);
        public void Ganar() => Resultado(sonidoGanar);
        public void Perder() => Resultado(sonidoPerder);
        public void TomarLana() => Efecto(sonidoTomarLana);
        public void ColocarLana() => Efecto(sonidoColocarLana != null ? sonidoColocarLana : sonidoBoton, 0.85f);
        public void BotonPerdido() => Efecto(sonidoBotonPerdido, 0.4f);
        public void BotonAparecer() => Efecto(sonidoBotonAparecer, 0.4f);
        public void TomarTinte() => Efecto(sonidoTomarTinte);
        public void PintarLana() => Efecto(sonidoPintarLana != null ? sonidoPintarLana : sonidoBoton, 0.85f);

        public void Acierto()
        {
            // Cada boton aceptado reproduce su clic, igual que en los niveles anteriores.
            Efecto(sonidoAcierto != null ? sonidoAcierto : sonidoBoton, 0.4f);
            if (isActiveAndEnabled && hilando) ReproducirFriccion();
        }

        public void IniciarHilado()
        {
            if (!isActiveAndEnabled) return;
            hilando = true;
        }

        private void Update()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (fuenteFriccion != null && fuenteFriccion.isPlaying && global::Santiago.Pausa.PausaGlobal.Tiempo >= finFriccion)
                fuenteFriccion.Stop();
        }

        private void ReproducirFriccion()
        {
            if (fuenteFriccion == null || sonidoFriccion == null || sonidoFriccion.length <= inicioFriccion) return;
            if (amplificadorFriccion == null)
            {
                amplificadorFriccion = fuenteFriccion.GetComponent<HiladoGananciaAudio>();
                if (amplificadorFriccion == null)
                {
                    amplificadorFriccion = fuenteFriccion.gameObject.AddComponent<HiladoGananciaAudio>();
                    amplificadorFriccion.Ganancia = 1.6f;
                }
            }
            fuenteFriccion.Stop();
            fuenteFriccion.clip = sonidoFriccion;
            fuenteFriccion.time = inicioFriccion;
            fuenteFriccion.Play();
            finFriccion = global::Santiago.Pausa.PausaGlobal.Tiempo + Mathf.Min(duracionFriccionPorPulsacion, sonidoFriccion.length - inicioFriccion);
        }

        public void MarcarProgreso(int aciertos)
        {
            if (!isActiveAndEnabled || !hilando || (aciertos != 8 && aciertos != 15) ||
                fuenteCampanilla == null || sonidoCampanilla == null || sonidoCampanilla.length <= inicioCampanilla) return;
            fuenteCampanilla.Stop();
            fuenteCampanilla.clip = sonidoCampanilla;
            fuenteCampanilla.time = inicioCampanilla;
            fuenteCampanilla.Play();
        }

        public void DetenerHilado()
        {
            hilando = false;
            if (fuenteFriccion != null) fuenteFriccion.Stop();
            if (fuenteCampanilla != null) fuenteCampanilla.Stop();
        }

        private void Efecto(AudioClip clip, float volumen = 1f)
        {
            if (isActiveAndEnabled && fuenteEfectos != null && clip != null)
                fuenteEfectos.PlayOneShot(clip, volumen);
        }

        private void Resultado(AudioClip clip)
        {
            if (!isActiveAndEnabled) return;
            DetenerHilado();
            if (fuenteEfectos != null) fuenteEfectos.Stop();
            if (fuenteResultados == null) return;
            fuenteResultados.Stop();
            if (clip != null) fuenteResultados.PlayOneShot(clip);
        }

        private void OnDisable()
        {
            DetenerHilado();
            if (botones != null)
                foreach (Button boton in botones)
                    if (boton != null) boton.onClick.RemoveListener(SonarBoton);
            if (fuenteMusica != null) fuenteMusica.Stop();
            if (fuenteEfectos != null) fuenteEfectos.Stop();
            if (fuenteResultados != null) fuenteResultados.Stop();
        }
    }
}
