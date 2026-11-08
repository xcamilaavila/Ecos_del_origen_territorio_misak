using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controla lo que pasa DESPUES de ganar el nivel 2 (tejer la mochila):
/// 1) Se ve el banner "¡tapik kor!" unos segundos.
/// 2) Se esconde la mecanica y aparece la mochila brillante con los dialogos de los guias.
/// 3) Escena final: el jugador toca la mochila con aura.
/// 4) Panel del segundo trofeo y boton "Continuar a la siguiente seccion".
///
/// Pon este script en un objeto vacio que SIEMPRE este activo (por ejemplo "FlujoNivel2").
/// Todo lo que no uses todavia se puede dejar vacio.
/// </summary>
public class Level2Flow : MonoBehaviour
{
    [Header("Al ganar")]
    public GameObject winBanner;             // el banner "¡tapik kor!" (PanelGanar)
    public float bannerSeconds = 2f;         // cuanto tiempo se ve el banner
    [Tooltip("Todo lo de la mecanica que se esconde: manos, mesa, bolas, barras, botones, mochila...")]
    public GameObject[] hideOnWin;

    [Header("Parte 1: mochila brillante y dialogos")]
    public GameObject finalPanel;            // PanelFinal (mochila con brillo + caja de dialogo)
    public GuideDialogue finalDialogue;      // el script de dialogos de esta parte

    [Header("Parte 2: escena de la mochila con aura")]
    public GameObject mochilaScene;          // avatar + mochila con aura + guia con globo

    [Header("Parte 3: trofeo")]
    public GameObject trophyPanel;           // "¡SEGUNDO TROFEO DESBLOQUEADO!"
    [Tooltip("Escribe aqui el nombre EXACTO de la escena que sigue (la misma que aparece en el Project y en Build Profiles).")]
    public string nextSceneName;             // nombre exacto de la siguiente escena (opcional)

    // Conectalo en WeavingManager -> On Win ()
    public void OnGameWon()
    {
        StartCoroutine(WinSequence());
    }

    private IEnumerator WinSequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // Se deja ver el banner de victoria un momento
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(bannerSeconds));

        if (winBanner != null) winBanner.SetActive(false);

        if (hideOnWin != null)
        {
            foreach (GameObject go in hideOnWin)
                if (go != null) go.SetActive(false);
        }

        if (finalPanel != null) finalPanel.SetActive(true);
        if (finalDialogue != null) finalDialogue.Play();
    }

    // Conectalo en el dialogo final -> On Finished ()
    public void OnDialogueFinished()
    {
        if (finalPanel != null) finalPanel.SetActive(false);
        if (mochilaScene != null) mochilaScene.SetActive(true);
    }

    // Conectalo en el boton de la mochila con aura -> On Click ()
    public void OnMochilaPressed()
    {
        Debug.Log("Level2Flow: se toco la mochila.");

        if (trophyPanel == null)
        {
            Debug.LogWarning("Level2Flow: falta arrastrar PanelTrofeo al campo 'Trophy Panel' de FlujoNivel2.");
            return;
        }

        if (mochilaScene != null) mochilaScene.SetActive(false);
        trophyPanel.SetActive(true);
    }

    // Conectalo en el boton "Continuar a la siguiente seccion" -> On Click ()
    public void OnContinue()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogWarning("Nivel 2: escribe la escena de destino en 'Next Scene Name' del objeto FlujoNivel2.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError("Nivel 2: la escena '" + nextSceneName + "' no esta en la lista de Build Profiles " +
                           "o el nombre no es exacto (mayusculas, espacios y guiones cuentan).");
            return;
        }

        SceneManager.LoadScene(nextSceneName);
    }
}