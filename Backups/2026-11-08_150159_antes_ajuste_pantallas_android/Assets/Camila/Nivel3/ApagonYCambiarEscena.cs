using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Espera unos segundos, hace un "apagon" (la pantalla se funde a negro) y carga otra escena.
///
/// COMO USARLO:
/// 1. Ponlo en cualquier objeto de tu escena (por ejemplo FlujoNivel3).
/// 2. En "Nombre Escena" escribe EXACTAMENTE el nombre de la escena: CInematica FInal
/// 3. En el objeto del museo (MuseoFinal), en "On Finished ()" pulsa "+", arrastra el objeto
///    donde pusiste este script y elige ApagonYCambiarEscena > Iniciar().
/// </summary>
public class ApagonYCambiarEscena : MonoBehaviour
{
    [Header("Escena que se abre")]
    public string nombreEscena = "CInematica FInal";

    [Header("Tiempos (segundos)")]
    public float esperaAntes = 3f;      // tiempo despues de que el guia termina
    public float duracionApagon = 1.2f; // lo que tarda en ponerse negra la pantalla

    private bool yaInicio;

    public void Iniciar()
    {
        if (yaInicio) return;
        yaInicio = true;
        StartCoroutine(Rutina());
    }

    private IEnumerator Rutina()
    {
        // espera
        float t = 0f;
        while (t < esperaAntes) { t += Time.unscaledDeltaTime; yield return null; }

        // crea una pantalla negra encima de todo
        GameObject go = new GameObject("Apagon");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        Image img = go.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = true;

        // fundido a negro
        t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duracionApagon);
            img.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t));
            yield return null;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(nombreEscena);
    }
}
