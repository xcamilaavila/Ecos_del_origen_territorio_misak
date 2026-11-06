using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public enum SpeakerType { Usuario, Guia }

[System.Serializable]
public class DialogueLine
{
    public SpeakerType speaker;
    [TextArea(2, 4)] public string text;

    [Header("Guía")]
    public Sprite guiaSprite;

    [Header("Voz del Guía")]
    [Tooltip("Arrastra aquí el audio de la voz para esta línea. Si está vacío, solo se mostrará el texto.")]
    public AudioClip audioVoz; // <-- NUEVO CAMPO

    [Header("Fondo y música")]
    public Sprite fondoEscena;
    [Tooltip("Si está vacío, la música actual sigue sonando")]
    public AudioClip musicaEscena;
}

public class CinematicManager : MonoBehaviour
{
    [Header("Paneles generales")]
    [Tooltip("Opcional. Dejar vacío si la escena no tiene menú")]
    [SerializeField] private GameObject panelMenu;
    [SerializeField] private GameObject panelCinematica;

    [Header("Fondo")]
    [SerializeField] private Image imagenFondo;
    [SerializeField] private float duracionFadeFondo = 0.25f;

    [Header("UI Usuario")]
    [Tooltip("Opcional si la escena no usa diálogos del usuario")]
    [SerializeField] private GameObject panelUsuario;
    [SerializeField] private TextMeshProUGUI textoUsuario;

    [Header("UI Guía")]
    [Tooltip("Opcional si la escena no usa diálogos del guía")]
    [SerializeField] private GameObject panelGuia;
    [SerializeField] private TextMeshProUGUI textoGuia;
    [SerializeField] private Image imagenGuia;

    [Header("Tamaño del sprite del guía")]
    [SerializeField] private float guiaAlturaObjetivo = 900f;
    [SerializeField] private float guiaAnchoMaximo = 700f;
    [SerializeField] private bool guiaPreserveAspect = true;

    [Header("Música")]
    [SerializeField] private AudioSource audioSourceA;
    [SerializeField] private AudioSource audioSourceB;
    [SerializeField] private AudioClip musicaInicial;
    [SerializeField] private float duracionCrossfade = 1.5f;
    [Range(0f, 1f)][SerializeField] private float volumenMusica = 0.6f;

    [Header("Voz de los Diálogos")]
    [Tooltip("AudioSource exclusivo para las voces. No poner en Loop.")]
    public AudioSource audioVozSource; // <-- NUEVO AUDIO SOURCE

    [Header("Diálogos")]
    [SerializeField] private DialogueLine[] dialogos;

    [Header("Escena siguiente")]
    [SerializeField] private string nombreEscenaJuego = "Gameplay";

    [Header("Máquina de escribir")]
    [SerializeField] private float velocidadTipeo = 0.03f;
    [SerializeField] private float pausaPuntuacion = 0.25f;
    [SerializeField] private bool tipeoEnGuia = true;
    [SerializeField] private bool tipeoEnUsuario = true;

    // Estados internos
    private int indiceActual = -1;
    private bool activa = false;
    private bool enTransicionFondo = false;
    private bool estaEscribiendo = false;
    private Coroutine corrutinaTipeo;
    private TextMeshProUGUI textoActualTMP;

    // Estados para la voz y espera
    private bool audioReproduciendo = false;
    private bool esperandoAvanceAuto = false;
    private Coroutine corrutinaEsperaAuto;

    // Control de música
    private AudioSource fuenteActiva;
    private AudioSource fuenteInactiva;
    private Coroutine corrutinaCrossfade;

    // ----- API pública (botón Empezar o auto-inicio) -----
    public void IniciarCinematica()
    {
        if (panelMenu != null) panelMenu.SetActive(false);
        if (panelCinematica != null) panelCinematica.SetActive(true);
        if (panelUsuario != null) panelUsuario.SetActive(false);
        if (panelGuia != null) panelGuia.SetActive(false);

        IniciarMusica();

        indiceActual = -1;
        activa = true;
        SiguienteDialogo();
    }

