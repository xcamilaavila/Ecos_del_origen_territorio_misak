using System;
using System.Collections.Generic;
using UnityEngine;

// Asset con las líneas de diálogo de una escena (por ejemplo: intro del guía, explicación del corte).
// Se crea con clic derecho en Project > Create > Ecos del Origen > Secuencia de diálogo
[CreateAssetMenu(fileName = "NuevoDialogo", menuName = "Ecos del Origen/Secuencia de diálogo")]
public class DialogueSequence : ScriptableObject
{
    [Serializable]
    public class Linea
    {
        public string personaje = "Guía";
        [TextArea(2, 6)] public string texto;
        [Tooltip("Opcional: imagen del guía para esta línea.")]
        public Sprite retrato;
        [Tooltip("Opcional: voz del guía para esta línea. Si está vacía, la línea funciona solo con el texto.")]
        public AudioClip voz;
    }

    public List<Linea> lineas = new List<Linea>();
}
