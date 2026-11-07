using UnityEngine;
using PausaGlobal = global::Santiago.Pausa.PausaGlobal;

// Cronómetro de toda la partida. Es estático, así que sigue contando aunque cambie la escena.
// Usa el reloj de PausaGlobal, por lo que el tiempo en pausa NO se cuenta.
//
//   CronometroPartida.Iniciar();     // al empezar la experiencia
//   CronometroPartida.Detener();     // al llegar al final
//   CronometroPartida.Segundos       // tiempo total
//   CronometroPartida.Formatear(s)   // "mm:ss"
//
// Si nadie llamó a Iniciar(), cuenta desde que se abrió el juego.
public static class CronometroPartida
{
    private static float inicio;
    private static float tiempoFinal;
    private static bool corriendo;
    private static bool detenido;

    public static bool Corriendo => corriendo;
    public static bool Detenido => detenido;

    public static float Segundos
    {
        get
        {
            if (detenido) return tiempoFinal;
            return Mathf.Max(0f, PausaGlobal.Tiempo - inicio);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void AlAbrirElJuego()
    {
        inicio = 0f;
        tiempoFinal = 0f;
        corriendo = false;
        detenido = false;
    }

    public static void Iniciar()
    {
        inicio = PausaGlobal.Tiempo;
        tiempoFinal = 0f;
        corriendo = true;
        detenido = false;
        Debug.Log("[Cronómetro] Inició la partida");
    }

    public static void Detener()
    {
        if (detenido) return;
        tiempoFinal = Segundos;
        corriendo = false;
        detenido = true;
        Debug.Log($"[Cronómetro] Partida terminada en {Formatear(tiempoFinal)}");
    }

    // Para una partida nueva (por ejemplo al volver al menú)
    public static void Reiniciar()
    {
        inicio = PausaGlobal.Tiempo;
        tiempoFinal = 0f;
        corriendo = false;
        detenido = false;
    }

    public static string Formatear(float segundos)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(segundos));
        return $"{total / 60:00}:{total % 60:00}";
    }
}
