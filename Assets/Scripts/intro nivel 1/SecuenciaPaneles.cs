using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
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

    [Header("Sonido al presionar el botón de saltar")]
    public AudioSource audioSourceClicBoton;
    public AudioClip sonidoClicBoton;

    [Header("Música de ambiente (se detiene al cambiar de escena)")]
    public AudioSource audioSourceMusica;

    [Header("Escena siguiente al terminar la secuencia")]
    public string nombreEscenaSiguiente = "NombreDeLaEscenaDeTuCompañero";

    // NUEVO: paneles que no avanzan solos, esperan un clic (por ejemplo el pin del mapa)
    [Header("Paneles que NO avanzan solos (esperan que se haga clic en algo)")]
    public int[] panelesQueEsperanClic;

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

    // NUEVO: revisa si el panel está en la lista de paneles que esperan un clic
    bool EsperaClic(int index)
    {
        if (panelesQueEsperanClic == null) return false;
        foreach (int i in panelesQueEsperanClic)
            if (i == index) return true;
        return false;
    }

    // NUEVO: lo llama el pin del mapa
    public void AvanzarDesdePin()
    {
        if (coroutineActual != null) StopCoroutine(coroutineActual);
        escribiendoTexto = false;
        SiguientePanel();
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

        // si es el último panel, o uno que espera clic, no avanza solo
        if (panelActualIndex == paneles.Length - 1 || EsperaClic(panelActualIndex))
            yield break;

        yield return new WaitForSeconds(esperaAntesDeAvanzar);
        SiguientePanel();
    }

    IEnumerator EsperarYAvanzar()
    {
        // si es el último panel, o uno que espera clic, no avanza solo
        if (panelActualIndex == paneles.Length - 1 || EsperaClic(panelActualIndex))
            yield break;

        yield return new WaitForSeconds(esperaAntesDeAvanzar);
        SiguientePanel();
    }

    // llamado cuando el jugador porime el boton 
    void OnClicSaltar()
    {
        if (audioSourceClicBoton != null && sonidoClicBoton != null)
            audioSourceClicBoton.PlayOneShot(sonidoClicBoton);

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
        {
            if (audioSourceMusica != null)
                audioSourceMusica.Stop();

            SceneManager.LoadScene(nombreEscenaSiguiente);
        }
    }
}

