using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Va en el objeto "Intro 3".
/// - Toca un collar incorrecto (rojo/verde) -> se activa "Intro incorrecto".
/// - Botón Reintentar -> se oculta "Intro incorrecto" y se puede volver a elegir.
/// - Toca todos los collares correctos (blanco y azul) -> se activa "Intro correcto".
/// Los collares son Images con el script CollarClickable (sin Button).
/// </summary>
public class SeleccionCollaresN3 : MonoBehaviour
{
    [Header("Los 4 collares (cada uno con CollarClickable)")]
    [SerializeField] private CollarClickable[] collares;

    [Header("Pantallas (objetos completos del Canvas)")]
    [SerializeField] private GameObject introIncorrecto;
    [SerializeField] private GameObject introCorrecto;

    [Header("Botón Reintentar (está dentro de Intro incorrecto)")]
    [SerializeField] private Button botonReintentar;

    [Header("Opcional")]
    [SerializeField] private float retrasoPanelCorrecto = 0.6f;

    private readonly HashSet<CollarClickable> seleccionados = new HashSet<CollarClickable>();
    private int totalCorrectos;
    private bool bloqueado;

    private void Awake()
    {
        // Validaciones: avisan exactamente qué falta asignar en el Inspector
        if (collares == null || collares.Length == 0)
        {
            Debug.LogError("[SeleccionCollaresN3] El arreglo 'Collares' está vacío.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < collares.Length; i++)
        {
            if (collares[i] == null)
            {
                Debug.LogError($"[SeleccionCollaresN3] 'Collares' Element {i} está vacío (None). Arrastra ahí el collar.", this);
                enabled = false;
                return;
            }
            if (collares[i].esCorrecto) totalCorrectos++;
        }

        if (introIncorrecto == null) Debug.LogError("[SeleccionCollaresN3] Falta asignar 'Intro Incorrecto'.", this);
        if (introCorrecto == null) Debug.LogError("[SeleccionCollaresN3] Falta asignar 'Intro Correcto'.", this);

        if (botonReintentar == null)
            Debug.LogError("[SeleccionCollaresN3] Falta asignar 'Boton Reintentar'.", this);
        else
            botonReintentar.onClick.AddListener(ReiniciarEstado);
    }

    // Cada vez que se muestra Intro 3, arranca limpio
    private void OnEnable()
    {
        ReiniciarEstado();
    }

    // Lo llama cada CollarClickable al recibir un clic
    public void AlTocarCollar(CollarClickable collar)
    {
        if (bloqueado) return;

        if (!collar.esCorrecto)
        {
            bloqueado = true;
            SetCollaresInteractuables(false);
            introIncorrecto.SetActive(true);
            return;
        }

        if (!seleccionados.Add(collar)) return; // ya estaba elegido

        collar.MostrarBrillo(true);

        if (seleccionados.Count >= totalCorrectos)
        {
            bloqueado = true;
            StartCoroutine(MostrarCorrecto());
        }
    }

    private IEnumerator MostrarCorrecto()
    {
        SetCollaresInteractuables(false);
        yield return new WaitForSeconds(retrasoPanelCorrecto);
        introCorrecto.SetActive(true);
    }

    private void ReiniciarEstado()
    {
        StopAllCoroutines();
        seleccionados.Clear();
        bloqueado = false;

        introIncorrecto.SetActive(false);
        introCorrecto.SetActive(false);

        foreach (var c in collares)
            c.MostrarBrillo(false);

        SetCollaresInteractuables(true);
    }

    private void SetCollaresInteractuables(bool valor)
    {
        foreach (var c in collares)
            c.interactuable = valor;
    }
}