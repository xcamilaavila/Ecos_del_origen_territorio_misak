using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class SecuenciaPaneles : MonoBehaviour
{
    [Header("Arrastra aquí los 10 paneles EN ORDEN")]
    public GameObject[] paneles;

    [Header("Configuración de velocidad")]
    public float velocidadLetra = 0.03f;
    public float esperaAntesDeAvanzar = 1.5f;

    [Header("Nombre del botón de saltar dentro del panel (debe llamarse igual en el Hierarchy)")]
    public string nombreBotonSaltar = "BotonSaltar";

    private int panelActualIndex = 0;
    private bool escribiendoTexto = false;
    private Coroutine coroutineActual;
    private Button botonSaltarActual;

    void Start()
    {
        // que todos esten apagados al inicio

        for (int i = 0; i < paneles.Length; i++)
            paneles[i].SetActive(false);

        MostrarPanel(panelActualIndex);
    }

    void MostrarPanel(int index)
    {
        paneles[index].SetActive(true);

        // botón de saltar si esta en ese panel
        botonSaltarActual = BuscarBotonSaltar(paneles[index]);
        if (botonSaltarActual != null)
        {
            botonSaltarActual.onClick.RemoveAllListeners();
            botonSaltarActual.onClick.AddListener(OnClicSaltar);
        }

        TextMeshProUGUI texto = paneles[index].GetComponentInChildren<TextMeshProUGUI>();
        if (texto != null)
        {
            coroutineActual = StartCoroutine(EscribirTexto(texto));
        }
        else
        {
            coroutineActual = StartCoroutine(EsperarYAvanzar());
        }
    }

    Button BuscarBotonSaltar(GameObject panel)
    {
        // Busca entre todos los hijos (incluso inactivos) uno que se llame como nombreBotonSaltar
        Transform encontrado = BuscarPorNombreRecursivo(panel.transform, nombreBotonSaltar);
        if (encontrado != null)
            return encontrado.GetComponent<Button>();
        return null;
    }

    Transform BuscarPorNombreRecursivo(Transform padre, string nombre)
    {
        foreach (Transform hijo in padre)
        {
            if (hijo.name == nombre) return hijo;
            Transform resultado = BuscarPorNombreRecursivo(hijo, nombre);
            if (resultado != null) return resultado;
        }
        return null;
    }

    IEnumerator EscribirTexto(TextMeshProUGUI textBox)
    {
        string textoCompleto = textBox.text;
        textBox.maxVisibleCharacters = 0;
        int total = textoCompleto.Length;

        escribiendoTexto = true;

        for (int i = 0; i <= total; i++)
        {
            textBox.maxVisibleCharacters = i;
            yield return new WaitForSeconds(velocidadLetra);
        }

        escribiendoTexto = false;

        yield return new WaitForSeconds(esperaAntesDeAvanzar);
        SiguientePanel();
    }

    IEnumerator EsperarYAvanzar()
    {
        yield return new WaitForSeconds(esperaAntesDeAvanzar);
        SiguientePanel();
    }

    // llamado cuando el jugador porime el boton 
    void OnClicSaltar()
    {
        TextMeshProUGUI texto = paneles[panelActualIndex].GetComponentInChildren<TextMeshProUGUI>();

        if (escribiendoTexto && texto != null)
        {
            // completa el texto de inmediato cuando le de clic
            StopCoroutine(coroutineActual);
            texto.maxVisibleCharacters = texto.text.Length;
            escribiendoTexto = false;
        }
        else
        {
            
            if (coroutineActual != null) StopCoroutine(coroutineActual);
            SiguientePanel();
        }
    }

    void SiguientePanel()
    {
        paneles[panelActualIndex].SetActive(false);
        panelActualIndex++;

        if (panelActualIndex < paneles.Length)
            MostrarPanel(panelActualIndex);
        else
            Debug.Log("¡Secuencia completa! Aquí puedes cargar el siguiente nivel o escena.");
    }
}
