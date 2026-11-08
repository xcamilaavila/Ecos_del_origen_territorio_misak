using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hace que una imagen (el destello) gire despacio y "lata" (crece, se achica y cambia de brillo).
/// Ponlo en la imagen del destello que va DETRAS de la mochila.
/// </summary>
[RequireComponent(typeof(Image))]
public class GlowPulse : MonoBehaviour
{
    [Header("Giro")]
    public float rotateSpeed = 12f;      // grados por segundo (0 = no gira)

    [Header("Latido")]
    public float pulseSpeed = 2f;        // que tan rapido late
    public float scaleAmount = 0.06f;    // cuanto crece y se achica (0.06 = 6%)
    public float alphaMin = 0.6f;        // brillo minimo (0 a 1)
    public float alphaMax = 1f;          // brillo maximo (0 a 1)

    private Image img;
    private Vector3 baseScale;

    private void Awake()
    {
        img = GetComponent<Image>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        // Gira
        transform.Rotate(0f, 0f, -rotateSpeed * Time.deltaTime);

        // Late (t va de 0 a 1 y de vuelta)
        float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;

        transform.localScale = baseScale * (1f + (t - 0.5f) * 2f * scaleAmount);

        Color c = img.color;
        c.a = Mathf.Lerp(alphaMin, alphaMax, t);
        img.color = c;
    }
}