using TMPro;
using UnityEngine;

/// <summary>
/// Reproduce la voz del guia cada vez que su texto cambia a una linea nueva.
/// No necesita tocar los otros scripts: solo vigila el texto.
///
/// COMO USARLO:
/// 1. Ponlo en el MISMO objeto que tiene el texto del guia (el TextMeshPro de ese dialogo)
///    o en cualquier objeto y arrastra el texto a "Texto".
/// 2. En "Voz" arrastra el objeto VozGuia (el que tiene VozGuia.cs).
/// 3. En "Orden De Clips" escribe los numeros de clip (de la lista de VozGuia) en el orden
///    en que aparecen las lineas. Ejemplo: linea 1 -> 3, linea 2 -> 4, linea 3 -> 5.
/// 4. Cada vez que el objeto se enciende, vuelve a empezar desde la primera linea.
/// </summary>
public class VozPorTexto : MonoBehaviour
{
    [Header("Referencias")]
    public TMP_Text texto;
    public VozGuia voz;

    [Header("Que clip suena en cada linea (numeros de la lista de VozGuia)")]
    public int[] ordenDeClips;

    [Header("Opciones")]
    public bool cortarAlApagar = true;

    private string ultimo = "";
    private int siguiente;

    private void Awake()
    {
        if (texto == null) texto = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        ultimo = "";
        siguiente = 0;
    }

    private void OnDisable()
    {
        if (cortarAlApagar && voz != null) voz.Stop();
    }

    private void LateUpdate()
    {
        if (texto == null || voz == null) return;

        string actual = texto.text;
        if (string.IsNullOrEmpty(actual) || actual == ultimo) return;

        ultimo = actual;

        if (ordenDeClips != null && siguiente < ordenDeClips.Length)
        {
            voz.Play(ordenDeClips[siguiente]);
            siguiente++;
        }
    }
}
