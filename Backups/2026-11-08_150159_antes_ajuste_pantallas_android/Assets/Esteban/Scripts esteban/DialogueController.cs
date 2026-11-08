using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PausaGlobal = global::Santiago.Pausa.PausaGlobal;

// Muestra una secuencia de diálogo con efecto de escritura y voz del guía.
//
// Flujo de cada línea:
//  1. Arranca la voz (si la línea tiene) y el texto se escribe letra por letra al mismo tiempo.
//  2. Espera a que terminen la voz y la escritura. Si uno termina primero, espera al otro.
//  3. Cuando terminan los dos, espera unos segundos y pasa sola a la siguiente línea.
//
// Toques sobre el globo del diálogo:
//  - Mientras se escribe: muestra todo el texto, detiene la voz y empieza la espera final.
//  - Si el texto ya terminó (la voz sigue o está en la espera final): avanza de inmediato.
//
// Pausa (PausaGlobal): se detienen la voz, la escritura y la espera, y todo sigue donde quedó.
// El botón Saltar (saltar toda la intro) lo sigue manejando DiaNochePrueba y llama a Cerrar().
public class DialogueController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject panelDialogo;
    [SerializeField] private TMP_Text textoNombre;   // opcional
    [SerializeField] private TMP_Text textoDialogo;

    [Header("Escritura")]
    [SerializeField] private float caracteresPorSegundo = 35f;

    [Header("Avance automático")]
    [Tooltip("Segundos que la frase queda completa en pantalla (después de que termina la voz) antes de pasar a la siguiente.")]
    [SerializeField] private float segundosDespuesDeEscribir = 2f;

    [Header("Voz")]
    [Tooltip("Opcional. Si está vacío, se crea uno automáticamente en este objeto.")]
    [SerializeField] private AudioSource fuenteVoz;
    [Range(0f, 1f)]
    [SerializeField] private float volumenVoz = 1f;

    [Header("Toques")]
    [Tooltip("Permite tocar el globo del diálogo para completar el texto o avanzar.")]
    [SerializeField] private bool permitirToques = true;

    public bool Activo { get; private set; }

    private DialogueSequence secuencia;
    private Coroutine rutina;
    private Action alTerminar;

    private bool tocarPedido;
    private bool vozPausada;

    private void Awake()
    {
        if (panelDialogo != null) panelDialogo.SetActive(false);

        if (fuenteVoz == null)
        {
            fuenteVoz = gameObject.AddComponent<AudioSource>();
            fuenteVoz.playOnAwake = false;
            fuenteVoz.loop = false;
            fuenteVoz.spatialBlend = 0f;
        }

        if (permitirToques && panelDialogo != null)
        {
            Button boton = panelDialogo.GetComponent<Button>();
            if (boton == null)
            {
                boton = panelDialogo.AddComponent<Button>();
                boton.transition = Selectable.Transition.None;
            }
            boton.onClick.AddListener(Tocar);
        }
    }

    private void Update()
    {
        // La voz se pausa y se reanuda junto con la pausa global.
        if (fuenteVoz == null) return;
        bool suspendido = PausaGlobal.Suspendido;
        if (suspendido && fuenteVoz.isPlaying)
        {
            fuenteVoz.Pause();
            vozPausada = true;
        }
        else if (!suspendido && vozPausada)
        {
            fuenteVoz.UnPause();
            vozPausada = false;
        }
    }

    public void Reproducir(DialogueSequence nuevaSecuencia, Action callbackAlTerminar)
    {
        if (nuevaSecuencia == null || nuevaSecuencia.lineas.Count == 0)
        {
            callbackAlTerminar?.Invoke();
            return;
        }

        if (rutina != null) StopCoroutine(rutina);
        DetenerVoz();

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
        DetenerVoz();
        if (panelDialogo != null) panelDialogo.SetActive(false);
    }

    // Toque sobre el globo: completa el texto o avanza (ver arriba).
    public void Tocar()
    {
        if (!Activo || PausaGlobal.Suspendido) return;
        tocarPedido = true;
    }

    private IEnumerator RutinaSecuencia()
    {
        while (PausaGlobal.Suspendido) yield return null;

        foreach (DialogueSequence.Linea linea in secuencia.lineas)
            yield return RutinaLinea(linea);

        rutina = null;
        Activo = false;
        DetenerVoz();
        if (panelDialogo != null) panelDialogo.SetActive(false);

        Action callback = alTerminar;
        alTerminar = null;
        callback?.Invoke();
    }

    private IEnumerator RutinaLinea(DialogueSequence.Linea linea)
    {
        tocarPedido = false;
        if (textoNombre != null) textoNombre.text = linea.personaje;

        // Preparar texto
        textoDialogo.text = linea.texto;
        textoDialogo.maxVisibleCharacters = 0;
        textoDialogo.ForceMeshUpdate();
        int total = textoDialogo.textInfo.characterCount;

        // 1. Voz y escritura al mismo tiempo
        DetenerVoz();
        bool hayVoz = linea.voz != null && fuenteVoz != null;
        if (hayVoz)
        {
            fuenteVoz.clip = linea.voz;
            fuenteVoz.volume = volumenVoz;
            fuenteVoz.Play();
        }

        float contador = 0f;
        while (textoDialogo.maxVisibleCharacters < total)
        {
            if (tocarPedido)
            {
                // Primer toque: todo el texto y se calla la voz
                tocarPedido = false;
                textoDialogo.maxVisibleCharacters = total;
                DetenerVoz();
                hayVoz = false;
                break;
            }
            contador += PausaGlobal.DeltaTime * caracteresPorSegundo;
            textoDialogo.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(contador));
            yield return null;
        }

        // 2. Si el texto terminó primero, esperar a la voz (un toque la corta y avanza)
        if (hayVoz)
        {
            while (PausaGlobal.Suspendido || vozPausada || fuenteVoz.isPlaying)
            {
                if (tocarPedido)
                {
                    DetenerVoz();
                    tocarPedido = false;
                    yield break;
                }
                yield return null;
            }
        }

        // 3. Espera final (un toque avanza de inmediato)
        float espera = 0f;
        while (espera < segundosDespuesDeEscribir)
        {
            if (tocarPedido)
            {
                tocarPedido = false;
                yield break;
            }
            espera += PausaGlobal.DeltaTime;
            yield return null;
        }
    }

    private void DetenerVoz()
    {
        vozPausada = false;
        if (fuenteVoz != null) fuenteVoz.Stop();
    }
}
