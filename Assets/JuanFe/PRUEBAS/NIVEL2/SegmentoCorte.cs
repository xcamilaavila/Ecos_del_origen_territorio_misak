using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider2D))]
public class SegmentoCorte : MonoBehaviour
{
    [HideInInspector] public LineaSegmentos linea;
    [HideInInspector] public bool consumido = false;

    private SpriteRenderer sr;
    private Collider2D col;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (!sr) sr = GetComponentInChildren<SpriteRenderer>();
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

        if (sr)
        {
            Color c = sr.color;
            c.a = 1;
            sr.color = c;
        }
    }

    IEnumerator Fade()
    {
        if (!sr) yield break;

        Color c = sr.color;
        float t = 0;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            c.a = 1 - (t / 0.25f);
            sr.color = c;
            yield return null;
        }
        c.a = 0;
        sr.color = c;
    }
}