    // ----- Update (input tap/click) -----
    void Update()
    {
        // Manejo de Pausa Global
        if (global::Santiago.Pausa.PausaGlobal.Suspendido)
        {
            if (audioVozSource != null && audioVozSource.isPlaying) audioVozSource.Pause();
            return;
        }
        else
        {
            // Reanudar voz si el juego se despausó
            if (audioVozSource != null && audioReproduciendo && !audioVozSource.isPlaying) audioVozSource.UnPause();
        }

        if (!activa) return;
        if (enTransicionFondo) return;

        bool tap =
            Input.GetMouseButtonDown(0) ||
            (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        if (!tap) return;

        // LÓGICA DE SALTAR (TOUCH)
        if (estaEscribiendo)
        {
            // Toque 1: Completar texto, detener voz e iniciar la espera
            CompletarTipeo();
            DetenerVoz();

            if (!esperandoAvanceAuto) IniciarEsperaAuto();
        }
        else if (audioReproduciendo)
        {
            // Texto ya terminó, pero la voz sigue: Detener voz y avanzar inmediatamente
            DetenerVoz();
            CancelarEsperaAuto();
            SiguienteDialogo();
        }
        else if (esperandoAvanceAuto)
        {
            // Toque 2: Avanzar inmediatamente saltándose los 2 segundos
            CancelarEsperaAuto();
            SiguienteDialogo();
        }
        else
        {
            // Avance normal por toque
            SiguienteDialogo();
        }
    }

    // ----- Avanzar diálogo -----
    void SiguienteDialogo()
    {
        if (dialogos == null || dialogos.Length == 0)
        {
            TerminarCinematica();
            return;
        }

        indiceActual++;

        if (indiceActual >= dialogos.Length)
        {
            TerminarCinematica();
            return;
        }

        MostrarLinea(dialogos[indiceActual]);
    }

    // ----- Mostrar una línea -----
    void MostrarLinea(DialogueLine linea)
    {
        DetenerTipeo();
        DetenerVoz(); // Asegura que no se superpongan voces
        CancelarEsperaAuto();

        // 1) Fondo
        if (linea.fondoEscena != null && imagenFondo != null)
        {
            StartCoroutine(CambiarFondoConFade(linea.fondoEscena));
        }

        // 2) Música
        if (linea.musicaEscena != null)
        {
            CambiarMusica(linea.musicaEscena);
        }

        // 3) Bocadillo según hablante
        if (linea.speaker == SpeakerType.Usuario)
        {
            if (panelUsuario != null) panelUsuario.SetActive(true);
            if (panelGuia != null) panelGuia.SetActive(false);

            if (textoUsuario != null)
            {
                if (tipeoEnUsuario)
                    IniciarTipeo(textoUsuario, linea.text);
                else
                {
                    textoUsuario.text = linea.text;
                    textoUsuario.ForceMeshUpdate();
                }
            }
        }
        else // Guia
        {
            if (panelUsuario != null) panelUsuario.SetActive(false);
            if (panelGuia != null) panelGuia.SetActive(true);

            if (linea.guiaSprite != null && imagenGuia != null)
            {
                imagenGuia.sprite = linea.guiaSprite;
                AplicarTamañoGuia();
            }

            // Reproducir voz
            if (linea.audioVoz != null && audioVozSource != null)
            {
                audioVozSource.clip = linea.audioVoz;
                audioVozSource.Play();
                audioReproduciendo = true;
            }

            if (textoGuia != null)
            {
                if (tipeoEnGuia)
                    IniciarTipeo(textoGuia, linea.text);
                else
                {
                    textoGuia.text = linea.text;
                    textoGuia.ForceMeshUpdate();
                }
            }
        }

        // Iniciar la comprobación de que ambos (texto y voz) terminen
        StartCoroutine(EsperarFinVozYTexto());
    }

    // ----- Tamaño proporcional del guía -----
    void AplicarTamañoGuia()
    {
        if (imagenGuia == null || imagenGuia.sprite == null) return;

        Sprite sprite = imagenGuia.sprite;
        float aspectSprite = sprite.rect.width / sprite.rect.height;

        float alto = guiaAlturaObjetivo;
        float ancho = alto * aspectSprite;

        if (ancho > guiaAnchoMaximo)
        {
            ancho = guiaAnchoMaximo;
            alto = ancho / aspectSprite;
        }

        imagenGuia.preserveAspect = guiaPreserveAspect;
        imagenGuia.rectTransform.sizeDelta = new Vector2(ancho, alto);
    }

    // ==================== LÓGICA DE VOZ Y ESPERA ====================

    void DetenerVoz()
    {
        if (audioVozSource != null) audioVozSource.Stop();
        audioReproduciendo = false;
    }

    void IniciarEsperaAuto()
    {
        CancelarEsperaAuto();
        corrutinaEsperaAuto = StartCoroutine(EsperarYAvanzar());
    }

    void CancelarEsperaAuto()
    {
        esperandoAvanceAuto = false;
        if (corrutinaEsperaAuto != null)
        {
            StopCoroutine(corrutinaEsperaAuto);
            corrutinaEsperaAuto = null;
        }
    }

    IEnumerator EsperarFinVozYTexto()
    {
        // El bucle se ejecuta mientras el texto se esté escribiendo O el audio esté sonando
        while (estaEscribiendo || audioReproduciendo)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido)
            {
                yield return null;
                continue;
            }

            // Si el audio terminó de forma natural (no fue interrumpido)
            if (audioReproduciendo && audioVozSource != null && !audioVozSource.isPlaying)
            {
                audioReproduciendo = false;
            }

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        // Si no se ha iniciado la espera por un toque del jugador, la iniciamos
        if (!esperandoAvanceAuto && activa)
        {
            IniciarEsperaAuto();
        }
    }

