using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems; // NUEVO: para detectar el clic en el pin

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class PinMapaAnimado : MonoBehaviour, IPointerClickHandler // NUEVO: IPointerClickHandler
{
    [Header("Aparición")]
    [Tooltip("Segundos de espera antes de empezar a aparecer")]
    public float retraso = 0.5f;
    [Tooltip("Segundos que tarda en aparecer por completo")]
    public float duracionAparicion = 0.8f;
    [Tooltip("Si está activo, además de aparecer crece desde 0")]
    public bool aparecerConEscala = true;

    [Header("Salto")]
    [Tooltip("Altura del salto en píxeles del Canvas")]
    public float alturaSalto = 25f;
    [Tooltip("Qué tan rápido salta (más alto = más rápido)")]
    public float velocidadSalto = 4f;

    // NUEVO: arrastra aquí el objeto Secuencia
    [Header("Clic en el pin")]
    [Tooltip("Objeto que tiene el script SecuenciaPaneles (el objeto Secuencia)")]
    public SecuenciaPaneles secuencia;

    private RectTransform rect;
    private CanvasGroup grupo;
    private Vector2 posicionBase;
    private Vector3 escalaBase;
    private bool inicializado;

    private void Inicializar()
    {
        if (inicializado) return;
        rect = GetComponent<RectTransform>();
        grupo = GetComponent<CanvasGroup>();
        posicionBase = rect.anchoredPosition;
        escalaBase = rect.localScale;
        inicializado = true;
    }

    // para que se active solo con el panel de mapa 
    private void OnEnable()
    {
        Inicializar();
        StopAllCoroutines();
        StartCoroutine(Animar());
    }

    private IEnumerator Animar()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;

        grupo.alpha = 0f;
        rect.anchoredPosition = posicionBase;
        if (aparecerConEscala) rect.localScale = Vector3.zero;

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retraso));

        // pa que salga de a pocos
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duracionAparicion;
            float p = Mathf.Clamp01(t);

            grupo.alpha = p;
            if (aparecerConEscala)
                rect.localScale = escalaBase * EaseOutBack(p);

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        grupo.alpha = 1f;
        rect.localScale = escalaBase;

        // pa que salte 
        float tiempo = 0f;
        while (true)
        {
            tiempo += Time.deltaTime * velocidadSalto;
            float salto = Mathf.Abs(Mathf.Sin(tiempo)) * alturaSalto;
            rect.anchoredPosition = posicionBase + new Vector2(0f, salto);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }

    // NUEVO: se ejecuta cuando el jugador hace clic en el pin
    public void OnPointerClick(PointerEventData eventData)
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (secuencia != null)
            secuencia.AvanzarDesdePin();
    }


    private float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}