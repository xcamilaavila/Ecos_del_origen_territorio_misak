using System.Collections;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SaltoOveja : MonoBehaviour
{
    [Header("Tiempos")]
    [Tooltip("Segundos de espera antes del primer salto. Usa valores distintos en cada oveja para que no salten a la vez")]
    public float retraso = 0.3f;
    [Tooltip("Lo que dura cada salto (subir y bajar)")]
    public float duracionSalto = 0.5f;
    [Tooltip("Pausa entre un salto y el siguiente")]
    public float pausaEntreSaltos = 1f;

    [Header("Salto")]
    [Tooltip("Altura del salto (en unidades locales del padre, prueba entre 15 y 40)")]
    public float alturaSalto = 25f;
    [Tooltip("Cantidad de saltos. 0 = salta de forma continua; 1 = un solo salto")]
    public int cantidadSaltos = 0;

    [Header("Efecto elástico (opcional)")]
    public bool estirarYAplastar = true;
    [Range(0f, 0.3f)]
    public float intensidadElastica = 0.12f;

    private RectTransform rect;
    private Vector2 posicionBase;
    private Vector3 escalaBase;
    private bool inicializado;

    private void Inicializar()
    {
        if (inicializado) return;
        rect = GetComponent<RectTransform>();
        posicionBase = rect.anchoredPosition;
        escalaBase = rect.localScale;
        inicializado = true;
    }

    // Se haga cuando el panel este activo
    private void OnEnable()
    {
        Inicializar();
        StopAllCoroutines();
        RestablecerPosicion();
        StartCoroutine(Animar());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (inicializado) RestablecerPosicion();
    }

    private void RestablecerPosicion()
    {
        rect.anchoredPosition = posicionBase;
        rect.localScale = escalaBase;
    }

    private IEnumerator Animar()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retraso));

        int saltosHechos = 0;
        while (cantidadSaltos == 0 || saltosHechos < cantidadSaltos)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(Saltar());
            saltosHechos++;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(pausaEntreSaltos));
        }
    }

    private IEnumerator Saltar()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duracionSalto;
            float p = Mathf.Clamp01(t);

            
            float altura = 4f * p * (1f - p);
            rect.anchoredPosition = posicionBase + new Vector2(0f, altura * alturaSalto);

            if (estirarYAplastar)
            {
       
                float estirar = altura * intensidadElastica;
                rect.localScale = new Vector3(
                    escalaBase.x * (1f - estirar * 0.5f),
                    escalaBase.y * (1f + estirar),
                    escalaBase.z);
            }

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        RestablecerPosicion();
    }
}