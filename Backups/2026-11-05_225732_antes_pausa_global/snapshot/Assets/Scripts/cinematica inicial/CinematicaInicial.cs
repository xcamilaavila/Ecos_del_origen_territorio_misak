using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class CinematicaInicial : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public string escenaSiguiente = "Nivel1";

    private bool cargando = false;

    void Start()
    {
        videoPlayer.loopPointReached += AlTerminar;
    }

    void AlTerminar(VideoPlayer vp)
    {
        IrASiguienteEscena();
    }

    // Lo llama el boton Saltar
    public void Saltar()
    {
        IrASiguienteEscena();
    }

    void IrASiguienteEscena()
    {
        if (cargando) return;
        cargando = true;
        Debug.Log("[Cinemática inicial] Terminó, cargando " + escenaSiguiente);
        SceneManager.LoadScene(escenaSiguiente);
    }
}
