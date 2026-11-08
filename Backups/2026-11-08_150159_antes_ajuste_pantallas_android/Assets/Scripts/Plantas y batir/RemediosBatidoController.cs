using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Santiago.Voces;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EcosDelOrigen.Remedios
{
    // Minijuego de revolver: el jugador sacude el celular de lado a lado.
    // Cada sacudida llena la barra de progreso y hace aparecer poco a poco la imagen
    // del agua preparada (ej. "Agua Calendula") encima del vaso.
    // Sirve para las 3 plantas: solo cambia el numero de vaso, la imagen y el aviso que se pasan en Iniciar().
    // Todo lo visual vive dentro del panel del acercamiento (ej. "Momento5 batirCalendula").
    // Para probar en el computador: activa "Contar Clics" y cada clic del mouse = 1 sacudida
    // (tambien sirven las teclas ← y → alternando). Antes de exportar al celular, desmarcalo.
    public class RemediosBatidoController : MonoBehaviour
    {
        [Header("Panel del batido (hermano de los otros paneles)")]
        [Tooltip("El panel del acercamiento, por ejemplo 'Momento5 batirCalendula'.")]
        [SerializeField] private GameObject panelBatido;
        [Tooltip("Los 3 vasos DEL ACERCAMIENTO, de izquierda a derecha (mismo orden que en Momento3).")]
        [SerializeField] private Image[] vasos = new Image[3];
        [Tooltip("Opcional: la flor encima de cada vaso del acercamiento. Solo se muestra la del vaso elegido.")]
        [SerializeField] private Image[] plantasEnVaso = new Image[0];
        [Tooltip("Opcional: un vaso de agua preparada acomodado A MANO encima de cada vaso " +
                 "(ej. Vaso_Agua_1, _2, _3), en el mismo orden que Vasos. Asi puedes ajustar su " +
                 "posicion, escala y ancho. Si esta vacio, el script crea la imagen solo.")]
        [SerializeField] private Image[] aguasPreparadas = new Image[0];
        [SerializeField] private TMP_Text textoGuia;
        [SerializeField] private RemediosVozGuia vozGuia;
        [Tooltip("Texto del globo dentro del panel de derrota, sin incluir el cartel grande.")]
        [SerializeField] private TMP_Text textoGuiaDerrota;
        private DialogoGuia dialogoVoz;
        private string mensajeDerrotaVisible;
        private int numeroAviso;
        [Tooltip("El globo de dialogo completo (ej. 'Dialogo' del Momento5). Se oculta mientras " +
                 "se ven los mensajes de ganar/perder. Si esta vacio, se oculta solo el texto.")]
        [SerializeField] private GameObject globoDialogo;
        [Tooltip("Otras cosas que se esconden mientras se ven los mensajes de ganar/perder " +
                 "(ej. 'Guia' del Momento5). Vuelven a aparecer al reintentar o al terminar el mensaje de ganar.")]
        [SerializeField] private GameObject[] ocultarDuranteMensajes = new GameObject[0];
        [Tooltip("Slider de progreso debajo del vaso (0 = vacio, 1 = lleno).")]
        [SerializeField] private Slider barraProgreso;
        [Tooltip("Slider del cronometro arriba a la izquierda (1 = tiempo completo, 0 = se acabo).")]
        [SerializeField] private Slider barraTiempo;

        [Header("Mensajes grandes")]
        [SerializeField] private GameObject bannerComienza;
        [SerializeField] private GameObject bannerGanaste;
        [SerializeField] private GameObject bannerPerdiste;
        [SerializeField] private Button botonReintentar;
        [Tooltip("El boton Saltar compartido. Solo se ve mientras el guia habla antes de '¡COMIENZA!'.")]
        [SerializeField] private Button botonSaltar;

        [Header("Reglas del minijuego")]
        [SerializeField, Min(1)] private float duracion = 15f;
        [Tooltip("Cuantas sacudidas de lado a lado se necesitan para llenar la barra.")]
        [SerializeField, Min(1)] private int sacudidasNecesarias = 20;
        [Tooltip("Que tan fuerte hay que mover el celular. Mas bajo = mas facil.")]
        [SerializeField, Range(0.1f, 2f)] private float umbralSacudida = 0.6f;
        [Tooltip("Tiempo minimo (segundos) entre una sacudida y la siguiente. Evita que un solo " +
                 "movimiento cuente varias veces por el rebote del celular. Mas alto = mas dificil.")]
        [SerializeField, Range(0f, 1f)] private float tiempoEntreSacudidas = 0.25f;

        [Header("Tiempos de los mensajes")]
        [Tooltip("Segundos que el guia habla antes de '¡COMIENZA!'. Saltar los acorta.")]
        [SerializeField, Min(0)] private float pausaInstruccion = 3f;
        [SerializeField, Min(0)] private float duracionComienza = 1.5f;
        [SerializeField, Min(0)] private float duracionGanaste = 2.5f;


        [Header("Dialogos editables")]
        [TextArea(2, 6)]
        [SerializeField]
        private string instruccion =
            "¡Sacude tu dispositivo de lado a lado para revolver el vaso y llenar la barra antes de que se acabe el tiempo!";
        [TextArea(2, 6)]
        [SerializeField]
        private string textoPerdiste =
            "Vaya, no completaste la misión antes de que se acabara el tiempo. ¡Vuelve a intentarlo!";
        [TextArea(2, 6)]
        [SerializeField]
        private string textoGanaste =
            "¡Muy bien! Revolviste el vaso a tiempo.";

        [Header("Modo de prueba")]
        [Tooltip("Marcado: cada clic del mouse cuenta como una sacudida (para probar en el PC). " +
                 "DESMARCALO antes de exportar al celular, para que solo cuente el movimiento.")]
        [SerializeField] private bool contarClics = true;
        [Tooltip("Opcional: un texto donde ver las sacudidas y los valores del acelerometro.")]
        [SerializeField] private TMP_Text textoDepuracion;

        [Header("Sonidos (opcional)")]
        [SerializeField] private AudioSource fuenteAudio;
        [SerializeField] private AudioClip sonidoSacudida;
        [SerializeField] private AudioClip sonidoGanar;
        [SerializeField] private AudioClip sonidoPerder;
        [Tooltip("Segundos maximos que suena el ruido de batir cada vez que se sacude.")]
        [SerializeField, Range(0.1f, 3f)] private float duracionSonidoBatir = 0.8f;

        [Header("Al ganar (opcional, ademas del aviso por codigo)")]
        [SerializeField] private UnityEvent alGanar = new UnityEvent();

        private enum Estado { Inactivo, Preparando, Jugando, Terminado }
        private Estado estado = Estado.Inactivo;
        private bool preparado;

        private Image vasoActual;
        private Image aguaPreparada;
        private Image plantaActual;
        private float alfaPlanta = 1f;   // opacidad maxima de la flor actual
        private float alfaVaso = 1f;     // opacidad original del vaso actual
        private float[] alfaBasePlantas; // opacidad que pusiste en el Inspector a cada flor
        private Vector3[] escalaBasePlantas;
        private float[] alfaBaseVasos;
        private Sprite spriteFinal;
        private Action avisoAlGanar;
        private string avisoActual;

        private int sacudidas;
        private float tiempoRestante;
        private float progresoVisible;
        private Coroutine secuencia;

        // Lectura del acelerometro.
        private Vector2 gravedad;
        private Vector2 energia;
        private bool gravedadIniciada;
        private int ultimoLado;
        private float ultimaSacudida = -10f;

        public bool EnCurso => estado != Estado.Inactivo;

        private void Awake()
        {
            if (textoGuiaDerrota != null) mensajeDerrotaVisible = textoGuiaDerrota.text;
            if (panelBatido == null || textoGuia == null || barraProgreso == null || barraTiempo == null ||
                bannerComienza == null || bannerGanaste == null || bannerPerdiste == null ||
                botonReintentar == null || transform.IsChildOf(panelBatido.transform) || !VasosValidos())
            {
                Debug.LogError("Remedios batido: asigna panel, texto, las dos barras (Slider), los tres banners, " +
                               "Reintentar y los 3 Vasos (dentro del panel del batido, sin repetir). " +
                               "Este controlador debe estar FUERA del panel del batido.", this);
                enabled = false;
                return;
            }

            // Las barras solo muestran informacion: el jugador no las puede mover.
            barraProgreso.interactable = false;
            barraTiempo.interactable = false;
            barraProgreso.minValue = barraTiempo.minValue = 0f;
            barraProgreso.maxValue = barraTiempo.maxValue = 1f;

            botonReintentar.onClick.AddListener(Reintentar);
            if (botonSaltar != null) botonSaltar.onClick.AddListener(SaltarAviso);
            OcultarBanners();
            // Los vasos de agua preparada puestos a mano empiezan escondidos.
            if (UsaAguasManuales())
                foreach (Image agua in aguasPreparadas)
                {
                    agua.raycastTarget = false;
                    agua.gameObject.SetActive(false);
                }

            GuardarValoresBase();
            panelBatido.SetActive(false);
            preparado = true;
        }

        // Version corta (sin cambiar la imagen de la flor).
        public void Iniciar(int indiceVaso, Sprite aguaFinal, string aviso, Action alTerminar)
            => Iniciar(indiceVaso, aguaFinal, null, aviso, alTerminar);

        // Esconde el acercamiento (lo usa el controlador de plantas al pasar a la siguiente planta).
        public void Ocultar()
        {
            if (!preparado || estado != Estado.Inactivo) return;
            OcultarBanners();
            panelBatido.SetActive(false);
        }

        // Lo llama el controlador de la planta cuando ya esta dentro del vaso.
        // flor: imagen de la planta que se ve sobre el vaso y se desvanece (calendula, menta o siempreviva).
        public void Iniciar(int indiceVaso, Sprite aguaFinal, Sprite flor, string aviso, Action alTerminar)
            => Iniciar(indiceVaso, aguaFinal, flor, aviso, alTerminar, 1f, 1f);

        // opacidad y escala: ajustes de ESTA planta, multiplicados por lo que pusiste en el Inspector.
        public void Iniciar(int indiceVaso, Sprite aguaFinal, Sprite flor, string aviso, Action alTerminar,
                            float opacidad, float escala, int numeroDeAviso = 0)
        {
            GuardarValoresBase();
            // Avisa en la Console por que no pudo empezar, en vez de quedarse callado.
            if (!preparado)
            {
                Debug.LogError("Remedios batido: no puede empezar. Revisa que ControladorBatido este ACTIVO " +
                               "(check del objeto y del script) y que no haya un error rojo de 'asigna panel...' al dar Play.", this);
                return;
            }
            if (estado != Estado.Inactivo) return;
            if (aguaFinal == null)
            {
                Debug.LogError("Remedios batido: falta la imagen del agua preparada.", this);
                return;
            }
            if (indiceVaso < 0 || indiceVaso >= vasos.Length)
            {
                Debug.LogError($"Remedios batido: el vaso {indiceVaso} no existe en la lista Vasos.", this);
                return;
            }

            Image vaso = vasos[indiceVaso];
            vasoActual = vaso;
            alfaVaso = alfaBaseVasos[indiceVaso];
            avisoActual = string.IsNullOrEmpty(aviso) ? instruccion : aviso;
            numeroAviso = string.IsNullOrEmpty(aviso) || numeroDeAviso == 0 ? 27 : numeroDeAviso;

            // Solo se ve la flor del vaso elegido.
            plantaActual = null;
            if (plantasEnVaso != null && plantasEnVaso.Length == vasos.Length)
            {
                for (int i = 0; i < plantasEnVaso.Length; i++)
                    if (plantasEnVaso[i] != null) plantasEnVaso[i].gameObject.SetActive(i == indiceVaso);
                plantaActual = plantasEnVaso[indiceVaso];
                if (plantaActual != null)
                {
                    if (flor != null)
                    {
                        plantaActual.sprite = flor;
                        plantaActual.preserveAspect = true;
                    }
                    // Respeta la opacidad y el tamaño del Inspector, ajustados por planta.
                    alfaPlanta = alfaBasePlantas[indiceVaso] * Mathf.Clamp01(opacidad);
                    plantaActual.rectTransform.localScale = escalaBasePlantas[indiceVaso] * escala;
                }
            }

            spriteFinal = aguaFinal;
            avisoAlGanar = alTerminar;
            if (UsaAguasManuales())
            {
                // Usa el vaso que acomodaste en la escena, con tu posicion y tamaño.
                aguaPreparada = aguasPreparadas[indiceVaso];
                aguaPreparada.sprite = spriteFinal;
                aguaPreparada.color = new Color(1f, 1f, 1f, 0f);
                aguaPreparada.gameObject.SetActive(true);
            }
            else
            {
                aguaPreparada = ObtenerCapaAgua(vaso, spriteFinal);
            }

            panelBatido.SetActive(true);
            OcultarBanners();
            Reiniciar();
            if (secuencia != null) StopCoroutine(secuencia);
            secuencia = StartCoroutine(Arrancar(true));
        }

        private IEnumerator Arrancar(bool conInstruccion)
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            estado = Estado.Preparando;
            if (conInstruccion)
            {
                MostrarDialogo(true);
                if (vozGuia != null) dialogoVoz = vozGuia.Mostrar(textoGuia, avisoActual, numeroAviso);
                else textoGuia.text = avisoActual;

                // Mientras el guia habla, Saltar se puede usar para no esperar.
                saltoPedido = false;
                esperandoAviso = true;
                MostrarSaltar(true);
                if (vozGuia != null)
                    yield return global::Santiago.Pausa.PausaGlobal.Esperar(vozGuia.Esperar(dialogoVoz));
                else
                {
                    float espera = 0f;
                    while (espera < pausaInstruccion && !saltoPedido)
                    {
                        espera += global::Santiago.Pausa.PausaGlobal.DeltaTime;
                        yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
                    }
                }
                esperandoAviso = false;
            }

            // Desde aqui (¡COMIENZA!, minijuego y mensajes) Saltar no se muestra.
            MostrarSaltar(false);

            // Mientras se ve "¡COMIENZA!" se esconden el guia y su dialogo.
            MostrarDialogo(false);
            bannerComienza.SetActive(true);
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(duracionComienza));
            bannerComienza.SetActive(false);

            // Durante el minijuego no se ve el guia ni su dialogo: solo los vasos, el panel del tiempo y la barra.
            MostrarDialogo(false);
            ultimoLado = 0;
            gravedadIniciada = false;
            estado = Estado.Jugando;
            secuencia = null;
        }

        private void Update()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (estado != Estado.Jugando) return;

            // Cronometro.
            tiempoRestante -= global::Santiago.Pausa.PausaGlobal.DeltaTime;
            barraTiempo.value = Mathf.Clamp01(tiempoRestante / duracion);

            // Modo prueba: cada clic cuenta directamente como una sacudida.
            if (contarClics && ClicEsteFrame()) ContarSacudida();

            // Sacudidas: cuenta cada vez que el movimiento cambia de lado (izquierda <-> derecha).
            int lado = LeerLado();
            if (lado != 0 && lado != ultimoLado)
            {
                // Solo cuenta si ya paso un momento desde la anterior (ignora rebotes).
                if (ultimoLado != 0 && global::Santiago.Pausa.PausaGlobal.Tiempo - ultimaSacudida >= tiempoEntreSacudidas)
                {
                    ContarSacudida();
                    ultimaSacudida = global::Santiago.Pausa.PausaGlobal.Tiempo;
                }
                ultimoLado = lado;
            }

            // La barra sube suave hacia el valor real.
            float progresoReal = Mathf.Clamp01((float)sacudidas / sacudidasNecesarias);
            progresoVisible = Mathf.MoveTowards(progresoVisible, progresoReal, global::Santiago.Pausa.PausaGlobal.DeltaTime * 2f);
            barraProgreso.value = progresoVisible;
            MostrarAgua(progresoVisible);

            ActualizarDepuracion();

            if (sacudidas >= sacudidasNecesarias)
            {
                Ganar();
                return;
            }
            if (tiempoRestante <= 0f) Perder();
        }

        private void ContarSacudida()
        {
            sacudidas++;
            SonarBatir();
        }

        // Devuelve -1 (izquierda), 1 (derecha) o 0 (quieto).
        private int LeerLado()
        {
            int teclado = LeerTeclado();
            if (teclado != 0) return teclado;

            if (!LeerAcelerometro(out Vector3 a)) return 0;

            Vector2 plano = new Vector2(a.x, a.y);
            // Algunos sistemas dan m/s2 en vez de "g": lo normalizamos.
            if (plano.magnitude > 3f) plano /= 9.81f;

            // Separa la gravedad (lenta) del movimiento de la mano (rapido).
            if (!gravedadIniciada)
            {
                gravedad = plano;
                energia = Vector2.zero;
                gravedadIniciada = true;
                return 0;
            }
            float k = 1f - Mathf.Exp(-global::Santiago.Pausa.PausaGlobal.DeltaTime * 2f);
            gravedad = Vector2.Lerp(gravedad, plano, k);
            Vector2 mano = plano - gravedad;

            // Solo cuenta el movimiento de IZQUIERDA a DERECHA de la pantalla (no arriba/abajo).
            // La gravedad dice cual eje del celular apunta "hacia abajo"; el otro es el lateral.
            // Asi funciona en celular y en tablet, sosteniendolos en horizontal.
            float lateral;
            float gx = Mathf.Abs(gravedad.x), gy = Mathf.Abs(gravedad.y);
            if (Mathf.Max(gx, gy) > 0.5f)
            {
                lateral = gy >= gx ? mano.x : mano.y;
            }
            else
            {
                // Celular casi acostado: usa el eje donde mas se esta moviendo.
                float suave = 1f - Mathf.Exp(-global::Santiago.Pausa.PausaGlobal.DeltaTime * 4f);
                energia.x = Mathf.Lerp(energia.x, Mathf.Abs(mano.x), suave);
                energia.y = Mathf.Lerp(energia.y, Mathf.Abs(mano.y), suave);
                lateral = energia.x >= energia.y ? mano.x : mano.y;
            }

            if (lateral > umbralSacudida) return 1;
            if (lateral < -umbralSacudida) return -1;
            return 0;
        }

        private static bool LeerAcelerometro(out Vector3 valor)
        {
            valor = Vector3.zero;
#if ENABLE_INPUT_SYSTEM
            if (Accelerometer.current != null)
            {
                if (!Accelerometer.current.enabled) InputSystem.EnableDevice(Accelerometer.current);
                valor = Accelerometer.current.acceleration.ReadValue();
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (SystemInfo.supportsAccelerometer)
            {
                valor = Input.acceleration;
                return true;
            }
#endif
            return false;
        }

        private static bool ClicEsteFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0)) return true;
