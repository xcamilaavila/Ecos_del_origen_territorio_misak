using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EcosDelOrigen.Santiago.Hilado
{
    public class TintadoLanaManager : MonoBehaviour
    {
        [SerializeField] private HiladoAudioController audioNivel;
        [Header("UI de tintado")]
        [SerializeField] private TMP_Text textoDialogo;
        [SerializeField] private Button botonSaltar;
        [SerializeField] private Image tinte;
        [SerializeField] private Image lanaParaPintar;
        [SerializeField] private GameObject lanasPreparadas;
        [SerializeField] private Sprite lanaBlanca;
        [SerializeField] private Sprite lanaRoja;
        [SerializeField, Min(0f)] private float segundosPorLetra = 0.03f;
        [SerializeField, Min(0f)] private float pausaTrasDialogo = 2f;

        [Header("Textos de la guia")]
        [SerializeField, TextArea(3, 6)] private string dialogoIntroduccion =
            "Ahora aqui tienes el colorante rosa para asi empezar con la siguiente fase que es el pintar la isikwan (lana)";
        [SerializeField, TextArea(3, 6)] private string dialogoInteraccion =
            "Agarra el colorante y arrastralo sobre la lana blanca. Sueltalo encima de la lana para pintarla.";
        [SerializeField, TextArea(3, 6)] private string dialogoFelicitacion =
            "¡Muy bien! Pintaste la lana. Ya podemos continuar con las tres lanas preparadas.";
        [SerializeField, TextArea(3, 6)] private string dialogoLanasPreparadas =
            "¡Listo! Terminaste de pintar las lanas. Ya tenemos las lanas blanca, café y roja preparadas. Ahora vamos a pasar al tejido de la mochila.";

        [Header("Conexion para la mecanica siguiente")]
        [SerializeField] private UnityEvent alPrepararLanas = new UnityEvent();

        private enum Estado { Introduccion, Pintando, Felicitacion, Preparadas }
        private Estado estado;
        private bool inicializado;
        private bool escribiendo;
        private Coroutine escritura;
        private Coroutine avance;
        public bool PuedeArrastrarTinte => isActiveAndEnabled && inicializado && estado == Estado.Pintando;
        public bool PuedeContinuar => inicializado && estado == Estado.Preparadas && !escribiendo;

        private void Awake()
        {
            if (textoDialogo == null || botonSaltar == null || tinte == null ||
                lanaParaPintar == null || lanasPreparadas == null || lanaBlanca == null || lanaRoja == null)
            {
                Debug.LogError("Tintado: asigna el dialogo, Saltar, tinte, lana y sprites en el Inspector.", this);
                enabled = false;
                return;
            }
            var arrastre = tinte.GetComponent<TinteLanaDrag>();
            if (arrastre == null) arrastre = tinte.gameObject.AddComponent<TinteLanaDrag>();
            arrastre.Inicializar(this);
            inicializado = true;
        }

        private void OnEnable()
        {
            if (!inicializado) return;
            estado = Estado.Introduccion;
            tinte.gameObject.SetActive(true);
            lanaParaPintar.sprite = lanaBlanca;
            lanaParaPintar.gameObject.SetActive(false);
            lanasPreparadas.SetActive(false);
            MostrarDialogo(dialogoIntroduccion);
            ActualizarSaltar();
            avance = StartCoroutine(AvanzarTrasDialogo());
        }

        private void MostrarDialogo(string contenido)
        {
            CompletarTexto();
            textoDialogo.text = contenido;
            textoDialogo.maxVisibleCharacters = 0;
            textoDialogo.ForceMeshUpdate();
            if (segundosPorLetra <= 0f) { CompletarTexto(); return; }
            escribiendo = true;
            escritura = StartCoroutine(EscribirTexto());
        }

        private IEnumerator EscribirTexto()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            int total = textoDialogo.textInfo.characterCount;
            for (int i = 1; i <= total; i++)
            {
                textoDialogo.maxVisibleCharacters = i;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(segundosPorLetra));
            }
            textoDialogo.maxVisibleCharacters = int.MaxValue;
            escribiendo = false;
            escritura = null;
        }

        private void CompletarTexto()
        {
            if (escritura != null) StopCoroutine(escritura);
            escritura = null;
            escribiendo = false;
            if (textoDialogo != null) textoDialogo.maxVisibleCharacters = int.MaxValue;
        }

        private IEnumerator AvanzarTrasDialogo()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            while (escribiendo) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(pausaTrasDialogo));
            avance = null;
            Avanzar();
        }

        public void Saltar()
        {
            if (!isActiveAndEnabled || estado == Estado.Pintando) return;
            if (escribiendo) { CompletarTexto(); return; }
            Avanzar();
        }

        private void Avanzar()
        {
            if (estado != Estado.Introduccion && estado != Estado.Felicitacion) return;
            if (avance != null) StopCoroutine(avance);
            avance = null;
            if (estado == Estado.Introduccion)
            {
                estado = Estado.Pintando;
                lanaParaPintar.gameObject.SetActive(true);
                MostrarDialogo(dialogoInteraccion);
            }
            else
            {
                estado = Estado.Preparadas;
                lanaParaPintar.gameObject.SetActive(false);
                lanasPreparadas.SetActive(true);
                MostrarDialogo(dialogoLanasPreparadas);
                alPrepararLanas.Invoke();
            }
            ActualizarSaltar();
        }

        public bool IntentarAplicarTinte(Vector2 posicionPantalla, Camera camaraEvento)
        {
            if (!PuedeArrastrarTinte || !lanaParaPintar.gameObject.activeInHierarchy ||
                !RectTransformUtility.RectangleContainsScreenPoint(lanaParaPintar.rectTransform,
                    posicionPantalla, camaraEvento)) return false;
            estado = Estado.Felicitacion;
            if (audioNivel != null) audioNivel.PintarLana();
            lanaParaPintar.sprite = lanaRoja;
            tinte.gameObject.SetActive(false);
            MostrarDialogo(dialogoFelicitacion);
            ActualizarSaltar();
            avance = StartCoroutine(AvanzarTrasDialogo());
            return true;
        }

        public void SonarTomarTinte()
        {
            if (PuedeArrastrarTinte && audioNivel != null) audioNivel.TomarTinte();
        }

        private void ActualizarSaltar()
        {
            botonSaltar.interactable = estado != Estado.Pintando;
            botonSaltar.gameObject.SetActive(estado != Estado.Pintando);
        }

        private void OnDisable()
        {
            if (avance != null) StopCoroutine(avance);
            avance = null;
            CompletarTexto();
            if (botonSaltar != null) botonSaltar.gameObject.SetActive(false);
        }

    }
}
