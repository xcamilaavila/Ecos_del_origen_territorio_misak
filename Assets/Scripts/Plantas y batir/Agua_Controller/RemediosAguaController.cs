using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EcosDelOrigen.Remedios
{
    // Controla solamente el primer paso: llenar tres vasos desde el jarron.
    public class RemediosAguaController : MonoBehaviour
    {
        [Header("Elementos del Canvas")]
        [SerializeField] private Button botonJarron;
        [Tooltip("Asigna los tres vasos de izquierda a derecha.")]
        [SerializeField] private Image[] vasos = new Image[3];
        [SerializeField] private TMP_Text textoGuia;

        [Header("Aspecto de los vasos")]
        [SerializeField] private Sprite vasoVacio;
        [SerializeField] private Sprite vasoConAgua;

        [Header("Sonido al llenar un vaso (opcional)")]
        [SerializeField] private AudioSource fuenteAudio;
        [SerializeField] private AudioClip sonidoServirAgua;
        [Tooltip("Segundo del audio donde comienza el fragmento de servir agua.")]
        [SerializeField, Min(0f)] private float inicioSonidoAgua = 0f;
        [Tooltip("Cuantos segundos del audio se reproducen por cada vaso llenado.")]
        [SerializeField, Min(0.01f)] private float duracionSonidoAgua = 0.5f;

        private AudioSource fuenteAgua;
        private Coroutine corteSonidoAgua;

        [Header("Conexion con el siguiente paso")]
        [SerializeField] private UnityEvent alCompletarAgua = new UnityEvent();

        private int vasosLlenos;
        private bool configurado;
        private bool[] llenados;

        public bool PuedeServir => isActiveAndEnabled && configurado && !AguaCompletada;

        public bool AguaCompletada => configurado && vasosLlenos == vasos.Length;
        public UnityEvent AlCompletarAgua => alCompletarAgua;

        private void Start()
        {
            // Detiene la fase si falta una referencia en el Inspector.
            configurado = ValidarReferencias();
            if (!configurado)
            {
                if (botonJarron != null) botonJarron.interactable = false;
                Debug.LogError("Remedios: asigna el jarron, el texto, los dos sprites y tres Images de vasos distintos.", this);
                enabled = false;
                return;
            }

            // Conserva las referencias del Inspector y prepara el arrastre automaticamente.
            llenados = new bool[vasos.Length];
            var arrastre = botonJarron.GetComponent<RemediosJarronDrag>();
            if (arrastre == null)
                arrastre = botonJarron.gameObject.AddComponent<RemediosJarronDrag>();
            arrastre.Inicializar(this);

            foreach (Image vaso in vasos)
            {
                vaso.raycastTarget = true;
                var destino = vaso.GetComponent<RemediosVasoDrop>();
                if (destino == null)
                    destino = vaso.gameObject.AddComponent<RemediosVasoDrop>();
                destino.Inicializar(this, vaso);
            }
            ReiniciarAgua();
        }

        public void ReiniciarAgua()
        {
            if (!configurado) return;

            vasosLlenos = 0;
            System.Array.Clear(llenados, 0, llenados.Length);
            foreach (Image vaso in vasos)
            {
                vaso.sprite = vasoVacio;
                vaso.preserveAspect = true;
            }

            botonJarron.interactable = true;
            textoGuia.text = "Arrastra el jarrón y suéltalo sobre un vaso para llenarlo. (0/3)";
        }

        public void ServirAgua(Image vaso)
        {
            // Impide llenar mas vasos o repetir la finalizacion de esta fase.
            if (!PuedeServir) return;

            // El jugador elige el vaso; cada uno cuenta una sola vez.
            int indice = System.Array.IndexOf(vasos, vaso);
            if (indice < 0) return;
            if (llenados[indice])
            {
                textoGuia.text = "Ese vaso ya tiene agua. Prueba con uno vacío.";
                return;
            }

            llenados[indice] = true;
            vaso.sprite = vasoConAgua;
            vasosLlenos++;

            // Suena solo al aceptar el agua en un vaso vacio, no al iniciar el arrastre.
            ReproducirFragmentoAgua();

            if (!AguaCompletada)
            {
                textoGuia.text = $"¡Bien! Arrastra el jarrón a otro vaso vacío. ({vasosLlenos}/3)";
                return;
            }

            botonJarron.interactable = false;
            textoGuia.text = "¡Perfecto! Los tres vasos tienen agua. Ahora prepararemos las plantas.";

            // Mas adelante conectaremos aqui la seleccion de la primera planta.
            alCompletarAgua.Invoke();
        }

        private void ReproducirFragmentoAgua()
        {
            if (fuenteAudio == null || sonidoServirAgua == null || sonidoServirAgua.length <= 0f) return;

            // Cada vaso reinicia el fragmento, sin acumular reproducciones.
            DetenerSonidoAgua();
            if (fuenteAgua == null)
            {
                var objeto = new GameObject("AudioFragmentoAgua");
                objeto.transform.SetParent(transform, false);
                fuenteAgua = objeto.AddComponent<AudioSource>();
                fuenteAgua.playOnAwake = false;
                fuenteAgua.loop = false;
                fuenteAgua.spatialBlend = 0f;
            }

            // Fuente independiente para no cortar los botones ni otros efectos.
            fuenteAgua.outputAudioMixerGroup = fuenteAudio.outputAudioMixerGroup;
            fuenteAgua.volume = fuenteAudio.volume;
            fuenteAgua.mute = fuenteAudio.mute;
            fuenteAgua.clip = sonidoServirAgua;
            float inicio = Mathf.Clamp(inicioSonidoAgua, 0f, Mathf.Max(0f, sonidoServirAgua.length - 0.01f));
            float duracion = Mathf.Min(Mathf.Max(0.01f, duracionSonidoAgua), sonidoServirAgua.length - inicio);
            fuenteAgua.time = inicio;
            fuenteAgua.Play();
            corteSonidoAgua = StartCoroutine(CortarFragmentoAgua(duracion));
        }

        private IEnumerator CortarFragmentoAgua(float duracion)
        {
            yield return new WaitForSecondsRealtime(duracion);
            if (fuenteAgua != null) fuenteAgua.Stop();
            corteSonidoAgua = null;
        }

        private void DetenerSonidoAgua()
        {
            if (corteSonidoAgua != null) StopCoroutine(corteSonidoAgua);
            corteSonidoAgua = null;
            if (fuenteAgua != null) fuenteAgua.Stop();
        }

        private void OnDisable()
        {
            DetenerSonidoAgua();
        }

        private bool ValidarReferencias()
        {
            if (botonJarron == null || textoGuia == null ||
                vasoVacio == null || vasoConAgua == null ||
                vasos == null || vasos.Length != 3) return false;

            for (int i = 0; i < vasos.Length; i++)
            {
                if (vasos[i] == null) return false;
                for (int j = 0; j < i; j++)
                    if (vasos[i] == vasos[j]) return false;
            }

            return true;
        }

    }
}
