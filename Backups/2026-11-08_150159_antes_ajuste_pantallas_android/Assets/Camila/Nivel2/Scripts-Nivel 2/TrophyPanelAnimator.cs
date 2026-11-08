using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Anima el panel de "trofeo desbloqueado".
/// Se ejecuta solo cada vez que el panel se enciende:
/// 1) el panel aparece suavemente
/// 2) el titulo cae desde arriba
/// 3) los trofeos "saltan" uno por uno (el nuevo con mas fuerza y con destello)
/// 4) los conos de fiesta lanzan confeti y despues cae lluvia de confeti
/// 5) aparece el boton "Continuar" y late suavemente
///
/// Ponlo en el objeto raiz del panel (PanelTrofeo). Los elementos que no uses, dejalos vacios.
/// IMPORTANTE: el tamano de cada elemento se cambia con Width/Height, NO con Scale (Scale debe ser 1).
///
/// NOVEDAD: el destello (Glow) y los "Extra Glows" empiezan invisibles y aparecen SOLO cuando sale el trofeo del centro.
/// Si Glow esta vacio, el script busca solo un hijo llamado "Brillo_Trofeo".
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class TrophyPanelAnimator : MonoBehaviour
{
    [Header("Elementos del panel")]
    public RectTransform title;              // titulo del panel
    public RectTransform trophyLeft;         // trofeo de la izquierda
    public RectTransform trophyRight;        // trofeo de la derecha
    public RectTransform trophyCenter;       // trofeo nuevo (el del centro)
    public RectTransform glow;               // destello detras del trofeo nuevo
    public RectTransform[] extraGlows;       // otros destellos que deben salir SOLO con el trofeo del centro
    public RectTransform coneLeft;           // cono de fiesta izquierdo
    public RectTransform coneRight;          // cono de fiesta derecho
    public RectTransform button;             // boton "Continuar a la siguiente seccion"

    [Header("Tiempos")]
    public float startDelay = 0.2f;
    public float stepDelay = 0.25f;

    [Header("Movimiento continuo")]
    public float glowSpin = 25f;             // grados por segundo del destello
    public float floatHeight = 10f;          // cuanto sube y baja el trofeo nuevo
    public float floatSpeed = 2f;
    public float buttonPulse = 0.05f;        // cuanto late el boton (0.05 = 5%)
    public bool keepGlowOn = true;           // el destello se queda encendido para siempre despues de aparecer
    public float glowBreath = 0.06f;         // cuanto "respira" el destello sin apagarse (0.06 = 6%)

    [Header("Confeti")]
    public RectTransform confettiParent;     // objeto que cubre toda la pantalla (va delante de los trofeos)
    public int burstCount = 40;              // piezas que lanza cada cono
    public float rainSeconds = 4f;           // cuanto tiempo llueve confeti
    public float rainPerSecond = 25f;
    public Vector2 pieceSize = new Vector2(14f, 26f);
    public Color[] confettiColors = new Color[]
    {
        new Color(1f, 0.35f, 0.35f),
        new Color(0.3f, 0.6f, 1f),
        new Color(1f, 0.85f, 0.2f),
        Color.white,
        new Color(0.4f, 1f, 0.5f)
    };

    [Header("Sonidos (opcional)")]
    public AudioSource audioSource;
    public AudioClip popClip;
    public AudioClip trophyClip;

    private class Saved
    {
        public Vector2 pos;
        public Vector3 scale;
    }

    private class Piece
    {
        public RectTransform rt;
        public Image img;
        public Vector2 vel;
        public float spin;
        public float age;
        public float life;
        public float sway;
    }

    private readonly Dictionary<RectTransform, Saved> saved = new Dictionary<RectTransform, Saved>();
    private readonly List<Piece> pieces = new List<Piece>();
    private CanvasGroup panelGroup;
    private bool idle;
    private bool glowOn;
    private float glowOnTime;
    private readonly Dictionary<RectTransform, float> baseAlpha = new Dictionary<RectTransform, float>();

    private void Awake()
    {
        panelGroup = GetComponent<CanvasGroup>();

        // Si el campo Glow quedo vacio (pasa al copiar el panel entre escenas), lo busca por nombre
        if (glow == null)
        {
            Transform g = transform.Find("Brillo_Trofeo");
            if (g != null) glow = g as RectTransform;
        }

        // Guarda como estaba puesto cada elemento en el editor
        Remember(title); Remember(trophyLeft); Remember(trophyRight); Remember(trophyCenter);
        Remember(glow); Remember(coneLeft); Remember(coneRight); Remember(button);

        if (extraGlows != null)
        {
            for (int i = 0; i < extraGlows.Length; i++) Remember(extraGlows[i]);
        }
    }

    private void Remember(RectTransform rt)
    {
        if (rt == null || saved.ContainsKey(rt)) return;
        saved[rt] = new Saved { pos = rt.anchoredPosition, scale = rt.localScale };

        Image im = rt.GetComponent<Image>();
        baseAlpha[rt] = (im != null && im.color.a > 0.05f) ? im.color.a : 1f;
    }

    private void OnEnable()
    {
        idle = false;
        glowOn = false;
        panelGroup.alpha = 0f;

        // Todo empieza escondido (escala 0) y en su lugar
        foreach (var kv in saved)
        {
            kv.Key.anchoredPosition = kv.Value.pos;
            kv.Key.localScale = Vector3.zero;
        }

        StartCoroutine(Sequence());
    }

    private void OnDisable()
    {
        foreach (var p in pieces)
            if (p.rt != null) Destroy(p.rt.gameObject);
        pieces.Clear();
    }

    private IEnumerator Sequence()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // 1) El panel aparece
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Fade(0.25f));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(startDelay));

        // 2) El titulo cae desde arriba
        if (title != null) yield return global::Santiago.Pausa.PausaGlobal.Esperar(Drop(title, 450f, 0.6f));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(stepDelay * 0.5f));

        // 3) Trofeos
        if (trophyLeft != null) { Play(popClip); StartCoroutine(Pop(trophyLeft, 0.45f, 1.7f)); }
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(stepDelay));

        if (trophyRight != null) { Play(popClip); StartCoroutine(Pop(trophyRight, 0.45f, 1.7f)); }
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(stepDelay));

        // El trofeo nuevo: los destellos y el salto grande salen JUNTOS, recien ahora
        glowOn = true;
        glowOnTime = Time.time;
        if (glow != null) StartCoroutine(Pop(glow, 0.8f, 1.2f));
        if (extraGlows != null)
        {
            for (int i = 0; i < extraGlows.Length; i++)
            {
                if (extraGlows[i] != null && extraGlows[i] != glow)
                    StartCoroutine(Pop(extraGlows[i], 0.8f, 1.2f));
            }
        }
        if (trophyCenter != null) { Play(trophyClip); StartCoroutine(Pop(trophyCenter, 0.7f, 2.4f)); }
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.6f));

        // 4) Conos y confeti
        if (coneLeft != null) { StartCoroutine(Pop(coneLeft, 0.4f, 2f)); Burst(coneLeft, 1f); }
        if (coneRight != null) { StartCoroutine(Pop(coneRight, 0.4f, 2f)); Burst(coneRight, -1f); }
        StartCoroutine(Rain());
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.5f));

        // 5) Boton
        if (button != null) yield return global::Santiago.Pausa.PausaGlobal.Esperar(Rise(button, 120f, 0.5f));

        idle = true;
    }

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        float dt = Time.deltaTime;

        if (glow != null) glow.Rotate(0f, 0f, -glowSpin * dt);

        if (extraGlows != null)
        {
            for (int i = 0; i < extraGlows.Length; i++)
            {
                if (extraGlows[i] != null && extraGlows[i] != glow)
                    extraGlows[i].Rotate(0f, 0f, -glowSpin * dt);
            }
        }

        if (idle)
        {
            // El trofeo nuevo flota suavemente
            if (trophyCenter != null && saved.ContainsKey(trophyCenter))
                trophyCenter.anchoredPosition = saved[trophyCenter].pos +
                    new Vector2(0f, Mathf.Sin(Time.time * floatSpeed) * floatHeight);

            // El boton late
            if (button != null && saved.ContainsKey(button))
                button.localScale = saved[button].scale * (1f + Mathf.Sin(Time.time * 3f) * buttonPulse);
        }

        UpdatePieces(dt);
    }

    // Se ejecuta DESPUES de todos los demas scripts: asi el destello se queda encendido
    // aunque otro script (o animacion) intente apagarlo o cambiarle la transparencia.
    private void LateUpdate()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!keepGlowOn || !glowOn) return;

        KeepOn(glow);
        if (extraGlows != null)
        {
            for (int i = 0; i < extraGlows.Length; i++)
            {
                if (extraGlows[i] != glow) KeepOn(extraGlows[i]);
            }
        }
    }

    private void KeepOn(RectTransform g)
    {
        if (g == null || !saved.ContainsKey(g)) return;

        if (!g.gameObject.activeSelf) g.gameObject.SetActive(true);

        CanvasGroup cg = g.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = 1f;

        Image img = g.GetComponent<Image>();
        if (img != null)
        {
            Color c = img.color;
            c.a = baseAlpha.ContainsKey(g) ? baseAlpha[g] : 1f;
            img.color = c;
        }

        // Cuando termina el rebote de aparicion, el destello "respira" suavemente sin apagarse
        if (Time.time - glowOnTime >= 0.85f)
        {
            float breath = 1f + Mathf.Sin(Time.time * 2f) * glowBreath;
            g.localScale = saved[g].scale * breath;
        }
    }

    // ---------- Animaciones ----------

    private IEnumerator Fade(float duration)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            panelGroup.alpha = Mathf.Clamp01(t / duration);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        panelGroup.alpha = 1f;
    }

    // Crece desde 0 con un pequeno rebote
    private IEnumerator Pop(RectTransform rt, float duration, float overshoot)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Vector3 target = saved[rt].scale;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = EaseOutBack(Mathf.Clamp01(t / duration), overshoot);
            rt.localScale = target * Mathf.Max(0f, k);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        rt.localScale = target;
    }

    // Cae desde arriba hasta su lugar
    private IEnumerator Drop(RectTransform rt, float offset, float duration)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Saved s = saved[rt];
        rt.localScale = s.scale;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = EaseOutBack(Mathf.Clamp01(t / duration), 1.2f);
            rt.anchoredPosition = s.pos + new Vector2(0f, offset * (1f - k));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        rt.anchoredPosition = s.pos;
    }

    // Sube desde abajo hasta su lugar
    private IEnumerator Rise(RectTransform rt, float offset, float duration)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        Saved s = saved[rt];
        rt.localScale = s.scale;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            float k = 1f - Mathf.Pow(1f - p, 3f);
            rt.anchoredPosition = s.pos - new Vector2(0f, offset * (1f - k));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
        rt.anchoredPosition = s.pos;
    }

    private static float EaseOutBack(float t, float s)
    {
        t -= 1f;
        return t * t * ((s + 1f) * t + s) + 1f;
    }

    private void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    // ---------- Confeti ----------

    // Lanza confeti hacia arriba desde un cono
    private void Burst(RectTransform cone, float dirX)
    {
        if (confettiParent == null) return;
        Vector2 origin = confettiParent.InverseTransformPoint(cone.position);

        for (int i = 0; i < burstCount; i++)
        {
            Vector2 vel = new Vector2(dirX * Random.Range(100f, 700f), Random.Range(500f, 1200f));
            SpawnPiece(origin + Random.insideUnitCircle * 20f, vel, Random.Range(2f, 3.5f));
        }
    }

    // Lluvia de confeti desde arriba
    private IEnumerator Rain()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (confettiParent == null) yield break;

        float timer = 0f;
        float carry = 0f;
        while (timer < rainSeconds)
        {
            float dt = Time.deltaTime;
            timer += dt;
            carry += rainPerSecond * dt;

            while (carry >= 1f)
            {
                carry -= 1f;
                float halfW = confettiParent.rect.width * 0.5f;
                float topY = confettiParent.rect.height * 0.5f + 40f;
                Vector2 pos = new Vector2(Random.Range(-halfW, halfW), topY);
                Vector2 vel = new Vector2(Random.Range(-40f, 40f), -Random.Range(150f, 300f));
                SpawnPiece(pos, vel, Random.Range(4f, 6f));
            }
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }

    private void SpawnPiece(Vector2 pos, Vector2 vel, float life)
    {
        if (confettiParent == null || confettiColors == null || confettiColors.Length == 0) return;

        GameObject go = new GameObject("Confeti", typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(confettiParent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = pieceSize * Random.Range(0.7f, 1.3f);
        rt.anchoredPosition = pos;
        rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.color = confettiColors[Random.Range(0, confettiColors.Length)];

        pieces.Add(new Piece
        {
            rt = rt,
            img = img,
            vel = vel,
            spin = Random.Range(-360f, 360f),
            life = life,
            sway = Random.Range(0f, 6.28f)
        });
    }

    private void UpdatePieces(float dt)
    {
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            Piece p = pieces[i];
            if (p.rt == null) { pieces.RemoveAt(i); continue; }

            p.age += dt;
            if (p.age >= p.life)
            {
                Destroy(p.rt.gameObject);
                pieces.RemoveAt(i);
                continue;
            }

            // Cae con gravedad, con un limite de velocidad, y se mece un poco
            p.vel.y = Mathf.Max(p.vel.y - 900f * dt, -450f);
            p.vel.x *= (1f - 0.8f * dt);

            Vector2 pos = p.rt.anchoredPosition;
            pos += p.vel * dt;
            pos.x += Mathf.Sin(p.age * 3f + p.sway) * 40f * dt;
            p.rt.anchoredPosition = pos;
            p.rt.Rotate(0f, 0f, p.spin * dt);

            // Se desvanece al final
            float fade = Mathf.Clamp01((p.life - p.age) / (p.life * 0.25f));
            Color c = p.img.color;
            c.a = fade;
            p.img.color = c;
        }
    }
}