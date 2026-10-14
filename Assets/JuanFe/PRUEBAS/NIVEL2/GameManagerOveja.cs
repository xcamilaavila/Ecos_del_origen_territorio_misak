using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManagerOveja : MonoBehaviour
{
    [Header("Oveja")]
    public SpriteRenderer ovejaRenderer;
    public Sprite ovejaConLana;
    public Sprite ovejaPelona;

    [Header("Líneas")]
    public LineaSegmentos[] lineas;

    [Header("HUD")]
    public HUDOveja hud;

    [Header("Panel de victoria")]
    public GameObject panelVictoria;
    [Tooltip("Segundos que se ve la oveja pelona antes de mostrar el panel")]
    public float delayPanel = 1.5f;

    [Header("Sonido de victoria")]
    public AudioClip sonidoVictoria;
    [Range(0f, 1f)] public float volumenVictoria = 1f;

    [Header("Siguiente escena")]
    [Tooltip("Nombre exacto de la escena a cargar al pulsar el botón del panel")]
    public string nombreSiguienteEscena = "";

    private int lineasCompletadas = 0;
    private bool terminado = false;

    void Start()
    {
        lineasCompletadas = 0;
        terminado = false;

        if (ovejaRenderer && ovejaConLana)
            ovejaRenderer.sprite = ovejaConLana;

        if (hud) hud.Actualizar(0);

        if (panelVictoria) panelVictoria.SetActive(false);
    }

    public void LineaCompletada(LineaSegmentos l)
    {
        if (terminado) return;

        lineasCompletadas++;

        if (hud) hud.Actualizar(lineasCompletadas);

        if (lineasCompletadas >= lineas.Length)
        {
            terminado = true;

            if (ovejaRenderer && ovejaPelona)
                ovejaRenderer.sprite = ovejaPelona;

            Invoke(nameof(MostrarPanel), delayPanel);
        }
    }

    void MostrarPanel()
    {
        if (panelVictoria) panelVictoria.SetActive(true);

        if (sonidoVictoria)
            AudioSource.PlayClipAtPoint(sonidoVictoria, Camera.main.transform.position, volumenVictoria);
    }

    // Este método lo va a llamar el botón
    public void IrASiguienteEscena()
    {
        if (string.IsNullOrEmpty(nombreSiguienteEscena))
        {
            Debug.LogWarning("No se configuró el nombre de la siguiente escena en el GameManager.");
            return;
        }

        SceneManager.LoadScene(nombreSiguienteEscena);
    }
}