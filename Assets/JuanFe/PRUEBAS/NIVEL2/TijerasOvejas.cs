using UnityEngine;

public class TijerasOvejas : MonoBehaviour
{
    [Header("Movimiento")]
    public SpriteRenderer sprite;
    public float velocidad = 20f;
    public bool rotarHaciaMovimiento = true;

    [Header("Sonido de corte (loop)")]
    public AudioSource audioCorte;      // AudioSource con Loop ✅ y el clip asignado
    public float volumenCorte = 0.7f;

    private Vector3 objetivo;
    private Vector3 anterior;

    void Awake()
    {
        if (!sprite) sprite = GetComponent<SpriteRenderer>();
        if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite) sprite.enabled = false;

        objetivo = transform.position;
        anterior = transform.position;

        // Aseguramos que el audio esté en loop y silenciado al inicio
        if (audioCorte)
        {
            audioCorte.loop = true;
            audioCorte.volume = volumenCorte;
            audioCorte.Stop();
        }
    }

    public void Mostrar(bool v)
    {
        if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>();
        if (!sprite) return;

        sprite.enabled = v;
        if (v) { transform.position = objetivo; anterior = objetivo; }

        // Encender/apagar el sonido en loop
        if (audioCorte)
        {
            if (v && !audioCorte.isPlaying) audioCorte.Play();
            else if (!v && audioCorte.isPlaying) audioCorte.Stop();
        }
    }

    public void MoverA(Vector3 p) => objetivo = p;

    void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!sprite || !sprite.enabled) return;

        transform.position = Vector3.Lerp(transform.position, objetivo, Time.deltaTime * velocidad);

        if (rotarHaciaMovimiento)
        {
            Vector3 dir = objetivo - anterior;
            if (dir.sqrMagnitude > 0.001f)
            {
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Lerp(transform.rotation,
                    Quaternion.Euler(0, 0, ang), Time.deltaTime * 15f);
            }
        }
        anterior = objetivo;
    }
}