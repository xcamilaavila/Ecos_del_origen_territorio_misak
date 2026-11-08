using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Va en el objeto "Intro 3".
/// - Toca un collar incorrecto (rojo/verde) -> suena, se sacude y se activa "Intro incorrecto".
/// - Botón Reintentar -> se oculta "Intro incorrecto" y se puede volver a elegir.
/// - Toca un collar correcto (blanco/azul) -> suena, salta y queda más grande.
/// - Toca todos los correctos -> se activa "Intro correcto" y luego pasa a Intro 4.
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

    [Header("Secuencia de paneles (objeto 'Secuencia')")]
    [SerializeField] private SecuenciaPaneles secuencia;

    [Header("Opcional")]
    [SerializeField] private float retrasoPanelCorrecto = 0.6f;
    [SerializeField] private float duracionPanelCorrecto = 4f;
    [SerializeField] private float retrasoPanelIncorrecto = 0.5f; // tiempo para ver la sacudida

    [Header("Sonidos")]
    [SerializeField] private AudioSource audioSourceEfectos;
    [SerializeField] private AudioClip sonidoCorrecto;   // blanco o azul
    [SerializeField] private AudioClip sonidoIncorrecto; // rojo o verde
    [SerializeField] private AudioClip sonidoExito;      // opcional: al acertar los dos

    // NUEVO: voz del guía para los paneles de correcto e incorrecto
    [Header("Voz del guía (arrastra el MISMO AudioSource de voz que usa 'Secuencia')")]
    [SerializeField] private AudioSource audioSourceVoz;
    [SerializeField] private AudioClip vozIncorrecto;    // suena al aparecer "Intro incorrecto"
    [SerializeField] private AudioClip vozCorrecto;      // suena al aparecer "Intro correcto"

    private readonly HashSet<CollarClickable> seleccionados = new HashSet<CollarClickable>();
    private int totalCorrectos;
    private bool bloqueado;

    private void Awake()
    {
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

            if (collares[i].GetComponent<AnimacionCollar>() == null)
                Debug.LogWarning($"[SeleccionCollaresN3] El collar '{collares[i].name}' no tiene AnimacionCollar.", collares[i]);
        }

        if (introIncorrecto == null) Debug.LogError("[SeleccionCollaresN3] Falta asignar 'Intro Incorrecto'.", this);
        if (introCorrecto == null) Debug.LogError("[SeleccionCollaresN3] Falta asignar 'Intro Correcto'.", this);
        if (secuencia == null) Debug.LogError("[SeleccionCollaresN3] Falta asignar 'Secuencia'.", this);

        if (botonReintentar == null)
            Debug.LogError("[SeleccionCollaresN3] Falta asignar 'Boton Reintentar'.", this);
        else
            botonReintentar.onClick.AddListener(AlPresionarReintentar); // NUEVO: corta la voz y reinicia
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

        AnimacionCollar anim = collar.GetComponent<AnimacionCollar>();

        if (!collar.esCorrecto)
        {
            bloqueado = true;
            SetCollaresInteractuables(false);
            Reproducir(sonidoIncorrecto);
            if (anim != null) anim.Sacudir();
            StartCoroutine(MostrarIncorrecto());
            return;
        }

        if (!seleccionados.Add(collar)) return; // ya estaba elegido

        collar.MostrarBrillo(true);
        Reproducir(sonidoCorrecto);
        if (anim != null) anim.Saltar();

        if (seleccionados.Count >= totalCorrectos)
        {
            bloqueado = true;
            StartCoroutine(MostrarCorrecto());
        }
    }

    private IEnumerator MostrarIncorrecto()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retrasoPanelIncorrecto));
        introIncorrecto.SetActive(true);
        ReproducirVoz(vozIncorrecto); // NUEVO
    }

    private IEnumerator MostrarCorrecto()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        SetCollaresInteractuables(false);
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(retrasoPanelCorrecto));
        introCorrecto.SetActive(true);
        Reproducir(sonidoExito);
        ReproducirVoz(vozCorrecto); // NUEVO

        // NUEVO: si la voz dura más que la duración configurada, espera a que termine
        float espera = duracionPanelCorrecto;
        if (vozCorrecto != null && vozCorrecto.length + 0.5f > espera)
            espera = vozCorrecto.length + 0.5f;

        // deja visible "Intro correcto" un momento y luego pasa a Intro 4
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(espera));
        ContinuarDesdeCorrecto();
    }

    // También se puede llamar desde un botón (On Click) dentro de "Intro correcto"
    public void ContinuarDesdeCorrecto()
    {
        introCorrecto.SetActive(false);

        // NUEVO: corta la voz del panel correcto antes de pasar a Intro 4
        if (audioSourceVoz != null)
            audioSourceVoz.Stop();

        if (secuencia != null)
            secuencia.AvanzarDesdePin(); // cierra Intro 3 y muestra Intro 4
    }

    // NUEVO: botón Reintentar (corta la voz del panel incorrecto y reinicia)
    private void AlPresionarReintentar()
    {
        if (audioSourceVoz != null)
            audioSourceVoz.Stop();

        ReiniciarEstado();
    }

    private void ReiniciarEstado()
    {
        StopAllCoroutines();
        seleccionados.Clear();
        bloqueado = false;

        introIncorrecto.SetActive(false);
        introCorrecto.SetActive(false);

        foreach (var c in collares)
        {
            c.MostrarBrillo(false);

            AnimacionCollar anim = c.GetComponent<AnimacionCollar>();
            if (anim != null) anim.ResetearVisual();
        }

        SetCollaresInteractuables(true);
    }

    private void SetCollaresInteractuables(bool valor)
    {
        foreach (var c in collares)
            c.interactuable = valor;
    }

    private void Reproducir(AudioClip clip)
    {
        if (audioSourceEfectos != null && clip != null)
            audioSourceEfectos.PlayOneShot(clip);
    }

    // NUEVO: reproduce la voz del guía (corta la que esté sonando)
    private void ReproducirVoz(AudioClip clip)
    {
        if (audioSourceVoz == null || clip == null) return;

        audioSourceVoz.Stop();
        audioSourceVoz.clip = clip;
        audioSourceVoz.Play();
    }
}