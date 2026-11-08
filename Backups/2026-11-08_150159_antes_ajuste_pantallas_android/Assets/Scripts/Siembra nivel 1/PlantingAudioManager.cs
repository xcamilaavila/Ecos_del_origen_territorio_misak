using UnityEngine;

public class PlantingAudioManager : MonoBehaviour
{
    [Header("AUDIO SOURCES")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [Tooltip("Canal exclusivo para la voz del guía. Permite detener el diálogo sin cortar los efectos.")]
    [SerializeField] private AudioSource voiceSource;


    [Header("MUSICA")]
    [SerializeField] private AudioClip backgroundMusic;


    [Header("EFECTOS")]
    [SerializeField] private AudioClip plantSeedSound;
    [SerializeField] private AudioClip selectBagSound;
    [SerializeField] private AudioClip victorySound;
    [SerializeField] private AudioClip defeatSound;
    [SerializeField] private AudioClip vamosButtonSound;
    [SerializeField] private AudioClip retryButtonSound;
    [Tooltip("Sonido que se reproduce al aparecer el panel Comienza.")]
    [SerializeField] private AudioClip startPanelSound;


    [Header("VOZ DEL GUÍA")]
    [Tooltip("Victoria: 'Lo lograste... ahora sigue la cosecha'.")]
    [SerializeField] private AudioClip victoryFirstDialogueVoice;

    [Tooltip("Victoria: 'Vamos, pasemos a la siguiente mecánica'.")]
    [SerializeField] private AudioClip victorySecondDialogueVoice;

    [Tooltip("Derrota por sembrar una semilla en el lugar incorrecto.")]
    [SerializeField] private AudioClip wrongSeedDialogueVoice;

    [Tooltip("Derrota porque la luna llegó al final. Puede quedar vacío hasta tener el audio.")]
    [SerializeField] private AudioClip timeExpiredDialogueVoice;


    private void Awake()
    {
        if (musicSource != null)
        {
            musicSource.playOnAwake = false;
            musicSource.loop = true;
        }

        if (sfxSource != null)
        {
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
        }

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
        if (musicSource == null || backgroundMusic == null)
            return;


        musicSource.clip = backgroundMusic;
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
    // EFECTOS
    // =====================================================

    public void PlayPlantSound()
    {
        PlaySFX(plantSeedSound);
    }


    public void PlayBagSelectSound()
    {
        PlaySFX(selectBagSound);
    }


    public void PlayVictorySound()
    {
        PlaySFX(victorySound);
    }


    public void PlayDefeatSound()
    {
        PlaySFX(defeatSound);
    }


    public void PlayStartPanelSound()
    {
        PlaySFX(startPanelSound);
    }


    public void StopSFX()
    {
        if (sfxSource != null)
        {
            sfxSource.Stop();
        }
    }


    // =====================================================
    // VOZ DEL GUÍA
    // =====================================================

    public bool IsVoicePlaying =>
        voiceSource != null && voiceSource.isPlaying;


    public void PlayVictoryFirstDialogueVoice()
    {
        PlayVoice(victoryFirstDialogueVoice);
    }


    public void PlayVictorySecondDialogueVoice()
    {
        PlayVoice(victorySecondDialogueVoice);
    }


    public void PlayDefeatDialogueVoice(DefeatReason reason)
    {
        AudioClip clip = reason == DefeatReason.WrongSeed
            ? wrongSeedDialogueVoice
            : timeExpiredDialogueVoice;

        PlayVoice(clip);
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

        // Los campos de voz son opcionales. Si todavía no existe un clip,
        // el diálogo escrito continúa normalmente y no se genera ningún error.
        if (voiceSource == null || clip == null)
            return;

        voiceSource.clip = clip;
        voiceSource.Play();
    }


    private void PlaySFX(AudioClip clip)
    {
        if (sfxSource == null || clip == null)
            return;


        sfxSource.PlayOneShot(clip);
    }

    public float PlayVamosButtonSound()
    {
        PlaySFX(vamosButtonSound);

        return vamosButtonSound != null
            ? vamosButtonSound.length
            : 0f;
    }

    public float PlayRetryButtonSound()
    {
        PlaySFX(retryButtonSound);

        return retryButtonSound != null
            ? retryButtonSound.length
            : 0f;
    }
}
