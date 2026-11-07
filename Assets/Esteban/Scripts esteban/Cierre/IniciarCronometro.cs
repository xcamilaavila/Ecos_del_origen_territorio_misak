using UnityEngine;

// Pon este componente en cualquier objeto de la PRIMERA escena de la experiencia.
// Al abrir esa escena arranca el cronómetro de la partida. No hace falta tocar otro código.
public class IniciarCronometro : MonoBehaviour
{
    [Tooltip("Si está activo, no reinicia el cronómetro si ya venía contando (por ejemplo al volver a esta escena).")]
    [SerializeField] private bool soloSiNoEstaCorriendo = true;

    private void Start()
    {
        if (soloSiNoEstaCorriendo && CronometroPartida.Corriendo) return;
        CronometroPartida.Iniciar();
    }
}
