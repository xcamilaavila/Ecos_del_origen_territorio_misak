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
