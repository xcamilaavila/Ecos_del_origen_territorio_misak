using System.Collections;
using UnityEngine;


public class MuseoAnimacion : MonoBehaviour
{
    [System.Serializable]
    public class Elemento
    {
        [Tooltip("Objeto de UI que se va a animar")]
        public RectTransform rect;
        [Tooltip("Segundos de espera (desde que se abre el panel) antes de empezar a aparecer")]
        public float retraso = 0f;
        [Tooltip("Segundos que tarda en aparecer por completo")]
        public float duracion = 0.8f;
        [Tooltip("Además de aparecer, crece con un pequeño rebote")]
        public bool crecer = false;

        [HideInInspector] public CanvasGroup grupo;
        [HideInInspector] public Vector3 escalaBase;
    }

    [Header("Elementos (orden de aparición por su retraso)")]
    public Elemento destello = new Elemento { retraso = 0f, duracion = 1.0f, crecer = true };
    public Elemento trofeo = new Elemento { retraso = 0.6f, duracion = 0.8f, crecer = true };
    public Elemento titulo = new Elemento { retraso = 1.4f, duracion = 0.8f, crecer = false };

    [Header("Giro del destello (solo este elemento)")]
    [Tooltip("Grados por segundo. Positivo = antihorario, negativo = horario")]
    public float velocidadGiro = -40f;

    private bool inicializado;
    private bool girando;
    private Quaternion rotacionBaseDestello;

    private void Inicializar()
    {
        if (inicializado) return;

        Preparar(destello);
        Preparar(trofeo);
        Preparar(titulo);

        if (destello.rect != null)
            rotacionBaseDestello = destello.rect.localRotation;

        inicializado = true;
    }

    private void Preparar(Elemento e)
    {
        if (e.rect == null) return;

        e.grupo = e.rect.GetComponent<CanvasGroup>();
        if (e.grupo == null) e.grupo = e.rect.gameObject.AddComponent<CanvasGroup>();

        e.escalaBase = e.rect.localScale;
    }

    // Se ejecuta cada vez que el panel del museo se activa
    private void OnEnable()
    {
        Inicializar();
        StopAllCoroutines();
        girando = false;

        // Estado inicial todo invisible 
        Ocultar(destello);
        Ocultar(trofeo);
        Ocultar(titulo);

        if (destello.rect != null)
            destello.rect.localRotation = rotacionBaseDestello;

        StartCoroutine(Aparecer(destello, empezarAGirar: true));
        StartCoroutine(Aparecer(trofeo, false));
        StartCoroutine(Aparecer(titulo, false));
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        girando = false;
    }

    private void Ocultar(Elemento e)
    {
        if (e.rect == null) return;
        e.grupo.alpha = 0f;
        if (e.crecer) e.rect.localScale = e.escalaBase * 0.5f;
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        // Gira solo el destello, sobre su propio eje (eje Z en UI)
        if (girando && destello.rect != null)
            destello.rect.Rotate(0f, 0f, velocidadGiro * Time.deltaTime, Space.Self);
    }

    private IEnumerator Aparecer(Elemento e, bool empezarAGirar)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (e.rect == null) yield break;

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(e.retraso));

        // El destello empieza a girar desde que comienza a aparecer
        if (empezarAGirar) girando = true;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, e.duracion);
            float p = Mathf.Clamp01(t);

            e.grupo.alpha = p;
            if (e.crecer)
                e.rect.localScale = Vector3.LerpUnclamped(e.escalaBase * 0.5f, e.escalaBase, EaseOutBack(p));

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        e.grupo.alpha = 1f;
        e.rect.localScale = e.escalaBase;
    }

    // Curva con un pequeño "rebote" al llegar a su tamaño final
    private float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}