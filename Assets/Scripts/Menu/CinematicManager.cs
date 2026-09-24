using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class CinematicManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject panelMenu;
    [SerializeField] private GameObject panelCinematica;
    [SerializeField] private TextMeshProUGUI textoDialogo;

    [Header("Diálogos")]
    [TextArea(2, 4)]
    [SerializeField] private string[] dialogos;

    [Header("Escena siguiente")]
    [SerializeField] private string nombreEscenaJuego = "Gameplay";

    private int indiceActual = -1;
    private bool activa = false;

    // Lo llama el botón "Empezar" del menú
    public void IniciarCinematica()
    {
        panelMenu.SetActive(false);
        panelCinematica.SetActive(true);
        indiceActual = -1;
        activa = true;
        SiguienteDialogo();
    }

    void Update()
    {
        if (!activa) return;

        // Funciona con tap (móvil) y click (PC/editor)
        if (Input.GetMouseButtonDown(0))
        {
            SiguienteDialogo();
        }
    }

    void SiguienteDialogo()
    {
        indiceActual++;

        if (indiceActual >= dialogos.Length)
        {
            TerminarCinematica();
            return;
        }

        textoDialogo.text = dialogos[indiceActual];
    }

    void TerminarCinematica()
    {
        activa = false;
        SceneManager.LoadScene(nombreEscenaJuego);
    }
}
