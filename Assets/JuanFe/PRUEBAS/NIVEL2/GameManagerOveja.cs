using UnityEngine;

public class GameManagerOveja : MonoBehaviour
{
    [Header("Oveja")]
    public SpriteRenderer ovejaRenderer;
    public Sprite ovejaConLana;
    public Sprite ovejaPelona;

    [Header("Líneas")]
    public LineaSegmentos[] lineas;

    private int lineasCompletadas = 0;
    private bool terminado = false;

    void Start()
    {
        // Forzar estado inicial limpio por si el Inspector quedó raro
        lineasCompletadas = 0;
        terminado = false;

        if (ovejaRenderer && ovejaConLana)
            ovejaRenderer.sprite = ovejaConLana;
    }

    public void LineaCompletada(LineaSegmentos l)
    {
        if (terminado) return;

        lineasCompletadas++;

        if (lineasCompletadas >= lineas.Length)
        {
            terminado = true;
            Invoke(nameof(CambiarAOvejaPelona), 0.5f);
        }
    }

    void CambiarAOvejaPelona()
    {
        if (ovejaRenderer && ovejaPelona)
            ovejaRenderer.sprite = ovejaPelona;

        Debug.Log("¡Oveja esquilada por completo!");
    }
}