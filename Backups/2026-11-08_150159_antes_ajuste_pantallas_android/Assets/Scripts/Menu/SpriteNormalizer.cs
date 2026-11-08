using UnityEngine;
using UnityEngine.UI;

public class SpriteNormalizer : MonoBehaviour
{
    /// <summary>
    /// Ajusta una Image para que el sprite ocupe como máximo el alto/ancho indicado,
    /// respetando el aspect ratio original. Además aplica un offset opcional
    /// para corregir sprites que tengan al personaje descentrado.
    /// </summary>
    public static void Ajustar(
        Image imagen,
        Sprite sprite,
        float alturaMax,
        float anchoMax = 9999f,
        Vector2 offset = default)
    {
        if (imagen == null || sprite == null) return;

        imagen.sprite = sprite;
        imagen.preserveAspect = true;

        // Dimensiones reales del sprite
        float spriteW = sprite.rect.width;
        float spriteH = sprite.rect.height;

        // Escala necesaria para caber dentro de la caja (altura Y anchura)
        float escalaAltura = alturaMax / spriteH;
        float escalaAncho = anchoMax / spriteW;
        float escala = Mathf.Min(escalaAltura, escalaAncho);

        // Tamaño final del RectTransform
        Vector2 tamaño = new Vector2(spriteW * escala, spriteH * escala);
        imagen.rectTransform.sizeDelta = tamaño;

        // Offset opcional (por si el personaje está descentrado dentro del sprite)
        imagen.rectTransform.anchoredPosition = offset;
    }
}