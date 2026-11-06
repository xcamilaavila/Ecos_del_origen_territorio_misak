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
    [Tooltip("Altura visual del guía en píxeles de UI. Todos los sprites se verán de esta altura")]
    [SerializeField] private float guiaAlturaObjetivo = 900f;
    [Tooltip("Ancho máximo permitido (por si un sprite es muy ancho, para que no se salga de pantalla)")]
    [SerializeField] private float guiaAnchoMaximo = 700f;
    [Tooltip("Recomendado activado. Mantiene la proporción del sprite sin deformar")]
    [SerializeField] private bool guiaPreserveAspect = true;

    [Header("Música")]
    [Tooltip("Opcional. Dejar vacío si no hay música en esta escena")]
    [SerializeField] private AudioSource audioSourceA;
    [SerializeField] private AudioSource audioSourceB;
    [SerializeField] private AudioClip musicaInicial;
    [SerializeField] private float duracionCrossfade = 1.5f;
    [Range(0f, 1f)]
    [SerializeField] private float volumenMusica = 0.6f;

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
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!activa) return;
        if (enTransicionFondo) return;

        bool tap =
            Input.GetMouseButtonDown(0) ||
            (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        if (!tap) return;

        if (estaEscribiendo)
        {
            CompletarTipeo();
            return;
        }

        SiguienteDialogo();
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
                    textoUsuario.text = linea.text;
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

            if (textoGuia != null)
            {
                if (tipeoEnGuia)
                    IniciarTipeo(textoGuia, linea.text);
                else
                    textoGuia.text = linea.text;
            }
        }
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

    // ==================== MÚSICA ====================

    void IniciarMusica()
    {
        if (audioSourceA == null || audioSourceB == null)
        {
            // No hay música en esta escena: no hacemos nada
            return;
        }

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

        if (fuenteActiva != null && fuenteActiva.clip == nuevoClip && fuenteActiva.isPlaying)
            return;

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

            if (saliente != null)
                saliente.volume = Mathf.Lerp(volumenSaliente, 0f, p);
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

        if (!string.IsNullOrEmpty(nombreEscenaJuego))
            SceneManager.LoadScene(nombreEscenaJuego);
    }
}