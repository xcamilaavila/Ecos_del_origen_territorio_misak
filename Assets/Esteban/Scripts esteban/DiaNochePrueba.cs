using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Flujo completo del Nivel 1 "Sembrado Lunar":
//  INTRO (se puede saltar completa con el botón Saltar):
//   1. De día: el guía explica que hay que esperar a que la cosecha florezca con la noche.
//   2. Se hace de noche, aparece la luna (en el Punto A) y crecen las plantas.
//   3. El guía: los yatules crecieron, pero hay que esperar la luna menguante.
//   4. La luna cambia de llena a menguante.
//   5. El guía explica por qué se cosecha en luna menguante.
//   6. Aparecen las tijeras y la primera marca de ejemplo; el guía explica el corte, el tiempo y dice "¡Vamos!".
//  JUEGO:
//   7. Cartel "¡COMIENZA!" y la luna empieza a moverse de A a B.
//   8. El jugador toma las tijeras y corta; las marcas van saliendo al azar con el tiempo.
//  FINAL:
//   - Cortó todos antes de que la luna llegue a B  > amanece y sale el panel Ganaste.
//   - La luna llegó a B                            > es de día y sale el panel Perdiste (tiempo).
//   - Cortó un yatul sin marca                     > sale el panel Perdiste (incorrecto).
public class DiaNochePrueba : MonoBehaviour
{
    private enum Resultado { Jugando, Gano, PerdioTiempo, PerdioIncorrecto }

    [Header("Escenario")]
    [SerializeField] private DayNightTransition diaNoche;
    [SerializeField] private CrecimientoCultivo cultivo;
    [SerializeField] private LunaAparicion luna;            // opcional
    [SerializeField] private LunaRecorrido lunaRecorrido;
    [SerializeField] private Tijeras tijeras;
    [SerializeField] private CorteManager corteManager;
    [SerializeField] private ResultadoNivel resultado;

    [Header("Diálogos del guía")]
    [SerializeField] private DialogueController dialogo;
    [SerializeField] private DialogueSequence dialogoIntro;
    [SerializeField] private DialogueSequence dialogoCrecieron;
    [SerializeField] private DialogueSequence dialogoMenguante;
    [SerializeField] private DialogueSequence dialogoTijeras;
    [SerializeField] private DialogueSequence dialogoTiempo;   // opcional
    [SerializeField] private DialogueSequence dialogoVamos;    // opcional

    [Header("Botón Saltar (salta toda la intro)")]
    [SerializeField] private Button botonSaltar;

    [Header("Cartel ¡COMIENZA! (opcional)")]
    [SerializeField] private GameObject cartelComienza;
    [SerializeField] private float duracionCartel = 1.5f;

    [Header("Ritmo")]
    [SerializeField] private float esperarAntes = 1f;
    [SerializeField] private float pausaEntrePasos = 0.6f;
    [Tooltip("Pausa temporal donde irá el cambio de la luna a menguante.")]
    [SerializeField] private float pausaCambioLuna = 1.5f;
    [Tooltip("Segundos que tarda en amanecer al ganar.")]
    [SerializeField] private float duracionAmanecerAlGanar = 2f;

    private Coroutine rutinaIntro;
    private bool introTerminada;
    private bool herramientasMostradas;

    private void Awake()
    {
        if (botonSaltar != null) botonSaltar.onClick.AddListener(SaltarIntro);
        if (cartelComienza != null) cartelComienza.SetActive(false);
        if (tijeras != null) tijeras.OnTomadas += AlTomarTijeras;
    }

    private void OnDestroy()
    {
        if (botonSaltar != null) botonSaltar.onClick.RemoveListener(SaltarIntro);
        if (tijeras != null) tijeras.OnTomadas -= AlTomarTijeras;
    }

    private void AlTomarTijeras()
    {
        SonidosNivel.Reproducir(SonidosNivel.Sonido.TomarTijeras);
    }

    private IEnumerator Start()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        diaNoche.PonerDia();
        if (lunaRecorrido != null) lunaRecorrido.Preparar();   // la luna arranca en el Punto A
        if (luna != null) luna.Ocultar();
        if (botonSaltar != null) botonSaltar.gameObject.SetActive(true);

