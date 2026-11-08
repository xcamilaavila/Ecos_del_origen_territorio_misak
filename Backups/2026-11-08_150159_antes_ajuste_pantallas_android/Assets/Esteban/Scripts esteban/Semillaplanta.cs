using System.Collections;
using UnityEngine;

// Va en cada punto de siembra. Tiene la semilla y la planta como hijos.
// Al crecer, la semilla se encoge y la planta sube desde el suelo.
// IMPORTANTE: el pivote de la planta debe estar abajo, para que crezca desde la tierra.
public class SemillaPlanta : MonoBehaviour
{
    [SerializeField] private Transform semillaVisual;
    [SerializeField] private Transform plantaVisual;

    [Header("Crecimiento por escala")]
    [SerializeField] private float duracion = 1.2f;

    [Header("Crecimiento por Animator (opcional)")]
    [Tooltip("Si asignas un Animator, se usa el trigger en lugar del crecimiento por escala.")]
    [SerializeField] private Animator animadorPlanta;
    [SerializeField] private string triggerCrecer = "Crecer";

    public bool Crecida { get; private set; }

    private Vector3 escalaPlanta;
    private Vector3 escalaSemilla;

    private void Awake()
    {
        if (plantaVisual != null)
        {
            escalaPlanta = plantaVisual.localScale;
            if (animadorPlanta == null) plantaVisual.localScale = Vector3.zero;
            else plantaVisual.gameObject.SetActive(false);
        }
        if (semillaVisual != null) escalaSemilla = semillaVisual.localScale;
    }

    public IEnumerator Crecer()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (Crecida) yield break;

        // 1. La semilla se encoge y desaparece
        if (semillaVisual != null)
        {
            float ts = 0f;
            const float durSemilla = 0.25f;
            while (ts < durSemilla)
            {
                ts += Time.deltaTime;
                semillaVisual.localScale = Vector3.Lerp(escalaSemilla, Vector3.zero, ts / durSemilla);
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
            semillaVisual.gameObject.SetActive(false);
        }

        // 2. La planta crece
        if (plantaVisual != null)
        {
            if (animadorPlanta != null)
            {
                plantaVisual.gameObject.SetActive(true);
                animadorPlanta.SetTrigger(triggerCrecer);
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(duracion));
            }
            else
            {
                float t = 0f;
                while (t < duracion)
                {
                    t += Time.deltaTime;
                    float p = Mathf.Clamp01(t / duracion);
                    float x = escalaPlanta.x * EaseOutCubic(Mathf.Clamp01(p * 1.6f));
                    float y = escalaPlanta.y * EaseOutBack(p);
                    plantaVisual.localScale = new Vector3(x, y, escalaPlanta.z);
                    yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
                }
                plantaVisual.localScale = escalaPlanta;
            }
        }

        Crecida = true;
    }

    // Deja la planta ya crecida al instante (se usa al saltar la intro).
    public void CrecerYa()
    {
        if (semillaVisual != null) semillaVisual.gameObject.SetActive(false);
        if (plantaVisual != null)
        {
            plantaVisual.gameObject.SetActive(true);
            plantaVisual.localScale = escalaPlanta;
        }
        Crecida = true;
    }

    private static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
