using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Santiago.Voces;

namespace EcosDelOrigen.Santiago.Hilado
{
    public class HiladoTutorialManager : MonoBehaviour
    {
        [SerializeField] private HiladoAudioController audioNivel;
        [SerializeField] private RemediosVozGuia vozGuia;
        private DialogoGuia dialogoVoz;
        private Coroutine avanceTintado;
        [Header("Pantallas")]
        [SerializeField] private GameObject panelTablero;
        [SerializeField] private GameObject panelSeleccion;

        [Header("Textos")]
        [SerializeField] private TMP_Text textoTitulo;
        [FormerlySerializedAs("textoDialogo")]
        [SerializeField] private TMP_Text textoDialogoTablero;
        [SerializeField] private TMP_Text textoDialogoSeleccion;

        [Header("Escritura del guia")]
        [SerializeField, Min(0f)] private float segundosPorLetra = 0.03f;
        [Tooltip("Pausa despues de terminar el dialogo del tablero antes de pasar automaticamente a la seleccion.")]
        [SerializeField, Min(0f)] private float pausaTrasTablero = 2f;
        [Tooltip("Pausa despues de terminar de escribir la felicitacion y antes de mostrar la explicacion.")]
        [SerializeField, Min(0f)] private float pausaTrasFelicitacion = 2f;
        [SerializeField, Min(0f)] private float pausaTrasExplicacion = 2f;

        [Header("Minijuego de hilado")]
        [SerializeField] private HiladoGameManager minijuego;

        [Header("Segunda ronda: lana cafe")]
        [SerializeField] private GameObject panelSeleccionCafe;
        [SerializeField] private Button botonLanaCafe;
        [SerializeField] private RectTransform zonaHusoCafe;
        [SerializeField] private TMP_Text textoDialogoCafe;
        [SerializeField] private GameObject recuadroExplicacionCafe;
        [SerializeField] private HiladoGameManager minijuegoCafe;
        [SerializeField, TextArea(3, 6)] private string dialogoVictoriaBlanca =
            "¡Muy bien! Lograste hilar la lana blanca. Ahora vamos a hacerlo con la lana café.";
        [SerializeField, TextArea(3, 6)] private string dialogoSeleccionCafe =
            "Selecciona la lana café y arrástrala hacia el volante de huso para empezar a hilarla.";
        [SerializeField, TextArea(3, 6)] private string dialogoVictoriaCafe =
            "¡Bien hecho! Lo hiciste muy bien. Hilaste la lana café. Ahora vamos a pintar la lana roja.";

        [Header("Continuacion despues de las dos lanas")]
        [SerializeField] private GameObject panelSiguienteSeccion;
        [SerializeField] private UnityEvent alCompletarLanas = new UnityEvent();

        [Header("Escena de destino despues de pintar y preparar las tres lanas")]
        [Tooltip("Nombre o ruta de la escena incluida en Build Profiles. Puede quedar vacio hasta crear la escena.")]
        [SerializeField] private string escenaSiguiente = "";

        [Header("Interaccion")]
        [SerializeField] private Button botonSaltar;
        [Tooltip("Boton Saltar del segundo panel, usado durante la felicitacion y la explicacion.")]
        [SerializeField] private Button botonSaltarSeleccion;
        [SerializeField] private Button botonLana;
        [Tooltip("Zona sobre el volante de huso donde se debe soltar la lana.")]
        [SerializeField] private RectTransform zonaHuso;

        [Header("Vista explicativa (opcional)")]
        [Tooltip("Recuadro con ejemplos visuales de botones. Se muestra despues de colocar la lana; no es una partida.")]
        [SerializeField] private GameObject recuadroExplicacion;

        [Header("Contenido editable")]
        [SerializeField, TextArea(2, 4)] private string titulo =
            "Proceso Paso 1: usa el volante de huso para hilar la lana";
        [SerializeField, TextArea(3, 6)] private string dialogoTablero =
            "Para poder volver la isikwan (lana) en hilos, necesitaremos el volante de huso para poder hacer el proceso de hilado";
        [SerializeField, TextArea(3, 6)] private string dialogoSeleccion =
            "Selecciona la lana que vas a trabajar y empieza a hilar la lana";
        [SerializeField, TextArea(3, 6)] private string dialogoFelicitacion =
            "¡Muy bien! Ya colocaste la lana en el volante de huso.";
        [FormerlySerializedAs("dialogoLanaColocada")]
        [InspectorName("Dialogo explicacion del minijuego")]
        [SerializeField, TextArea(4, 8)] private string dialogoExplicacion =
            "Dentro del recuadro aparecerán botones en posiciones aleatorias. Presiónalos antes de que desaparezcan para hilar la lana. Cada acierto sumará al contador; los botones que desaparezcan sin pulsarlos contarán como perdidos.";
        [SerializeField, TextArea(3, 6)] private string dialogoVictoria =
            "¡Muy bien! Completaste los 20 botones y lograste hilar la lana.";

