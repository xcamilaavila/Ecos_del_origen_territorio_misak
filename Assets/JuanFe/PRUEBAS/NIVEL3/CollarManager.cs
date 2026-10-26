using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CollarManager : MonoBehaviour
{
    [Header("Collares")]
    public RectTransform collarIzquierda;
    public RectTransform collarDerecha;
    public GameObject collarFinal;

    [Header("Botones")]
    public Button botonIzquierda;
    public Button botonDerecha;
    public Image fondoBotonIzquierda; // La imagen del botón para cambiar su color
    public Image fondoBotonDerecha;

    [Header("Colores de los Botones")]
    public Color colorResaltado = Color.yellow; // Color cuando toca presionar
    public Color colorNormal = Color.white;     // Color cuando está inactivo

    [Header("Configuración del Juego")]
    public int toquesParaCombinar = 5; // Cuántos toques correctos antes de que se junten
    public float velocidadMovimiento = 0.2f; // Qué tan suave se deslizan

    // Variables internas
    private int toquesActuales = 0;
    private bool esperandoIzquierda = false;
    private bool juegoTerminado = false;

    private Vector2 posOriginalIzq;
    private Vector2 posOriginalDer;
    private Vector2 posObjetivoIzq;
    private Vector2 posObjetivoDer;

    void Start()
    {
        // Guardamos las posiciones iniciales
        posOriginalIzq = collarIzquierda.anchoredPosition;
        posOriginalDer = collarDerecha.anchoredPosition;

        // Calculamos el centro de la pantalla (0,0 en UI)
        posObjetivoIzq = new Vector2(0, posOriginalIzq.y);
        posObjetivoDer = new Vector2(0, posOriginalDer.y);

        collarFinal.SetActive(false);

        // Conectar los botones
        botonIzquierda.onClick.AddListener(() => PresionarBoton(true));
        botonDerecha.onClick.AddListener(() => PresionarBoton(false));

        ElegirSiguienteBoton();
    }

    void ElegirSiguienteBoton()
    {
        if (juegoTerminado) return;

        // Lógica aleatoria: 50% Izquierda, 50% Derecha
        esperandoIzquierda = Random.value > 0.5f;

        if (esperandoIzquierda)
        {
            fondoBotonIzquierda.color = colorResaltado;
            fondoBotonDerecha.color = colorNormal;
            // Efecto de escala opcional para que llame más la atención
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

        // Si presionó el botón correcto
        if (esIzquierda == esperandoIzquierda)
        {
            toquesActuales++;

            // Apagar visualmente los botones mientras se mueve
            fondoBotonIzquierda.color = colorNormal;
            fondoBotonDerecha.color = colorNormal;

            MoverCollares();

            if (toquesActuales >= toquesParaCombinar)
            {
                TerminarJuego();
            }
            else
            {
                // Preparar el siguiente botón tras un pequeño delay
                Invoke(nameof(ElegirSiguienteBoton), 0.3f);
            }
        }
        else
        {
            // Feedback de error (opcional): Hacer que el botón equivocado parpadee en rojo
            StartCoroutine(FeedbackError(esIzquierda ? fondoBotonIzquierda : fondoBotonDerecha));
        }
    }

    void MoverCollares()
    {
        // Calculamos cuánto avanzar en cada toque
        float porcentaje = (float)toquesActuales / toquesParaCombinar;

        // Interpolamos las posiciones (Lerp)
        collarIzquierda.anchoredPosition = Vector2.Lerp(posOriginalIzq, posObjetivoIzq, porcentaje);
        collarDerecha.anchoredPosition = Vector2.Lerp(posOriginalDer, posObjetivoDer, porcentaje);
    }

    void TerminarJuego()
    {
        juegoTerminado = true;

        // Efecto: Ocultar mitades y mostrar el collar final
        collarIzquierda.gameObject.SetActive(false);
        collarDerecha.gameObject.SetActive(false);
        collarFinal.SetActive(true);

        // Aquí puedes hacer una pequeña animación de escala para el collar final
        StartCoroutine(AnimacionAparicionFinal());
    }
    IEnumerator AnimacionAparicionFinal()
    {
        // Guardamos la escala original que tiene en el Inspector
        Vector3 escalaOriginal = collarFinal.transform.localScale;

        collarFinal.transform.localScale = Vector3.zero;
        float t = 0;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            // Crece hasta un 20% más de su tamaño original
            collarFinal.transform.localScale = Vector3.Lerp(Vector3.zero, escalaOriginal * 1.2f, t / 0.3f);
            yield return null;
        }

        // Vuelve a su tamaño original exacto
        collarFinal.transform.localScale = escalaOriginal;

        // Aquí puedes activar tu panel de victoria después de un delay
        // Invoke(nameof(MostrarPanelVictoria), 1f); 
    }

    IEnumerator FeedbackError(Image boton)
    {
        boton.color = Color.red;
        yield return new WaitForSeconds(0.2f);
        ElegirSiguienteBoton(); // Vuelve a mostrar el botón correcto
    }
}