using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SheepIntroController : MonoBehaviour
{
    [Header("INTERFAZ INTRO")]
    [SerializeField]
    private GameObject introGroup;

    [SerializeField]
    private TMP_Text dialogueText;


    [Header("BOTON SALTAR")]
    [SerializeField]
    private Button skipButton;

    [SerializeField]
    private SheepAudioManager audioManager;


    [Header("MANO")]
    [SerializeField]
    private GameObject handObject;

    [SerializeField]
    private RectTransform handRect;

    [SerializeField]
    private float handPulseAmount = 0.12f;

    [SerializeField]
    private float handPulseSpeed = 1.2f;


    [Header("MESA Y MOCHILA")]
    [SerializeField]
    private GameObject tableAndBag;


    [Header("DEMOSTRACION")]
    [SerializeField]
    private SheepController demoSheep;

    [SerializeField]
    private RectTransform demoTarget;

    [SerializeField]
    private float demoMoveDuration = 1.5f;

    [SerializeField]
    private float demoFadeDuration = 0.5f;


    [Header("DIALOGOS")]
    [SerializeField]
    private float secondsPerCharacter = 0.035f;

    [Tooltip(
        "Tiempo que el diálogo permanece " +
        "en pantalla después de escribirse."
    )]
    [SerializeField]
    private float dialogueHoldDuration = 2.5f;


    private Coroutine handPulseCoroutine;
    private Coroutine demoCoroutine;

    private bool introActive;
    private bool isTyping;

    // Se activa cuando el usuario quiere
    // completar inmediatamente el texto.
    private bool completeTypingRequested;

    // Se activa cuando el usuario quiere
    // pasar al siguiente diálogo / terminar intro.
    private bool advanceRequested;


    private const string Dialogue1 =
        "Selecciona las opis'a (ovejas) necesarias que están moviéndose por el escenario antes de que se acabe el tiempo";


    private const string Dialogue2 =
        "Después de seleccionar la opis'a (ovejas), lleva la oveja seleccionada a la bolsa, para subir el contador";


    // =====================================================
    // INTRODUCCION COMPLETA
    // =====================================================

    public IEnumerator PlayIntro()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        introActive = true;

        completeTypingRequested = false;
        advanceRequested = false;


        if (introGroup != null)
            introGroup.SetActive(true);


        if (skipButton != null)
        {
            skipButton.gameObject.SetActive(true);
            skipButton.interactable = true;
        }


        if (tableAndBag != null)
            tableAndBag.SetActive(false);


        // =================================================
        // PRIMER DIALOGO
        // =================================================

        if (handObject != null)
            handObject.SetActive(true);


        if (handRect != null)
        {
            handPulseCoroutine =
                StartCoroutine(
                    PulseHand()
                );
        }


        dialogueText.text = "";

        advanceRequested = false;

        if (audioManager != null)
        {
            audioManager.PlayFirstInstructionVoice();
        }


        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            TypeText(
                Dialogue1
            )
        ));


        yield return global::Santiago.Pausa.PausaGlobal.Esperar(
            WaitForVoiceToFinish()
        );


        // El texto queda visible el tiempo configurado.
        // Si se pulsa Saltar otra vez,
        // esta espera termina inmediatamente.
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            WaitForAdvanceOrTimeout(
                dialogueHoldDuration
            )
        ));


        StopHandPulse();


        // =================================================
        // SEGUNDO DIALOGO
        // =================================================

        if (tableAndBag != null)
            tableAndBag.SetActive(true);


        dialogueText.text = "";

        advanceRequested = false;


        if (demoSheep != null &&
            demoTarget != null)
        {
            demoCoroutine =
                StartCoroutine(
                    DemoSheepMovement()
                );
        }


        if (audioManager != null)
        {
            audioManager.PlaySecondInstructionVoice();
        }


        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
            TypeText(
                Dialogue2
            )
        ));


        // Si la demostración de la oveja todavía
        // está ocurriendo, esperamos.
        // Pero otra pulsación de Saltar puede
        // terminar la introducción inmediatamente.
        while ((demoCoroutine != null ||
                (audioManager != null && audioManager.IsVoicePlaying)) &&
               !advanceRequested)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }


        if (advanceRequested)
        {
            if (audioManager != null)
            {
                audioManager.StopVoice();
            }

            StopDemoCoroutine();

            advanceRequested = false;
        }
        else
        {
            // El segundo texto queda visible
            // durante los segundos configurados.
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(
                WaitForAdvanceOrTimeout(
                    dialogueHoldDuration
                )
            ));
        }


        StopDemoCoroutine();


        // =================================================
        // FIN INTRO
        // =================================================

        introActive = false;


        if (skipButton != null)
        {
            skipButton.interactable = false;
            skipButton.gameObject.SetActive(false);
        }
    }


    // =====================================================
    // BOTON SALTAR
    // =====================================================

    public void OnSkipPressed()
    {
        if (!introActive)
            return;


        // Sonido de botón
        if (audioManager != null)
        {
            audioManager
                .PlaySkipButtonSound();
        }


        // ---------------------------------------------
        // SI EL TEXTO TODAVIA SE ESTA ESCRIBIENDO
        // ---------------------------------------------

        if (isTyping)
        {
            // Primera pulsación:
            // completar inmediatamente el texto.
            if (!completeTypingRequested)
            {
                completeTypingRequested = true;

                if (audioManager != null)
                {
                    audioManager.StopVoice();
                }
            }

            // Si pulsa dos veces muy rápido,
            // la segunda pulsación también
            // solicita avanzar.
            else
            {
                advanceRequested = true;
            }

            return;
        }


        // ---------------------------------------------
        // SI EL TEXTO YA ESTA COMPLETO
        // ---------------------------------------------

        // La pulsación significa:
        // pasar al siguiente diálogo,
        // o terminar la introducción.
        if (audioManager != null)
        {
            audioManager.StopVoice();
        }

        advanceRequested = true;
    }


    // =====================================================
    // ESPERA DESPUES DEL DIALOGO
    // =====================================================

    private IEnumerator WaitForAdvanceOrTimeout(
        float duration)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float elapsed = 0f;


        while (elapsed < duration &&
               !advanceRequested)
        {
            elapsed +=
                global::Santiago.Pausa.PausaGlobal.DeltaTime;


            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }


        // Consumimos la solicitud.
        advanceRequested = false;
    }


    private IEnumerator WaitForVoiceToFinish()
    {
        while (audioManager != null && audioManager.IsVoicePlaying)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }


    // =====================================================
    // OCULTAR INTRO
    // =====================================================

    public void HideIntro()
    {
        introActive = false;

        completeTypingRequested = false;
        advanceRequested = false;


        StopHandPulse();

        StopDemoCoroutine();

        if (audioManager != null)
        {
            audioManager.StopVoice();
        }


        if (introGroup != null)
            introGroup.SetActive(false);


        if (handObject != null)
            handObject.SetActive(false);


        if (skipButton != null)
        {
            skipButton.interactable = false;
            skipButton.gameObject.SetActive(false);
        }
    }


    // =====================================================
    // TEXTO PROGRESIVO
    // =====================================================

    private IEnumerator TypeText(
        string completeText)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        isTyping = true;

        completeTypingRequested = false;


        dialogueText.text =
            completeText;


        dialogueText
            .maxVisibleCharacters = 0;


        dialogueText
            .ForceMeshUpdate();


        int characters =
            dialogueText
            .textInfo
            .characterCount;


        for (int i = 0;
             i <= characters;
             i++)
        {
            // -----------------------------------------
            // SALTAR ESCRITURA
            // -----------------------------------------

            if (completeTypingRequested)
            {
                dialogueText
                    .maxVisibleCharacters =
                    int.MaxValue;

                break;
            }


            dialogueText
                .maxVisibleCharacters = i;


            // Esperar entre caracteres,
            // pero comprobar cada frame si
            // el usuario pulsó Saltar.
            float elapsed = 0f;


            while (elapsed <
                   secondsPerCharacter)
            {
                if (completeTypingRequested)
                {
                    dialogueText
                        .maxVisibleCharacters =
                        int.MaxValue;

                    isTyping = false;

                    completeTypingRequested =
                        false;

                    yield break;
                }


                elapsed +=
                    global::Santiago.Pausa.PausaGlobal.DeltaTime;


                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
        }


        dialogueText
            .maxVisibleCharacters =
            int.MaxValue;


        isTyping = false;

        completeTypingRequested =
            false;
    }


    // =====================================================
    // MANO
    // =====================================================

    private IEnumerator PulseHand()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Vector3 initialScale =
            handRect.localScale;


        while (true)
        {
            float wave =
                (
                    Mathf.Sin(
                        global::Santiago.Pausa.PausaGlobal.Tiempo *
                        handPulseSpeed *
                        Mathf.PI * 2f
                    )
                    + 1f
                )
                * 0.5f;


            float multiplier =
                Mathf.Lerp(
                    1f,
                    1f + handPulseAmount,
                    wave
                );


            handRect.localScale =
                initialScale *
                multiplier;


            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }


    private void StopHandPulse()
    {
        if (handPulseCoroutine != null)
        {
            StopCoroutine(
                handPulseCoroutine
            );

            handPulseCoroutine = null;
        }


        if (handObject != null)
            handObject.SetActive(false);
    }


    // =====================================================
    // DEMOSTRACION OVEJA
    // =====================================================

    private IEnumerator DemoSheepMovement()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        demoSheep.SetGameplayEnabled(
            false
        );


        demoSheep.SetIdleSprite();


        RectTransform sheepRect =
            demoSheep.RectTransform;


        Vector3 start =
            sheepRect.position;


        Vector3 end =
            demoTarget.position;


        float elapsed = 0f;


        while (elapsed <
               demoMoveDuration)
        {
            elapsed +=
                global::Santiago.Pausa.PausaGlobal.DeltaTime;


            float progress =
                Mathf.Clamp01(
                    elapsed /
                    demoMoveDuration
                );


            sheepRect.position =
                Vector3.Lerp(
                    start,
                    end,
                    progress
                );


            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }


        sheepRect.position = end;


        // -----------------------------------------
        // DESVANECER
        // -----------------------------------------

        elapsed = 0f;


        while (elapsed <
               demoFadeDuration)
        {
            elapsed +=
                global::Santiago.Pausa.PausaGlobal.DeltaTime;


            float progress =
                Mathf.Clamp01(
                    elapsed /
                    demoFadeDuration
                );


            demoSheep.SetAlpha(
                Mathf.Lerp(
                    1f,
                    0f,
                    progress
                )
            );


            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }


        demoSheep.SetAlpha(0f);


        demoCoroutine = null;
    }


    private void StopDemoCoroutine()
    {
        if (demoCoroutine != null)
        {
            StopCoroutine(
                demoCoroutine
            );

            demoCoroutine = null;


            // Si se salta la demostración,
            // ocultamos esa oveja hasta que
            // SheepGameManager reinicie las ovejas
            // detrás del PanelComienza.
            if (demoSheep != null)
            {
                demoSheep.SetAlpha(0f);
            }
        }
    }
}
