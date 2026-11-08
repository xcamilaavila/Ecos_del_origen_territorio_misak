using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Santiago.Voces;

namespace EcosDelOrigen.Remedios
{
    // Se ejecuta antes del controlador de agua para mantener el juego oculto al entrar.
    [DefaultExecutionOrder(-100)]
    public class RemediosIntroduccion : MonoBehaviour
    {
        [Serializable]
        public class Momento
        {
            public GameObject panel;
            public TMP_Text texto;
            [TextArea(2, 6)] public string dialogo;
        }

        [Header("Recuadros de la introduccion, en orden")]
        [SerializeField] private Momento[] momentos;
        [SerializeField] private Button botonSaltar;
        [Tooltip("Contenedor de toda la UI jugable y de ControladorAgua.")]
        [SerializeField] private GameObject panelJuego;
        [SerializeField] private RemediosVozGuia vozGuia;
        private DialogoGuia dialogoVoz;

        [Header("Ritmo del dialogo")]
        [SerializeField, Min(0)] private float segundosPorLetra = 0.03f;
        [SerializeField, Min(0)] private float pausaTrasTexto = 3.3f;
        [Tooltip("Tiempo desde que aparece cada momento hasta mostrar Saltar.")]
        [SerializeField, Min(0)] private float retrasoBotonSaltar = 1f;

        private int indice;
        private bool terminada;
        private bool preparada;
        private Coroutine secuencia;
        private Coroutine aparicionBoton;
        private bool escribiendo;

        private void Awake()
        {
            // Este controlador debe estar fuera de los paneles que activa y desactiva.
            if (panelJuego == null || botonSaltar == null ||
                momentos == null || momentos.Length == 0 ||
                transform.IsChildOf(panelJuego.transform))
            {
                FallarConfiguracion();
                return;
            }
            foreach (Momento momento in momentos)
            {
                if (momento == null || momento.panel == null || momento.texto == null ||
                    momento.panel == panelJuego || transform.IsChildOf(momento.panel.transform))
                {
                    FallarConfiguracion();
                    return;
                }
                // Los paneles deben ser hermanos: un hijo no puede verse con su padre apagado.
                if (momento.panel.transform.parent != panelJuego.transform.parent ||
                    !momento.texto.transform.IsChildOf(momento.panel.transform) ||
                    botonSaltar.transform.IsChildOf(momento.panel.transform))
                {
                    FallarConfiguracion();
                    return;
                }
            }

            if (botonSaltar.transform.IsChildOf(panelJuego.transform))
            {
                FallarConfiguracion();
                return;
            }
            for (int i = 0; i < momentos.Length; i++)
                for (int j = 0; j < i; j++)
                    if (momentos[i].panel == momentos[j].panel)
                    {
                        FallarConfiguracion();
                        return;
                    }

            panelJuego.SetActive(false);
            foreach (Momento momento in momentos) momento.panel.SetActive(false);
            botonSaltar.onClick.AddListener(Saltar);
            preparada = true;
        }

        private void Start()
        {
            if (preparada) MostrarMomento();
        }

        private void MostrarMomento()
        {
            // Reafirma la exclusividad en cada cambio, no solo al iniciar.
            OcultarMomentos();
            panelJuego.SetActive(false);
            if (aparicionBoton != null) StopCoroutine(aparicionBoton);
            botonSaltar.gameObject.SetActive(false);
            botonSaltar.interactable = false;
            Momento momento = momentos[indice];
            momento.panel.SetActive(true);
            if (vozGuia != null)
            {
                dialogoVoz = vozGuia.Mostrar(momento.texto, momento.dialogo, indice + 1, segundosPorLetra);
                aparicionBoton = StartCoroutine(MostrarBotonConRetraso());
                secuencia = StartCoroutine(RevelarTexto(momento.texto));
                return;
            }
            momento.texto.text = momento.dialogo;
            momento.texto.maxVisibleCharacters = 0;
            momento.texto.ForceMeshUpdate();
            escribiendo = true;
            aparicionBoton = StartCoroutine(MostrarBotonConRetraso());
            secuencia = StartCoroutine(RevelarTexto(momento.texto));
        }

        private IEnumerator MostrarBotonConRetraso()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(retrasoBotonSaltar));
            aparicionBoton = null;
            if (terminada) yield break;
            botonSaltar.gameObject.SetActive(true);
            botonSaltar.interactable = true;
        }

        private void OcultarMomentos()
        {
            foreach (Momento momento in momentos)
                momento.panel.SetActive(false);
        }

        private IEnumerator RevelarTexto(TMP_Text texto)
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            if (vozGuia != null)
            {
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(vozGuia.Esperar(dialogoVoz));
                secuencia = null;
                Avanzar();
                yield break;
            }
            // characterCount evita contar las etiquetas de formato como letras visibles.
            int total = texto.textInfo.characterCount;
            for (int i = 1; i <= total; i++)
            {
                texto.maxVisibleCharacters = i;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(segundosPorLetra));
            }
            escribiendo = false;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(pausaTrasTexto));
            secuencia = null;
            Avanzar();
        }

        private void Saltar()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (!preparada || terminada || !botonSaltar.isActiveAndEnabled ||
                !botonSaltar.interactable) return;
            if (vozGuia != null)
            {
                if (vozGuia.IntentarSaltar(dialogoVoz, out bool avanzar) && avanzar)
                {
                    if (secuencia != null) StopCoroutine(secuencia);
                    secuencia = null;
                    Avanzar();
                }
                return;
            }
            if (secuencia != null) StopCoroutine(secuencia);
            secuencia = null;

            // Primera pulsacion durante la escritura: muestra todo y espera otro clic.
            // Al detener la corrutina tambien se cancela su avance automatico.
            if (escribiendo)
            {
                momentos[indice].texto.maxVisibleCharacters = int.MaxValue;
                escribiendo = false;
                return;
            }

            // Con el texto completo, la siguiente pulsacion cambia de momento.
            Avanzar();
        }

        private void Avanzar()
        {
            if (terminada) return;
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            OcultarMomentos();
            indice++;
            if (indice < momentos.Length)
            {
                MostrarMomento();
                return;
            }

            terminada = true;
            if (aparicionBoton != null) StopCoroutine(aparicionBoton);
            aparicionBoton = null;
            botonSaltar.gameObject.SetActive(false);
            // El controlador de agua inicia al activarse por primera vez PanelJuego.
            panelJuego.SetActive(true);
        }

        private void FallarConfiguracion()
        {
            Debug.LogError("Remedios: revisa los momentos, sus textos, Saltar y PanelJuego. " +
                           "Los paneles deben ser distintos y hermanos bajo el mismo padre; " +
                           "cada texto debe estar dentro de su momento. Coloca ControladorIntroduccion " +
                           "y el boton Saltar fuera de los paneles.", this);
            enabled = false;
        }

        private void OnDestroy()
        {
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            if (botonSaltar != null) botonSaltar.onClick.RemoveListener(Saltar);
        }
    }
}
