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


    public void PlayBagStoreSound()
    {
        PlaySFX(
            bagStoreSound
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


    // =====================================================
    // SONIDOS ALEATORIOS DE OVEJAS
    // =====================================================

    public void StartSheepSounds()
    {
        StopSheepSounds();


        sheepSoundsCoroutine =
            StartCoroutine(
                SheepSoundsRoutine()
            );
    }


    public void StopSheepSounds()
    {
        if (sheepSoundsCoroutine != null)
        {
            StopCoroutine(
                sheepSoundsCoroutine
            );

            sheepSoundsCoroutine = null;
        }


        if (sheepSource != null)
        {
            sheepSource.Stop();
        }
    }


    private IEnumerator SheepSoundsRoutine()
    {
        while (true)
        {
            // Esperar un tiempo aleatorio
            // antes del siguiente sonido.
            float delay =
                Random.Range(
                    minimumSheepDelay,
                    maximumSheepDelay
                );


            yield return
                new WaitForSecondsRealtime(
                    delay
                );


            AudioClip selectedClip =
                Random.value < 0.5f
                ? sheepSound1
                : sheepSound2;


            if (selectedClip == null ||
                sheepSource == null)
            {
                continue;
            }


            sheepSource.clip =
                selectedClip;

            sheepSource.Play();


            // Esperar a que termine el sonido
            // antes de iniciar la próxima pausa.
            yield return
                new WaitForSecondsRealtime(
                    selectedClip.length
                );
        }
    }
}