        private enum Estado { Tablero, Seleccion, Felicitacion, Explicacion, Jugando, Finalizado, VictoriaBlanca }
        private Estado estado = Estado.Tablero;
        private bool escribiendo;
        private bool minijuegoActivo;
        private TMP_Text textoActual;
        private Coroutine escritura;
        private Coroutine avanceTablero;
        private Coroutine secuenciaTrasEntrega;
        private Coroutine avanceExplicacion;
        private Image fondoTablero;
        private Image fondoSeleccion;
        private bool trabajandoCafe;
        private Coroutine avanceLanaCafe;
        private bool continuacionEmitida;
        private bool cambiandoEscena;

        private void OnEnable()
        {
            Canvas.preWillRenderCanvases += AjustarFondos;
        }

        private void AjustarFondos()
        {
            if (panelTablero == null || panelSeleccion == null) return;
            if (fondoTablero == null) fondoTablero = BuscarFondo(panelTablero);
            if (fondoSeleccion == null) fondoSeleccion = BuscarFondo(panelSeleccion);
            CubrirCanvas(fondoTablero);
            CubrirCanvas(fondoSeleccion);
        }

        private static Image BuscarFondo(GameObject panel)
        {
            foreach (Image imagen in panel.GetComponentsInChildren<Image>(true))
                if (imagen.gameObject.name == "Fondo") return imagen;
            return null;
        }

