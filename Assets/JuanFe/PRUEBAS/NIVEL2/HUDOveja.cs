using UnityEngine;
using TMPro;

public class HUDOveja : MonoBehaviour
{
    [Header("Textos")]
    public TextMeshProUGUI textoContador;
    public TextMeshProUGUI textoProgreso;

    [Header("Configuración")]
    public int totalLineas = 5;
    public string formatoContador = "Cortes realizados: {0}/{1}";
    public string formatoProgreso = "Lana cortada: {0}%";

    private int completadas = 0;

    void Start()
    {
        Actualizar(0);
    }

    public void Actualizar(int nuevasCompletadas)
    {
        completadas = nuevasCompletadas;
        if (completadas > totalLineas) completadas = totalLineas;

        if (textoContador)
            textoContador.text = string.Format(formatoContador, completadas, totalLineas);

        int porcentaje = totalLineas > 0
            ? Mathf.RoundToInt((float)completadas / totalLineas * 100f)
            : 0;

        if (textoProgreso)
            textoProgreso.text = string.Format(formatoProgreso, porcentaje);
    }
}