using System;
using System.Collections;
using TMPro;
using UnityEngine;

// Muestra una secuencia de diálogo con efecto de escritura.
// Cada línea se escribe letra por letra, espera unos segundos y pasa sola a la siguiente.
// Al terminar la última línea, oculta el panel y avisa que terminó.
// El botón Saltar ya NO va aquí: lo maneja el script del flujo (DiaNochePrueba) para saltar toda la intro.
public class DialogueController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject panelDialogo;
    [SerializeField] private TMP_Text textoNombre;   // opcional
    [SerializeField] private TMP_Text textoDialogo;

    [Header("Escritura")]
    [SerializeField] private float caracteresPorSegundo = 35f;

    [Header("Avance automático")]
    [Tooltip("Segundos que la frase queda completa en pantalla antes de pasar a la siguiente.")]
    [SerializeField] private float segundosDespuesDeEscribir = 2.5f;

    public bool Activo { get; private set; }

    private DialogueSequence secuencia;
    private Coroutine rutina;
    private Action alTerminar;

    private void Awake()
    {
        if (panelDialogo != null) panelDialogo.SetActive(false);
    }

    public void Reproducir(DialogueSequence nuevaSecuencia, Action callbackAlTerminar)
    {
        if (nuevaSecuencia == null || nuevaSecuencia.lineas.Count == 0)
        {
            callbackAlTerminar?.Invoke();
            return;
        }

        if (rutina != null) StopCoroutine(rutina);

        secuencia = nuevaSecuencia;
        alTerminar = callbackAlTerminar;
        Activo = true;
        if (panelDialogo != null) panelDialogo.SetActive(true);
        rutina = StartCoroutine(RutinaSecuencia());
    }

    // Cierra el diálogo sin avisar que terminó (se usa al saltar toda la intro).
    public void Cerrar()
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        alTerminar = null;
        Activo = false;
        if (panelDialogo != null) panelDialogo.SetActive(false);
    }

    private IEnumerator RutinaSecuencia()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        foreach (DialogueSequence.Linea linea in secuencia.lineas)
        {
            if (textoNombre != null) textoNombre.text = linea.personaje;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(Escribir(linea.texto));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(segundosDespuesDeEscribir));
        }

        rutina = null;
        Activo = false;
        if (panelDialogo != null) panelDialogo.SetActive(false);

        Action callback = alTerminar;
        alTerminar = null;
        callback?.Invoke();
    }

    private IEnumerator Escribir(string texto)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        textoDialogo.text = texto;
        textoDialogo.maxVisibleCharacters = 0;
        textoDialogo.ForceMeshUpdate();

        int total = textoDialogo.textInfo.characterCount;
        float contador = 0f;

        while (textoDialogo.maxVisibleCharacters < total)
        {
            contador += Time.deltaTime * caracteresPorSegundo;
            textoDialogo.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(contador));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }
    }
}
