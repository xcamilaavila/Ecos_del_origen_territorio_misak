using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Escena final del museo, con mucha animacion:
///  1. El museo aparece en GRIS y los trofeos de los niveles 1 y 2 ya estan en sus bases, a todo color.
///  2. Pausa dramatica. Cae el trofeo del nivel 3 con rebote y hay una EXPLOSION de luz y estrellitas:
///     el color invade toda la sala con una franja de luz, el fondo da un golpe de zoom.
///  3. Los tres trofeos flotan con su resplandor, los rayos de luz giran, suben estrellitas por la sala
///     y un destello cruza cada trofeo cada 3 segundos.
///  4. Entran el guia y el jugador, el guia salta de alegria y dice el mensaje final.
///
/// COMO USARLO:
/// 1. Ponlo en "PanelMuseo". Arranca solo cada vez que el panel se enciende (lo enciende Level3Flow).
/// 2. "MuseoGris" va ENCIMA del museo a color, estirado igual. El script lo convierte solo en una imagen que se va vaciando.
/// 3. Todos los objetos con anclas en el CENTRO y Scale 1. Los tamanos se cambian con Width/Height.
/// 4. Los trofeos y los personajes se dejan en el editor EXACTAMENTE donde van al final: el script los trae hasta ahi.
/// 5. Para el destello de cada trofeo: el trofeo lleva un componente Mask y un hijo con la imagen "destello".
/// 6. Los campos que no uses, dejalos vacios.
/// </summary>
public class MuseoFinal : MonoBehaviour
{
    [Header("Museo")]
    public Image museoGris;                  // el museo en gris, encima del museo a color
    public RectTransform museoColor;         // el museo a color (para el golpe de zoom, opcional)
    public RectTransform wave;               // franja de luz en el borde del color (opcional)
    public float colorRevealSeconds = 2.2f;  // lo que tarda el color en invadir la sala
    public float zoomPunch = 0.03f;          // golpe de zoom del fondo al explotar el color (0.03 = 3%)
    public RectTransform rays;               // rayos de luz que giran detras de los trofeos (opcional)
    [Range(0f, 1f)] public float raysMaxAlpha = 0.5f;
    public float raySpin = 8f;

    [Header("Trofeos (en el orden de los niveles)")]
    public RectTransform[] trophies;
    public Image[] glows;                    // un resplandor por trofeo, en el mismo orden (opcional)
    public RectTransform[] shines;           // destello que barre cada trofeo: hijo del trofeo, que lleva Mask (opcional)
    public int startVisibleCount = 2;        // cuantos trofeos ya estan en sus bases al empezar
    public float startDelay = 0.8f;
    public float popSeconds = 0.6f;          // aparicion de los trofeos que ya estaban
    public float betweenStart = 0.35f;
    public float pauseBeforeLast = 1.4f;     // pausa dramatica antes de que caiga el ultimo
    public float dropHeight = 520f;          // de que altura cae el ultimo
    public float dropSeconds = 0.9f;

    [Header("Trofeos flotando")]
    public float floatHeight = 14f;
    public float floatSpeed = 1.8f;
    public float swayDegrees = 1.5f;
    public float pulseAmount = 0.03f;
    public float glowSpin = 20f;
    public float glowPulse = 0.12f;
    [Range(0f, 1f)] public float glowMaxAlpha = 0.8f;
    [Range(0f, 1f)] public float glowIdleFactor = 0.35f;   // brillo antes de la explosion de color

    [Header("Destello que cruza los trofeos")]
    public float sweepSeconds = 0.9f;        // lo que tarda en cruzar un trofeo
    public float sweepEvery = 3f;            // cada cuantos segundos vuelve a pasar
    public float sweepStagger = 0.4f;        // espera entre un trofeo y el siguiente

    [Header("Personajes")]
    public RectTransform guide;
    public RectTransform player;
    public Vector2 guideStartOffset = new Vector2(-1300f, 0f);
    public Vector2 playerStartOffset = new Vector2(1300f, 0f);
    public float slideSeconds = 0.8f;
    public float hopHeight = 45f;

    [Header("Globo final")]
    public GameObject bubble;                // el globo del guia (empieza oculto)
    public TMP_Text bubbleText;
    [TextArea]
    public string finalText = "Como puedes ver, ahora todo este museo está iluminado, pues lograste completar toda la experiencia y ahora la esencia Misak en el museo vive. ¡Felicidades!";
    public float charsPerSecond = 40f;
    public float finishDelay = 5f;
    public UnityEvent onFinished;

