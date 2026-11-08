using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Santiago.Voces;

namespace EcosDelOrigen.Remedios
{
    // Controlador propio del cierre. Debe permanecer activo fuera de sus paneles.
    public class RemediosCierreController : MonoBehaviour
    {
        [Serializable]
        public class Momento
        {
            public GameObject panel;
            public TMP_Text texto;
            [TextArea(3, 10)] public string dialogo;
        }

        [Header("Paneles del cierre, en orden")]
        [SerializeField] private Momento[] momentos = new Momento[2];
        [SerializeField] private Button botonSaltar;
        [SerializeField] private RemediosVozGuia vozGuia;
        private DialogoGuia dialogoVoz;
        [Header("Panel antiguo (se mantiene oculto)")]
        [SerializeField] private GameObject panelTrofeo;



        [Tooltip("Nombre exacto o ruta de la escena incluida en la lista de escenas del build. Puede quedar vacio hasta elegir el destino.")]
        [Header("Escena del trofeo al terminar el momento siete")]
        [SerializeField] private string siguienteEscena;
        [Header("Ritmo del dialogo")]
        [SerializeField, Min(0f)] private float segundosPorLetra = 0.03f;
        [SerializeField, Min(0f)] private float retrasoBotonSaltar = 1f;
        [Header("Conexion futura (opcional)")]
        [SerializeField] private UnityEvent alTerminarCierre = new UnityEvent();

        private bool preparado;
        private bool iniciado;
        private bool terminado;
        private bool escribiendo;
        private int indice;
        private Coroutine escritura;
        private bool cargandoEscena;

        private void Awake()
        {
            preparado = Validar();
            if (!preparado)
            {
                Debug.LogError("Remedios cierre: asigna paneles hermanos distintos, el texto hijo de cada panel y Saltar. El controlador y Saltar deben estar fuera de esos paneles.", this);
                return;
            }
            foreach (Momento momento in momentos) momento.panel.SetActive(false);
            if (panelTrofeo != null) panelTrofeo.SetActive(false);

            // Todavia no tocamos Saltar: lo usan la introduccion y las plantas.
        }

        public bool Iniciar()
        {
            if (!preparado || !isActiveAndEnabled || iniciado) return false;
            iniciado = true;
            indice = 0;
            botonSaltar.onClick.AddListener(Saltar);
            MostrarMomento();
            return true;
        }

        private void MostrarMomento()
        {
            StopAllCoroutines();
            foreach (Momento momento in momentos) momento.panel.SetActive(false);
            Momento actual = momentos[indice];
            actual.panel.SetActive(true);
            if (vozGuia != null)
            {
                dialogoVoz = vozGuia.Mostrar(actual.texto, actual.dialogo, 32 + indice, segundosPorLetra);
                botonSaltar.gameObject.SetActive(false);
                botonSaltar.interactable = false;
                escritura = StartCoroutine(Escribir(actual.texto));
                StartCoroutine(MostrarBoton());
                return;
            }
            actual.texto.text = actual.dialogo;
            actual.texto.maxVisibleCharacters = 0;
            actual.texto.ForceMeshUpdate();
            botonSaltar.gameObject.SetActive(false);
            botonSaltar.interactable = false;
            escribiendo = true;
            escritura = StartCoroutine(Escribir(actual.texto));
            StartCoroutine(MostrarBoton());
        }

        private IEnumerator Escribir(TMP_Text texto)
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            if (vozGuia != null)
            {
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(vozGuia.Esperar(dialogoVoz));
                escritura = null;
                Avanzar();
                yield break;
            }
            int total = texto.textInfo.characterCount;
            for (int i = 1; i <= total; i++)
            {
                texto.maxVisibleCharacters = i;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(segundosPorLetra));
            }
            escribiendo = false;
            escritura = null;
        }

        private IEnumerator MostrarBoton()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(retrasoBotonSaltar));
            // Saltar solo pertenece a los dialogos, nunca a la pantalla del trofeo.
            if (terminado || (panelTrofeo != null && panelTrofeo.activeInHierarchy)) yield break;
            botonSaltar.gameObject.SetActive(true);
            botonSaltar.interactable = true;
        }

        private void Saltar()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (!iniciado || terminado || !botonSaltar.isActiveAndEnabled || !botonSaltar.interactable) return;
            if (vozGuia != null)
            {
                if (vozGuia.IntentarSaltar(dialogoVoz, out bool avanzar) && avanzar) Avanzar();
                return;
            }
            // Primer clic durante la escritura: revela el texto sin cambiar de panel.
            if (escribiendo)
            {
                if (escritura != null) StopCoroutine(escritura);
                escritura = null;
                momentos[indice].texto.maxVisibleCharacters = int.MaxValue;
                escribiendo = false;
                return;
            }
            Avanzar();
        }

        private void Avanzar()
        {
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            if (indice + 1 < momentos.Length)
            {
                indice++;
                MostrarMomento();
                return;
            }
            // Con voz, tambien se llega aqui al terminar ambos y esperar dos segundos.
            string destino = siguienteEscena == null ? "" : siguienteEscena.Trim();
            if (cargandoEscena) return;
            if (string.IsNullOrEmpty(destino) || !Application.CanStreamedLevelBeLoaded(destino))
            {
                Debug.LogError("Remedios cierre: asigna Siguiente Escena y agregala a la lista de escenas del build. Saltar permanece disponible para reintentar.", this);
                return;
            }
            cargandoEscena = true;
            terminado = true;
            StopAllCoroutines();
            escritura = null;
            botonSaltar.onClick.RemoveListener(Saltar);
            botonSaltar.interactable = false;
            botonSaltar.gameObject.SetActive(false);
            SceneManager.LoadSceneAsync(destino);
            alTerminarCierre.Invoke();
        }
        private bool Validar()
        {
            if (botonSaltar == null || momentos == null || momentos.Length == 0) return false;
            Transform padre = null;
            for (int i = 0; i < momentos.Length; i++)
            {
                Momento m = momentos[i];
                if (m == null || m.panel == null || m.texto == null) return false;
                if (panelTrofeo != null && (m.panel == panelTrofeo ||
                    m.panel.transform.parent != panelTrofeo.transform.parent)) return false;
                if (i == 0) padre = m.panel.transform.parent;
                if (m.panel.transform.parent != padre || !m.texto.transform.IsChildOf(m.panel.transform) ||
                    transform.IsChildOf(m.panel.transform) || botonSaltar.transform.IsChildOf(m.panel.transform)) return false;
                for (int j = 0; j < i; j++)
                    if (momentos[j].panel == m.panel) return false;
            }
            return true;
        }

        private void OnDestroy()
        {
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            if (botonSaltar != null) botonSaltar.onClick.RemoveListener(Saltar);

        }
    }
}
