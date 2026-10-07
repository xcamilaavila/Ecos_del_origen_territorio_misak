using UnityEngine;

public class PuntoDeCorte : MonoBehaviour
{
    [HideInInspector] public bool fueCortado = false;
    public RutaDeCorte rutaPadre;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Tijeras") && !fueCortado)
        {
            rutaPadre.RegistrarCorte(this);
            fueCortado = true;

            // Ocultar el segmento de línea visual
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;

            // Desactivar el collider para que no se vuelva a detectar
            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col != null) col.enabled = false;

            // AQUÍ PUEDES AÑADIR: Sonido de corte y partículas de lana
        }
    }

    // Herramienta visual para colocar los puntos exactamente sobre la línea
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null)
        {
            Gizmos.DrawWireSphere(transform.position, col.radius);
        }
    }
}