    [Header("Estrellitas")]
    public RectTransform sparkleParent;      // objeto vacio estirado, DELANTE de los trofeos
    public Sprite sparkleSprite;
    public float sparklesIdlePerSecond = 3f;     // antes de la explosion de color
    public float sparklesPerSecond = 16f;        // despues
    public int burstCount = 30;                  // al aparecer cada trofeo
    public int bigBurstCount = 60;               // en la explosion de color
    public Vector2 sparkleSizeRange = new Vector2(25f, 65f);
    public Vector2 sparkleLifeRange = new Vector2(2f, 3.5f);
    public float sparkleRiseSpeed = 60f;
    public Color[] sparkleColors = new Color[]
    {
        new Color(1f, 0.95f, 0.6f),
        Color.white,
        new Color(1f, 0.85f, 0.3f),
        new Color(0.7f, 0.85f, 1f)
    };

    [Header("Destello de pantalla (opcional)")]
    public Image flash;                      // imagen blanca a pantalla completa
    [Range(0f, 1f)] public float flashAlpha = 0.45f;     // al aparecer cada trofeo
    [Range(0f, 1f)] public float flashBigAlpha = 0.85f;  // en la explosion de color

    [Header("Sonido (opcional)")]
    public AudioSource audioSource;
    public AudioClip landClip;
    public AudioClip celebrateClip;
    public AudioClip finalClip;

    private class Piece
    {
        public RectTransform rt;
        public Image img;
        public Vector2 vel;
        public float spin;
        public float rot;
        public float age;
        public float life;
        public float drag;
        public Color color;
    }

    private readonly List<Piece> pieces = new List<Piece>();

    private int n;
    private Vector2[] trophyBase;
    private Vector3[] trophyScale;
    private bool[] landed;
    private float[] landTime;
    private Vector2[] glowBasePos;
    private Vector3[] glowBaseScale;
    private Color[] glowBaseColor;
    private Image[] shineImages;

    private Vector2 guideBase, playerBase;
    private Vector3 bubbleBaseScale = Vector3.one;
    private Vector3 grisBaseScale = Vector3.one;
    private Vector3 colorBaseScale = Vector3.one;
    private Image waveImage, raysImage;
    private Color raysBaseColor = Color.white;

    private float clock;
    private float emitAcc;
    private float targetFill = 1f;
    private int landedCount;
    private bool celebrate;
    private float celebrateTime;

    private void Awake()
    {
        n = trophies != null ? trophies.Length : 0;
        trophyBase = new Vector2[n];
        trophyScale = new Vector3[n];
        landed = new bool[n];
        landTime = new float[n];
        glowBasePos = new Vector2[n];
        glowBaseScale = new Vector3[n];
        glowBaseColor = new Color[n];
        shineImages = new Image[n];

        for (int i = 0; i < n; i++)
        {
            if (trophies[i] != null)
            {
                trophyBase[i] = trophies[i].anchoredPosition;
                trophyScale[i] = trophies[i].localScale;
            }
            if (glows != null && i < glows.Length && glows[i] != null)
            {
                glowBasePos[i] = glows[i].rectTransform.anchoredPosition;
                glowBaseScale[i] = glows[i].rectTransform.localScale;
                glowBaseColor[i] = glows[i].color;
            }
            if (shines != null && i < shines.Length && shines[i] != null)
            {
                shineImages[i] = shines[i].GetComponent<Image>();
            }
        }

        if (guide != null) guideBase = guide.anchoredPosition;
        if (player != null) playerBase = player.anchoredPosition;
        if (bubble != null) bubbleBaseScale = bubble.transform.localScale;

        if (wave != null) waveImage = wave.GetComponent<Image>();
        if (rays != null)
        {
            raysImage = rays.GetComponent<Image>();
            if (raysImage != null) raysBaseColor = raysImage.color;
        }

        if (museoColor != null) colorBaseScale = museoColor.localScale;

        if (museoGris != null)
        {
            grisBaseScale = museoGris.rectTransform.localScale;
            museoGris.type = Image.Type.Filled;
            museoGris.fillMethod = Image.FillMethod.Horizontal;
            museoGris.fillOrigin = (int)Image.OriginHorizontal.Right;   // el gris se va quedando a la derecha
            museoGris.raycastTarget = false;
        }
    }

