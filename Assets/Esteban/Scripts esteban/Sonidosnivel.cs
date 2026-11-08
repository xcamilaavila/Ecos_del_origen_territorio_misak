using System.Collections;
using UnityEngine;

// Todos los sonidos del Nivel 1 en un solo lugar.
// Va en un objeto vacío "Sonidos". Los demás scripts lo llaman así:
//     SonidosNivel.Reproducir(SonidosNivel.Sonido.Corte);
// Si un sonido no tiene audio asignado, simplemente no suena (no da error).
public class SonidosNivel : MonoBehaviour
{
    public enum Sonido
    {
        Noche,          // al empezar a hacerse de noche
        Luna,           // cuando aparece la luna
        Crecer,         // cuando crecen las plantas
        Tijeras,        // cuando aparecen las tijeras
        TomarTijeras,   // cuando el jugador toca las tijeras
        Marca,          // cuando aparece una línea de corte
        Comienza,       // cartel ¡COMIENZA!
        Corte,          // corte correcto
        CorteMalo,      // corte de una planta sin marca
        Ganar,
        Perder,
        Boton           // botones (Saltar, Reintentar...)
    }

    private static SonidosNivel instancia;

    [Header("Música de fondo")]
    [Tooltip("Suena en loop desde el inicio (de día).")]
    [SerializeField] private AudioClip musicaFondo;
    [Tooltip("Opcional: ambiente nocturno (grillos, viento) que entra al hacerse de noche.")]
    [SerializeField] private AudioClip ambienteNoche;
    [Range(0f, 1f)] [SerializeField] private float volumenMusica = 0.4f;
    [Range(0f, 1f)] [SerializeField] private float volumenAmbiente = 0.5f;

    [Header("Efectos")]
    [SerializeField] private AudioClip noche;
    [SerializeField] private AudioClip luna;
    [SerializeField] private AudioClip crecer;
    [SerializeField] private AudioClip tijeras;
    [SerializeField] private AudioClip tomarTijeras;
    [SerializeField] private AudioClip marca;
    [SerializeField] private AudioClip comienza;
    [SerializeField] private AudioClip corte;
    [SerializeField] private AudioClip corteMalo;
    [SerializeField] private AudioClip ganar;
    [SerializeField] private AudioClip perder;
    [SerializeField] private AudioClip boton;
    [Range(0f, 1f)] [SerializeField] private float volumenEfectos = 1f;

    private AudioSource fuenteMusica;
    private AudioSource fuenteAmbiente;
    private AudioSource fuenteEfectos;

    private void Awake()
    {
        instancia = this;

        fuenteMusica = CrearFuente(true);
        fuenteAmbiente = CrearFuente(true);
        fuenteEfectos = CrearFuente(false);
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    private void Start()
    {
        if (musicaFondo != null)
        {
            fuenteMusica.clip = musicaFondo;
            fuenteMusica.volume = volumenMusica;
            fuenteMusica.Play();
        }
    }

    private AudioSource CrearFuente(bool loop)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f; // sonido 2D
        return s;
    }

    // ---------- Para usar desde otros scripts ----------

    public static void Reproducir(Sonido sonido)
    {
        if (instancia == null) return;
        AudioClip clip = instancia.Clip(sonido);
        if (clip != null) instancia.fuenteEfectos.PlayOneShot(clip, instancia.volumenEfectos);
    }

    // Hace entrar el ambiente nocturno poco a poco
    public static void EmpezarAmbienteNoche(float segundos = 2f)
    {
        if (instancia == null || instancia.ambienteNoche == null) return;
        AudioSource s = instancia.fuenteAmbiente;
        if (s.isPlaying) return;
        s.clip = instancia.ambienteNoche;
        s.volume = 0f;
        s.Play();
        instancia.StartCoroutine(instancia.Fundir(s, instancia.volumenAmbiente, segundos));
    }

    // Baja la música y el ambiente (al ganar o perder)
    public static void ApagarFondo(float segundos = 1f)
    {
        if (instancia == null) return;
        instancia.StartCoroutine(instancia.Fundir(instancia.fuenteMusica, 0f, segundos));
        instancia.StartCoroutine(instancia.Fundir(instancia.fuenteAmbiente, 0f, segundos));
    }

    public static void ReanudarFondoNoche()
    {
        if (instancia == null) return;
        // Cancela también los fundidos de la derrota que todavía no hayan terminado.
        instancia.StopAllCoroutines();
        if (instancia.musicaFondo != null)
        {
            instancia.fuenteMusica.clip = instancia.musicaFondo;
            instancia.fuenteMusica.volume = instancia.volumenMusica;
            if (!instancia.fuenteMusica.isPlaying) instancia.fuenteMusica.Play();
        }
        if (instancia.ambienteNoche != null)
        {
            instancia.fuenteAmbiente.clip = instancia.ambienteNoche;
            instancia.fuenteAmbiente.volume = instancia.volumenAmbiente;
            if (!instancia.fuenteAmbiente.isPlaying) instancia.fuenteAmbiente.Play();
        }
    }

    // ---------- Interno ----------

    private AudioClip Clip(Sonido s)
    {
        switch (s)
        {
            case Sonido.Noche:        return noche;
            case Sonido.Luna:         return luna;
            case Sonido.Crecer:       return crecer;
            case Sonido.Tijeras:      return tijeras;
            case Sonido.TomarTijeras: return tomarTijeras;
            case Sonido.Marca:        return marca;
            case Sonido.Comienza:     return comienza;
            case Sonido.Corte:        return corte;
            case Sonido.CorteMalo:    return corteMalo;
            case Sonido.Ganar:        return ganar;
            case Sonido.Perder:       return perder;
            case Sonido.Boton:        return boton;
        }
        return null;
    }

    private IEnumerator Fundir(AudioSource s, float volumenFinal, float segundos)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float inicial = s.volume;
        float t = 0f;
        while (t < segundos)
        {
            t += Time.deltaTime;
            s.volume = Mathf.Lerp(inicial, volumenFinal, t / segundos);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        s.volume = volumenFinal;
        if (volumenFinal <= 0f) s.Stop();
    }
}
