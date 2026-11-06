using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Paneles de final del Nivel 1:
//  - Ganaste: "¡tapik kor! (¡BIEN HECHO!)" y el guía felicita al jugador.
//  - Perdiste: "¡katɨken, katɨken! (INTÉNTALO NUEVAMENTE)" con botón Reintentar.
//    El mensaje del guía cambia según si se acabó el tiempo o si cortó un yatul incorrecto.
// El texto del globo del guía se escribe letra por letra, igual que en los diálogos.
public class ResultadoNivel : MonoBehaviour
{
    [Header("Panel Ganaste")]
    [SerializeField] private GameObject panelGanaste;
    [Tooltip("Texto del globo del guía dentro del panel de ganaste.")]
    [SerializeField] private TMP_Text textoMensajeGanaste;
    [TextArea(2, 4)]
    [SerializeField] private string mensajeGanaste =
        "¡Lo lograste!, conseguiste cosechar todos los yatules antes que amaneciera, ¡ahora sigamos con la aventura!";
    [Tooltip("Opcional: botón para seguir con la aventura.")]
    [SerializeField] private Button botonContinuar;
    [Tooltip("Opcional: botón para volver a jugar el nivel desde el panel de ganaste.")]
    [SerializeField] private Button botonRepetir;
    [Tooltip("Nombre de la escena que sigue. Si está vacío, el botón Continuar solo escribe en la consola.")]
    [SerializeField] private string escenaSiguiente;

    [Header("Panel Perdiste")]
    [SerializeField] private GameObject panelPerdiste;
    [SerializeField] private Button botonReintentar;
    [Tooltip("Texto del globo del guía dentro del panel de perdiste.")]
    [SerializeField] private TMP_Text textoMensajePerdiste;
    [TextArea(2, 4)]
    [SerializeField] private string mensajeTiempo =
        "Oh no, el día ya se hizo, no fuiste lo suficientemente rápido para cortar los yatules, inténtalo de nuevo";
    [TextArea(2, 4)]
    [SerializeField] private string mensajeIncorrecto =
        "Cortaste el yatul incorrecto, pero está bien, vuelve a intentarlo";

    [Header("Animación")]
    [SerializeField] private float duracionAparicion = 0.35f;
    [SerializeField] private float caracteresPorSegundo = 35f;

    private void Awake()
    {
        if (panelGanaste != null) panelGanaste.SetActive(false);
        if (panelPerdiste != null) panelPerdiste.SetActive(false);

        if (botonReintentar != null) botonReintentar.onClick.AddListener(Reintentar);
        if (botonRepetir != null) botonRepetir.onClick.AddListener(Reintentar);
        if (botonContinuar != null) botonContinuar.onClick.AddListener(Continuar);
    }

    public void MostrarGanaste()
    {
        SonidosNivel.Reproducir(SonidosNivel.Sonido.Ganar);
        Mostrar(panelGanaste, textoMensajeGanaste, mensajeGanaste);
    }

    public void MostrarPerdiste(bool porTiempo)
    {
        SonidosNivel.Reproducir(SonidosNivel.Sonido.Perder);
        Mostrar(panelPerdiste, textoMensajePerdiste, porTiempo ? mensajeTiempo : mensajeIncorrecto);
    }

    public void Reintentar()
    {
        SonidosNivel.Reproducir(SonidosNivel.Sonido.Boton);
        StartCoroutine(CargarEscena(SceneManager.GetActiveScene().name));
    }

    public void Continuar()
    {
        SonidosNivel.Reproducir(SonidosNivel.Sonido.Boton);
        if (string.IsNullOrEmpty(escenaSiguiente))
        {
            Debug.Log("[Resultado] Continuar: todavía no hay escena siguiente asignada.");
            return;
        }
        StartCoroutine(CargarEscena(escenaSiguiente));
    }

    // Pequeña espera para que alcance a sonar el clic del botón
    private IEnumerator CargarEscena(string nombre)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.15f));
        SceneManager.LoadScene(nombre);
    }

    private void Mostrar(GameObject panel, TMP_Text texto, string mensaje)
    {
        if (panel == null) return;
        if (texto != null) texto.text = "";

        panel.transform.SetAsLastSibling(); // encima de todo
        panel.SetActive(true);
        StartCoroutine(Aparecer(panel, texto, mensaje));
    }

    private IEnumerator Aparecer(GameObject panel, TMP_Text texto, string mensaje)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        CanvasGroup grupo = panel.GetComponent<CanvasGroup>();
        if (grupo == null) grupo = panel.AddComponent<CanvasGroup>();

        Transform tr = panel.transform;
        float t = 0f;
        while (t < duracionAparicion)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duracionAparicion);
            grupo.alpha = p;
            tr.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, 1f - Mathf.Pow(1f - p, 3f));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        grupo.alpha = 1f;
        tr.localScale = Vector3.one;

        // El guía "habla": el texto se escribe letra por letra
        if (texto != null) yield return global::Santiago.Pausa.PausaGlobal.Esperar(Escribir(texto, mensaje));
    }

    private IEnumerator Escribir(TMP_Text texto, string mensaje)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        texto.text = mensaje;
        texto.maxVisibleCharacters = 0;
        texto.ForceMeshUpdate();

        int total = texto.textInfo.characterCount;
        float contador = 0f;
        while (texto.maxVisibleCharacters < total)
        {
            contador += Time.deltaTime * caracteresPorSegundo;
            texto.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(contador));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }
}
