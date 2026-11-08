using System.Collections;
using UnityEngine;

public class SheepAudioManager : MonoBehaviour
{
    [Header("AUDIO SOURCES")]
    [SerializeField]
    private AudioSource musicSource;

    [SerializeField]
    private AudioSource sfxSource;

    [SerializeField]
    private AudioSource sheepSource;

    [Tooltip("Canal exclusivo para las voces de la guía.")]
    [SerializeField]
    private AudioSource voiceSource;


    [Header("MUSICA")]
    [SerializeField]
    private AudioClip backgroundMusic;


    [Header("EFECTOS")]
    [SerializeField]
    private AudioClip victorySound;

    [SerializeField]
    private AudioClip defeatSound;

    [SerializeField]
    private AudioClip retryButtonSound;

    [SerializeField]
    private AudioClip bagStoreSound;

    [SerializeField]
    private AudioClip skipButtonSound;

    [Tooltip("Sonido que se reproduce al aparecer el panel Comienza.")]
    [SerializeField]
    private AudioClip startPanelSound;


    [Header("VOCES DE LA GUÍA")]
    [SerializeField]
    private AudioClip firstInstructionVoice;

    [SerializeField]
    private AudioClip secondInstructionVoice;

    [SerializeField]
    private AudioClip victoryDialogueVoice;

    [SerializeField]
    private AudioClip defeatDialogueVoice;


    [Header("SONIDOS DE OVEJAS")]
    [SerializeField]
    private AudioClip sheepSound1;

    [SerializeField]
    private AudioClip sheepSound2;

    [Tooltip("Tiempo mínimo entre sonidos de ovejas")]
    [SerializeField]
    private float minimumSheepDelay = 1f;

    [Tooltip("Tiempo máximo entre sonidos de ovejas")]
    [SerializeField]
    private float maximumSheepDelay = 2f;


    private Coroutine sheepSoundsCoroutine;


    private void Awake()
    {
        if (voiceSource != null)
        {
            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
        }
    }


    // =====================================================
    // MUSICA
    // =====================================================

    public void PlayMusic()
    {
        if (musicSource == null ||
            backgroundMusic == null)
            return;


        musicSource.clip =
            backgroundMusic;

        musicSource.loop = true;

        musicSource.Play();
    }


    public void StopMusic()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
        }
    }


    // =====================================================
    // EFECTOS GENERALES
    // =====================================================

    public void PlayVictory()
    {
        PlaySFX(victorySound);
    }


    public void PlayDefeat()
    {
        PlaySFX(defeatSound);
    }


    public void PlayBagStoreSound()
    {
        PlaySFX(bagStoreSound);
    }

    public void PlaySkipButtonSound()
    {
        PlaySFX(skipButtonSound);
    }

    public void PlayStartPanelSound()
    {
        PlaySFX(startPanelSound);
    }

    public float PlayRetry()
    {
        PlaySFX(retryButtonSound);
        return retryButtonSound != null ? retryButtonSound.length : 0f;
    }


    private void PlaySFX(
        AudioClip clip)
    {
        if (sfxSource == null || clip == null)
            return;

        sfxSource.PlayOneShot(clip);
    }


    // =====================================================
    // VOCES DE LA GUÍA
    // =====================================================

    public bool IsVoicePlaying =>
        voiceSource != null && voiceSource.isPlaying;


    public void PlayFirstInstructionVoice()
    {
        PlayVoice(firstInstructionVoice);
    }


    public void PlaySecondInstructionVoice()
    {
        PlayVoice(secondInstructionVoice);
    }


    public void PlayVictoryDialogueVoice()
    {
        PlayVoice(victoryDialogueVoice);
    }


    public void PlayDefeatDialogueVoice()
    {
        PlayVoice(defeatDialogueVoice);
    }


    public void StopVoice()
    {
        if (voiceSource == null)
            return;

        voiceSource.Stop();
        voiceSource.clip = null;
    }


    private void PlayVoice(AudioClip clip)
    {
        StopVoice();

        if (voiceSource == null || clip == null)
            return;

        voiceSource.clip = clip;
        voiceSource.Play();
    }


    // =====================================================
    // SONIDOS ALEATORIOS DE OVEJAS
    // =====================================================

    public void StartSheepSounds()
    {
        StopSheepSounds();
        sheepSoundsCoroutine = StartCoroutine(SheepSoundsRoutine());
    }


    public void StopSheepSounds()
    {
        if (sheepSoundsCoroutine != null)
        {
            StopCoroutine(sheepSoundsCoroutine);

            sheepSoundsCoroutine = null;
        }

        if (sheepSource != null)
        {
            sheepSource.Stop();
        }
    }


    private IEnumerator SheepSoundsRoutine()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        while (true)
        {
            // Esperar un tiempo aleatorio antes del siguiente sonido.
            float delay = Random.Range(minimumSheepDelay, maximumSheepDelay);

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(delay));

            AudioClip selectedClip = Random.value < 0.5f ? sheepSound1 : sheepSound2;

            if (selectedClip == null ||
                sheepSource == null)
            {
                continue;
            }

            sheepSource.clip = selectedClip;

            sheepSource.Play();

            // Esperar a que termine el sonido antes de iniciar la próxima pausa.
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(selectedClip.length));
        }
    }
}
