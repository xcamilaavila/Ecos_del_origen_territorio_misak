using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider2D))]
public class SegmentoCorte : MonoBehaviour
{
    [HideInInspector] public LineaSegmentos linea;
    [HideInInspector] public bool consumido = false;

    private SpriteRenderer[] renderers;
    private Collider2D col;

    void Awake()
    {
        // Guardamos TODOS los renderers (el propio y los de los hijos, como la flecha)
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        col = GetComponent<Collider2D>();
    }

    void Reset()
    {
        RestaurarVisual();
    }

    void OnValidate()
    {
        if (Application.isPlaying) return;

        consumido = false;
        if (renderers == null) renderers = GetComponentsInChildren<SpriteRenderer>(true);
        RestaurarVisual();
    }

    public void Desaparecer()
    {
        if (consumido) return;
        consumido = true;
        if (col) col.enabled = false;
        StartCoroutine(Fade());
    }

    public void Reaparecer()
    {
        StopAllCoroutines();
        consumido = false;
        RestaurarVisual();
    }

    void RestaurarVisual()
    {
        if (col) col.enabled = true;

        // Restauramos el alpha de todos los sprites (segmento + flecha)
        if (renderers != null)
        {
            foreach (var r in renderers)
            {
                if (r != null)
                {
                    Color c = r.color;
                    c.a = 1;
                    r.color = c;
                }
            }
        }
    }

    IEnumerator Fade()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (renderers == null || renderers.Length == 0) yield break;

        float t = 0;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            float alpha = 1f - (t / 0.25f);

            // Desvanecemos todos los sprites a la vez
            foreach (var r in renderers)
            {
                if (r != null)
                {
                    Color c = r.color;
                    c.a = alpha;
                    r.color = c;
                }
            }
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        // Aseguramos que queden totalmente transparentes
        foreach (var r in renderers)
        {
            if (r != null)
            {
                Color c = r.color;
                c.a = 0;
                r.color = c;
            }
        }
    }
}