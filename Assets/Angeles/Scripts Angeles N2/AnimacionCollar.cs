using System.Collections;
using UnityEngine;

/// <summary>
/// Va en cada collar (junto a CollarClickable).
/// - Saltar(): collar correcto -> da un saltito y queda más grande.
/// - Sacudir(): collar incorrecto -> se sacude de lado a lado.
/// - ResetearVisual(): vuelve al tamaño y posición originales.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class AnimacionCollar : MonoBehaviour
{
    [Header("Seleccionado (correcto)")]
    [SerializeField] private float escalaSeleccionado = 1.25f;
    [SerializeField] private float alturaSalto = 25f;
    [SerializeField] private float duracionSalto = 0.3f;

    [Header("Incorrecto")]
    [SerializeField] private float intensidadSacudida = 15f;
    [SerializeField] private float duracionSacudida = 0.45f;

    private RectTransform rt;
    private Vector3 escalaOriginal;
    private Vector2 posOriginal;
    private bool iniciado;
    private Coroutine rutina;

    // Se guarda el estado original la primera vez que se necesita
    private void Iniciar()
    {
        if (iniciado) return;
        rt = GetComponent<RectTransform>();
        escalaOriginal = rt.localScale;
        posOriginal = rt.anchoredPosition;
        iniciado = true;
    }

    public void Saltar()
    {
        Iniciar();
        DetenerRutina();
        rutina = StartCoroutine(AnimarSalto());
    }

    public void Sacudir()
    {
        Iniciar();
        DetenerRutina();
        rutina = StartCoroutine(AnimarSacudida());
    }

    public void ResetearVisual()
    {
        Iniciar();
        DetenerRutina();
        rt.localScale = escalaOriginal;
        rt.anchoredPosition = posOriginal;
    }

    private void DetenerRutina()
    {
        if (rutina != null)
        {
            StopCoroutine(rutina);
            rutina = null;
        }
    }

    private IEnumerator AnimarSalto()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Vector3 escalaFinal = escalaOriginal * escalaSeleccionado;
        float t = 0f;

        while (t < 1f)
        {
            t += global::Santiago.Pausa.PausaGlobal.DeltaTime / duracionSalto;
            float k = Mathf.Clamp01(t);

            // sube y baja (arco) mientras crece
            float salto = Mathf.Sin(k * Mathf.PI) * alturaSalto;
            rt.anchoredPosition = posOriginal + new Vector2(0f, salto);
            rt.localScale = Vector3.Lerp(escalaOriginal, escalaFinal, Mathf.SmoothStep(0f, 1f, k));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        rt.anchoredPosition = posOriginal;
        rt.localScale = escalaFinal; // se queda grande mientras esté seleccionado
        rutina = null;
    }

    private IEnumerator AnimarSacudida()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;

        while (t < 1f)
        {
            t += global::Santiago.Pausa.PausaGlobal.DeltaTime / duracionSacudida;
            float k = Mathf.Clamp01(t);

            // oscila de lado a lado y se va apagando
            float x = Mathf.Sin(k * Mathf.PI * 8f) * intensidadSacudida * (1f - k);
            rt.anchoredPosition = posOriginal + new Vector2(x, 0f);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        rt.anchoredPosition = posOriginal;
        rutina = null;
    }
}