using UnityEngine;

public class SheepManager : MonoBehaviour
{
    public GameObject ovejaConLana;
    public GameObject ovejaRapada;
    public int totalRutas = 3;
    private int rutasCompletadas = 0;

    void Start()
    {
        ovejaRapada.SetActive(false); // Ocultar la oveja rapada al inicio
    }

    public void RutaCompletada()
    {
        rutasCompletadas++;

        if (rutasCompletadas >= totalRutas)
        {
            FinalizarAfeitado();
        }
    }

    private void FinalizarAfeitado()
    {
        ovejaConLana.SetActive(false);
        ovejaRapada.SetActive(true);

        // Desactivar las tijeras para que el jugador ya no pueda cortar
        FindObjectOfType<TijerasController>().enabled = false;
    }
}