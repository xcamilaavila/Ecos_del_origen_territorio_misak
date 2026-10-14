using UnityEngine;
using System.Collections.Generic;

public class LineaSegmentos : MonoBehaviour
{
    [Header("Referencias")]
    public TijerasOvejas tijeras;
    public GameManagerOveja manager;

    [Header("Sonido al completar línea")]
    public AudioClip sonidoCompletado;
    [Range(0f, 1f)] public float volumenCompletado = 1f;

    private List<SegmentoCorte> segmentos = new List<SegmentoCorte>();
    private int indiceActual = 0;
    private bool iniciada = false;
    private bool completada = false;

    public bool Completada => completada;
    public bool Iniciada => iniciada;

    void Awake()
    {
        segmentos.Clear();
        for (int i = 0; i < transform.childCount; i++)
        {
            var s = transform.GetChild(i).GetComponent<SegmentoCorte>();
            if (s != null)
            {
                s.linea = this;
                segmentos.Add(s);
            }
        }
    }

    void OnEnable()
    {
        completada = false;
        iniciada = false;
        indiceActual = 0;
        foreach (var s in segmentos) if (s) s.Reaparecer();
    }

    void Update()
    {
        if (completada) return;

        bool down = false, held = false, up = false;
        Vector2 screenPos = Vector2.zero;

#if UNITY_EDITOR || UNITY_STANDALONE
        down = Input.GetMouseButtonDown(0);
        held = Input.GetMouseButton(0);
        up = Input.GetMouseButtonUp(0);
        screenPos = Input.mousePosition;
#else
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            down = t.phase == TouchPhase.Began;
            held = t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary;
            up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            screenPos = t.position;
        }
#endif

        Vector3 mundo = ScreenADestino(screenPos);

        if (!iniciada)
        {
            if (down && segmentos.Count > 0 && TocaSegmento(mundo, segmentos[0]))
            {
                iniciada = true;
                indiceActual = 0;
                if (tijeras) { tijeras.Mostrar(true); tijeras.MoverA(mundo); }
            }
            return;
        }

        if (held)
        {
            if (tijeras) tijeras.MoverA(mundo);

            if (indiceActual < segmentos.Count && TocaSegmento(mundo, segmentos[indiceActual]))
            {
                segmentos[indiceActual].Desaparecer();
                indiceActual++;
                if (indiceActual >= segmentos.Count) Completar();
            }
        }
        else if (up)
        {
            Cancelar();
        }
    }

    bool TocaSegmento(Vector3 mundo, SegmentoCorte s)
    {
        if (!s || s.consumido) return false;
        Collider2D col = s.GetComponent<Collider2D>();
        return col != null && col.enabled && col.OverlapPoint(mundo);
    }

    Vector3 ScreenADestino(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        Vector3 p = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
        p.z = 0;
        return p;
    }

    void Cancelar()
    {
        foreach (var s in segmentos) if (s) s.Reaparecer();
        indiceActual = 0;
        iniciada = false;
        if (tijeras) tijeras.Mostrar(false);
    }

    void Completar()
    {
        completada = true;
        iniciada = false;
        if (tijeras) tijeras.Mostrar(false);

        // Sonido al completar la línea
        if (sonidoCompletado)
            AudioSource.PlayClipAtPoint(sonidoCompletado, Camera.main.transform.position, volumenCompletado);

        if (manager) manager.LineaCompletada(this);
    }
}