    private void OnEnable()
    {
        clock = 0f;
        emitAcc = 0f;
        landedCount = 0;
        targetFill = 1f;
        celebrate = false;

        if (museoGris != null)
        {
            museoGris.enabled = true;
            museoGris.fillAmount = 1f;
            museoGris.rectTransform.localScale = grisBaseScale;
        }
        if (museoColor != null) museoColor.localScale = colorBaseScale;
        if (waveImage != null) waveImage.enabled = false;
        if (raysImage != null) SetAlpha(raysImage, 0f);

        for (int i = 0; i < n; i++)
        {
            landed[i] = false;
            if (trophies[i] != null) trophies[i].localScale = Vector3.zero;
            if (glows != null && i < glows.Length && glows[i] != null) SetAlpha(glows[i], 0f);
            if (shineImages[i] != null) shineImages[i].enabled = false;
        }

        if (guide != null) guide.anchoredPosition = guideBase + guideStartOffset;
        if (player != null) player.anchoredPosition = playerBase + playerStartOffset;
        if (bubble != null) bubble.SetActive(false);
        if (flash != null) SetAlpha(flash, 0f);

        StartCoroutine(Run());
    }

    private void OnDisable()
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            if (pieces[i].rt != null) Destroy(pieces[i].rt.gameObject);
        }
        pieces.Clear();
    }

    private IEnumerator Run()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(startDelay));

        // Los trofeos de los niveles anteriores ya estan en sus bases, con color, en la sala gris
        int start = Mathf.Clamp(startVisibleCount, 0, n);
        for (int i = 0; i < start; i++)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(TrophyPop(i)));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(betweenStart));
        }

        // Pausa dramatica y cae el trofeo nuevo
        if (start < n) yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(pauseBeforeLast));
        for (int i = start; i < n; i++)
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(TrophyArrive(i)));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(betweenStart * 2f));
        }

        // Espera a que el color termine de invadir la sala
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(colorRevealSeconds + 0.4f));

        // Entran los personajes
        StartCoroutine(SlideIn(guide, guideBase, guideStartOffset));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.25f));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(SlideIn(player, playerBase, playerStartOffset)));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.2f));
        StartCoroutine(Hop(guide, guideBase));
        if (audioSource != null && finalClip != null) audioSource.PlayOneShot(finalClip);

        // Globo final con maquina de escribir
        if (bubble != null)
        {
            bubble.SetActive(true);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(StartCoroutine(PopBubble()));
        }

        if (bubbleText != null)
        {
            bubbleText.text = finalText;
            bubbleText.maxVisibleCharacters = 0;

            float acc = 0f;
            int shown = 0;
            while (shown < finalText.Length)
            {
                acc += Time.deltaTime * charsPerSecond;
                int count = Mathf.Min(finalText.Length, Mathf.FloorToInt(acc));
                if (count != shown)
                {
                    shown = count;
                    bubbleText.maxVisibleCharacters = shown;
                }
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
            bubbleText.maxVisibleCharacters = 99999;
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(finishDelay));
        onFinished.Invoke();
    }

    // Aparicion con rebote de un trofeo que ya estaba en su base
    private IEnumerator TrophyPop(int i)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        RectTransform tr = trophies[i];
        if (tr == null) yield break;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, popSeconds);
            tr.anchoredPosition = trophyBase[i];
            tr.localScale = trophyScale[i] * EaseOutBack(Mathf.Clamp01(t));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        tr.localScale = trophyScale[i];
        landed[i] = true;
        landTime[i] = clock;
        landedCount++;

        Burst(trophyBase[i] + new Vector2(0f, tr.rect.height * 0.15f), burstCount);
        if (audioSource != null && landClip != null) audioSource.PlayOneShot(landClip);

        if (landedCount >= n) Celebrate();
    }

    // El trofeo nuevo cae desde arriba con rebote
    private IEnumerator TrophyArrive(int i)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        RectTransform tr = trophies[i];
        if (tr == null) yield break;

        Vector2 basePos = trophyBase[i];
        Vector3 baseScale = trophyScale[i];

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, dropSeconds);
            float e = Mathf.Clamp01(t);
            float y = Mathf.Lerp(dropHeight, 0f, EaseOutBounce(e));
            tr.anchoredPosition = basePos + new Vector2(0f, y);
            tr.localScale = baseScale * Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(e * 2f));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        tr.anchoredPosition = basePos;
        tr.localScale = baseScale;
        landed[i] = true;
        landTime[i] = clock;
        landedCount++;

        Burst(basePos + new Vector2(0f, tr.rect.height * 0.15f), burstCount);
        StartCoroutine(Flash(flashAlpha));
        if (audioSource != null && landClip != null) audioSource.PlayOneShot(landClip);

        if (landedCount >= n) Celebrate();
    }

    // Explosion de luz: el color invade la sala
    private void Celebrate()
    {
        if (celebrate) return;
        celebrate = true;
        celebrateTime = clock;
        targetFill = 0f;

        StartCoroutine(Flash(flashBigAlpha));
        StartCoroutine(Punch());

        for (int i = 0; i < n; i++)
        {
            if (trophies[i] != null)
                Burst(trophyBase[i] + new Vector2(0f, trophies[i].rect.height * 0.15f), bigBurstCount / Mathf.Max(1, n));
        }
        if (n > 0 && trophies[n - 1] != null)
            Burst(trophyBase[n - 1], bigBurstCount / 2);

        if (audioSource != null && celebrateClip != null) audioSource.PlayOneShot(celebrateClip);
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        float dt = Time.deltaTime;
        clock += dt;

        float celebrateF = celebrate ? Mathf.Clamp01((clock - celebrateTime) / 1f) : 0f;

        // El color invade la sala de izquierda a derecha con una franja de luz
        if (museoGris != null && museoGris.enabled)
        {
            float speed = 1f / Mathf.Max(0.05f, colorRevealSeconds);
            museoGris.fillAmount = Mathf.MoveTowards(museoGris.fillAmount, targetFill, speed * dt);

            bool moving = museoGris.fillAmount > targetFill + 0.001f && museoGris.fillAmount < 0.999f;
            if (wave != null && waveImage != null)
            {
                float w = museoGris.rectTransform.rect.width;
                float x = -w * 0.5f + (1f - museoGris.fillAmount) * w;
                wave.anchoredPosition = new Vector2(x, wave.anchoredPosition.y);
                waveImage.enabled = moving;
            }

            if (museoGris.fillAmount <= 0.001f)
            {
                museoGris.enabled = false;
                if (waveImage != null) waveImage.enabled = false;
            }
        }

        // Rayos de luz detras de los trofeos (solo despues de la explosion)
        if (rays != null && raysImage != null)
        {
            rays.localRotation = Quaternion.Euler(0f, 0f, -clock * raySpin);
            Color c = raysBaseColor;
            c.a = raysMaxAlpha * celebrateF * (0.85f + 0.15f * Mathf.Sin(clock * 1.7f));
            raysImage.color = c;
        }

        // Trofeos flotando, resplandor y destello que los cruza
        for (int i = 0; i < n; i++)
        {
            if (!landed[i] || trophies[i] == null) continue;

            float lt = clock - landTime[i];
            float bob = Mathf.Sin(lt * floatSpeed + i * 1.3f) * floatHeight;
            trophies[i].anchoredPosition = trophyBase[i] + new Vector2(0f, bob);
            trophies[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(lt * floatSpeed * 0.7f + i) * swayDegrees);
            float p = 1f + Mathf.Sin(lt * 2.2f + i) * pulseAmount;
            trophies[i].localScale = trophyScale[i] * p;

            if (glows != null && i < glows.Length && glows[i] != null)
            {
                RectTransform g = glows[i].rectTransform;
                Color c = glowBaseColor[i];
                c.a = Mathf.Clamp01(lt / 0.6f) * glowMaxAlpha * Mathf.Lerp(glowIdleFactor, 1f, celebrateF);
                glows[i].color = c;
                g.anchoredPosition = glowBasePos[i] + new Vector2(0f, bob);
                g.localRotation = Quaternion.Euler(0f, 0f, -lt * glowSpin * (i % 2 == 0 ? 1f : -1f));
                g.localScale = glowBaseScale[i] * (1f + Mathf.Sin(lt * 2.2f + i) * glowPulse);
            }

            // El destello cruza cada trofeo cada "sweepEvery" segundos, uno tras otro
            if (shines != null && i < shines.Length && shines[i] != null && shineImages[i] != null)
            {
                float t0 = (clock - celebrateTime) - i * sweepStagger;
                bool on = false;
                if (celebrate && t0 >= 0f)
                {
                    float ct = Mathf.Repeat(t0, Mathf.Max(sweepSeconds + 0.1f, sweepEvery));
                    if (ct <= sweepSeconds)
                    {
                        on = true;
                        float k = ct / Mathf.Max(0.01f, sweepSeconds);
                        float w = trophies[i].rect.width;
                        float x = Mathf.Lerp(-w * 0.8f, w * 0.8f, k);
                        shines[i].anchoredPosition = new Vector2(x, shines[i].anchoredPosition.y);
                    }
                }
                shineImages[i].enabled = on;
            }
        }

        // Estrellitas por toda la sala
        if (sparkleParent != null && sparkleSprite != null && landedCount > 0)
        {
            float rate = Mathf.Lerp(sparklesIdlePerSecond, sparklesPerSecond, celebrateF);
            emitAcc += rate * dt;
            while (emitAcc >= 1f)
            {
                emitAcc -= 1f;
                Rect r = sparkleParent.rect;
                Vector2 pos = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));
                SpawnSparkle(pos, false);
            }
        }

        UpdatePieces(dt);
    }

    // Golpe de zoom del fondo cuando explota el color
    private IEnumerator Punch()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.7f;
            float k = 1f + zoomPunch * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            if (museoGris != null) museoGris.rectTransform.localScale = grisBaseScale * k;
            if (museoColor != null) museoColor.localScale = colorBaseScale * k;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        if (museoGris != null) museoGris.rectTransform.localScale = grisBaseScale;
        if (museoColor != null) museoColor.localScale = colorBaseScale;
    }

    private IEnumerator SlideIn(RectTransform rt, Vector2 basePos, Vector2 offset)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (rt == null) yield break;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, slideSeconds);
            float e = EaseOutBack(Mathf.Clamp01(t));
            rt.anchoredPosition = Vector2.LerpUnclamped(basePos + offset, basePos, e);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        rt.anchoredPosition = basePos;
    }

    private IEnumerator Hop(RectTransform rt, Vector2 basePos)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (rt == null) yield break;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.7f;
            float k = Mathf.Clamp01(t);
            float h = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * hopHeight * (1f - k);
            rt.anchoredPosition = basePos + new Vector2(0f, h);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        rt.anchoredPosition = basePos;
    }

    private IEnumerator PopBubble()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Transform bt = bubble.transform;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.35f;
            bt.localScale = bubbleBaseScale * EaseOutBack(Mathf.Clamp01(t));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        bt.localScale = bubbleBaseScale;
    }

    private IEnumerator Flash(float peak)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (flash == null) yield break;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.45f;
            SetAlpha(flash, peak * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        SetAlpha(flash, 0f);
    }

    private void Burst(Vector2 where, int count)
    {
        if (sparkleParent == null || sparkleSprite == null) return;
        for (int i = 0; i < count; i++) SpawnSparkle(where, true);
    }

    private void SpawnSparkle(Vector2 pos, bool burst)
    {
        GameObject go = new GameObject("Estrella", typeof(RectTransform), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(sparkleParent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        float size = Random.Range(sparkleSizeRange.x, sparkleSizeRange.y);
        rt.sizeDelta = new Vector2(size, size);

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
        p.rot = Random.Range(0f, 360f);
        p.spin = Random.Range(-70f, 70f);

        if (burst)
        {
            float ang = Random.value * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            rt.anchoredPosition = pos + dir * Random.Range(10f, 80f);
            p.vel = dir * Random.Range(250f, 700f);
            p.life = Random.Range(0.9f, 1.6f);
            p.drag = 2.5f;
        }
        else
        {
            rt.anchoredPosition = pos;
            p.vel = new Vector2(Random.Range(-15f, 15f), sparkleRiseSpeed * Random.Range(0.6f, 1.2f));
            p.life = Random.Range(sparkleLifeRange.x, sparkleLifeRange.y);
            p.drag = 0f;
        }

        pieces.Add(p);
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

            if (p.drag > 0f) p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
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

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = x - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    private static float EaseOutBounce(float x)
    {
        const float n1 = 7.5625f;
        const float d1 = 2.75f;
        if (x < 1f / d1) return n1 * x * x;
        if (x < 2f / d1) { x -= 1.5f / d1; return n1 * x * x + 0.75f; }
        if (x < 2.5f / d1) { x -= 2.25f / d1; return n1 * x * x + 0.9375f; }
        x -= 2.625f / d1;
        return n1 * x * x + 0.984375f;
    }
}