        private static void CubrirCanvas(Image imagen)
        {
            if (imagen == null || imagen.sprite == null) return;
            Canvas canvas = imagen.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var superficie = canvas.rootCanvas.transform as RectTransform;
            RectTransform fondo = imagen.rectTransform;
            if (superficie == null || fondo.parent == null ||
                superficie.rect.width <= 0f || superficie.rect.height <= 0f ||
                Mathf.Abs(fondo.localScale.x) < 0.0001f || Mathf.Abs(fondo.localScale.y) < 0.0001f) return;

            Vector2 sprite = imagen.sprite.rect.size;
            float factor = Mathf.Max(superficie.rect.width / sprite.x, superficie.rect.height / sprite.y);
            Vector3 tamano = fondo.parent.InverseTransformVector(
                superficie.TransformVector(new Vector3(sprite.x * factor, sprite.y * factor, 0f)));
            float ancho = Mathf.Abs(tamano.x / fondo.localScale.x);
            float alto = Mathf.Abs(tamano.y / fondo.localScale.y);
            if (!Mathf.Approximately(fondo.rect.width, ancho))
                fondo.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ancho);
            if (!Mathf.Approximately(fondo.rect.height, alto))
                fondo.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, alto);
            Vector3 centro = fondo.parent.InverseTransformPoint(superficie.TransformPoint(superficie.rect.center));
            if ((fondo.localPosition - centro).sqrMagnitude > 0.0001f) fondo.localPosition = centro;
        }

        public bool PuedeArrastrarLana => isActiveAndEnabled &&
            estado == Estado.Seleccion && panelSeleccion.activeInHierarchy;

        private void Awake()
        {
            if (panelTablero == null || panelSeleccion == null ||
                textoTitulo == null || textoDialogoTablero == null ||
                textoDialogoSeleccion == null ||
                botonSaltar == null || botonLana == null || zonaHuso == null)
            {
                Debug.LogError("Hilado tutorial: asigna todas las referencias del Inspector.", this);
                enabled = false;
                return;
            }

            botonSaltar.onClick.AddListener(Saltar);
            if (botonSaltarSeleccion != null && botonSaltarSeleccion != botonSaltar)
                botonSaltarSeleccion.onClick.AddListener(Saltar);
            var arrastre = botonLana.GetComponent<HiladoLanaDrag>();
            if (arrastre == null)
                arrastre = botonLana.gameObject.AddComponent<HiladoLanaDrag>();
            arrastre.Inicializar(this);

            textoTitulo.text = titulo;
            textoDialogoTablero.text = dialogoTablero;
            textoDialogoSeleccion.text = "";
            textoDialogoTablero.maxVisibleCharacters = 0;
            textoDialogoSeleccion.maxVisibleCharacters = 0;
            panelTablero.SetActive(true);
            panelSeleccion.SetActive(false);
            ActualizarBotonesSaltar();
            botonLana.interactable = false;
            if (recuadroExplicacion != null) recuadroExplicacion.SetActive(false);
            if (panelSeleccionCafe != null) panelSeleccionCafe.SetActive(false);
        }

        private void Start()
        {
            if (!enabled) return;
            MostrarDialogo(textoDialogoTablero, dialogoTablero, 1);
            avanceTablero = StartCoroutine(AvanzarTrasDialogoTablero());
        }

        private IEnumerator AvanzarTrasDialogoTablero()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(EsperarDialogo(pausaTrasTablero));
            while (minijuegoActivo) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);

            avanceTablero = null;
            MostrarSeleccion();
        }

        private void Saltar()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (panelSiguienteSeccion != null && panelSiguienteSeccion.activeInHierarchy)
            {
                var tintado = panelSiguienteSeccion.GetComponent<TintadoLanaManager>();
                if (tintado != null && tintado.isActiveAndEnabled)
                {
                    if (tintado.PuedeContinuar) CambiarAEscenaSiguiente();
                    else tintado.Saltar();
                    return;
                }
            }
            if (!isActiveAndEnabled || minijuegoActivo || estado == Estado.Seleccion) return;

            if (vozGuia != null)
            {
                if (!vozGuia.IntentarSaltar(dialogoVoz, out bool avanzar) || !avanzar) return;
            }

            if (vozGuia == null && escribiendo)
            {
                CompletarTexto();
                return;
            }

            if (estado == Estado.Tablero) MostrarSeleccion();
            else if (estado == Estado.Felicitacion) MostrarExplicacion();
            else if (estado == Estado.Explicacion && minijuego != null) ComenzarPartida();
            else if (estado == Estado.VictoriaBlanca) MostrarSeleccionCafe();
            else if (estado == Estado.Finalizado && trabajandoCafe) ContinuarTrasLanas();
        }

        public void CambiarAEscenaSiguiente()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (cambiandoEscena || minijuegoActivo || estado != Estado.Finalizado || !trabajandoCafe) return;
            if (panelSiguienteSeccion == null || !panelSiguienteSeccion.activeInHierarchy) return;
            var tintado = panelSiguienteSeccion.GetComponent<TintadoLanaManager>();
            if (tintado == null || !tintado.isActiveAndEnabled || !tintado.PuedeContinuar) return;
            string destino = escenaSiguiente.Trim();
            if (string.IsNullOrEmpty(destino))
            {
                Debug.LogWarning("Hilado: escribe la escena de destino en Escena Siguiente del HiladoTutorialManager.", this);
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(destino))
            {
                Debug.LogWarning("Hilado: la escena '" + destino + "' no esta disponible. Agregala a la lista de escenas de Build Profiles.", this);
                return;
            }
            cambiandoEscena = true;
            ConfigurarBotonSaltar(botonSaltar, false);
            ConfigurarBotonSaltar(botonSaltarSeleccion, false);
            SceneManager.LoadScene(destino);
        }

        private void MostrarSeleccion()
        {
            if (!isActiveAndEnabled || estado != Estado.Tablero) return;

            if (avanceTablero != null) StopCoroutine(avanceTablero);
            avanceTablero = null;
            estado = Estado.Seleccion;
            panelTablero.SetActive(false);
            panelSeleccion.SetActive(true);
            ActualizarBotonesSaltar();
            botonLana.interactable = true;
            MostrarDialogo(textoDialogoSeleccion, dialogoSeleccion, 2);
        }

        private void MostrarDialogo(TMP_Text texto, string contenido, int numero)
        {
            CompletarTexto();
            textoActual = texto;
            if (vozGuia != null)
            {
                dialogoVoz = vozGuia.Mostrar(texto, contenido, numero, segundosPorLetra);
                return;
            }
            textoActual.text = contenido;
            textoActual.maxVisibleCharacters = 0;
            textoActual.ForceMeshUpdate();

            if (segundosPorLetra <= 0f)
            {
                CompletarTexto();
                return;
            }

            escribiendo = true;
            escritura = StartCoroutine(EscribirTexto());
        }

        private IEnumerator EscribirTexto()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            int total = textoActual.textInfo.characterCount;
            for (int i = 1; i <= total; i++)
            {
                textoActual.maxVisibleCharacters = i;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(segundosPorLetra));
            }

            textoActual.maxVisibleCharacters = int.MaxValue;
            escribiendo = false;
            escritura = null;
        }

        private void CompletarTexto()
        {
            if (escritura != null) StopCoroutine(escritura);
            escritura = null;
            escribiendo = false;
            if (textoActual != null) textoActual.maxVisibleCharacters = int.MaxValue;
        }

        public bool IntentarEntregarLana(Vector2 posicionPantalla, Camera camaraEvento)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return false;
            if (!PuedeArrastrarLana || !zonaHuso.gameObject.activeInHierarchy ||
                !RectTransformUtility.RectangleContainsScreenPoint(
                    zonaHuso, posicionPantalla, camaraEvento)) return false;

            estado = Estado.Felicitacion;
            if (audioNivel != null) audioNivel.ColocarLana();
            ActualizarBotonesSaltar();
            botonLana.GetComponent<RectTransform>().position = zonaHuso.position;
            botonLana.interactable = false;
            if (recuadroExplicacion != null) recuadroExplicacion.SetActive(false);
            MostrarDialogo(textoDialogoSeleccion, dialogoFelicitacion, 3);
            secuenciaTrasEntrega = StartCoroutine(MostrarExplicacionTrasFelicitacion());
            return true;
        }

        public void SonarTomarLana()
        {
            if (PuedeArrastrarLana && audioNivel != null) audioNivel.TomarLana();
        }

        private IEnumerator MostrarExplicacionTrasFelicitacion()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(EsperarDialogo(pausaTrasFelicitacion));
            while (minijuegoActivo) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);

            secuenciaTrasEntrega = null;
            MostrarExplicacion();
        }

        private void MostrarExplicacion()
        {
            if (!isActiveAndEnabled || minijuegoActivo || estado != Estado.Felicitacion) return;
            if (secuenciaTrasEntrega != null) StopCoroutine(secuenciaTrasEntrega);
            secuenciaTrasEntrega = null;
            estado = Estado.Explicacion;
            ActualizarBotonesSaltar();
            if (recuadroExplicacion != null) recuadroExplicacion.SetActive(true);
            MostrarDialogo(textoDialogoSeleccion, dialogoExplicacion, 4);
            if (minijuego != null)
                avanceExplicacion = StartCoroutine(AvanzarTrasExplicacion());
        }

        private IEnumerator AvanzarTrasExplicacion()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(EsperarDialogo(pausaTrasExplicacion));
            avanceExplicacion = null;
            ComenzarPartida();
        }

        private void ComenzarPartida()
        {
            if (!isActiveAndEnabled || estado != Estado.Explicacion || minijuegoActivo) return;
            if (avanceExplicacion != null) StopCoroutine(avanceExplicacion);
            avanceExplicacion = null;
            if (minijuego == null)
            {
                Debug.LogError("Hilado tutorial: asigna el HiladoGameManager en el campo Minijuego.", this);
                return;
            }
            minijuego.Iniciar();
        }

        public void IniciarMinijuego()
        {
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            estado = Estado.Jugando;
            minijuegoActivo = true;
            ActualizarBotonesSaltar();
        }

        public void FinalizarMinijuego()
        {
            minijuegoActivo = false;
            if (estado == Estado.Jugando) estado = Estado.Explicacion;
            ActualizarBotonesSaltar();
        }

        public void MostrarResultadoHilado()
        {
            minijuegoActivo = false;
            if (!trabajandoCafe && minijuegoCafe != null)
            {
                estado = Estado.VictoriaBlanca;
                MostrarDialogo(textoDialogoSeleccion, dialogoVictoriaBlanca, 5);
                ActualizarBotonesSaltar();
                avanceLanaCafe = StartCoroutine(AvanzarALanaCafe());
                return;
            }
            estado = Estado.Finalizado;
            MostrarDialogo(textoDialogoSeleccion, trabajandoCafe ? dialogoVictoriaCafe : dialogoVictoria, trabajandoCafe ? 7 : 13);
            ActualizarBotonesSaltar();
            if (vozGuia != null && trabajandoCafe)
                avanceTintado = StartCoroutine(ContinuarTrasDialogoFinal());
        }

        private IEnumerator EsperarDialogo(float pausaSinVoz)
        {
            if (vozGuia != null)
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(vozGuia.Esperar(dialogoVoz));
            else
            {
                while (escribiendo) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(pausaSinVoz));
            }
        }

        private IEnumerator ContinuarTrasDialogoFinal()
        {
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(vozGuia.Esperar(dialogoVoz));
            avanceTintado = null;
            ContinuarTrasLanas();
        }

        private void ContinuarTrasLanas()
        {
            if (estado != Estado.Finalizado || !trabajandoCafe || continuacionEmitida) return;
            if (avanceTintado != null) StopCoroutine(avanceTintado);
            avanceTintado = null;
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            continuacionEmitida = true;
            if (panelSiguienteSeccion != null)
            {
                minijuego.OcultarResultado();
                panelSeleccion.SetActive(false);
                ConfigurarBotonSaltar(botonSaltar, false);
                ConfigurarBotonSaltar(botonSaltarSeleccion, false);
                panelSiguienteSeccion.SetActive(true);
            }
            alCompletarLanas.Invoke();
        }

        private IEnumerator AvanzarALanaCafe()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(EsperarDialogo(pausaTrasFelicitacion));
            avanceLanaCafe = null;
            MostrarSeleccionCafe();
        }

        private void MostrarSeleccionCafe()
        {
            if (!isActiveAndEnabled || estado != Estado.VictoriaBlanca) return;
            if (panelSeleccionCafe == null || botonLanaCafe == null || zonaHusoCafe == null ||
                textoDialogoCafe == null || recuadroExplicacionCafe == null || minijuegoCafe == null)
            {
                Debug.LogError("Hilado: asigna las referencias de la segunda ronda de lana cafe.", this);
                return;
            }
            if (avanceLanaCafe != null) StopCoroutine(avanceLanaCafe);
            avanceLanaCafe = null;
            minijuego.OcultarResultado();
            panelSeleccion.SetActive(false);

            // Cada ronda conserva su propia UI y controlador; el tutorial conduce ambas.
            trabajandoCafe = true;
            panelSeleccion = panelSeleccionCafe;
            botonLana = botonLanaCafe;
            zonaHuso = zonaHusoCafe;
            textoDialogoSeleccion = textoDialogoCafe;
            recuadroExplicacion = recuadroExplicacionCafe;
            minijuego = minijuegoCafe;
            fondoSeleccion = null;
            var arrastre = botonLana.GetComponent<HiladoLanaDrag>();
            if (arrastre == null) arrastre = botonLana.gameObject.AddComponent<HiladoLanaDrag>();
            arrastre.Inicializar(this);
            estado = Estado.Seleccion;
            panelSeleccion.SetActive(true);
            botonLana.gameObject.SetActive(true);
            botonLana.interactable = true;
            recuadroExplicacion.SetActive(false);
            ActualizarBotonesSaltar();
            MostrarDialogo(textoDialogoSeleccion, dialogoSeleccionCafe, 6);
        }

        private void ActualizarBotonesSaltar()
        {
            bool disponible = isActiveAndEnabled && !minijuegoActivo && estado != Estado.Seleccion;
            if (botonSaltar == botonSaltarSeleccion)
            {
                ConfigurarBotonSaltar(botonSaltar, disponible);
                return;
            }
            ConfigurarBotonSaltar(botonSaltar, disponible && estado == Estado.Tablero);
            ConfigurarBotonSaltar(botonSaltarSeleccion, disponible && estado != Estado.Tablero);
        }

        private static void ConfigurarBotonSaltar(Button boton, bool visible)
        {
            if (boton == null) return;
            boton.interactable = visible;
            boton.gameObject.SetActive(visible);
        }

        private void OnDisable()
        {
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            if (avanceTintado != null) StopCoroutine(avanceTintado);
            avanceTintado = null;
            Canvas.preWillRenderCanvases -= AjustarFondos;
            ConfigurarBotonSaltar(botonSaltar, false);
            ConfigurarBotonSaltar(botonSaltarSeleccion, false);
            if (avanceTablero != null) StopCoroutine(avanceTablero);
            avanceTablero = null;
            if (avanceExplicacion != null) StopCoroutine(avanceExplicacion);
            avanceExplicacion = null;
            if (avanceLanaCafe != null) StopCoroutine(avanceLanaCafe);
            avanceLanaCafe = null;
            if (secuenciaTrasEntrega != null) StopCoroutine(secuenciaTrasEntrega);
            secuenciaTrasEntrega = null;
            CompletarTexto();
        }

        private void OnDestroy()
        {
            if (botonSaltar != null)
                botonSaltar.onClick.RemoveListener(Saltar);
            if (botonSaltarSeleccion != null && botonSaltarSeleccion != botonSaltar)
                botonSaltarSeleccion.onClick.RemoveListener(Saltar);
        }
    }
}
