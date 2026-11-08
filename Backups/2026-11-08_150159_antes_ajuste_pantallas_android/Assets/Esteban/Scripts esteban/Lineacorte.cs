using System.Collections;
using UnityEngine;

// Línea blanca punteada que indica dónde cortar una planta.
// Va como hijo de la Planta, en un objeto con Image (la imagen de la línea punteada).
// Empieza invisible; con Mostrar() aparece y queda parpadeando suave.
public class LineaCorte : MonoBehaviour
{
    [SerializeField] private float duracionAparicion = 0.4f;
    [SerializeField] private float alfaMinimo = 0.35f;
    [SerializeField] private float velocidadParpadeo = 1.5f;

    private CanvasGroup grupo;
    private Coroutine rutina;

    public bool Visible { get; private set; }

    private void Awake()
    {
        grupo = GetComponent<CanvasGroup>();
        if (grupo == null) grupo = gameObject.AddComponent<CanvasGroup>();

        // La línea no debe bloquear los toques sobre la planta
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
        grupo.alpha = 0f;
    }

    public void Mostrar()
    {
        if (rutina != null) StopCoroutine(rutina);
        Visible = true;
        rutina = StartCoroutine(RutinaMostrar());
    }

    public void Ocultar()
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        Visible = false;
        if (grupo != null) grupo.alpha = 0f;
    }

    private IEnumerator RutinaMostrar()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;
        while (t < duracionAparicion)
        {
            t += Time.deltaTime;
            grupo.alpha = Mathf.Clamp01(t / duracionAparicion);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        float tiempo = 0f;
        while (true)
        {
            tiempo += Time.deltaTime * velocidadParpadeo;
            float onda = (Mathf.Cos(tiempo * Mathf.PI * 2f) + 1f) * 0.5f; // de 1 a 0 y vuelve
            grupo.alpha = Mathf.Lerp(alfaMinimo, 1f, onda);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }
}
