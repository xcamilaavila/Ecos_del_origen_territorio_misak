using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Tijeras del Nivel 1.
//  1. Mostrar(): aparecen con un rebote, pero todavía no se pueden tomar.
//     Habilitar(): cuando empieza el minijuego; desde ahí "laten" para invitar a tocarlas.
//  2. Al tocarlas: el jugador las toma y desde ahí siguen su dedo (o el mouse en el editor).
//  3. AnimarCorte(): cambian un momento a la imagen de tijeras cerradas (el "tijeretazo").
// Va en un objeto de UI con Image, dentro del Canvas.
[RequireComponent(typeof(Image))]
public class Tijeras : MonoBehaviour, IPointerClickHandler
{
    [Header("Imágenes")]
    [Tooltip("Tijeras abiertas. Si lo dejas vacío, usa la imagen que ya tiene el Image.")]
    [SerializeField] private Sprite imagenAbierta;
    [Tooltip("Tijeras cerradas, se muestra al cortar.")]
    [SerializeField] private Sprite imagenCerrada;

    [Header("Aparición")]
    [SerializeField] private float duracionAparicion = 0.5f;

    [Header("Latido (invitación a tocar)")]
    [SerializeField] private float escalaLatido = 1.15f;
    [SerializeField] private float duracionLatido = 0.8f;
    [SerializeField] private float pausaEntreLatidos = 0.3f;

    [Header("Seguir el dedo")]
    [Tooltip("Qué tan separadas quedan las tijeras del dedo, para que el dedo no las tape.")]
    [SerializeField] private Vector2 desplazamiento = new Vector2(40f, 40f);
    [Tooltip("Más alto = siguen el dedo más pegado.")]
    [SerializeField] private float suavizado = 25f;

    [Header("Corte")]
    [SerializeField] private float duracionCorte = 0.18f;

    [Header("Al tocarlas")]
    public UnityEvent alSerTomadas;
    public event Action OnTomadas;

    public bool Disponibles { get; private set; }
    public bool Tomadas { get; private set; }
    public bool Visibles => gameObject.activeSelf;

    private Image imagen;
    private RectTransform rect;
    private Canvas canvas;
    private Vector3 escalaNormal;
    private Vector2 posicionInicial;
    private Quaternion rotacionInicial;
    private int indiceHermanoInicial;
    private Coroutine rutina;
    private Coroutine rutinaCorte;
    private bool inicializado;
    private bool mostrando;
    private bool habilitadas;

    private void Awake()
    {
        Inicializar();
        // Empiezan ocultas hasta que alguien llame a Mostrar()
        if (!mostrando) gameObject.SetActive(false);
    }

    private void Inicializar()
    {
        if (inicializado) return;
        imagen = GetComponent<Image>();
        rect = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        escalaNormal = transform.localScale;
        posicionInicial = rect.anchoredPosition;
        rotacionInicial = rect.localRotation;
        indiceHermanoInicial = transform.GetSiblingIndex();
        if (imagenAbierta == null) imagenAbierta = imagen.sprite;
        inicializado = true;
    }

    public void Mostrar()
    {
        Inicializar();
        StopAllCoroutines();
        rutina = rutinaCorte = null;
        mostrando = true;
        Tomadas = false;
        Disponibles = false;
        habilitadas = false;
        rect.anchoredPosition = posicionInicial;
        rect.localRotation = rotacionInicial;
        transform.localScale = escalaNormal;
        transform.SetSiblingIndex(indiceHermanoInicial);
        gameObject.SetActive(true);
        imagen.sprite = imagenAbierta;
        imagen.raycastTarget = true;

        if (rutina != null) StopCoroutine(rutina);
        rutina = StartCoroutine(RutinaMostrar());
    }

    public void Ocultar()
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        mostrando = false;
        Disponibles = false;
        habilitadas = false;
        gameObject.SetActive(false);
    }

    // Desde aquí el jugador ya puede tomarlas (se llama al empezar el minijuego)
    public void Habilitar()
    {
        habilitadas = true;
    }

    // Para usar desde otra corrutina: yield return tijeras.EsperarAQueLasTomen();
    public IEnumerator EsperarAQueLasTomen()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        while (!Tomadas) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!habilitadas || !Disponibles || Tomadas) return;

        Tomadas = true;
        Disponibles = false;

        // Ya no deben bloquear los toques: el jugador ahora toca las plantas
        imagen.raycastTarget = false;
        // Que se dibujen encima de todo lo demás
        transform.SetAsLastSibling();

        if (rutina != null) StopCoroutine(rutina);
        rutina = StartCoroutine(RutinaToque());

        alSerTomadas?.Invoke();
        OnTomadas?.Invoke();
    }

    // La llama el CorteManager cada vez que el jugador toca una planta.
    public void AnimarCorte()
    {
        if (!Tomadas) return;
        if (rutinaCorte != null) StopCoroutine(rutinaCorte);
        rutinaCorte = StartCoroutine(RutinaCorte());
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!Tomadas || canvas == null) return;

        RectTransform padre = rect.parent as RectTransform;
        Canvas raiz = canvas.rootCanvas;
        Camera cam = raiz.renderMode == RenderMode.ScreenSpaceOverlay ? null : raiz.worldCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(padre, PosicionPuntero(), cam, out Vector2 local))
        {
            Vector3 destino = local + desplazamiento;
            float f = 1f - Mathf.Exp(-suavizado * Time.deltaTime);
            rect.localPosition = Vector3.Lerp(rect.localPosition, destino, f);
        }
    }

    private static Vector2 PosicionPuntero()
    {
#if ENABLE_INPUT_SYSTEM
        return Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    private IEnumerator RutinaMostrar()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // 1. Aparecen creciendo desde 0 con un pequeño rebote
        float t = 0f;
        while (t < duracionAparicion)
        {
            t += Time.deltaTime;
            transform.localScale = escalaNormal * EaseOutBack(Mathf.Clamp01(t / duracionAparicion));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        transform.localScale = escalaNormal;
        Disponibles = true;

        // Quietas hasta que empiece el minijuego
        while (!habilitadas) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);

        // 2. Laten hasta que las toquen
        while (true)
        {
            float l = 0f;
            while (l < duracionLatido)
            {
                l += Time.deltaTime;
                float onda = Mathf.Sin(Mathf.PI * Mathf.Clamp01(l / duracionLatido));
                transform.localScale = escalaNormal * (1f + (escalaLatido - 1f) * onda);
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
            transform.localScale = escalaNormal;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(pausaEntreLatidos));
        }
    }

    // Pequeño "apretón" al tomarlas
    private IEnumerator RutinaToque()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        const float dur = 0.15f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float onda = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur));
            transform.localScale = escalaNormal * (1f - 0.12f * onda);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        transform.localScale = escalaNormal;
        rutina = null;
    }

    // Tijeretazo: se cierran, se aprietan un poco y vuelven a abrirse
    private IEnumerator RutinaCorte()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (imagenCerrada != null) imagen.sprite = imagenCerrada;

        float t = 0f;
        while (t < duracionCorte)
        {
            t += Time.deltaTime;
            float onda = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duracionCorte));
            transform.localScale = escalaNormal * (1f - 0.1f * onda);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        transform.localScale = escalaNormal;
        imagen.sprite = imagenAbierta;
        rutinaCorte = null;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
