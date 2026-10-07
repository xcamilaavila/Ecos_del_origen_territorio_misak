using UnityEngine;

public class GeneradorDeRuta : MonoBehaviour
{
    [Header("Configuración")]
    public GameObject prefabPunto; // Arrastra aquí tu Punto_Prefab
    public Sprite[] spritesDeLaLinea; // Arrastra aquí tus sprites LINEA1_0, LINEA1_1, etc.
    public Transform[] puntosDeReferencia; // Objetos vacíos que marcan la curva

    [ContextMenu("Generar Puntos de Línea")]
    public void GenerarPuntos()
    {
        // 1. Limpiar puntos anteriores (por si acaso)
        foreach (Transform hijo in transform)
        {
            DestroyImmediate(hijo.gameObject);
        }

        // 2. Validar que los arrays coincidan
        if (spritesDeLaLinea.Length != puntosDeReferencia.Length)
        {
            Debug.LogError("¡El número de sprites no coincide con el número de puntos de referencia!");
            return;
        }

        // 3. Generar cada punto
        for (int i = 0; i < spritesDeLaLinea.Length; i++)
        {
            // Instanciar el prefab como hijo de esta Ruta
            GameObject nuevoPunto = Instantiate(prefabPunto, transform);
            nuevoPunto.name = $"Punto_{i}";

            // Asignar la posición y rotación del punto de referencia
            nuevoPunto.transform.position = puntosDeReferencia[i].position;
            nuevoPunto.transform.rotation = puntosDeReferencia[i].rotation;

            // Asignar el sprite correspondiente del pack
            SpriteRenderer sr = nuevoPunto.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = spritesDeLaLinea[i];
            }
        }

        Debug.Log($"¡Se generaron {spritesDeLaLinea.Length} puntos para {gameObject.name}!");
    }
}