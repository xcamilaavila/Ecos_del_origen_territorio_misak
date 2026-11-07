using UnityEngine;

/// <summary>
/// Hace que un dialogo del guia (GuideDialogue) dure lo que dura el audio de cada linea,
/// sin tener que tocar el script del dialogo.
///
/// COMO USARLO:
/// 1. Ponlo en el MISMO objeto que tiene el GuideDialogue (por ejemplo GuiaManager o DialogoFinalManager).
/// 2. Arrastra ese GuideDialogue a "Dialogo" (se llena solo si esta en el mismo objeto) y VozGuia a "Voz".
/// 3. Listo: cada vez que arranca una voz, el tiempo de lectura ("Read Time") del dialogo se ajusta
///    para que el globo espere a que termine el audio y haga una pausa corta antes de pasar al siguiente.
/// </summary>
public class DialogoSigueLaVoz : MonoBehaviour
{
    public GuideDialogue dialogo;
    public VozGuia voz;

    [Header("Tiempos")]
    public float pauseAfterVoice = 0.7f;     // pausa despues de que termina el audio
    public float minReadTime = 1f;           // nunca menos que esto

    private int lastPlayCount;
    private float originalReadTime;

    private void Awake()
    {
        if (dialogo == null) dialogo = GetComponent<GuideDialogue>();
        if (dialogo != null) originalReadTime = dialogo.readTime;
    }

    private void OnEnable()
    {
        if (voz != null) lastPlayCount = voz.PlayCount;
    }

    private void LateUpdate()
    {
        if (dialogo == null || voz == null) return;
        if (voz.PlayCount == lastPlayCount) return;
        lastPlayCount = voz.PlayCount;

        // Solo si este dialogo esta en pantalla ahora mismo
        if (dialogo.dialogueText == null || !dialogo.dialogueText.gameObject.activeInHierarchy) return;

        // Lo que tarda en escribirse la linea (para no contarlo dos veces)
        float typing = 0f;
        if (dialogo.typewriter && dialogo.charsPerSecond > 0f)
            typing = dialogo.dialogueText.text.Length / dialogo.charsPerSecond;

        dialogo.readTime = Mathf.Max(minReadTime, voz.CurrentLength - typing + pauseAfterVoice);
    }
}