#endif
            return false;
        }

        private void ActualizarDepuracion()
        {
            if (textoDepuracion == null) return;
            string sensor = LeerAcelerometro(out Vector3 a)
                ? $"Acelerómetro: X {a.x:0.00}  Y {a.y:0.00}  Z {a.z:0.00}"
                : "Acelerómetro: no detectado (normal en el PC)";
            textoDepuracion.text = $"Sacudidas: {sacudidas}/{sacudidasNecesarias}\n{sensor}";
        }

        // Para probar en el computador: ← / A = izquierda, → / D = derecha.
        private static int LeerTeclado()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) return -1;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) return 1;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) return -1;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) return 1;
#endif
            return 0;
        }

        private void Ganar()
        {
            estado = Estado.Terminado;
            barraProgreso.value = 1f;
            MostrarAgua(1f);
            textoGuia.text = textoGanaste;
            MostrarDialogo(false);
            bannerGanaste.SetActive(true);
            CallarBatir();
            Sonar(sonidoGanar);
            if (secuencia != null) StopCoroutine(secuencia);
            secuencia = StartCoroutine(TerminarVictoria());
        }

        private IEnumerator TerminarVictoria()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(duracionGanaste));
            bannerGanaste.SetActive(false);
            // El acercamiento se queda visible con el vaso ya preparado y vuelve el guia.
            textoGuia.text = textoGanaste;
            MostrarDialogo(true);
            if (vozGuia != null)
            {
                dialogoVoz = vozGuia.Mostrar(textoGuia, textoGanaste, 28);
                esperandoAviso = true;
                MostrarSaltar(true);
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(vozGuia.Esperar(dialogoVoz));
                esperandoAviso = false;
                MostrarSaltar(false);
            }
            estado = Estado.Inactivo;
            secuencia = null;

            // El vaso se queda con su color final. Avisamos para seguir con la historia.
            Action aviso = avisoAlGanar;
            avisoAlGanar = null;
            aviso?.Invoke();
            alGanar.Invoke();
        }

        private void Perder()
        {
            estado = Estado.Terminado;
            barraTiempo.value = 0f;
            textoGuia.text = textoPerdiste;
            MostrarDialogo(false);
            bannerPerdiste.SetActive(true);
            if (vozGuia != null)
            {
                TMP_Text destino = textoGuiaDerrota != null ? textoGuiaDerrota : textoGuia;
                string mensaje = string.IsNullOrEmpty(mensajeDerrotaVisible) ? textoPerdiste : mensajeDerrotaVisible;
                dialogoVoz = vozGuia.Mostrar(destino, mensaje, textoGuiaDerrota != null ? 30 : 29);
            }
            CallarBatir();
            Sonar(sonidoPerder);
        }

        private void Reintentar()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (estado != Estado.Terminado || !bannerPerdiste.activeSelf) return;
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            bannerPerdiste.SetActive(false);
            Reiniciar();
            if (secuencia != null) StopCoroutine(secuencia);
            secuencia = StartCoroutine(Arrancar(false));
        }

        private void Reiniciar()
        {
            sacudidas = 0;
            progresoVisible = 0f;
            tiempoRestante = duracion;
            barraProgreso.value = 0f;
            barraTiempo.value = 1f;
            MostrarAgua(0f);
        }

        // 0 = invisible (se ve el vaso normal), 1 = se ve completa el agua preparada.
        // Mientras se revuelve: la flor se desvanece y el agua preparada aparece.
        // 0 = flor completa y vaso normal, 1 = flor invisible y agua preparada completa.
        private void MostrarAgua(float progreso)
        {
            if (aguaPreparada != null)
                aguaPreparada.color = new Color(1f, 1f, 1f, progreso);
            if (plantaActual != null)
            {
                Color c = plantaActual.color;
                c.a = alfaPlanta * (1f - progreso);
                plantaActual.color = c;
            }
            // El vaso sin batir (agua normal) tambien se desvanece, para que al final
            // solo quede el vaso con el agua de color. Sus hijos (flor, agua) no se afectan.
            if (vasoActual != null)
            {
                Color v = vasoActual.color;
                v.a = alfaVaso * (1f - progreso);
                vasoActual.color = v;
            }
        }

        // Crea (una sola vez) una imagen del agua preparada encima del vaso, del mismo tamaño.
        // Queda debajo de la planta porque se pone como primer hijo del vaso.
        private static Image ObtenerCapaAgua(Image vaso, Sprite sprite)
        {
            Transform existente = vaso.transform.Find("AguaPreparada");
            Image capa;
            if (existente != null && existente.TryGetComponent(out capa))
            {
                capa.sprite = sprite;
                return capa;
            }

            var objeto = new GameObject("AguaPreparada", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = (RectTransform)objeto.transform;
            rect.SetParent(vaso.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling();

            capa = objeto.GetComponent<Image>();
            capa.sprite = sprite;
            capa.preserveAspect = true;
            capa.raycastTarget = false;
            capa.color = new Color(1f, 1f, 1f, 0f);
            return capa;
        }

        // Guarda (una sola vez) la opacidad y escala que pusiste en el Inspector.
        private void GuardarValoresBase()
        {
            if (alfaBaseVasos != null) return;
            alfaBaseVasos = new float[vasos.Length];
            for (int i = 0; i < vasos.Length; i++)
                alfaBaseVasos[i] = vasos[i] != null ? vasos[i].color.a : 1f;

            int n = plantasEnVaso != null ? plantasEnVaso.Length : 0;
            alfaBasePlantas = new float[Mathf.Max(n, vasos.Length)];
            escalaBasePlantas = new Vector3[Mathf.Max(n, vasos.Length)];
            for (int i = 0; i < alfaBasePlantas.Length; i++)
            {
                Image p = i < n ? plantasEnVaso[i] : null;
                alfaBasePlantas[i] = p != null ? p.color.a : 1f;
                escalaBasePlantas[i] = p != null ? p.rectTransform.localScale : Vector3.one;
            }
        }

        private bool UsaAguasManuales()
        {
            if (aguasPreparadas == null || aguasPreparadas.Length != vasos.Length) return false;
            foreach (Image agua in aguasPreparadas)
                if (agua == null) return false;
            return true;
        }

        private bool VasosValidos()
        {
            if (vasos == null || vasos.Length != 3) return false;
            for (int i = 0; i < vasos.Length; i++)
            {
                if (vasos[i] == null || !vasos[i].transform.IsChildOf(panelBatido.transform)) return false;
                for (int j = 0; j < i; j++)
                    if (vasos[i] == vasos[j]) return false;
            }
            return true;
        }

        // Muestra u oculta el globo del guia (o solo el texto si no hay globo asignado).
        private void MostrarDialogo(bool visible)
        {
            GameObject objetivo = globoDialogo != null ? globoDialogo : textoGuia.gameObject;
            objetivo.SetActive(visible);
            if (ocultarDuranteMensajes == null) return;
            foreach (GameObject objeto in ocultarDuranteMensajes)
                if (objeto != null) objeto.SetActive(visible);
        }

        private void OcultarBanners()
        {
            bannerComienza.SetActive(false);
            bannerGanaste.SetActive(false);
            bannerPerdiste.SetActive(false);
        }

        private bool saltoPedido;
        private bool esperandoAviso;

        private void SaltarAviso()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (vozGuia != null)
            {
                if (esperandoAviso && botonSaltar != null && botonSaltar.isActiveAndEnabled && botonSaltar.interactable)
                    vozGuia.IntentarSaltar(dialogoVoz, out _);
                return;
            }
            if (esperandoAviso) saltoPedido = true;
        }

        private void MostrarSaltar(bool visible)
        {
            if (botonSaltar == null) return;
            botonSaltar.gameObject.SetActive(visible);
            botonSaltar.interactable = visible;
        }

        // El ruido de batir va en su propio "parlante" para poder cortarlo cuando termina el juego.
        private AudioSource fuenteBatir;
        private Coroutine cortarBatir;

        private void SonarBatir()
        {
            if (sonidoSacudida == null) return;
            if (fuenteBatir == null)
            {
                fuenteBatir = gameObject.AddComponent<AudioSource>();
                fuenteBatir.playOnAwake = false;
                fuenteBatir.loop = false;
                if (fuenteAudio != null)
                {
                    fuenteBatir.volume = fuenteAudio.volume;
                    fuenteBatir.outputAudioMixerGroup = fuenteAudio.outputAudioMixerGroup;
                }
            }
            // Si ya esta sonando, sigue sonando (no lo reinicia); solo alarga el tiempo.
            if (!fuenteBatir.isPlaying)
            {
                fuenteBatir.clip = sonidoSacudida;
                fuenteBatir.Play();
            }
            if (cortarBatir != null) StopCoroutine(cortarBatir);
            cortarBatir = StartCoroutine(CortarBatirLuego());
        }

        private IEnumerator CortarBatirLuego()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(duracionSonidoBatir));
            if (fuenteBatir != null) fuenteBatir.Stop();
            cortarBatir = null;
        }

        private void CallarBatir()
        {
            if (cortarBatir != null) StopCoroutine(cortarBatir);
            cortarBatir = null;
            if (fuenteBatir != null) fuenteBatir.Stop();
        }

        private void Sonar(AudioClip clip)
        {
            if (fuenteAudio != null && clip != null) fuenteAudio.PlayOneShot(clip);
        }

        private void OnDisable()
        {
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            CallarBatir();
        }

        private void OnDestroy()
        {
            if (botonReintentar != null) botonReintentar.onClick.RemoveListener(Reintentar);
            if (botonSaltar != null) botonSaltar.onClick.RemoveListener(SaltarAviso);
        }
    }
}
