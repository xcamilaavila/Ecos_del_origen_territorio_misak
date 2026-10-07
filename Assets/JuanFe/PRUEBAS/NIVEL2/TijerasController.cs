using UnityEngine;

public class TijerasController : MonoBehaviour
{
    public float velocidadSuavizado = 15f;

    void Update()
    {
        if (Input.GetMouseButton(0)) // Funciona para PC y Móvil
        {
            Vector3 posPantalla = Input.mousePosition;
            posPantalla.z = 10f; // Distancia de la cámara al plano 2D
            Vector3 posicionObjetivo = Camera.main.ScreenToWorldPoint(posPantalla);

            // Movimiento suave
            transform.position = Vector3.Lerp(transform.position, posicionObjetivo, Time.deltaTime * velocidadSuavizado);
        }
    }
}