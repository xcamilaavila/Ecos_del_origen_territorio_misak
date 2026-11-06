using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Anima la escena del Pawei terminado: el collar aparece con rebote, flota suavemente,
/// tiene un resplandor dorado que gira detras, estrellitas fijas que titilan,
/// estrellitas que suben alrededor y un destello que lo barre cada cierto tiempo.
///
/// COMO USARLO:
/// 1. Ponlo en el objeto que contiene la escena del collar (ej: "EscenaPawei").
///    Arranca solo cada vez que ese objeto se enciende.
/// 2. Arrastra los elementos a los campos. Los que no uses, dejalos vacios.
/// 3. IMPORTANTE: el tamano de cada imagen se cambia con Width/Height, NO con Scale (Scale debe ser 1).
/// 4. Todas las imagenes (collar, resplandor, estrellas) deben tener las anclas en el CENTRO.
/// </summary>
public class PaweiShowcase : MonoBehaviour
{
    [Header("Elementos (los que no uses, dejalos vacios)")]
    public RectTransform pawei;              // el collar
    public RectTransform glow;               // resplandor dorado detras del collar (va ANTES del collar en la Hierarchy)
    public RectTransform shine;              // destello diagonal que barre el collar (hijo del collar, con Mask en el collar)
    public RectTransform[] twinklers;        // estrellitas que pones tu a mano y titilan
    public RectTransform sparkleParent;      // objeto vacio, estirado, DESPUES del collar (aqui nacen las estrellitas)
    public Sprite sparkleSprite;             // imagen de la estrellita de 4 puntas

    [Header("Entrada")]
    public float startDelay = 0.3f;          // espera antes de aparecer
    public float introSeconds = 0.9f;        // lo que dura el rebote de entrada
    public int burstCount = 30;              // estrellitas que explotan al aparecer

    [Header("Movimiento continuo del collar")]
    public float floatHeight = 14f;          // cuanto sube y baja
    public float floatSpeed = 1.6f;
    public float swayDegrees = 2f;           // balanceo leve
    public float pulseAmount = 0.03f;        // cuanto late (0.03 = 3%)
    public float pulseSpeed = 2.2f;

    [Header("Resplandor de fondo")]
    public float glowSpin = 20f;             // grados por segundo
    public float glowPulse = 0.12f;          // cuanto late el resplandor
    [Range(0f, 1f)] public float glowMaxAlpha = 0.9f;

    [Header("Estrellitas fijas")]
    public float twinkleSpeed = 3f;

    [Header("Destello que barre el collar (opcional)")]
    public float sweepSeconds = 1.1f;        // lo que tarda en cruzar
    public float sweepEvery = 3f;            // pausa entre un destello y otro

    [Header("Estrellitas que suben")]
    public float sparklesPerSecond = 10f;
    public Vector2 sparkleSizeRange = new Vector2(30f, 70f);
    public Vector2 sparkleLifeRange = new Vector2(1.2f, 2.2f);
    public float sparkleRiseSpeed = 40f;
    public Color[] sparkleColors = new Color[]
    {
        new Color(1f, 0.95f, 0.6f),
        Color.white,
        new Color(1f, 0.85f, 0.3f),
        new Color(0.7f, 0.85f, 1f)
    };

    [Header("Sonido (opcional)")]
    public AudioSource audioSource;
    public AudioClip chimeClip;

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

    private Vector2 paweiBasePos;
    private Vector3 paweiBaseScale = Vector3.one;
    private Vector3 glowBaseScale = Vector3.one;
    private Image glowImage;
    private Color glowBaseColor = Color.white;
    private Image shineImage;
    private Vector3[] twinkleBase;

    private float age;
    private float emitAcc;
    private bool introStarted;

