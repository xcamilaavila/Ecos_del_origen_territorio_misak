using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Una fila de la tabla de clasificación. Va en el objeto que sirve de plantilla de fila.
// La plantilla se deja desactivada en la escena; el panel la copia por cada registro.
public class FilaClasificacion : MonoBehaviour
{
    [SerializeField] private TMP_Text textoPosicion;
    [SerializeField] private TMP_Text textoNombre;
    [SerializeField] private TMP_Text textoTiempo;

    [Header("Resaltar la partida actual (opcional)")]
    [Tooltip("Fondo de la fila. Si se asigna, cambia de color cuando es la partida del jugador.")]
    [SerializeField] private Image fondo;
    [SerializeField] private Color colorNormal = new Color(1f, 1f, 1f, 0f);
    [SerializeField] private Color colorJugador = new Color(1f, 0.85f, 0.3f, 0.6f);
    [Tooltip("Objeto extra que solo se ve en la fila del jugador (una flecha, un marco...).")]
    [SerializeField] private GameObject marcaJugador;

    public void Configurar(int posicion, string nombre, float segundos, bool esJugador)
    {
        if (textoPosicion != null) textoPosicion.text = posicion.ToString();
        if (textoNombre != null) textoNombre.text = nombre;
        if (textoTiempo != null) textoTiempo.text = CronometroPartida.Formatear(segundos);

        if (fondo != null) fondo.color = esJugador ? colorJugador : colorNormal;
        if (marcaJugador != null) marcaJugador.SetActive(esJugador);
    }
}
