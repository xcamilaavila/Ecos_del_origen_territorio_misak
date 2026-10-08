using UnityEngine;

public class TijerasOvejas : MonoBehaviour
{
    public SpriteRenderer sprite;
    public float velocidad = 20f;
    public bool rotarHaciaMovimiento = true;

    private Vector3 objetivo;
    private Vector3 anterior;

    void Awake()
    {
        if (!sprite) sprite = GetComponent<SpriteRenderer>();
        if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite) sprite.enabled = false;

        objetivo = transform.position;
        anterior = transform.position;
    }

    public void Mostrar(bool v)
    {
        if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>();
        if (!sprite) return;
        sprite.enabled = v;
        if (v) { transform.position = objetivo; anterior = objetivo; }
    }

    public void MoverA(Vector3 p) => objetivo = p;

    void Update()
    {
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