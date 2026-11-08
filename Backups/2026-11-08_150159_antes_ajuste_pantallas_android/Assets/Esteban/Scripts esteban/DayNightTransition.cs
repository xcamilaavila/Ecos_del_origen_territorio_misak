using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Pasa el escenario de día a noche (y de vuelta) haciendo aparecer o desaparecer el fondo de noche
// encima del fondo de día. Valor 0 = día, 1 = noche.
// Funciona con fondo en SpriteRenderer (mundo 2D) o con Image (fondo dentro de un Canvas).
public class DayNightTransition : MonoBehaviour
{
    [Header("Fondo de noche (asigna uno de los dos)")]
    [SerializeField] private SpriteRenderer fondoNocheSprite;
    [SerializeField] private Image fondoNocheUI;

    [Header("Transición")]
    [SerializeField] private float duracion = 3f;
    [SerializeField] private AnimationCurve curva = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Oscurecer otros elementos (opcional, solo sprites)")]
    [SerializeField] private SpriteRenderer[] elementosATintar;
    [SerializeField] private Color colorNoche = new Color(0.55f, 0.6f, 0.85f, 1f);

    public float ValorActual { get; private set; }

    private Color[] coloresDia;

    private void Awake()
    {
        coloresDia = new Color[elementosATintar.Length];
        for (int i = 0; i < elementosATintar.Length; i++)
        {
            if (elementosATintar[i] != null) coloresDia[i] = elementosATintar[i].color;
        }
    }

    public void PonerDia() => Aplicar(0f);
    public void PonerNoche() => Aplicar(1f);

    // Para cambios graduales controlados desde otro script (por ejemplo, el amanecer con la luna).
    public void PonerValor(float valor) => Aplicar(Mathf.Clamp01(valor));

    // Día > noche
    public IEnumerator Transicionar()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Animar(ValorActual, 1f, duracion));
    }

    // Noche > día (parte desde donde esté el cielo en ese momento)
    public IEnumerator TransicionarADia(float segundos = -1f)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Animar(ValorActual, 0f, segundos > 0f ? segundos : duracion));
    }

    private IEnumerator Animar(float desde, float hasta, float segundos)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;
        while (t < segundos)
        {
            t += Time.deltaTime;
            float p = curva.Evaluate(Mathf.Clamp01(t / segundos));
            Aplicar(Mathf.Lerp(desde, hasta, p));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        Aplicar(hasta);
    }

    private void Aplicar(float valor)
    {
        ValorActual = valor;

        if (fondoNocheSprite != null)
        {
            Color c = fondoNocheSprite.color;
            c.a = valor;
            fondoNocheSprite.color = c;
        }

        if (fondoNocheUI != null)
        {
            Color c = fondoNocheUI.color;
            c.a = valor;
            fondoNocheUI.color = c;
        }

        if (coloresDia == null) return;
        for (int i = 0; i < elementosATintar.Length; i++)
        {
            if (elementosATintar[i] == null) continue;
            Color objetivo = coloresDia[i] * colorNoche;
            objetivo.a = coloresDia[i].a;
            elementosATintar[i].color = Color.Lerp(coloresDia[i], objetivo, valor);
        }
    }
}
