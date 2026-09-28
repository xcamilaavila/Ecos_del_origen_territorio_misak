using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcosDelOrigen.Remedios
{
    // Vive fuera de los paneles. Solo gestiona agua terminada y la primera planta.
    public class RemediosCalendulaController : MonoBehaviour
    {
        [Header("Conexion con agua y boton compartido")]
        [SerializeField] private RemediosAguaController controladorAgua;
        [SerializeField] private GameObject panelAgua;
        [SerializeField] private Button botonSaltar;

        [Header("Momento 3: seleccionar y colocar calendula")]
        [SerializeField] private GameObject panelSeleccion;
        [SerializeField] private TMP_Text textoSeleccion;
        [SerializeField] private Button botonBolsa;
        [Tooltip("Image del primer vaso: recibe la flor al soltarla, sin necesitar Button.")]
        [SerializeField] private Image vasoDestino;
        [Tooltip("Image de calendula junto a la bolsa, visible cuando se selecciona.")]
        [SerializeField] private Image plantaSeleccionada;

        [Header("Momento 4: planta en el vaso")]
        [SerializeField] private GameObject panelResultado;
        [SerializeField] private TMP_Text textoResultado;
        [Tooltip("Image hija del primer vaso del resultado, colocada sobre su agua.")]
        [SerializeField] private Image plantaSobreVaso;
        [SerializeField] private Sprite spriteCalendula;

        [Header("Dialogos editables")]
        [TextArea(2, 6)]
        [SerializeField] private string instruccion =
            "¡Listo! Mantén presionada la bolsa, arrastra la caléndula y suéltala sobre el primer vaso.";
        [TextArea(2, 6)]
        [SerializeField] private string confirmacion =
            "¡Muy bien! Ya colocaste la caléndula en el primer vaso.";
        [SerializeField, Min(0)] private float segundosPorLetra = 0.03f;
        [SerializeField, Min(0)] private float retrasoSaltar = 1f;

        private enum Estado { EsperandoAgua, AguaLista, Seleccion, PlantaTomada, Resultado }
        private Estado estado;
        private TMP_Text textoActual;
        private bool preparada;
        private bool escribiendo;
        private Coroutine escritura;
        private Coroutine esperaBoton;
        public bool PuedeTomarPlanta => preparada && isActiveAndEnabled &&
            panelSeleccion.activeInHierarchy && estado == Estado.Seleccion;

        private void Awake()
        {
            if (!Validar())
            {
                Debug.LogError("Remedios caléndula: asigna todas las referencias. Los tres paneles " +
                    "deben ser hermanos distintos; el controlador y Saltar deben estar fuera de ellos. " +
                    "Los botones, textos e imagenes deben pertenecer al momento correspondiente.", this);
                enabled = false;
                return;
            }

            // No toca el boton compartido durante la introduccion existente.
            panelSeleccion.SetActive(false);
            panelResultado.SetActive(false);
            plantaSeleccionada.sprite = spriteCalendula;
            plantaSobreVaso.sprite = spriteCalendula;
            plantaSeleccionada.preserveAspect = plantaSobreVaso.preserveAspect = true;
            plantaSeleccionada.raycastTarget = plantaSobreVaso.raycastTarget = false;
            plantaSeleccionada.gameObject.SetActive(false);
            plantaSobreVaso.gameObject.SetActive(false);
            controladorAgua.AlCompletarAgua.AddListener(AguaTerminada);
            botonSaltar.onClick.AddListener(Saltar);
            // Reutiliza las referencias existentes, pero conecta eventos de arrastre.
            var arrastre = botonBolsa.GetComponent<RemediosCalendulaDrag>();
            if (arrastre == null) arrastre = botonBolsa.gameObject.AddComponent<RemediosCalendulaDrag>();
            arrastre.Inicializar(this, plantaSeleccionada);
            var destino = vasoDestino.GetComponent<RemediosCalendulaDrop>();
            if (destino == null) destino = vasoDestino.gameObject.AddComponent<RemediosCalendulaDrop>();
            destino.Inicializar(this);
            botonBolsa.GetComponent<Image>().raycastTarget = true;
            vasoDestino.raycastTarget = true;
            preparada = true;
        }

        private void Start()
        {
            if (preparada && controladorAgua.AguaCompletada) AguaTerminada();
        }

        private void AguaTerminada()
        {
            if (!preparada || estado != Estado.EsperandoAgua) return;
            estado = Estado.AguaLista;
            // Los vasos siguen visibles; solo se cambia de fase al pulsar Saltar.
            botonSaltar.gameObject.SetActive(true);
            botonSaltar.interactable = true;
        }

        private void Saltar()
        {
            if (!preparada || estado == Estado.EsperandoAgua ||
                !botonSaltar.isActiveAndEnabled || !botonSaltar.interactable) return;
            if (estado == Estado.AguaLista)
            {
                panelAgua.SetActive(false);
                panelResultado.SetActive(false);
                panelSeleccion.SetActive(true);
                estado = Estado.Seleccion;
                botonBolsa.interactable = true;
                MostrarDialogo(textoSeleccion, instruccion);
                return;
            }
            if (escribiendo)
            {
                CompletarTexto();
                return;
            }
            // No omite la accion requerida ni entra en una mecanica aun no implementada.
            botonSaltar.gameObject.SetActive(false);
        }

        public void TomarPlanta()
        {
            if (!PuedeTomarPlanta) return;
            estado = Estado.PlantaTomada;
            MostrarDialogo(textoSeleccion, "Arrastra la caléndula y suéltala sobre el primer vaso.");
        }

        public void CancelarPlanta()
        {
            if (estado != Estado.PlantaTomada) return;
            estado = Estado.Seleccion;
            plantaSeleccionada.gameObject.SetActive(false);
            if (isActiveAndEnabled && panelSeleccion.activeInHierarchy)
                MostrarDialogo(textoSeleccion, "Vuelve a tomar la caléndula de la bolsa y suéltala sobre el primer vaso.");
        }

        public void ColocarPlanta()
        {
            if (!isActiveAndEnabled || !panelSeleccion.activeInHierarchy || estado != Estado.PlantaTomada) return;
            estado = Estado.Resultado;
            plantaSeleccionada.gameObject.SetActive(false);
            panelSeleccion.SetActive(false);
            panelResultado.SetActive(true);
            plantaSobreVaso.gameObject.SetActive(true);
            MostrarDialogo(textoResultado, confirmacion);
        }

        private void MostrarDialogo(TMP_Text texto, string contenido)
        {
            if (escritura != null) StopCoroutine(escritura);
            if (esperaBoton != null) StopCoroutine(esperaBoton);
            textoActual = texto;
            texto.text = contenido;
            texto.maxVisibleCharacters = 0;
            texto.ForceMeshUpdate();
            escribiendo = true;
            botonSaltar.gameObject.SetActive(false);
            botonSaltar.interactable = false;
            escritura = StartCoroutine(Escribir());
            esperaBoton = StartCoroutine(MostrarSaltar());
        }

        private IEnumerator Escribir()
        {
            int total = textoActual.textInfo.characterCount;
            for (int i = 1; i <= total; i++)
            {
                textoActual.maxVisibleCharacters = i;
                yield return new WaitForSecondsRealtime(segundosPorLetra);
            }
            escribiendo = false;
            escritura = null;
        }

        private IEnumerator MostrarSaltar()
        {
            yield return new WaitForSecondsRealtime(retrasoSaltar);
            esperaBoton = null;
            botonSaltar.gameObject.SetActive(true);
            botonSaltar.interactable = true;
        }

        private void CompletarTexto()
        {
            if (escritura != null) StopCoroutine(escritura);
            escritura = null;
            textoActual.maxVisibleCharacters = int.MaxValue;
            escribiendo = false;
        }

        private bool Validar()
        {
            if (controladorAgua == null || panelAgua == null || botonSaltar == null ||
                panelSeleccion == null || textoSeleccion == null || botonBolsa == null ||
                vasoDestino == null || plantaSeleccionada == null || panelResultado == null ||
                textoResultado == null || plantaSobreVaso == null || spriteCalendula == null) return false;
            if (botonBolsa.GetComponent<Image>() == null ||
                plantaSeleccionada.gameObject == botonBolsa.gameObject) return false;
            if (panelSeleccion == panelResultado || panelAgua == panelSeleccion || panelAgua == panelResultado ||
                panelSeleccion.transform.parent != panelAgua.transform.parent ||
                panelResultado.transform.parent != panelAgua.transform.parent) return false;
            foreach (GameObject panel in new[] { panelAgua, panelSeleccion, panelResultado })
                if (transform.IsChildOf(panel.transform) || botonSaltar.transform.IsChildOf(panel.transform)) return false;
            return textoSeleccion.transform.IsChildOf(panelSeleccion.transform) &&
                botonBolsa.transform.IsChildOf(panelSeleccion.transform) &&
                vasoDestino.transform.IsChildOf(panelSeleccion.transform) &&
                plantaSeleccionada.transform.IsChildOf(panelSeleccion.transform) &&
                textoResultado.transform.IsChildOf(panelResultado.transform) &&
                plantaSobreVaso.transform.IsChildOf(panelResultado.transform);
        }

        private void OnDestroy()
        {
            if (controladorAgua != null) controladorAgua.AlCompletarAgua.RemoveListener(AguaTerminada);
            if (botonSaltar != null) botonSaltar.onClick.RemoveListener(Saltar);
        }
    }
}