    IEnumerator EsperarYAvanzar()
    {
        esperandoAvanceAuto = true;

        // Espera de 2 segundos respetando la pausa global
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(2f));

        if (esperandoAvanceAuto)
        {
            esperandoAvanceAuto = false;
            SiguienteDialogo();
        }
    }

    // ==================== MÚSICA ====================

    void IniciarMusica()
    {
        if (audioSourceA == null || audioSourceB == null) return;

        audioSourceA.volume = 0f;
        audioSourceB.volume = 0f;

        fuenteActiva = audioSourceA;
        fuenteInactiva = audioSourceB;

        if (musicaInicial != null)
        {
            fuenteActiva.clip = musicaInicial;
            fuenteActiva.loop = true;
            fuenteActiva.Play();

            StartCoroutine(FadeVolumen(fuenteActiva, 0f, volumenMusica, duracionCrossfade));
        }
    }

    void CambiarMusica(AudioClip nuevoClip)
    {
        if (audioSourceA == null || audioSourceB == null) return;
        if (fuenteActiva != null && fuenteActiva.clip == nuevoClip && fuenteActiva.isPlaying) return;

        if (corrutinaCrossfade != null)
        {
            StopCoroutine(corrutinaCrossfade);
            corrutinaCrossfade = null;
        }

        corrutinaCrossfade = StartCoroutine(CrossfadeMusica(nuevoClip));
    }

    IEnumerator CrossfadeMusica(AudioClip nuevoClip)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;

        AudioSource saliente = fuenteActiva;
        AudioSource entrante = fuenteInactiva;

        if (entrante == null) yield break;

        entrante.clip = nuevoClip;
        entrante.loop = true;
        entrante.volume = 0f;
        entrante.Play();

        float volumenSaliente = saliente != null ? saliente.volume : 0f;
        float t = 0f;

        while (t < duracionCrossfade)
        {
            t += Time.deltaTime;
            float p = t / duracionCrossfade;

            if (saliente != null) saliente.volume = Mathf.Lerp(volumenSaliente, 0f, p);
            entrante.volume = Mathf.Lerp(0f, volumenMusica, p);

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        if (saliente != null)
        {
            saliente.volume = 0f;
            saliente.Stop();
        }
        entrante.volume = volumenMusica;

        fuenteActiva = entrante;
        fuenteInactiva = saliente;

        corrutinaCrossfade = null;
    }

    IEnumerator FadeVolumen(AudioSource fuente, float desde, float hasta, float duracion)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (fuente == null) yield break;

        float t = 0f;
        fuente.volume = desde;
        while (t < duracion)
        {
            t += Time.deltaTime;
            fuente.volume = Mathf.Lerp(desde, hasta, t / duracion);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        fuente.volume = hasta;
    }

    // ==================== MÁQUINA DE ESCRIBIR ====================

    void IniciarTipeo(TextMeshProUGUI tmp, string texto)
    {
        if (tmp == null) return;

        textoActualTMP = tmp;
        tmp.text = texto;
        tmp.ForceMeshUpdate();
        tmp.maxVisibleCharacters = 0;

        estaEscribiendo = true;
        corrutinaTipeo = StartCoroutine(EfectoTipeo(tmp));
    }

    IEnumerator EfectoTipeo(TextMeshProUGUI tmp)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (tmp == null) yield break;

        tmp.ForceMeshUpdate();
        int totalCaracteres = tmp.textInfo.characterCount;

        for (int i = 0; i <= totalCaracteres; i++)
        {
            tmp.maxVisibleCharacters = i;
            tmp.ForceMeshUpdate();

            if (i < totalCaracteres)
            {
                char c = tmp.textInfo.characterInfo[i].character;
                if (c == '.' || c == '!' || c == '?' || c == '…')
                {
                    yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(velocidadTipeo + pausaPuntuacion));
                    continue;
                }
            }

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(velocidadTipeo));
        }

        tmp.maxVisibleCharacters = totalCaracteres;
        estaEscribiendo = false;
        corrutinaTipeo = null;
    }

    void CompletarTipeo()
    {
        if (corrutinaTipeo != null)
        {
            StopCoroutine(corrutinaTipeo);
            corrutinaTipeo = null;
        }

        if (textoActualTMP != null)
        {
            textoActualTMP.ForceMeshUpdate();
            textoActualTMP.maxVisibleCharacters = textoActualTMP.textInfo.characterCount;
        }

        estaEscribiendo = false;
    }

    void DetenerTipeo()
    {
        if (corrutinaTipeo != null)
        {
            StopCoroutine(corrutinaTipeo);
            corrutinaTipeo = null;
        }
        estaEscribiendo = false;
    }

    // ==================== FONDO ====================

    IEnumerator CambiarFondoConFade(Sprite nuevoFondo)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (imagenFondo == null) yield break;

        enTransicionFondo = true;

        float t = 0f;
        Color c = imagenFondo.color;
        while (t < duracionFadeFondo)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, t / duracionFadeFondo);
            imagenFondo.color = c;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        c.a = 0f;
        imagenFondo.color = c;

        imagenFondo.sprite = nuevoFondo;

        t = 0f;
        while (t < duracionFadeFondo)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, t / duracionFadeFondo);
            imagenFondo.color = c;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        c.a = 1f;
        imagenFondo.color = c;

        enTransicionFondo = false;
    }

    // ==================== FIN ====================

    void TerminarCinematica()
    {
        activa = false;
        DetenerVoz();

        if (!string.IsNullOrEmpty(nombreEscenaJuego))
            SceneManager.LoadScene(nombreEscenaJuego);
    }
}