    private void Awake()
    {
        if (pawei != null)
        {
            paweiBasePos = pawei.anchoredPosition;
            paweiBaseScale = pawei.localScale;
        }

        if (glow != null)
        {
            glowBaseScale = glow.localScale;
            glowImage = glow.GetComponent<Image>();
            if (glowImage != null) glowBaseColor = glowImage.color;
        }

        if (shine != null) shineImage = shine.GetComponent<Image>();

        int n = twinklers != null ? twinklers.Length : 0;
        twinkleBase = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            if (twinklers[i] != null) twinkleBase[i] = twinklers[i].localScale;
        }
    }

    private void OnEnable()
    {
        age = 0f;
        emitAcc = 0f;
        introStarted = false;

        if (pawei != null)
        {
            pawei.anchoredPosition = paweiBasePos;
            pawei.localRotation = Quaternion.identity;
            pawei.localScale = Vector3.zero;
        }

        if (glow != null)
        {
            glow.localScale = Vector3.zero;
            SetGlowAlpha(0f);
        }

        if (shineImage != null) shineImage.enabled = false;

        if (twinklers != null)
        {
            for (int i = 0; i < twinklers.Length; i++)
            {
                if (twinklers[i] != null) twinklers[i].localScale = Vector3.zero;
            }
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            if (pieces[i].rt != null) Destroy(pieces[i].rt.gameObject);
        }
        pieces.Clear();
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        float dt = Time.deltaTime;
        age += dt;
        float t = age - startDelay;
        if (t < 0f) return;

        if (!introStarted)
        {
            introStarted = true;
            if (burstCount > 0) Burst();
            if (audioSource != null && chimeClip != null) audioSource.PlayOneShot(chimeClip);
        }

        float intro = Mathf.Clamp01(t / Mathf.Max(0.01f, introSeconds));
        float pop = EaseOutBack(intro);

        // Collar: rebote de entrada, flotar, balanceo y latido
        if (pawei != null)
        {
            float bob = Mathf.Sin(t * floatSpeed) * floatHeight * intro;
            pawei.anchoredPosition = paweiBasePos + new Vector2(0f, bob);
            pawei.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * floatSpeed * 0.7f) * swayDegrees * intro);
            float pulse = 1f + Mathf.Sin(t * pulseSpeed) * pulseAmount * intro;
            pawei.localScale = paweiBaseScale * (pop * pulse);
        }

        // Resplandor: gira, late y se enciende
        if (glow != null)
        {
            glow.localRotation = Quaternion.Euler(0f, 0f, -t * glowSpin);
            float gs = 1f + Mathf.Sin(t * pulseSpeed) * glowPulse;
            glow.localScale = glowBaseScale * (gs * Mathf.Lerp(0.6f, 1f, intro));
            SetGlowAlpha(glowMaxAlpha * intro);
        }

        // Estrellitas fijas: titilan
        if (twinklers != null)
        {
            for (int i = 0; i < twinklers.Length; i++)
            {
                RectTransform r = twinklers[i];
                if (r == null) continue;
                float s = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * twinkleSpeed + i * 1.7f));
                r.localScale = twinkleBase[i] * (s * intro);
                r.localRotation = Quaternion.Euler(0f, 0f, t * 15f * (i % 2 == 0 ? 1f : -1f));
            }
        }

        // Destello que barre el collar
        if (shine != null && pawei != null && shineImage != null)
        {
            float cycle = Mathf.Max(0.1f, sweepSeconds + sweepEvery);
            float ct = Mathf.Repeat(t - introSeconds, cycle);
            bool sweeping = t > introSeconds && ct <= sweepSeconds;
            shineImage.enabled = sweeping;
            if (sweeping)
            {
                float k = ct / Mathf.Max(0.01f, sweepSeconds);
                float w = pawei.rect.width;
                float x = Mathf.Lerp(-w * 0.8f, w * 0.8f, k);
                shine.anchoredPosition = new Vector2(x, shine.anchoredPosition.y);
            }
        }

        // Estrellitas que nacen alrededor del collar
        if (sparkleParent != null && sparkleSprite != null && pawei != null)
        {
            emitAcc += sparklesPerSecond * dt * intro;
            while (emitAcc >= 1f)
            {
                emitAcc -= 1f;
                SpawnSparkle(false);
            }
        }

        UpdatePieces(dt);
    }

    private void Burst()
    {
        if (sparkleParent == null || sparkleSprite == null || pawei == null) return;
        for (int i = 0; i < burstCount; i++) SpawnSparkle(true);
    }

    private void SpawnSparkle(bool burst)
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

        Piece p = new Piece();
        p.rt = rt;
        p.img = img;
        p.color = col;
        p.rot = Random.Range(0f, 360f);
        p.spin = Random.Range(-60f, 60f);

        float halfW = pawei.rect.width * paweiBaseScale.x * 0.5f;
        float halfH = pawei.rect.height * paweiBaseScale.y * 0.5f;

        if (burst)
        {
            float ang = Random.value * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            rt.anchoredPosition = paweiBasePos + dir * Random.Range(20f, 120f);
            p.vel = dir * Random.Range(250f, 650f);
            p.life = Random.Range(0.8f, 1.5f);
            p.drag = 2.5f;
        }
        else
        {
            rt.anchoredPosition = paweiBasePos + new Vector2(
                Random.Range(-halfW, halfW),
                Random.Range(-halfH, halfH));
            p.vel = new Vector2(Random.Range(-12f, 12f), sparkleRiseSpeed * Random.Range(0.6f, 1.2f));
            p.life = Random.Range(sparkleLifeRange.x, sparkleLifeRange.y);
            p.drag = 0f;
        }

        img.color = new Color(col.r, col.g, col.b, 0f);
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
            float a = Mathf.Sin(f * Mathf.PI);   // aparece, brilla y se desvanece

            if (p.drag > 0f) p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
            p.rt.anchoredPosition += p.vel * dt;

            p.rot += p.spin * dt;
            p.rt.localRotation = Quaternion.Euler(0f, 0f, p.rot);
            p.rt.localScale = Vector3.one * (0.4f + 0.6f * a);
            p.img.color = new Color(p.color.r, p.color.g, p.color.b, a);
        }
    }

    private void SetGlowAlpha(float alpha)
    {
        if (glowImage == null) return;
        Color c = glowBaseColor;
        c.a = alpha;
        glowImage.color = c;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = x - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
