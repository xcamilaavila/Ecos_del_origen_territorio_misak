using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
        [Header("Trofeo al terminar los dialogos (opcional)")]
        [SerializeField] private GameObject panelTrofeo;
        [SerializeField] private Button botonContinuar;
        [SerializeField] private AudioSource fuenteAudio;
        [SerializeField] private AudioClip sonidoCelebracion;
        [Tooltip("Nombre exacto o ruta de la escena incluida en la lista de escenas del build. Puede quedar vacio hasta elegir el destino.")]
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
                Debug.LogError("Remedios cierre: asigna paneles hermanos distintos, el texto hijo de cada panel y Saltar. El controlador y Saltar deben estar fuera de esos paneles. Si asignas Trofeo, debe ser otro panel hermano con su boton Continuar dentro.", this);
                return;
            }
            foreach (Momento momento in momentos) momento.panel.SetActive(false);
            if (panelTrofeo != null) panelTrofeo.SetActive(false);
            if (botonContinuar != null) botonContinuar.onClick.AddListener(Continuar);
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
            int total = texto.textInfo.characterCount;
            for (int i = 1; i <= total; i++)
            {
                texto.maxVisibleCharacters = i;
                yield return new WaitForSecondsRealtime(segundosPorLetra);
            }
            escribiendo = false;
            escritura = null;
        }

        private IEnumerator MostrarBoton()
        {
            yield return new WaitForSecondsRealtime(retrasoBotonSaltar);
            // Saltar solo pertenece a los dialogos, nunca a la pantalla del trofeo.
            if (terminado || (panelTrofeo != null && panelTrofeo.activeInHierarchy)) yield break;
            botonSaltar.gameObject.SetActive(true);
            botonSaltar.interactable = true;
        }

        private void Saltar()
        {
            if (!iniciado || terminado || !botonSaltar.isActiveAndEnabled || !botonSaltar.interactable) return;
            // Primer clic durante la escritura: revela el texto sin cambiar de panel.
            if (escribiendo)
            {
                if (escritura != null) StopCoroutine(escritura);
                escritura = null;
                momentos[indice].texto.maxVisibleCharacters = int.MaxValue;
                escribiendo = false;
                return;
            }
            if (indice + 1 < momentos.Length)
            {
                indice++;
                MostrarMomento();
                return;
            }
            // Entrega la pantalla al trofeo una sola vez, tras el ultimo dialogo.
            terminado = true;
            // Cancela cualquier aparicion pendiente del boton antes de mostrar el trofeo.
            StopAllCoroutines();
            escritura = null;
            botonSaltar.onClick.RemoveListener(Saltar);
            botonSaltar.interactable = false;
            botonSaltar.gameObject.SetActive(false);
            if (panelTrofeo != null)
            {
                foreach (Momento momento in momentos) momento.panel.SetActive(false);
                panelTrofeo.SetActive(true);
                botonContinuar.interactable = true;
                if (fuenteAudio != null && sonidoCelebracion != null)
                    fuenteAudio.PlayOneShot(sonidoCelebracion);
            }
            alTerminarCierre.Invoke();
        }

        private void Continuar()
        {
            if (!terminado || cargandoEscena || panelTrofeo == null || !panelTrofeo.activeInHierarchy) return;
            // El destino puede configurarse despues sin impedir probar el trofeo.
            string destino = siguienteEscena == null ? "" : siguienteEscena.Trim();
            if (string.IsNullOrEmpty(destino) || !Application.CanStreamedLevelBeLoaded(destino))
            {
                Debug.LogWarning("Remedios cierre: asigna Siguiente Escena y agregala a la lista de escenas del build para continuar.", this);
                return;
            }
            cargandoEscena = true;
            botonContinuar.interactable = false;
            SceneManager.LoadSceneAsync(destino);
        }

        private bool Validar()
        {
            if (botonSaltar == null || momentos == null || momentos.Length == 0) return false;
            if (panelTrofeo != null && (botonContinuar == null ||
                !botonContinuar.transform.IsChildOf(panelTrofeo.transform) ||
                transform.IsChildOf(panelTrofeo.transform) ||
                botonSaltar.transform.IsChildOf(panelTrofeo.transform))) return false;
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
            if (botonSaltar != null) botonSaltar.onClick.RemoveListener(Saltar);
            if (botonContinuar != null) botonContinuar.onClick.RemoveListener(Continuar);
        }
    }
}
