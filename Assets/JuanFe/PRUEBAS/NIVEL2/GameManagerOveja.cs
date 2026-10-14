using UnityEngine;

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

            // Cambia la oveja YA
            if (ovejaRenderer && ovejaPelona)
                ovejaRenderer.sprite = ovejaPelona;

            // Y después de un delay, muestra el panel
            Invoke(nameof(MostrarPanel), delayPanel);
        }
    }

    void MostrarPanel()
    {
        if (panelVictoria) panelVictoria.SetActive(true);

        // Sonido de victoria
        if (sonidoVictoria)
            AudioSource.PlayClipAtPoint(sonidoVictoria, Camera.main.transform.position, volumenVictoria);

        Debug.Log("¡Oveja esquilada por completo!");
    }
}