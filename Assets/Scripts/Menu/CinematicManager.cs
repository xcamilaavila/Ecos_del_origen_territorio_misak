using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public enum SpeakerType { Usuario, Guia }

[System.Serializable]
public class DialogueLine
{
    public SpeakerType speaker;
    [TextArea(2, 4)] public string text;

    [Header("Guía (solo si speaker == Guia)")]
    public Sprite guiaSprite;

    [Header("Fondo (opcional, dejar vacío para mantener el actual)")]
    public Sprite fondoEscena;
}

public class CinematicManager : MonoBehaviour
{
    [Header("Paneles generales")]
    [SerializeField] private GameObject panelMenu;
    [SerializeField] private GameObject panelCinematica;

    [Header("Fondo")]
    [SerializeField] private Image imagenFondo;

    [Header("UI Usuario")]
    [SerializeField] private GameObject panelUsuario;
    [SerializeField] private TextMeshProUGUI textoUsuario;

    [Header("UI Guía")]
    [SerializeField] private GameObject panelGuia;
    [SerializeField] private TextMeshProUGUI textoGuia;
    [SerializeField] private Image imagenGuia;

    [Header("Diálogos")]
    [SerializeField] private DialogueLine[] dialogos;

    [Header("Escena siguiente")]
    [SerializeField] private string nombreEscenaJuego = "Gameplay";

    [Header("Transición de fondo")]
    [Tooltip("Duración del fade de salida y entrada (segundos)")]
    [SerializeField] private float duracionFadeFondo = 0.25f;

    private int indiceActual = -1;
    private bool activa = false;
    private bool enTransicionFondo = false;

    // ----- API pública (botón Empezar) -----
    public void IniciarCinematica()
    {
        panelMenu.SetActive(false);
        panelCinematica.SetActive(true);
        panelUsuario.SetActive(false);
        panelGuia.SetActive(false);

        indiceActual = -1;
        activa = true;
        SiguienteDialogo();
    }

    // ----- Update (input tap/click) -----
    void Update()
    {
        if (!activa) return;
        if (enTransicionFondo) return; // bloquear input durante el fade

        if (Input.GetMouseButtonDown(0))
            SiguienteDialogo();
    }

    // ----- Avanzar diálogo -----
    void SiguienteDialogo()
    {
        indiceActual++;

        if (indiceActual >= dialogos.Length)
        {
            TerminarCinematica();
            return;
        }

        MostrarLinea(dialogos[indiceActual]);
    }

    // ----- Mostrar una línea -----
    void MostrarLinea(DialogueLine linea)
    {
        // 1) Fondo (solo si la línea trae uno nuevo)
        if (linea.fondoEscena != null && imagenFondo != null)
        {
            StartCoroutine(CambiarFondoConFade(linea.fondoEscena));
        }

        // 2) Bocadillo según hablante
        if (linea.speaker == SpeakerType.Usuario)
        {
            panelUsuario.SetActive(true);
            panelGuia.SetActive(false);
            textoUsuario.text = linea.text;
        }
        else // Guia
        {
            panelUsuario.SetActive(false);
            panelGuia.SetActive(true);
            textoGuia.text = linea.text;

            if (linea.guiaSprite != null)
            {
                imagenGuia.sprite = linea.guiaSprite;
            }
        }
    }

    // ----- Fade del fondo -----
    IEnumerator CambiarFondoConFade(Sprite nuevoFondo)
    {
        if (imagenFondo == null) yield break;

        enTransicionFondo = true;

        // Fade out
        float t = 0f;
        Color c = imagenFondo.color;
        while (t < duracionFadeFondo)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, t / duracionFadeFondo);
            imagenFondo.color = c;
            yield return null;
        }
        c.a = 0f;
        imagenFondo.color = c;

        // Cambiar sprite
        imagenFondo.sprite = nuevoFondo;

        // Fade in
        t = 0f;
        while (t < duracionFadeFondo)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, t / duracionFadeFondo);
            imagenFondo.color = c;
            yield return null;
        }
        c.a = 1f;
        imagenFondo.color = c;

        enTransicionFondo = false;
    }

    // ----- Fin de la cinemática -----
    void TerminarCinematica()
    {
        activa = false;
        SceneManager.LoadScene(nombreEscenaJuego);
    }
}