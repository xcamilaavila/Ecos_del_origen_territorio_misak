using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Conecta el cronómetro y el cierre con las escenas del juego, SIN tocar las escenas ni los
// scripts de los demás. Funciona solo: escucha qué escena se carga y actúa según su nombre.
//
//  - Menú principal (N1 - 1Juanfe)   -> reinicia el cronómetro (partida nueva).
//  - Primer minijuego (N1 - 2Angeles) -> empieza a contar (si no estaba contando ya).
//  - Cinemática final (CInematica FInal) -> detiene el cronómetro y, cuando termina el video,
//    carga la escena de puntuación.
//
// El tiempo NO se muestra en ningún momento del juego; solo se cuenta por debajo.
// Si cambia el nombre de alguna escena, se ajusta aquí abajo.
public static class FlujoCierre
{
    public const string EscenaMenu = "N1 - 1Juanfe";
    public const string EscenaInicioPartida = "N1 - 2Angeles";
    public const string EscenaCinematicaFinal = "CInematica FInal";
    public const string EscenaPuntuacion = "Puntuacion";

    // Segundos que se queda el letrero FIN antes de pasar a la puntuación
    public const float EsperaDespuesDelVideo = 2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Conectar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        // La escena con la que se abrió el juego también cuenta
        AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        switch (escena.name)
        {
            case EscenaMenu:
                CronometroPartida.Reiniciar();
                break;

            case EscenaInicioPartida:
                // Si se reintenta el minijuego no se reinicia el tiempo
                if (!CronometroPartida.Corriendo) CronometroPartida.Iniciar();
                break;

            case EscenaCinematicaFinal:
                CronometroPartida.Detener();
                new GameObject("[EsperarFinCinematica]").AddComponent<EsperarFinCinematica>();
                break;
        }
    }

    // Objeto temporal que vive en la escena de la cinemática y espera a que termine el video.
    private class EsperarFinCinematica : MonoBehaviour
    {
        private IEnumerator Start()
        {
            VideoPlayer video = FindFirstObjectByType<VideoPlayer>();
            if (video == null || video.clip == null)
            {
                Debug.LogWarning("[Cierre] No encontré el video de la cinemática final.");
                yield break;
            }

            // Esperar a que empiece
            while (!video.isPlaying) yield return null;

            // Esperar a que llegue al final (la cinemática lo deja pausado en el último cuadro)
            double duracion = video.clip.length;
            while (video.time < duracion - 0.1) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);

            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(EsperaDespuesDelVideo));
            SceneManager.LoadScene(EscenaPuntuacion);
        }
    }
}
