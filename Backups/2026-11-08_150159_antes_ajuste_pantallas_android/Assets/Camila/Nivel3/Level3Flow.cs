using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Maneja el orden de las pantallas del Nivel 3 con una transicion suave (fundido):
///   Escena del Pawei -> Dato curioso -> Tercer trofeo -> Museo final
///
/// COMO USARLO:
/// 1. Ponlo en un objeto vacio que SIEMPRE este activo (por ejemplo "FlujoNivel3").
///    Este objeto NO va dentro de ninguna de las pantallas.
/// 2. Arrastra las 4 pantallas a sus campos. Al empezar, solo queda encendida "Escena Pawei".
/// 3. Conecta los eventos:
///    - EntregaPawei -> On Delivered      -> Level3Flow.ShowDatoCurioso
///    - DatoCuriosoDialogo -> On Finished -> Level3Flow.ShowTrofeo
///    - Boton "Continuar" del trofeo      -> Level3Flow.ShowMuseo
/// </summary>
public class Level3Flow : MonoBehaviour
{
    [Header("Pantallas (las 4 dentro del Canvas)")]
    public GameObject escenaPawei;
    public GameObject panelDatoCurioso;
    public GameObject panelTrofeo;
    public GameObject panelMuseo;

    [Header("Transicion")]
    public float fadeSeconds = 0.5f;         // duracion total del fundido

    [Header("Al terminar el nivel")]
    public string nextSceneName = "";        // escena que sigue (vacio = no pasa nada)

    private GameObject current;
    private bool busy;

    private void Awake()
    {
        GameObject[] all = { escenaPawei, panelDatoCurioso, panelTrofeo, panelMuseo };
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null) all[i].SetActive(all[i] == escenaPawei);
        }
        current = escenaPawei;
    }

    public void ShowDatoCurioso() { Go(panelDatoCurioso); }
    public void ShowTrofeo() { Go(panelTrofeo); }
    public void ShowMuseo() { Go(panelMuseo); }

    public void LoadNextScene()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogWarning("Level3Flow: falta escribir el nombre de la escena en 'Next Scene Name'.");
            return;
        }
        SceneManager.LoadScene(nextSceneName);
    }

    private void Go(GameObject next)
    {
        if (next == null)
        {
            Debug.LogWarning("Level3Flow: falta arrastrar una pantalla al flujo.");
            return;
        }
        if (next == current) return;
        StartCoroutine(Transition(next));
    }

    private IEnumerator Transition(GameObject next)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        while (busy) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        busy = true;

        float half = Mathf.Max(0.01f, fadeSeconds * 0.5f);

        // Sale la pantalla actual
        if (current != null)
        {
            CanvasGroup from = GetGroup(current);
            from.blocksRaycasts = false;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / half;
                from.alpha = 1f - Mathf.Clamp01(t);
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }

            current.SetActive(false);
            from.alpha = 1f;
            from.blocksRaycasts = true;
        }

        // Entra la nueva. Si ya tenia su propio CanvasGroup (como el panel de trofeos, que se anima solo),
        // no le tocamos la transparencia para no pelear con su animacion.
        bool selfFades = next.GetComponent<CanvasGroup>() != null;
        CanvasGroup to = GetGroup(next);

        if (!selfFades) to.alpha = 0f;
        next.SetActive(true);
        current = next;

        if (!selfFades)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / half;
                to.alpha = Mathf.Clamp01(t);
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
            to.alpha = 1f;
        }

        busy = false;
    }

    private static CanvasGroup GetGroup(GameObject go)
    {
        CanvasGroup g = go.GetComponent<CanvasGroup>();
        if (g == null) g = go.AddComponent<CanvasGroup>();
        return g;
    }
}
