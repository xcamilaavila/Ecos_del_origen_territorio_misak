using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Entrega del Pawei a mama Misak.
/// El jugador toca el collar: mama Misak aparece, el collar vuela hacia su pecho dando una vuelta,
/// hay un destello y estrellitas, y desde ahi mama respira y parpadea suavemente.
///
/// COMO USARLO:
/// 1. Ponlo en "EscenaPawei" (el mismo objeto donde esta PaweiShowcase).
/// 2. El collar ("Pawei") debe tener un componente Button (Transition = None) y Raycast Target MARCADO.
/// 3. Collar, mama, su capa de ojos, su sombra y el marcador "PuntoCollar" deben tener las anclas
///    en el CENTRO, el Pivot en 0.5 / 0.5 y ser hijos de EscenaPawei.
/// 4. "MamaOjos" debe ser un duplicado de "MamaMisak" (Ctrl + D), con la imagen de ojos cerrados,
///    y quedar justo DESPUES de "MamaMisak" en la Hierarchy.
/// 5. Los campos que no uses, dejalos vacios.
/// 6. El tamano de las imagenes se cambia con Width/Height, NO con Scale (Scale debe ser 1).
/// </summary>
public class EntregaPawei : MonoBehaviour
{
    [Header("Collar")]
    public RectTransform pawei;              // el collar
    public Button paweiButton;               // el Button del collar (se conecta solo)
    public PaweiShowcase showcase;           // el script de brillos (se apaga al tocar el collar)
    public Image[] fadeOnDelivery;           // lo que se desvanece: BrilloPawei, Barrido, EstrellaFija1-4

    [Header("Mama Misak")]
    public Image mama;                       // la imagen de mama Misak
    public Sprite mamaSinCollar;
    public Sprite mamaConCollar;             // con collar, ojos abiertos
    public Sprite mamaOjosCerrados;          // con collar, ojos cerrados (se usa en la capa MamaOjos)
    public RectTransform target;             // marcador "PuntoCollar" sobre el pecho de mama
    public float endScale = 0.22f;           // tamano final del collar al llegar (fraccion del inicial)
    public Vector2 swapOffset = new Vector2(-8f, 0f);   // ajuste fino al cambiar a las imagenes "con collar"
    public float swapScale = 0.98f;                      // ajuste fino de tamano al cambiar

    [Header("Parpadeo (capa de ojos)")]
    public Image blinkLayer;                 // "MamaOjos": duplicado de MamaMisak con la imagen de ojos cerrados
    public Vector2 blinkOffset = Vector2.zero;   // para alinear los ojos con la cara
    public float blinkScale = 1f;                // para alinear el tamano de los ojos
    public Vector2 blinkEvery = new Vector2(2.5f, 5f);
    public float blinkFadeIn = 0.05f;
    public float blinkHold = 0.05f;
    public float blinkFadeOut = 0.08f;

    [Header("Sombra en el piso")]
    public Image shadow;                     // "SombraMama": ovalo oscuro bajo los pies
    [Range(0f, 1f)] public float shadowAlpha = 0.35f;

    [Header("Tiempos")]
    public float mamaFadeSeconds = 0.7f;
    public float slideIn = 80f;              // cuanto entra mama desde la derecha
    public float flightSeconds = 1.3f;       // lo que dura el vuelo del collar
    public float arcHeight = 160f;           // curvatura del vuelo
    public float spinDegrees = 360f;         // vueltas que da el collar
    public float popSeconds = 0.35f;

    [Header("Respiracion (los pies no se mueven)")]
    public float breathAmount = 0.006f;      // cuanto se estira (0.006 = 0.6%)
    public float breathSpeed = 1.6f;

    [Header("Destello y estrellitas")]
    public Image flash;                      // imagen blanca a pantalla completa (opcional)
    [Range(0f, 1f)] public float flashAlpha = 0.7f;
    public RectTransform sparkleParent;      // "Estrellas"
    public Sprite sparkleSprite;
    public int burstCount = 40;
    public Vector2 sparkleSizeRange = new Vector2(30f, 70f);
    public Color[] sparkleColors = new Color[]
    {
        new Color(1f, 0.95f, 0.6f),
        Color.white,
        new Color(1f, 0.85f, 0.3f),
        new Color(0.7f, 0.85f, 1f)
    };

    [Header("Texto del guia (opcional)")]
    public TMP_Text guideText;
    [TextArea] public string textAfter = "Ya le diste el Pawei a mamá Misak, ¡bien hecho!";
    public float textDelay = 0.8f;

