using UnityEngine;

public class PlantingAudioManager : MonoBehaviour
{
    [Header("AUDIO SOURCES")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;


    [Header("MUSICA")]
    [SerializeField] private AudioClip backgroundMusic;


    [Header("EFECTOS")]
    [SerializeField] private AudioClip plantSeedSound;
    [SerializeField] private AudioClip selectBagSound;
    [SerializeField] private AudioClip victorySound;
    [SerializeField] private AudioClip defeatSound;
    [SerializeField] private AudioClip vamosButtonSound;
    [SerializeField] private AudioClip retryButtonSound;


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


    public void StopSFX()
    {
        if (sfxSource != null)
        {
            sfxSource.Stop();
        }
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
