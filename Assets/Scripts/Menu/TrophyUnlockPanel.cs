using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class TrophyUnlockPanel : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private GameObject panelTrofeo;

    [Header("Elementos visuales")]
    [SerializeField] private Image fondo;
    [Tooltip("Arrastra aquí todas las decoraciones (confeti, serpentinas, etc.) en orden de aparición")]
    [SerializeField] private RectTransform[] decoraciones;
    [SerializeField] private RectTransform textoTrofeo;
    [SerializeField] private Image trofeoBloqueado;
    [SerializeField] private Image trofeoDesbloqueado;

    [Header("Botón")]
    [SerializeField] private GameObject botonContinuar;

    [Header("Escena siguiente (al pulsar Continuar)")]
    [SerializeField] private string nombreEscenaSiguiente = "Menu";

    [Header("Input")]
    [Tooltip("Permitir que un tap en cualquier parte continúe, además del botón")]
    [SerializeField] private bool tapEnCualquierParteContinua = true;

    [Header("Tiempos (segundos)")]
    [SerializeField] private float tiempoFadeFondo = 0.6f;

    [Header("Decoraciones")]
    [SerializeField] private float retrasoDecoraciones = 0.2f;
    [SerializeField] private float duracionPopDecoraciones = 0.4f;
    [Tooltip("Tiempo entre la aparición de cada decoración (0 = todas a la vez)")]
    [SerializeField] private float staggerDecoraciones = 0.12f;

    [Header("Texto")]
    [SerializeField] private float retrasoTexto = 0.2f;
    [SerializeField] private float duracionPopTexto = 0.4f;
    [Tooltip("Marcar si quieres que el texto también haga fade además del pop")]
    [SerializeField] private bool textoConFade = false;

    [Header("Trofeo")]
    [SerializeField] private float retrasoBloqueado = 0.3f;
    [SerializeField] private float duracionFadeBloqueado = 0.3f;
    [SerializeField] private float retrasoDesbloqueado = 0.4f;
    [SerializeField] private float duracionPopTrofeo = 0.5f;

    // Estados internos
    private bool secuenciaIniciada = false;
    private bool secuenciaTerminada = false;
    private bool esperandoTapInicial = true;

    // Diccionario con las escalas originales de cada objeto
    private Dictionary<RectTransform, Vector3> escalasOriginales
        = new Dictionary<RectTransform, Vector3>();

    private void Awake()
    {
        // Guardar escala original de cada decoración
        foreach (var deco in decoraciones)
        {
            if (deco != null && !escalasOriginales.ContainsKey(deco))
                escalasOriginales[deco] = deco.localScale;
        }

        // Guardar escala original del texto
        if (textoTrofeo != null && !escalasOriginales.ContainsKey(textoTrofeo))
            escalasOriginales[textoTrofeo] = textoTrofeo.localScale;

        // Guardar escala original del trofeo desbloqueado
        if (trofeoDesbloqueado != null)
        {
            var rt = trofeoDesbloqueado.rectTransform;
            if (!escalasOriginales.ContainsKey(rt))
                escalasOriginales[rt] = rt.localScale;
        }

        panelTrofeo.SetActive(false);
    }

    // --------- INPUT ----------
    void Update()
    {
        bool tap =
            Input.GetMouseButtonDown(0) ||
            (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        if (!tap) return;

        // 1) Tap inicial → arranca la secuencia
        if (esperandoTapInicial && !secuenciaIniciada)
        {
            esperandoTapInicial = false;
            secuenciaIniciada = true;
            MostrarPanel();
            return;
        }

        // 2) Tap después de que aparezca el botón → continuar
        if (tapEnCualquierParteContinua && secuenciaTerminada)
        {
            Continuar();
        }
    }

    // --------- INICIO DE SECUENCIA ----------
    public void MostrarPanel()
    {
        panelTrofeo.SetActive(true);
        StartCoroutine(SecuenciaAparicion());
    }

    IEnumerator SecuenciaAparicion()
    {
        // --- Reset de estados ---
        SetAlpha(fondo, 0f);

        foreach (var deco in decoraciones)
        {
            if (deco != null) deco.localScale = Vector3.zero;
        }

        if (textoTrofeo != null)
            textoTrofeo.localScale = Vector3.zero;

        if (textoConFade && textoTrofeo != null)
            SetAlphaTMP(textoTrofeo.GetComponent<TextMeshProUGUI>(), 0f);

        SetAlpha(trofeoBloqueado, 0f);
        trofeoDesbloqueado.transform.localScale = Vector3.zero;
        SetAlpha(trofeoDesbloqueado, 1f);
        botonContinuar.SetActive(false);

        // --- 1. Fade del fondo ---
        yield return StartCoroutine(FadeIn(fondo, tiempoFadeFondo));

        // --- 2. Decoraciones con pop (en cascada) ---
        yield return new WaitForSeconds(retrasoDecoraciones);
        yield return StartCoroutine(PopDecoracionesEnCascada());

        // --- 3. Texto con pop ---
        yield return new WaitForSeconds(retrasoTexto);
        yield return StartCoroutine(PopTexto());

        // --- 4. Silueta bloqueada con fade ---
        yield return new WaitForSeconds(retrasoBloqueado);
        yield return StartCoroutine(FadeIn(trofeoBloqueado, duracionFadeBloqueado));

        // --- 5. Trofeo dorado con pop ---
        yield return new WaitForSeconds(retrasoDesbloqueado);
        yield return StartCoroutine(PopScaleConRebote(
            trofeoDesbloqueado.rectTransform,
            duracionPopTrofeo
        ));

        // --- 6. Mostrar botón ---
        yield return new WaitForSeconds(0.3f);
        botonContinuar.SetActive(true);

        secuenciaTerminada = true;
    }

    // -------- Decoraciones en cascada --------
    IEnumerator PopDecoracionesEnCascada()
    {
        if (decoraciones.Length == 0) yield break;

        for (int i = 0; i < decoraciones.Length; i++)
        {
            if (decoraciones[i] != null)
                StartCoroutine(PopScale(decoraciones[i], duracionPopDecoraciones));

            if (i < decoraciones.Length - 1 && staggerDecoraciones > 0f)
                yield return new WaitForSeconds(staggerDecoraciones);
        }

        yield return new WaitForSeconds(duracionPopDecoraciones);
    }

    // -------- Texto --------
    IEnumerator PopTexto()
    {
        if (textoTrofeo == null) yield break;

        if (textoConFade)
        {
            StartCoroutine(PopScale(textoTrofeo, duracionPopTexto));
            yield return StartCoroutine(FadeInTMP(
                textoTrofeo.GetComponent<TextMeshProUGUI>(),
                duracionPopTexto
            ));
        }
        else
        {
            yield return StartCoroutine(PopScale(textoTrofeo, duracionPopTexto));
        }
    }

    // -------- Helpers Fade (Image) --------
    IEnumerator FadeIn(Image img, float duracion)
    {
        float t = 0f;
        Color c = img.color;
        while (t < duracion)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, t / duracion);
            img.color = c;
            yield return null;
        }
        c.a = 1f;
        img.color = c;
    }

    // -------- Helpers Fade (TMP) --------
    IEnumerator FadeInTMP(TextMeshProUGUI tmp, float duracion)
    {
        if (tmp == null) yield break;
        float t = 0f;
        Color c = tmp.color;
        while (t < duracion)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, t / duracion);
            tmp.color = c;
            yield return null;
        }
        c.a = 1f;
        tmp.color = c;
    }

    void SetAlphaTMP(TextMeshProUGUI tmp, float a)
    {
        if (tmp == null) return;
        Color c = tmp.color;
        c.a = a;
        tmp.color = c;
    }

    // -------- Helpers Escala (respetan escala original) --------
    IEnumerator PopScale(RectTransform rt, float duracion)
    {
        Vector3 escalaFinal = escalasOriginales.ContainsKey(rt)
            ? escalasOriginales[rt]
            : Vector3.one;

        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float p = t / duracion;
            float factor = EaseOutBack(p);
            rt.localScale = escalaFinal * factor;
            yield return null;
        }
        rt.localScale = escalaFinal;
    }

    IEnumerator PopScaleConRebote(RectTransform rt, float duracion)
    {
        Vector3 escalaFinal = escalasOriginales.ContainsKey(rt)
            ? escalasOriginales[rt]
            : Vector3.one;

        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float p = t / duracion;
            float factor = EaseOutBackConSobre(p);
            rt.localScale = escalaFinal * factor;
            yield return null;
        }
        rt.localScale = escalaFinal;
    }

    float EaseOutBack(float p)
    {
        float c1 = 1.70158f;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
    }

    float EaseOutBackConSobre(float p)
    {
        float c1 = 2.5f;
        float c3 = c1 + 1f;
        float v = 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
        return Mathf.Min(v, 1.15f);
    }

    void SetAlpha(Image img, float a)
    {
        Color c = img.color;
        c.a = a;
        img.color = c;
    }

    // -------- Continuar --------
    public void Continuar()
    {
        SceneManager.LoadScene(nombreEscenaSiguiente);
    }
}