    [Header("Guia (cambia de pose al entregar)")]
    public Image guide;                      // la imagen del guia ("Guia")
    public Sprite guideAfter;                // la pose nueva
    public Vector2 guideAfterOffset = Vector2.zero;   // ajuste fino de posicion al cambiar
    public float guideAfterScale = 1f;                // ajuste fino de tamano al cambiar

    [Header("Brillo en el collar de mama (opcional)")]
    public RectTransform collarShine;        // destello que cruza el collar (hijo de una mascara con la forma del collar)
    public float collarShineSeconds = 0.8f;  // lo que tarda en cruzar
    public float collarShineEvery = 3f;      // cada cuantos segundos vuelve a pasar
    public RectTransform[] collarSparkles;   // estrellitas que titilan sobre el collar
    public float collarTwinkleSpeed = 3f;

    [Header("Al terminar")]
    public float finishDelay = 4f;           // segundos despues de llegar el collar
    public UnityEvent onDelivered;           // aqui conectas lo que sigue (otro panel, otra escena...)

    [Header("Sonido (opcional)")]
    public AudioSource audioSource;
    public AudioClip arriveClip;

    private class Piece
    {
        public RectTransform rt;
        public Image img;
        public Vector2 vel;
        public float spin;
        public float rot;
        public float age;
        public float life;
        public Color color;
    }

    private readonly List<Piece> pieces = new List<Piece>();

    private RectTransform mamaRect;
    private RectTransform blinkRect;
    private RectTransform shadowRect;
    private RectTransform guideRect;
    private Image collarShineImage;
    private Vector3[] collarSparkleBase;
    private float collarClock;
    private Vector2 guideBasePos;
    private Vector3 guideBaseScale = Vector3.one;
    private Vector2 mamaBasePos;
    private Vector3 mamaBaseScale = Vector3.one;
    private Vector2 shadowBasePos;
    private bool swapped;
    private float popScale = 1f;

    private bool delivered;
    private bool alive;
    private bool blinking;
    private float aliveTime;
    private float blinkTimer;

    private void Awake()
    {
        if (mama != null)
        {
            mamaRect = mama.rectTransform;
            mamaBasePos = mamaRect.anchoredPosition;
            mamaBaseScale = mamaRect.localScale;
            if (mamaSinCollar != null) mama.sprite = mamaSinCollar;
            SetAlpha(mama, 0f);
        }

        if (blinkLayer != null)
        {
            blinkRect = blinkLayer.rectTransform;
            if (mamaOjosCerrados != null) blinkLayer.sprite = mamaOjosCerrados;
            blinkLayer.raycastTarget = false;
            SetAlpha(blinkLayer, 0f);
        }

        if (shadow != null)
        {
            shadowRect = shadow.rectTransform;
            shadowBasePos = shadowRect.anchoredPosition;
            shadow.raycastTarget = false;
            SetAlpha(shadow, 0f);
        }

        if (guide != null)
        {
            guideRect = guide.rectTransform;
            guideBasePos = guideRect.anchoredPosition;
            guideBaseScale = guideRect.localScale;
        }

        if (collarShine != null)
        {
            collarShineImage = collarShine.GetComponent<Image>();
            if (collarShineImage != null)
            {
                collarShineImage.raycastTarget = false;
                collarShineImage.enabled = false;
            }
        }

        int cs = collarSparkles != null ? collarSparkles.Length : 0;
        collarSparkleBase = new Vector3[cs];
        for (int i = 0; i < cs; i++)
        {
            if (collarSparkles[i] == null) continue;
            collarSparkleBase[i] = collarSparkles[i].localScale;
            collarSparkles[i].localScale = Vector3.zero;     // invisibles hasta que llegue el collar
        }

        if (flash != null) SetAlpha(flash, 0f);
        if (paweiButton != null) paweiButton.onClick.AddListener(OnPaweiPressed);
    }

