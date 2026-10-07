using UnityEngine;

public class SheepAudioManager : MonoBehaviour
{
    [Header("AUDIO SOURCES")]
    [SerializeField]
    private AudioSource musicSource;

    [SerializeField]
    private AudioSource sfxSource;


    [Header("AUDIOS")]
    [SerializeField]
    private AudioClip backgroundMusic;

    [SerializeField]
    private AudioClip victorySound;

    [SerializeField]
    private AudioClip defeatSound;

    [SerializeField]
    private AudioClip retryButtonSound;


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
            musicSource.Stop();
    }


    public void PlayVictory()
    {
        PlaySFX(
            victorySound
        );
    }


    public void PlayDefeat()
    {
        PlaySFX(
            defeatSound
        );
    }


    public float PlayRetry()
    {
        PlaySFX(
            retryButtonSound
        );


        return retryButtonSound != null
            ? retryButtonSound.length
            : 0f;
    }


    private void PlaySFX(
        AudioClip clip)
    {
        if (sfxSource == null ||
            clip == null)
            return;


        sfxSource.PlayOneShot(
            clip
        );
    }
}
