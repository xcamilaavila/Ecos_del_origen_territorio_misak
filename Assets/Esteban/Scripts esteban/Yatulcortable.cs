using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Va en cada Planta (el objeto con la Image de la planta).
// Cada planta debe tener una LineaCorte como hija. El CorteManager decide al azar
// cuáles hay que cortar y les va mostrando la línea durante el juego.
// Solo se puede cortar bien una planta que tenga la línea visible (Marcado).
// Al cortarla, la parte de arriba se cae girando y se desvanece.
[RequireComponent(typeof(Image))]
public class YatulCortable : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("Se busca solo en los padres (el objeto 'cultivo').")]
    [SerializeField] private CorteManager corteManager;
    [Tooltip("Se busca sola entre los hijos.")]
    [SerializeField] private LineaCorte lineaCorte;

    [Header("Después del corte")]
    [Tooltip("Opcional: imagen del tallito que queda en la tierra. Si está vacío, la planta desaparece.")]
    [SerializeField] private Sprite imagenCortada;
    [SerializeField] private float duracionCaida = 0.8f;
    [SerializeField] private float distanciaCaida = 60f;

    // Puede ser elegida como objetivo (tiene línea)
    public bool PuedeSerObjetivo => lineaCorte != null;
    // Ya se le mostró la línea y se puede cortar
    public bool Marcado { get; private set; }
    public bool Cortado { get; private set; }

    private Image imagen;
    private RectTransform rect;
    private Coroutine sacudida;
    private Sprite spriteOriginal;
    private Color colorOriginal;
    private Quaternion rotacionOriginal;
    private bool imagenHabilitadaOriginal, raycastOriginal, inicializado;
    private GameObject piezaCortada;

    private void Awake() => Inicializar();

    private void Inicializar()
    {
        if (inicializado) return;
        imagen = GetComponent<Image>();
        rect = GetComponent<RectTransform>();
        spriteOriginal = imagen.sprite;
        colorOriginal = imagen.color;
        imagenHabilitadaOriginal = imagen.enabled;
        raycastOriginal = imagen.raycastTarget;
        rotacionOriginal = rect.localRotation;
        if (corteManager == null) corteManager = GetComponentInParent<CorteManager>();
        if (lineaCorte == null) lineaCorte = GetComponentInChildren<LineaCorte>(true);
        inicializado = true;
    }

    public void Reiniciar()
    {
        Inicializar();
        StopAllCoroutines();
        sacudida = null;
        if (piezaCortada != null) Destroy(piezaCortada);
        piezaCortada = null;
        Cortado = false;
        Marcado = false;
        if (lineaCorte != null) lineaCorte.Ocultar();
        imagen.sprite = spriteOriginal;
        imagen.color = colorOriginal;
        imagen.enabled = imagenHabilitadaOriginal;
        imagen.raycastTarget = raycastOriginal;
        rect.localRotation = rotacionOriginal;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (corteManager != null) corteManager.IntentarCortar(this);
    }

    // La llama el CorteManager cuando le toca a esta planta
    public void Marcar()
    {
        if (Cortado || Marcado || lineaCorte == null) return;
        Marcado = true;
        lineaCorte.Mostrar();
    }

    public void Cortar()
    {
        if (Cortado) return;
        Cortado = true;
        Marcado = false;

        if (lineaCorte != null) lineaCorte.Ocultar();

        // Copia de la planta que se cae
        GameObject pieza = new GameObject("PiezaCortada", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        piezaCortada = pieza;
        RectTransform r = pieza.GetComponent<RectTransform>();
        r.SetParent(rect.parent, false);
        r.anchorMin = rect.anchorMin;
        r.anchorMax = rect.anchorMax;
        r.pivot = rect.pivot;
        r.anchoredPosition = rect.anchoredPosition;
        r.sizeDelta = rect.sizeDelta;
        r.localScale = rect.localScale;
        r.localRotation = rect.localRotation;
        r.SetSiblingIndex(rect.GetSiblingIndex() + 1);

        Image img = pieza.GetComponent<Image>();
        img.sprite = imagen.sprite;
        img.preserveAspect = imagen.preserveAspect;
        img.color = imagen.color;
        img.raycastTarget = false;

        // La planta original queda como tallito o desaparece
        if (imagenCortada != null) imagen.sprite = imagenCortada;
        else imagen.enabled = false;
        imagen.raycastTarget = false;

        StartCoroutine(Caer(r, img));
    }

    // Planta que no se debía cortar: se sacude como diciendo "esa no"
    public void Rechazar()
    {
        if (sacudida != null) StopCoroutine(sacudida);
        sacudida = StartCoroutine(Sacudir());
    }

    private IEnumerator Caer(RectTransform pieza, Image img)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Vector2 inicio = pieza.anchoredPosition;
        float giro = Random.value < 0.5f ? -40f : 40f;
        Color colorInicial = img.color;

        float t = 0f;
        while (t < duracionCaida)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duracionCaida);
            float ease = p * p;

            pieza.anchoredPosition = inicio + new Vector2(giro * 0.5f * ease, -distanciaCaida * ease);
            pieza.localRotation = Quaternion.Euler(0f, 0f, giro * ease);

            Color c = colorInicial;
            c.a = colorInicial.a * (1f - Mathf.Clamp01((p - 0.4f) / 0.6f));
            img.color = c;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        Destroy(pieza.gameObject);
        piezaCortada = null;
    }

    private IEnumerator Sacudir()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        const float dur = 0.35f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float p = t / dur;
            float angulo = Mathf.Sin(p * Mathf.PI * 6f) * 8f * (1f - p);
            rect.localRotation = Quaternion.Euler(0f, 0f, angulo);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        rect.localRotation = Quaternion.identity;
        sacudida = null;
    }
}