        // ---------- INTRO ----------
        rutinaIntro = StartCoroutine(Intro());
        while (!introTerminada) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);

        if (botonSaltar != null) botonSaltar.gameObject.SetActive(false);

        if (tijeras == null || corteManager == null || lunaRecorrido == null)
        {
            Debug.LogWarning("[Nivel] Faltan asignar las Tijeras, el Corte Manager o el Luna Recorrido.");
            yield break;
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(JugarMinijuego());
    }

    // El primer intento y los reintentos comparten el mismo cartel y la misma mecánica.
    private IEnumerator JugarMinijuego()
    {
        // ---------- JUEGO ----------
        if (cartelComienza != null)
        {
            cartelComienza.SetActive(true);
            SonidosNivel.Reproducir(SonidosNivel.Sonido.Comienza);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(duracionCartel));
            cartelComienza.SetActive(false);
        }

        tijeras.Habilitar();   // recién ahora se pueden tomar las tijeras
        corteManager.Activar();
        lunaRecorrido.Iniciar();
        Debug.Log("[Nivel] ¡Comienza! La luna empezó su recorrido");

        Resultado res = Resultado.Jugando;
        while (res == Resultado.Jugando)
        {
            if (corteManager.TodosCortados) res = Resultado.Gano;
            else if (corteManager.HuboCorteIncorrecto) res = Resultado.PerdioIncorrecto;
            else if (lunaRecorrido.Llego) res = Resultado.PerdioTiempo;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        // ---------- FINAL ----------
        SonidosNivel.ApagarFondo();
        corteManager.Desactivar();
        lunaRecorrido.Detener();
        tijeras.Ocultar();

        switch (res)
        {
            case Resultado.Gano:
                Debug.Log("[Nivel] ¡Ganaste!");
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(diaNoche.TransicionarADia(duracionAmanecerAlGanar));
                if (resultado != null) resultado.MostrarGanaste();
                break;

            case Resultado.PerdioTiempo:
                Debug.Log("[Nivel] Se acabó el tiempo");
                diaNoche.PonerDia();
                if (resultado != null) resultado.MostrarPerdiste(true);
                break;

            case Resultado.PerdioIncorrecto:
                Debug.Log("[Nivel] Cortó un yatul incorrecto");
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(0.8f)); // que alcance a verse el corte
                if (resultado != null) resultado.MostrarPerdiste(false);
                break;
        }
    }

    public void ReiniciarMinijuego()
    {
        if (tijeras == null || corteManager == null || lunaRecorrido == null) return;

        StopAllCoroutines();
        rutinaIntro = null;
        introTerminada = true;
        if (resultado != null) resultado.OcultarResultados();
        if (dialogo != null) dialogo.Cerrar();
        if (botonSaltar != null) botonSaltar.gameObject.SetActive(false);

        corteManager.Reiniciar();
        lunaRecorrido.Preparar();
        diaNoche.PonerNoche();
        if (luna != null) { luna.MostrarYa(); luna.PonerMenguanteYa(); }
        cultivo.CrecerTodasYa();
        tijeras.Ocultar();
        herramientasMostradas = false;
        MostrarHerramientas();
        SonidosNivel.ReanudarFondoNoche();

        StartCoroutine(JugarMinijuego());
    }

    private IEnumerator Intro()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        // 1. De día, el guía explica
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(esperarAntes));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Hablar(dialogoIntro));

        // 2. Noche, luna y crecimiento
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(pausaEntrePasos));
        SonidosNivel.Reproducir(SonidosNivel.Sonido.Noche);
        SonidosNivel.EmpezarAmbienteNoche();
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(diaNoche.Transicionar());

        if (luna != null)
        {
            SonidosNivel.Reproducir(SonidosNivel.Sonido.Luna);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(luna.Aparecer());
        }

        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(pausaEntrePasos));
        SonidosNivel.Reproducir(SonidosNivel.Sonido.Crecer);
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(cultivo.CrecerTodas());

        // 3. Los yatules crecieron, pero hay que esperar
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(pausaEntrePasos));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Hablar(dialogoCrecieron));

        // 4. La luna pasa de llena a menguante
        if (luna != null)
        {
            SonidosNivel.Reproducir(SonidosNivel.Sonido.Luna);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(luna.CambiarAMenguante());
        }
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(pausaCambioLuna));

        // 5. Por qué en luna menguante
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Hablar(dialogoMenguante));

        // 6. Tijeras y líneas mientras el guía explica el corte
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSeconds(pausaEntrePasos));
        MostrarHerramientas();
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Hablar(dialogoTijeras));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Hablar(dialogoTiempo));
        yield return global::Santiago.Pausa.PausaGlobal.Esperar(Hablar(dialogoVamos));

        rutinaIntro = null;
        introTerminada = true;
    }

    private void MostrarHerramientas()
    {
        if (herramientasMostradas) return;
        herramientasMostradas = true;

        if (tijeras != null)
        {
            tijeras.Mostrar();
            SonidosNivel.Reproducir(SonidosNivel.Sonido.Tijeras);
        }
        // Solo la primera marca, como ejemplo; las demás salen durante el juego
        if (corteManager != null) corteManager.MostrarPrimera();
    }

    // Botón Saltar: deja todo como queda al final de la intro y pasa directo al juego.
    public void SaltarIntro()
    {
        if (introTerminada) return;

        SonidosNivel.Reproducir(SonidosNivel.Sonido.Boton);
        SonidosNivel.EmpezarAmbienteNoche(0.5f);
        if (rutinaIntro != null) StopCoroutine(rutinaIntro);
        rutinaIntro = null;

        if (dialogo != null) dialogo.Cerrar();
        diaNoche.PonerNoche();
        if (luna != null) { luna.MostrarYa(); luna.PonerMenguanteYa(); }
        cultivo.CrecerTodasYa();
        MostrarHerramientas();

        Debug.Log("[Nivel] Intro saltada");
        introTerminada = true;
    }

    // Reproduce un diálogo y espera a que termine (pasa solo por tiempo).
    private IEnumerator Hablar(DialogueSequence secuencia)
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        if (secuencia == null) yield break; // los opcionales se saltan sin aviso
        if (dialogo == null)
        {
            Debug.LogWarning("[Nivel] El campo 'Dialogo' está vacío: arrastra ahí el objeto que tiene el DialogueController.");
            yield break;
        }
        if (secuencia.lineas.Count == 0)
        {
            Debug.LogWarning($"[Nivel] El diálogo '{secuencia.name}' no tiene líneas: agrégalas con el + en el Inspector.");
            yield break;
        }

        bool terminado = false;
        dialogo.Reproducir(secuencia, () => terminado = true);
        while (!terminado) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
    }
}
