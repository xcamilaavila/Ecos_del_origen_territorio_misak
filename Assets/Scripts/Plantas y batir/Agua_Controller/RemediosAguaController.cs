using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Santiago.Voces;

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
        [SerializeField] private RemediosVozGuia vozGuia;
        public DialogoGuia DialogoVozActual { get; private set; }

        [Header("Aspecto de los vasos")]
        [SerializeField] private Sprite vasoVacio;
        [SerializeField] private Sprite vasoConAgua;

        [Header("Tamaño del vaso cuando ya tiene agua")]
        [Tooltip("La imagen del vaso con agua trae espacio arriba para el humo, por eso necesita " +
                 "un recuadro mas grande para que el vaso se vea del mismo tamaño que el vacio.")]
        [SerializeField] private bool ajustarTamanoConAgua = true;
        [Tooltip("Width y Height del vaso cuando tiene agua.")]
        [SerializeField] private Vector2 tamanoConAgua = new Vector2(190f, 285f);
        [Tooltip("Cuanto sube (Pos Y) el vaso cuando tiene agua, para que siga apoyado en la mesa.")]
        [SerializeField] private float subirConAgua = 50f;

        [Header("Sonidos (opcional)")]
        [Tooltip("Si esta vacio, el script agrega uno solo.")]
        [SerializeField] private AudioSource fuenteAudio;
        [Tooltip("Suena cada vez que se llena un vaso (ej. burbujas o agua cayendo).")]
        [SerializeField] private AudioClip sonidoServir;
        [Tooltip("Suena cuando los tres vasos ya tienen agua (opcional).")]
        [SerializeField] private AudioClip sonidoCompletado;
        [SerializeField, Range(0f, 1f)] private float volumen = 1f;
        [Tooltip("Segundos maximos que suena cada vez que se sirve agua. Luego se apaga suave.")]
        [SerializeField, Range(0.2f, 5f)] private float duracionSonido = 1.2f;
        [Tooltip("Segundos que tarda en bajar el volumen hasta apagarse.")]
        [SerializeField, Range(0f, 1f)] private float desvanecer = 0.3f;

        [Header("Conexion con el siguiente paso")]
        [SerializeField] private UnityEvent alCompletarAgua = new UnityEvent();

        private int vasosLlenos;
        private bool configurado;
        private bool[] llenados;
        private Vector2[] tamanoOriginal;
        private Vector2[] posicionOriginal;
        private Coroutine sonidoActual;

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

            // Prepara el sonido sin que suene solo al empezar.
            if (fuenteAudio == null && (sonidoServir != null || sonidoCompletado != null))
                fuenteAudio = gameObject.AddComponent<AudioSource>();
            if (fuenteAudio != null)
            {
                // Solo suena cuando el script lo pide: nunca al empezar ni repitiendose.
                fuenteAudio.playOnAwake = false;
                fuenteAudio.loop = false;
                fuenteAudio.Stop();
            }

            // Guarda el tamaño y la posicion que pusiste en el Inspector (los del vaso vacio).
            tamanoOriginal = new Vector2[vasos.Length];
            posicionOriginal = new Vector2[vasos.Length];
            for (int i = 0; i < vasos.Length; i++)
            {
                tamanoOriginal[i] = vasos[i].rectTransform.sizeDelta;
                posicionOriginal[i] = vasos[i].rectTransform.anchoredPosition;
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
            for (int i = 0; i < vasos.Length; i++)
            {
                vasos[i].sprite = vasoVacio;
                vasos[i].preserveAspect = true;
                // Vuelve al tamaño y posicion del vaso vacio.
                vasos[i].rectTransform.sizeDelta = tamanoOriginal[i];
                vasos[i].rectTransform.anchoredPosition = posicionOriginal[i];
                // Vaso vacio = sin humo.
                ActivarHumo(vasos[i], false);
            }

            botonJarron.interactable = true;
            MostrarMensaje("Arrastra el jarrón y suéltalo sobre un vaso para llenarlo. (0/3)", 3);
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
                MostrarMensaje("Ese vaso ya tiene agua. Prueba con uno vacío.", 4);
                return;
            }

            llenados[indice] = true;
            vaso.sprite = vasoConAgua;

            // Agranda el recuadro para que el vaso con agua se vea igual que el vacio.
            if (ajustarTamanoConAgua)
            {
                vaso.rectTransform.sizeDelta = tamanoConAgua;
                vaso.rectTransform.anchoredPosition = posicionOriginal[indice] + new Vector2(0f, subirConAgua);
            }

            // Ahora que tiene agua caliente, sale el humo animado (si el vaso tiene RemediosHumo).
            ActivarHumo(vaso, true);

            vasosLlenos++;
            SonarCorto(sonidoServir);

            if (!AguaCompletada)
            {
                MostrarMensaje($"¡Bien! Arrastra el jarrón a otro vaso vacío. ({vasosLlenos}/3)", vasosLlenos == 1 ? 5 : 6);
                return;
            }

            botonJarron.interactable = false;
            Sonar(sonidoCompletado);
            MostrarMensaje("¡Perfecto! Los tres vasos tienen agua. Ahora prepararemos las plantas.", 7);

            // Mas adelante conectaremos aqui la seleccion de la primera planta.
            alCompletarAgua.Invoke();
        }

        private static void ActivarHumo(Image vaso, bool activo)
        {
            var humo = vaso.GetComponent<RemediosHumo>();
            if (humo != null) humo.enabled = activo;
        }

        private void MostrarMensaje(string contenido, int numero)
        {
            if (vozGuia != null) DialogoVozActual = vozGuia.Mostrar(textoGuia, contenido, numero);
            else textoGuia.text = contenido;
        }

        private void Sonar(AudioClip clip)
        {
            if (fuenteAudio != null && clip != null) fuenteAudio.PlayOneShot(clip, volumen);
        }

        // Suena solo un momento y se apaga suave. Si se llena otro vaso, vuelve a empezar.
        private void SonarCorto(AudioClip clip)
        {
            if (fuenteAudio == null || clip == null) return;
            if (sonidoActual != null) StopCoroutine(sonidoActual);
            fuenteAudio.Stop();
            fuenteAudio.clip = clip;
            fuenteAudio.loop = false;
            fuenteAudio.volume = volumen;
            fuenteAudio.Play();
            sonidoActual = StartCoroutine(ApagarSonido());
        }

        private IEnumerator ApagarSonido()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            float espera = Mathf.Max(0f, duracionSonido - desvanecer);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(espera));
            float t = 0f;
            while (t < desvanecer)
            {
                t += global::Santiago.Pausa.PausaGlobal.DeltaTime;
                fuenteAudio.volume = Mathf.Lerp(volumen, 0f, t / desvanecer);
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
            fuenteAudio.Stop();
            fuenteAudio.volume = volumen;
            sonidoActual = null;
        }

        private void OnDisable()
        {
            if (vozGuia != null) vozGuia.Detener(DialogoVozActual);
            // Si se cambia de panel, el sonido no sigue sonando.
            if (sonidoActual != null) StopCoroutine(sonidoActual);
            sonidoActual = null;
            if (fuenteAudio != null) fuenteAudio.Stop();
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
