using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Va en el objeto de la luna. Al empezar queda oculta y con Aparecer() crece con un pequeño rebote
// mientras se hace visible. Con CambiarAMenguante() pasa de luna llena a menguante.
// Funciona con SpriteRenderer o con Image (UI).
public class LunaAparicion : MonoBehaviour
{
    [SerializeField] private float duracion = 1.2f;

    [Header("Luna menguante")]
    [SerializeField] private Sprite spriteMenguante;
    [Tooltip("Segundos que tarda el cambio de llena a menguante.")]
    [SerializeField] private float duracionCambio = 1.6f;

    private SpriteRenderer spriteLuna;
    private Image imagenLuna;
    private Vector3 escalaFinal;
    private bool inicializado;

    private void Awake() => Inicializar();

    private void Inicializar()
    {
        if (inicializado) return;
        escalaFinal = transform.localScale;
        spriteLuna = GetComponent<SpriteRenderer>();
        imagenLuna = GetComponent<Image>();
        inicializado = true;
    }

    // Cambio suave: la luna se apaga, cambia a menguante y vuelve a brillar con un pequeño rebote.
    public IEnumerator CambiarAMenguante()
    {
        Inicializar();
        if (spriteMenguante == null)
        {
            Debug.LogWarning("[Luna] Falta asignar el sprite de luna menguante.");
            yield break;
        }

        float mitad = duracionCambio * 0.5f;

        // Se apaga
        float t = 0f;
        while (t < mitad)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / mitad);
            PonerAlfa(1f - p * 0.9f);
            transform.localScale = escalaFinal * (1f - 0.1f * p);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        PonerSprite(spriteMenguante);

        // Vuelve a brillar
        t = 0f;
        while (t < mitad)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / mitad);
            PonerAlfa(0.1f + 0.9f * p);
            transform.localScale = escalaFinal * Mathf.LerpUnclamped(0.9f, 1f, EaseOutBack(p));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        PonerAlfa(1f);
        transform.localScale = escalaFinal;
    }

    // Deja la luna en menguante al instante (al saltar la intro o al reintentar).
    public void PonerMenguanteYa()
    {
        Inicializar();
        if (spriteMenguante != null) PonerSprite(spriteMenguante);
    }

    private void PonerSprite(Sprite s)
    {
        if (spriteLuna != null) spriteLuna.sprite = s;
        if (imagenLuna != null)
        {
            imagenLuna.sprite = s;
            imagenLuna.preserveAspect = true;   // la menguante tiene otra proporción
        }
    }

    public void Ocultar()
    {
        Inicializar();
        transform.localScale = Vector3.zero;
        PonerAlfa(0f);
    }

    // Deja la luna visible al instante (se usa al saltar la intro).
    public void MostrarYa()
    {
        Inicializar();
        transform.localScale = escalaFinal;
        PonerAlfa(1f);
    }

    public IEnumerator Aparecer()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Inicializar();
        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duracion);
            transform.localScale = escalaFinal * EaseOutBack(p);
            PonerAlfa(p);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        transform.localScale = escalaFinal;
        PonerAlfa(1f);
    }

    private void PonerAlfa(float a)
    {
        if (spriteLuna != null)
        {
            Color c = spriteLuna.color;
            c.a = a;
            spriteLuna.color = c;
        }
        if (imagenLuna != null)
        {
            Color c = imagenLuna.color;
            c.a = a;
            imagenLuna.color = c;
        }
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
