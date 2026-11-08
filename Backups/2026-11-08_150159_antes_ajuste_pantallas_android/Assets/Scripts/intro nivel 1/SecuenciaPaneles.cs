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

    // NUEVO: voz guía
    [Header("Voz guía: un audio por panel, EN EL MISMO ORDEN que los paneles")]
    public AudioClip[] audiosPaneles;
    public AudioSource audioSourceVoz;   // un AudioSource SOLO para la voz

    [Tooltip("Ajusta la velocidad de las letras para que el texto termine cuando termina el audio")]
    public bool sincronizarTextoConAudio = true;

    // NUEVO: segundo audio para UN solo panel (suena cuando termina el primero)
    [Header("Segundo audio (solo para UN panel): suena cuando termina el primero")]
    public int panelConSegundoAudio = -1;   // posición del panel en la lista (-1 = ninguno)
    public AudioClip segundoAudio;
    private Coroutine coroutineVoz;

    private int panelActualIndex = 0;
    private bool escribiendoTexto = false;
    private Coroutine coroutineActual;
    private Button botonSaltarActual;

    void Start()
    {
        // que todos estén apagados al inicio

        for (int i = 0; i < paneles.Length; i++)
            paneles[i].SetActive(false);

        MostrarPanel(panelActualIndex);
    }

    void MostrarPanel(int index)
    {
        paneles[index].SetActive(true);

        // NUEVO: reproduce el audio de este panel (corta el anterior)
        ReproducirAudio(index);

        // botón de saltar si está en ese panel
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

    // NUEVO: devuelve el audio del panel (o null si no hay)
    AudioClip ObtenerClip(int index)
    {
        if (audiosPaneles != null && index >= 0 && index < audiosPaneles.Length)
            return audiosPaneles[index];
        return null;
    }

    // NUEVO: reproduce la voz del panel
    void ReproducirAudio(int index)
    {
        if (audioSourceVoz == null) return;

        if (coroutineVoz != null) StopCoroutine(coroutineVoz);
        audioSourceVoz.Stop();

        AudioClip clip = ObtenerClip(index);
        if (clip != null)
        {
            audioSourceVoz.clip = clip;
            audioSourceVoz.Play();
        }

        // NUEVO: si este panel tiene segundo audio, lo reproduce al terminar el primero
        if (index == panelConSegundoAudio && segundoAudio != null)
            coroutineVoz = StartCoroutine(ReproducirSegundo(clip));
    }

    // NUEVO: espera a que termine el primer audio y reproduce el segundo
    IEnumerator ReproducirSegundo(AudioClip primero)
    {
        if (primero != null)
            yield return new WaitForSeconds(primero.length);

        audioSourceVoz.clip = segundoAudio;
        audioSourceVoz.Play();
    }

    // NUEVO: duración total de los audios de un panel (primero + segundo si aplica)
    float DuracionAudios(int index)
    {
        float total = 0f;
        AudioClip clip = ObtenerClip(index);
        if (clip != null) total += clip.length;
        if (index == panelConSegundoAudio && segundoAudio != null) total += segundoAudio.length;
        return total;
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
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        string textoCompleto = textBox.text;
        textBox.maxVisibleCharacters = 0;
        int total = textoCompleto.Length;

        // NUEVO: el texto dura lo mismo que el audio (o los dos audios, si el panel tiene segundo)
        float velocidad = velocidadLetra;
        float duracion = DuracionAudios(panelActualIndex);
        if (sincronizarTextoConAudio && duracion > 0f && total > 0)
            velocidad = duracion / total;

        escribiendoTexto = true;

        for (int i = 0; i <= total; i++)
        {
            textBox.maxVisibleCharacters = i;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(velocidad));
        }

        escribiendoTexto = false;

        // si es un panel que espera clic, no avanza solo
        if (EsperaClic(panelActualIndex))
            yield break;

        // si es el último panel, pasa directo a la siguiente escena apenas termina el diálogo
        if (panelActualIndex == paneles.Length - 1)
        {
            SiguientePanel();
            yield break;
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(esperaAntesDeAvanzar));
        SiguientePanel();
    }

    IEnumerator EsperarYAvanzar()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // si es un panel que espera clic, no avanza solo
        if (EsperaClic(panelActualIndex))
            yield break;

        // si es el último panel, pasa directo a la siguiente escena
        if (panelActualIndex == paneles.Length - 1)
        {
            SiguientePanel();
            yield break;
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(esperaAntesDeAvanzar));
        SiguientePanel();
    }

    // llamado cuando el jugador presiona el botón
    void OnClicSaltar()
    {
        if (audioSourceClicBoton != null && sonidoClicBoton != null)
            audioSourceClicBoton.PlayOneShot(sonidoClicBoton);

        TextMeshProUGUI texto = paneles[panelActualIndex].GetComponentInChildren<TextMeshProUGUI>();

        if (escribiendoTexto && texto != null)
        {
            // completa el texto de inmediato cuando le dé clic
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

            // NUEVO: corta la voz antes de cambiar de escena
            if (coroutineVoz != null) StopCoroutine(coroutineVoz);
            if (audioSourceVoz != null)
                audioSourceVoz.Stop();

            SceneManager.LoadScene(nombreEscenaSiguiente);
        }
    }
}