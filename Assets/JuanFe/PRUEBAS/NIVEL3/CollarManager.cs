using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class CollarManager : MonoBehaviour
{
    [Header("Collares")]
    public RectTransform collarIzquierda;
    public RectTransform collarDerecha;
    public GameObject collarFinal;

    [Header("Botones")]
    public Button botonIzquierda;
    public Button botonDerecha;
    public Image fondoBotonIzquierda;
    public Image fondoBotonDerecha;

    [Header("Colores de los Botones")]
    public Color colorResaltado = Color.yellow;
    public Color colorNormal = Color.white;

    [Header("Configuración del Juego")]
    public int toquesParaCombinar = 10;
    public float velocidadMovimiento = 0.2f;

    [Header("Guía y Diálogos")]
    public Image imagenGuia;
    public TextMeshProUGUI textoGuia;
    [Tooltip("Cada cuántos aciertos el guía cambia su diálogo")]
    public int aciertosPorMensaje = 3;

    [Tooltip("El índice 0 es el inicio. Los demás se mostrarán según la frecuencia.")]
    public DialogueData[] dialogos;

    // Variables internas
    private int toquesActuales = 0;
    private int indiceDialogoActual = 0;
    private bool esperandoIzquierda = false;
    private bool juegoTerminado = false;
    private Coroutine corrutinaTipeo;

    private Vector2 posOriginalIzq;
    private Vector2 posOriginalDer;
    private Vector2 posObjetivoIzq;
    private Vector2 posObjetivoDer;

    [System.Serializable]
    public class DialogueData
    {
        public Sprite spriteGuia;
        [TextArea(2, 4)] public string texto;
    }

    void Start()
    {
        posOriginalIzq = collarIzquierda.anchoredPosition;
        posOriginalDer = collarDerecha.anchoredPosition;
        posObjetivoIzq = new Vector2(0, posOriginalIzq.y);
        posObjetivoDer = new Vector2(0, posOriginalDer.y);

        collarFinal.SetActive(false);

        botonIzquierda.onClick.AddListener(() => PresionarBoton(true));
        botonDerecha.onClick.AddListener(() => PresionarBoton(false));

        // Mostrar el primer diálogo (Tutorial)
        indiceDialogoActual = 0;
        MostrarDialogo(indiceDialogoActual);

        ElegirSiguienteBoton();
    }

    void ElegirSiguienteBoton()
    {
        if (juegoTerminado) return;

        esperandoIzquierda = Random.value > 0.5f;

        if (esperandoIzquierda)
        {
            fondoBotonIzquierda.color = colorResaltado;
            fondoBotonDerecha.color = colorNormal;
            botonIzquierda.transform.localScale = Vector3.one * 1.1f;
            botonDerecha.transform.localScale = Vector3.one;
        }
        else
        {
            fondoBotonIzquierda.color = colorNormal;
            fondoBotonDerecha.color = colorResaltado;
            botonIzquierda.transform.localScale = Vector3.one;
            botonDerecha.transform.localScale = Vector3.one * 1.1f;
        }
    }

    public void PresionarBoton(bool esIzquierda)
    {
        if (juegoTerminado) return;

        if (esIzquierda == esperandoIzquierda)
        {
            toquesActuales++;

            fondoBotonIzquierda.color = colorNormal;
            fondoBotonDerecha.color = colorNormal;

            MoverCollares();

            // Si NO es el último toque, comprobamos si toca cambiar el diálogo
            if (toquesActuales < toquesParaCombinar)
            {
                // Si los toques actuales son múltiplos de "aciertosPorMensaje"
                if (toquesActuales % aciertosPorMensaje == 0)
                {
                    indiceDialogoActual++;
                    // Evitar que el índice se salga del array antes de tiempo
                    if (indiceDialogoActual >= dialogos.Length - 1)
                        indiceDialogoActual = dialogos.Length - 2; // Deja el último reservado para la victoria

                    MostrarDialogo(indiceDialogoActual);
                }

                Invoke(nameof(ElegirSiguienteBoton), 0.3f);
            }
            else
            {
                // Es el último toque, terminamos el juego
                TerminarJuego();
            }
        }
        else
        {
            StartCoroutine(FeedbackError(esIzquierda ? fondoBotonIzquierda : fondoBotonDerecha));
        }
    }

    void MoverCollares()
    {
        float porcentaje = (float)toquesActuales / toquesParaCombinar;
        collarIzquierda.anchoredPosition = Vector2.Lerp(posOriginalIzq, posObjetivoIzq, porcentaje);
        collarDerecha.anchoredPosition = Vector2.Lerp(posOriginalDer, posObjetivoDer, porcentaje);
    }

    void TerminarJuego()
    {
        juegoTerminado = true;

        collarIzquierda.gameObject.SetActive(false);
        collarDerecha.gameObject.SetActive(false);
        collarFinal.SetActive(true);

        // Forzar el último diálogo (el de la celebración) al ganar
        MostrarDialogo(dialogos.Length - 1);

        StartCoroutine(AnimacionAparicionFinal());
    }

    // ==================== SISTEMA DE DIÁLOGOS ====================

    void MostrarDialogo(int indice)
    {
        if (dialogos == null || indice >= dialogos.Length || indice < 0) return;

        if (imagenGuia != null && dialogos[indice].spriteGuia != null)
            imagenGuia.sprite = dialogos[indice].spriteGuia;

        if (textoGuia != null)
        {
            if (corrutinaTipeo != null) StopCoroutine(corrutinaTipeo);
            corrutinaTipeo = StartCoroutine(EfectoTipeo(dialogos[indice].texto));
        }
    }

    IEnumerator EfectoTipeo(string texto)
    {
        textoGuia.text = texto;
        textoGuia.ForceMeshUpdate();
        textoGuia.maxVisibleCharacters = 0;

        int total = textoGuia.textInfo.characterCount;
        for (int i = 0; i <= total; i++)
        {
            textoGuia.maxVisibleCharacters = i;
            yield return new WaitForSeconds(0.03f);
        }
        corrutinaTipeo = null;
    }

    // ==================== EXTRAS ====================

    IEnumerator AnimacionAparicionFinal()
    {
        Vector3 escalaOriginal = collarFinal.transform.localScale;
        collarFinal.transform.localScale = Vector3.zero;
        float t = 0;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            collarFinal.transform.localScale = Vector3.Lerp(Vector3.zero, escalaOriginal * 1.2f, t / 0.3f);
            yield return null;
        }
        collarFinal.transform.localScale = escalaOriginal;
    }

    IEnumerator FeedbackError(Image boton)
    {
        boton.color = Color.red;
        yield return new WaitForSeconds(0.2f);
        ElegirSiguienteBoton();
    }
}