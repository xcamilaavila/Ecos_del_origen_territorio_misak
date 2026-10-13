using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider2D))]
public class SegmentoCorte : MonoBehaviour
{
    [HideInInspector] public LineaSegmentos linea;
    [HideInInspector] public bool consumido = false;

    private Vector3 escalaOriginal;
    private SpriteRenderer sr;

    void Awake()
    {
        // Guardamos la escala configurada en el Inspector ANTES de que nada la toque
        escalaOriginal = transform.localScale;
        sr = GetComponent<SpriteRenderer>();
        if (!sr) sr = GetComponentInChildren<SpriteRenderer>();
    }

    public void Desaparecer()
    {
        if (consumido) return;
        consumido = true;
        StartCoroutine(Fade());
    }

    public void Reaparecer()
    {
        StopAllCoroutines();
        consumido = false;
        gameObject.SetActive(true);
        transform.localScale = escalaOriginal;   // ← restaura la escala original

        if (sr)
        {
            Color c = sr.color;
            c.a = 1;
            sr.color = c;
        }
    }

    IEnumerator Fade()
    {
        Vector3 escalaInicial = escalaOriginal;   // ← usa la original, no la actual
        Color c = sr ? sr.color : Color.white;

        float t = 0;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            float k = t / 0.25f;
            transform.localScale = escalaInicial * (1 - k * 0.5f);
            if (sr) { c.a = 1 - k; sr.color = c; }
            yield return null;
        }
        gameObject.SetActive(false);
    }
}