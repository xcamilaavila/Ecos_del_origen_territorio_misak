using System.Collections;
using UnityEngine;

/// <summary>
/// Reproduce las voces del guia. Una sola voz suena a la vez (si llega otra, la anterior se corta).
///
/// COMO USARLO:
/// 1. Crea un objeto vacio llamado "VozGuia" dentro de tu Canvas (o en la raiz de la escena).
/// 2. Ponle este script (el Audio Source se agrega solo). En el Audio Source quita "Play On Awake" y "Loop".
/// 3. En "Clips" arrastra los audios del guia en el orden que quieras (0, 1, 2...).
/// 4. Para que suene una voz, en cualquier evento de Unity (por ejemplo "On Delivered" o un Button > On Click)
///    pulsa "+", arrastra el objeto VozGuia y elige VozGuia > Play(int) y escribe el numero del clip.
///
/// "Bajar musica": si tienes musica de fondo, arrastrala a "Music" y se baja mientras habla el guia.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class VozGuia : MonoBehaviour
{
    [Header("Voces del guia (en orden)")]
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 1f;

    [Header("Musica de fondo (opcional)")]
    public AudioSource music;
    [Range(0f, 1f)] public float musicVolumeWhileTalking = 0.3f;

    /// <summary>Cuantos clips han empezado (sirve para detectar que arranco uno nuevo).</summary>
    public int PlayCount { get; private set; }

    /// <summary>Duracion en segundos del ultimo clip que se reprodujo.</summary>
    public float CurrentLength { get; private set; }

    private AudioSource source;
    private float musicNormal = -1f;
    private Coroutine duckRoutine;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
    }

    /// <summary>True mientras suena una voz del guia.</summary>
    public bool IsTalking
    {
        get { return source != null && source.isPlaying; }
    }

    /// <summary>Reproduce el clip numero "index" (empieza en 0).</summary>
    public void Play(int index)
    {
        if (clips == null || index < 0 || index >= clips.Length || clips[index] == null)
        {
            Debug.LogWarning("VozGuia: no hay clip en la posicion " + index);
            return;
        }

        if (source == null) source = GetComponent<AudioSource>();
        source.Stop();
        source.clip = clips[index];
        source.volume = volume;
        source.Play();
        CurrentLength = clips[index].length;
        PlayCount++;

        if (music != null)
        {
            if (musicNormal < 0f) musicNormal = music.volume;
            if (duckRoutine != null) StopCoroutine(duckRoutine);
            duckRoutine = StartCoroutine(DuckMusic());
        }
    }

    public void Stop()
    {
        // Seguro: si todavia no se ha iniciado, no hace nada (antes daba error)
        if (source == null) source = GetComponent<AudioSource>();
        if (source != null) source.Stop();
    }

    /// <summary>Duracion del clip, por si quieres esperar a que termine.</summary>
    public float ClipLength(int index)
    {
        if (clips == null || index < 0 || index >= clips.Length || clips[index] == null) return 0f;
        return clips[index].length;
    }

    private IEnumerator DuckMusic()
    {
        // baja la musica suavemente
        float from = music.volume;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.3f;
            music.volume = Mathf.Lerp(from, musicVolumeWhileTalking, Mathf.Clamp01(t));
            yield return null;
        }

        // espera a que termine la voz
        while (source.isPlaying) yield return null;

        // sube la musica de nuevo
        from = music.volume;
        t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.6f;
            music.volume = Mathf.Lerp(from, musicNormal, Mathf.Clamp01(t));
            yield return null;
        }
        music.volume = musicNormal;
        duckRoutine = null;
    }
}