    private void OnDisable()
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            if (pieces[i].rt != null) Destroy(pieces[i].rt.gameObject);
        }
        pieces.Clear();
    }

    public void OnPaweiPressed()
    {
        if (delivered || pawei == null || mama == null) return;
        delivered = true;
        if (paweiButton != null) paweiButton.interactable = false;
        StartCoroutine(Deliver());
    }

    private IEnumerator Deliver()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // Se apagan los brillos del collar para que no estorben el vuelo
        if (showcase != null) showcase.enabled = false;
        StartCoroutine(FadeOutList());
        StartCoroutine(FadeMama());

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.15f));

        // Vuelo del collar hacia el pecho de mama
        Vector2 p0 = pawei.anchoredPosition;
        Vector2 p2 = target != null ? target.anchoredPosition : p0;
        Vector2 p1 = (p0 + p2) * 0.5f + new Vector2(0f, arcHeight);
        Vector3 s0 = pawei.localScale;
        Vector3 s1 = s0 * endScale;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, flightSeconds);
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            Vector2 a = Vector2.Lerp(p0, p1, e);
            Vector2 b = Vector2.Lerp(p1, p2, e);
            pawei.anchoredPosition = Vector2.Lerp(a, b, e);
            pawei.localScale = Vector3.Lerp(s0, s1, e);
            pawei.localRotation = Quaternion.Euler(0f, 0f, spinDegrees * e);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        // Llegada
        pawei.gameObject.SetActive(false);
        Arrive(p2);

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(textDelay));
        if (guideText != null && !string.IsNullOrEmpty(textAfter)) guideText.text = textAfter;

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(Mathf.Max(0f, finishDelay - textDelay)));
        onDelivered.Invoke();
    }

    private void Arrive(Vector2 where)
    {
        if (mamaConCollar != null) mama.sprite = mamaConCollar;
        swapped = true;

        // El guia cambia de pose justo cuando llega el collar (el destello tapa el cambio)
        if (guide != null && guideAfter != null)
        {
            guide.sprite = guideAfter;
            guideRect.anchoredPosition = guideBasePos + guideAfterOffset;
            guideRect.localScale = guideBaseScale * guideAfterScale;
        }

        StartCoroutine(Pop());
        StartCoroutine(Flash());
        Burst(where);

        if (audioSource != null && arriveClip != null) audioSource.PlayOneShot(arriveClip);

        alive = true;
        aliveTime = 0f;
        collarClock = 0f;
        blinkTimer = 0.9f;
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        float dt = Time.deltaTime;
        UpdatePieces(dt);

        if (!alive || mamaRect == null) return;

        aliveTime += dt;

        // Respira estirandose apenas; los pies se quedan en su sitio
        float breath = 1f + Mathf.Sin(aliveTime * breathSpeed) * breathAmount;
        Vector3 sc0 = mamaBaseScale * (swapped ? swapScale : 1f);
        mamaRect.localScale = new Vector3(sc0.x * popScale, sc0.y * popScale * breath, sc0.z);

        float height = mamaRect.rect.height * sc0.y;
        float feetFix = height * (popScale * breath - 1f) * 0.5f;
        Vector2 basePos = mamaBasePos + (swapped ? swapOffset : Vector2.zero);
        mamaRect.anchoredPosition = basePos + new Vector2(0f, feetFix);

        // La capa de ojos sigue a mama (solo si NO es hija de mama; si es hija, ya se mueve con ella)
        if (blinkRect != null && !blinkRect.IsChildOf(mamaRect))
        {
            blinkRect.anchoredPosition = mamaRect.anchoredPosition + blinkOffset;
            blinkRect.localScale = new Vector3(
                mamaRect.localScale.x * blinkScale,
                mamaRect.localScale.y * blinkScale,
                1f);
            blinkRect.localRotation = mamaRect.localRotation;
        }

        // Brillo sobre el collar: un destello lo cruza cada cierto tiempo y titilan estrellitas
        collarClock += dt;

        if (collarShine != null && collarShineImage != null)
        {
            float start = 0.8f;   // espera a que termine el saltito de llegada
            bool on = false;
            if (collarClock >= start)
            {
                float ct = Mathf.Repeat(collarClock - start, Mathf.Max(collarShineSeconds + 0.1f, collarShineEvery));
                if (ct <= collarShineSeconds)
                {
                    on = true;
                    RectTransform maskRect = collarShine.parent as RectTransform;
                    float w = maskRect != null ? maskRect.rect.width : 100f;
                    float k = ct / Mathf.Max(0.01f, collarShineSeconds);
                    float x = Mathf.Lerp(-w * 0.8f, w * 0.8f, k);
                    collarShine.anchoredPosition = new Vector2(x, collarShine.anchoredPosition.y);
                }
            }
            collarShineImage.enabled = on;
        }

        if (collarSparkles != null)
        {
            for (int i = 0; i < collarSparkles.Length; i++)
            {
                if (collarSparkles[i] == null) continue;
                float s = 0.5f + 0.5f * Mathf.Sin(collarClock * collarTwinkleSpeed + i * 2.1f);
                s *= s;   // titila: casi se apaga y brilla fuerte
                collarSparkles[i].localScale = collarSparkleBase[i] * s;
                collarSparkles[i].localRotation = Quaternion.Euler(0f, 0f, collarClock * 40f * (i % 2 == 0 ? 1f : -1f));
            }
        }

        blinkTimer -= dt;
        if (blinkTimer <= 0f && !blinking && blinkLayer != null)
        {
            StartCoroutine(Blink());
        }
    }

    private IEnumerator Blink()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        blinking = true;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, blinkFadeIn);
            SetAlpha(blinkLayer, Mathf.Clamp01(t));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        SetAlpha(blinkLayer, 1f);

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(blinkHold));

        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, blinkFadeOut);
            SetAlpha(blinkLayer, 1f - Mathf.Clamp01(t));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        SetAlpha(blinkLayer, 0f);

        blinking = false;
        blinkTimer = Random.Range(blinkEvery.x, blinkEvery.y);
    }

    private IEnumerator Pop()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, popSeconds);
            popScale = 1f + 0.06f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        popScale = 1f;
    }

    private IEnumerator Flash()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (flash == null) yield break;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.4f;
            SetAlpha(flash, flashAlpha * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        SetAlpha(flash, 0f);
    }

    private IEnumerator FadeMama()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, mamaFadeSeconds);
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            SetAlpha(mama, e);
            mamaRect.anchoredPosition = Vector2.Lerp(mamaBasePos + new Vector2(slideIn, 0f), mamaBasePos, e);

            if (shadow != null)
            {
                SetAlpha(shadow, shadowAlpha * e);
                shadowRect.anchoredPosition = Vector2.Lerp(shadowBasePos + new Vector2(slideIn, 0f), shadowBasePos, e);
            }
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        SetAlpha(mama, 1f);
        mamaRect.anchoredPosition = mamaBasePos;
        if (shadow != null)
        {
            SetAlpha(shadow, shadowAlpha);
            shadowRect.anchoredPosition = shadowBasePos;
        }
    }

    private IEnumerator FadeOutList()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (fadeOnDelivery == null || fadeOnDelivery.Length == 0) yield break;

        Color[] start = new Color[fadeOnDelivery.Length];
        for (int i = 0; i < fadeOnDelivery.Length; i++)
        {
            if (fadeOnDelivery[i] != null) start[i] = fadeOnDelivery[i].color;
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.5f;
            float k = 1f - Mathf.Clamp01(t);
            for (int i = 0; i < fadeOnDelivery.Length; i++)
            {
                if (fadeOnDelivery[i] == null) continue;
                Color c = start[i];
                c.a = start[i].a * k;
                fadeOnDelivery[i].color = c;
            }
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        for (int i = 0; i < fadeOnDelivery.Length; i++)
        {
            if (fadeOnDelivery[i] != null) fadeOnDelivery[i].gameObject.SetActive(false);
        }
    }

    private void Burst(Vector2 where)
    {
        if (sparkleParent == null || sparkleSprite == null) return;

        for (int i = 0; i < burstCount; i++)
        {
            GameObject go = new GameObject("Estrella", typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(sparkleParent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            float size = Random.Range(sparkleSizeRange.x, sparkleSizeRange.y);
            rt.sizeDelta = new Vector2(size, size);

            float ang = Random.value * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            rt.anchoredPosition = where + dir * Random.Range(10f, 60f);

            Image img = go.GetComponent<Image>();
            img.sprite = sparkleSprite;
            img.raycastTarget = false;

            Color col = Color.white;
            if (sparkleColors != null && sparkleColors.Length > 0)
                col = sparkleColors[Random.Range(0, sparkleColors.Length)];
            img.color = new Color(col.r, col.g, col.b, 0f);

            Piece p = new Piece();
            p.rt = rt;
            p.img = img;
            p.color = col;
            p.vel = dir * Random.Range(250f, 700f);
            p.life = Random.Range(0.9f, 1.6f);
            p.rot = Random.Range(0f, 360f);
            p.spin = Random.Range(-80f, 80f);
            pieces.Add(p);
        }
    }

    private void UpdatePieces(float dt)
    {
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            Piece p = pieces[i];
            p.age += dt;

            if (p.rt == null || p.age >= p.life)
            {
                if (p.rt != null) Destroy(p.rt.gameObject);
                pieces.RemoveAt(i);
                continue;
            }

            float f = p.age / p.life;
            float a = Mathf.Sin(f * Mathf.PI);

            p.vel *= Mathf.Max(0f, 1f - 2.5f * dt);
            p.rt.anchoredPosition += p.vel * dt;
            p.rot += p.spin * dt;
            p.rt.localRotation = Quaternion.Euler(0f, 0f, p.rot);
            p.rt.localScale = Vector3.one * (0.4f + 0.6f * a);
            p.img.color = new Color(p.color.r, p.color.g, p.color.b, a);
        }
    }

    private static void SetAlpha(Graphic g, float alpha)
    {
        Color c = g.color;
        c.a = alpha;
        g.color = c;
    }
}