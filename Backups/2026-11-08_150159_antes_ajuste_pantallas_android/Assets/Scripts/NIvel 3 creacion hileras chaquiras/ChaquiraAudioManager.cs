using UnityEngine;

public class ChaquiraAudioManager : MonoBehaviour
{
    [Header("AUDIO SOURCES")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [Tooltip("Canal exclusivo para las voces del guía.")]
    [SerializeField] private AudioSource voiceSource;


    [Header("AUDIOS")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip mashButtonSound;
    [SerializeField] private AudioClip victorySound;
    [SerializeField] private AudioClip defeatSound;
    [SerializeField] private AudioClip retryButtonSound;
    [SerializeField] private AudioClip skipButtonSound;
    [SerializeField] private AudioClip startPanelSound;

    [SerializeField] private AudioClip completionSparkleSound;
    [SerializeField] private AudioClip finalConfirmationSound;


    [Header("VOCES DEL GUÍA")]
    [SerializeField] private AudioClip firstInstructionVoice;
    [SerializeField] private AudioClip secondInstructionVoice;
    [SerializeField] private AudioClip victoryDialogueVoice;
    [SerializeField] private AudioClip blueToWhiteDialogueVoice;

    [Tooltip("Diálogo final. Puede quedar vacío hasta tener el audio.")]
    [SerializeField] private AudioClip finalDialogueVoice;

    [SerializeField] private AudioClip defeatDialogueVoice;


    private void Awake()
    {
        if (voiceSource != null)
        {
            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
        }
    }

    public void PlayMusic()
    {
        if (musicSource == null || backgroundMusic == null)
            return;

        musicSource.clip = backgroundMusic;
        musicSource.loop = true;
        musicSource.Play();
    }


    public void StopMusic()
    {
        if (musicSource != null)
            musicSource.Stop();
    }


    public void PlayMashButton()
    {
        PlaySFX(mashButtonSound);
    }

    public void PlayVictory()
    {
        PlaySFX(victorySound);
    }

    public void PlayDefeat()
    {
        PlaySFX(defeatSound);
    }

    public float PlayRetry()
    {
        PlaySFX(retryButtonSound);
        return retryButtonSound != null ? retryButtonSound.length : 0f;
    }

    private void PlaySFX(AudioClip clip)
    {
        if (sfxSource == null || clip == null)
            return;

        sfxSource.PlayOneShot(clip);
    }

    public void PlaySkipButton()
    {
        PlaySFX(skipButtonSound);
    }

    public void PlayStartPanelSound()
    {
        PlaySFX(startPanelSound);
    }

    public void PlayCompletionSparkle()
    {
        PlaySFX(completionSparkleSound);
    }

    public void PlayFinalConfirmation()
    {
        PlaySFX(finalConfirmationSound);
    }


    // =====================================================
    // VOCES DEL GUÍA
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

    public void PlayBlueToWhiteDialogueVoice()
    {
        PlayVoice(blueToWhiteDialogueVoice);
    }

    public void PlayFinalDialogueVoice()
    {
        PlayVoice(finalDialogueVoice);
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

        // El diálogo final puede permanecer sin clip hasta que el audio exista.
        if (voiceSource == null || clip == null)
            return;

        voiceSource.clip = clip;
        voiceSource.Play();
    }
}
