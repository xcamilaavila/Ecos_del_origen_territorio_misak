using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Santiago.Voces;

namespace Santiago.Ensartado
{
    public sealed class EnsartadoRitmicoManager : MonoBehaviour
    {
        [Header("Referencias de la escena (azul, rojo, verde, blanco)")]
        [SerializeField] private GameObject guia, dialogoPanel, panelComienza, panelGanaste, panelPerdiste;
        [SerializeField] private TMP_Text dialogo, contador, perdidas, evaluacion, textoGanaste, textoPerdiste, textoMensajeDerrota;
        [SerializeField] private GameObject panelEvaluacion;
        [SerializeField] private Button saltar, reintentar;
        [SerializeField] private RectTransform contenedorNotas;
        [SerializeField] private Image plantillaNota;
        [SerializeField] private Image[] receptores = new Image[4];
        [Header("Tres hileras, en el orden en que se completan")]
        [SerializeField] private Image[] hileras = new Image[3];
        [Header("Segunda ronda y composición final")]
        [SerializeField] private Image[] hilerasAzules = new Image[3];
        [SerializeField] private GameObject grupoHilerasBlancas, grupoHilerasAzules, composicionFinal, panelJuego, marcador;
        [SerializeField, TextArea] private string felicitacionFinal = "¡Lo hiciste super! Completaste el ensartado de chaquiras.";
        [SerializeField, TextArea] private string mensajeDerrotaAzul = "Dejaste pasar diez notas. Vuelve a intentarlo para completar las hileras de chaquiras azules.";
        [Tooltip("Tiempo de revelación de cada porción ganada con un acierto.")]
        [SerializeField, Range(0.1f, 0.8f)] private float duracionRevelado = 0.3f;
        [SerializeField] private Sprite[] botones = new Sprite[4];
        [Header("Ritmo y dificultad")]
        [SerializeField, Min(1)] private int metaAciertos = 30;
        [Tooltip("0 permite practicar sin perder. Un valor mayor activa derrota y reintento.")]
        [SerializeField, Min(0)] private int limitePerdidas = 10;
        [SerializeField, Range(40, 180)] private float pulsosPorMinuto = 90;
        [Tooltip("Duración compartida por la ronda blanca y la azul.")]
        [SerializeField, Min(0.5f)] private float tiempoCaida = 1.5f;
        [SerializeField, Range(0.08f, 0.4f)] private float toleranciaSegundos = 0.22f;
        [SerializeField] private float origenY = 420;
        [SerializeField] private KeyCode[] teclas = { KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.F };
        [Header("Diálogos y transición")]
        [SerializeField, TextArea] private string bienvenida = "Bienvenido a la siguiente mecánica llamada “Ensartado rítmico” que consiste en armar un Pawel, un collar emblemático de mi comunidad.";
        [SerializeField, TextArea] private string instrucciones = "Debes oprimir los botones cuando las teclas se alineen para ir hilando las chaquiras blancas. ¡Completa 30 aciertos! Si dejas pasar diez notas, tendrás que intentarlo nuevamente.";
        [SerializeField, TextArea] private string felicitacion = "Lo hiciste super, completaste las hileras de las chaquiras blancas, ahora vamos con las chaquiras azules.";
        [SerializeField, Min(0.01f)] private float segundosPorLetra = 0.035f;
        [SerializeField, Min(0)] private float esperaDialogo = 2;
        [SerializeField, Min(1)] private float duracionComienza = 3;
        [Header("Carteles del nivel anterior")]
        [SerializeField, TextArea] private string mensajeGanaste = "itapik kor!\n(¡BIEN HECHO!)";
        [SerializeField, TextArea] private string mensajePerdiste = "PERDISTE";
        [SerializeField, TextArea] private string mensajeDerrota = "Dejaste pasar diez notas. Vuelve a intentarlo para completar las hileras de chaquiras blancas.";
        [Tooltip("Nombre o ruta de la próxima escena, incluida en Build Settings. Puede quedar vacío.")]
        [SerializeField] private string escenaSiguiente;
        [Header("Audio (fuentes propias de esta escena)")]
        [SerializeField] private AudioSource musica, efectos;
        [SerializeField] private RemediosVozGuia vozGuia;
        private DialogoGuia dialogoVoz;
        private bool avanceFinalIntentado;
        [SerializeField] private AudioClip sonidoAcierto, sonidoComienza, sonidoGanar, sonidoPerder, sonidoSaltar;
        [SerializeField, Range(0, 1)] private float volumenAcierto = 0.45f;
        [Header("Movimiento y destellos")]
        [SerializeField] private Image[] hilerasFinales = new Image[0];
        [SerializeField] private Image destelloBlanco, destelloAzul;
        [SerializeField] private EnsartadoAnimaciones.Ajustes ajustesVisuales = new EnsartadoAnimaciones.Ajustes();
        private EnsartadoAnimaciones animaciones;

        private enum Estado { Bienvenida, Instrucciones, Comienza, Jugando, CompletandoHileras, DestelloVictoria, Ganaste, TransicionAzul, Final, Perdiste }
        private Estado estado;
        private EnsartadoRitmicoReglas reglas;
        private readonly Dictionary<int, Image> vistas = new Dictionary<int, Image>();
        private readonly List<Image> pool = new List<Image>();
        private readonly float[] destellos = new float[4];
        private readonly Vector3[] escalasReceptores = new Vector3[4];
        private bool rondaAzul;
        private Image[] HilerasActuales => rondaAzul ? hilerasAzules : hileras;
        private double reloj, proximaNota;
        private float duracionCaidaRonda;
        private float tiempoEstado, tiempoTexto, feedbackTiempo;
        private float esperaTextoCompleto;
        private bool iniciarDialogoEnSiguienteFrame;
        private int caracteres;
        private bool pausado, configurado;
        private bool tieneFoco = true, aplicacionSuspendida;
        private bool pausaManual;
        private bool descartarFrameTrasPausa;

        public bool EnPausa => pausado;

        public void EstablecerPausaManual(bool pausar)
        {
            pausaManual = pausar;
            ActualizarSuspension();
        }

        private void Start()
        {
            if (contenedorNotas == null || plantillaNota == null || dialogo == null || saltar == null ||
                guia == null || dialogoPanel == null || panelComienza == null || panelGanaste == null || panelPerdiste == null ||
                contador == null || perdidas == null || evaluacion == null || textoGanaste == null || textoPerdiste == null || textoMensajeDerrota == null || reintentar == null ||
                grupoHilerasBlancas == null || grupoHilerasAzules == null || composicionFinal == null || panelJuego == null || marcador == null ||
                botones.Length != 4 || receptores.Length != 4 || hileras.Length != 3 || hilerasAzules.Length != 3 || teclas.Length != 4)
            { Debug.LogError("Ensartado: revisa las referencias del Manager.", this); enabled = false; return; }
            for (int i = 0; i < 4; i++)
                if (botones[i] == null || receptores[i] == null)
                { Debug.LogError("Ensartado: falta el sprite o receptor de un carril.", this); enabled = false; return; }
            foreach (Image hilera in hileras)
                if (hilera == null || hilera.sprite == null)
                { Debug.LogError("Ensartado: asigna las tres imágenes de las hileras.", this); enabled = false; return; }
            foreach (Image hilera in hilerasAzules)
                if (hilera == null || hilera.sprite == null)
                { Debug.LogError("Ensartado: asigna las tres imágenes de las hileras azules.", this); enabled = false; return; }
            for (int i = 0; i < 4; i++) escalasReceptores[i] = receptores[i].rectTransform.localScale;
            animaciones = new EnsartadoAnimaciones(hileras, hilerasAzules, hilerasFinales, destelloBlanco, destelloAzul, ajustesVisuales);
            configurado = true;
            rondaAzul = false;
            panelJuego.SetActive(true);
            marcador.SetActive(true);
            grupoHilerasBlancas.SetActive(true);
            grupoHilerasAzules.SetActive(false);
            composicionFinal.SetActive(false);
            plantillaNota.gameObject.SetActive(false);
            saltar.onClick.AddListener(Saltar);
            reintentar.onClick.AddListener(IniciarCuenta);
            panelGanaste.SetActive(false);
            panelPerdiste.SetActive(false);
            panelComienza.SetActive(false);
            contador.text = $"00/{metaAciertos:00}";
            perdidas.text = limitePerdidas > 0 ? $"PERDIDAS: 0/{limitePerdidas}" : "PERDIDAS: 0";
            LimpiarFeedback();
            ReiniciarHileras();
            Hablar(Estado.Bienvenida, bienvenida, 1);
            if (musica != null && musica.clip != null && !musica.isPlaying) musica.Play();
            ActualizarSuspension();
        }

        private void Update()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (!configurado || pausado) return;
            // Android can report a long first frame after the application resumes.
            if (descartarFrameTrasPausa) { descartarFrameTrasPausa = false; return; }
            float dt = global::Santiago.Pausa.PausaGlobal.DeltaTime;
            tiempoEstado += dt;
            animaciones.Actualizar(dt, rondaAzul, estado == Estado.Final, estado == Estado.Jugando);
            ActualizarReceptores(dt);
            if (estado == Estado.Jugando || estado == Estado.CompletandoHileras)
            {
                bool completas = AnimarHileras(dt);
                if (estado == Estado.CompletandoHileras && completas)
                {
                    estado = Estado.DestelloVictoria;
                    tiempoEstado = 0;
                    animaciones.MostrarDestello(rondaAzul);
                }
            }
            if (estado == Estado.Bienvenida || estado == Estado.Instrucciones || estado == Estado.TransicionAzul || estado == Estado.Final)
            {
                if (vozGuia != null)
                {
                    if (dialogoVoz != null && dialogoVoz.PuedeContinuar &&
                        (estado != Estado.Final || (!avanceFinalIntentado && !string.IsNullOrWhiteSpace(escenaSiguiente))))
                    {
                        if (estado == Estado.Final) avanceFinalIntentado = true;
                        Avanzar();
                    }
                }
                else
                {
                    // Scene loading can leave a very large first unscaledDeltaTime.
                    // Start from zero on the next frame instead of consuming that time.
                    if (iniciarDialogoEnSiguienteFrame) { iniciarDialogoEnSiguienteFrame = false; return; }
                    float dtTexto = Mathf.Min(dt, 0.1f);
                    float porLetra = Mathf.Max(0.01f, segundosPorLetra);
                    float duracionTexto = caracteres * porLetra;
                    if (tiempoTexto < duracionTexto)
                    {
                        tiempoTexto = Mathf.Min(duracionTexto, tiempoTexto + dtTexto);
                        dialogo.maxVisibleCharacters = tiempoTexto >= duracionTexto
                            ? caracteres : Mathf.FloorToInt(tiempoTexto / porLetra);
                        esperaTextoCompleto = 0;
                    }
                    else
                    {
                        esperaTextoCompleto += dtTexto;
                        if (estado != Estado.Final && esperaTextoCompleto >= esperaDialogo) Avanzar();
                    }
                }
            }
            else if (estado == Estado.DestelloVictoria && tiempoEstado >= Mathf.Max(0.4f, ajustesVisuales.duracionDestello)) Terminar(true);
            else if (estado == Estado.Comienza && tiempoEstado >= duracionComienza &&
                     (vozGuia == null || (dialogoVoz != null && dialogoVoz.PuedeContinuar)))
            {
                panelComienza.SetActive(false);
                guia.SetActive(false);
                dialogoPanel.SetActive(false);
                estado = Estado.Jugando;
                return; // The countdown frame must not consume the falling-notes clock.
            }
            else if (estado == Estado.Ganaste && tiempoEstado >= 2)
            {
                panelGanaste.SetActive(false);
                if (rondaAzul) MostrarFinal();
                else Hablar(Estado.TransicionAzul, felicitacion, 4);
            }
            if (estado != Estado.Jugando) return;
            reloj += dt;
            if (ProcesarPerdidas()) return;
            // Schedule at a steady tempo; frame rate does not change note speed or spacing.
            while (reloj >= proximaNota)
            {
                CrearNota(Random.Range(0, 4), proximaNota + duracionCaidaRonda);
                proximaNota += 60d / Mathf.Max(40, pulsosPorMinuto);
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < 4; i++) if (Input.GetKeyDown(teclas[i])) Oprimir(i);
#endif
            if (estado != Estado.Jugando) return;
            foreach (var nota in reglas.Notas)
            {
                float progreso = (float)(1d - (nota.Instante - reloj) / duracionCaidaRonda);
                Vector2 destino = CentroReceptor(nota.Carril);
                vistas[nota.Id].rectTransform.anchoredPosition = new Vector2(destino.x, Mathf.LerpUnclamped(origenY, destino.y, progreso));
            }
            feedbackTiempo -= dt;
            if (feedbackTiempo <= 0) LimpiarFeedback();
        }

        private void Hablar(Estado nuevo, string texto, int numero)
        {
            estado = nuevo;
            tiempoEstado = tiempoTexto = 0;
            esperaTextoCompleto = 0;
            iniciarDialogoEnSiguienteFrame = true;
            guia.SetActive(true);
            dialogoPanel.SetActive(true);
            saltar.gameObject.SetActive(true);
            avanceFinalIntentado = false;
            if (vozGuia != null)
            {
                dialogoVoz = vozGuia.Mostrar(dialogo, texto, numero, segundosPorLetra);
                return;
            }
            dialogo.text = texto;
            dialogo.maxVisibleCharacters = 0;
            dialogo.ForceMeshUpdate(true, true);
            caracteres = dialogo.textInfo.characterCount;
            // The Canvas/font may still be initializing during Start.
            if (caracteres <= 0 && !string.IsNullOrEmpty(texto)) caracteres = texto.Length;
        }

        private void Saltar()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (pausado || (estado != Estado.Bienvenida && estado != Estado.Instrucciones && estado != Estado.TransicionAzul && estado != Estado.Final)) return;
            if (vozGuia != null)
            {
                if (vozGuia.IntentarSaltar(dialogoVoz, out bool avanzar))
                {
                    Sonar(sonidoSaltar);
                    if (avanzar) Avanzar();
                }
                return;
            }
            Sonar(sonidoSaltar);
            if (tiempoTexto < caracteres * segundosPorLetra)
            { tiempoTexto = caracteres * segundosPorLetra; dialogo.maxVisibleCharacters = caracteres; return; }
            Avanzar();
        }

        private void Avanzar()
        {
            if (estado == Estado.Bienvenida) Hablar(Estado.Instrucciones, instrucciones, 2);
            else if (estado == Estado.Instrucciones) IniciarCuenta();
            else if (estado == Estado.TransicionAzul)
            {
                rondaAzul = true;
                IniciarCuenta();
            }
            else if (estado == Estado.Final)
            {
                if (string.IsNullOrWhiteSpace(escenaSiguiente))
                { Debug.LogWarning("Ensartado: asigna Escena Siguiente en el Manager para continuar.", this); return; }
                if (!Application.CanStreamedLevelBeLoaded(escenaSiguiente))
                { Debug.LogWarning("Ensartado: la escena de destino no está incluida en Build Settings.", this); return; }
                if (vozGuia != null) vozGuia.Detener(dialogoVoz);
                SceneManager.LoadScene(escenaSiguiente);
            }
        }

        private void IniciarCuenta()
        {
            if (pausado || global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            LimpiarNotas();
            animaciones.CancelarDestellos();
            reglas = new EnsartadoRitmicoReglas(Mathf.Max(0.08f, toleranciaSegundos), Mathf.Max(1, metaAciertos), Mathf.Max(0, limitePerdidas));
            duracionCaidaRonda = Mathf.Max(0.5f, tiempoCaida);
            reloj = proximaNota = 0;
            tiempoEstado = 0;
            estado = Estado.Comienza;
            grupoHilerasBlancas.SetActive(!rondaAzul);
            grupoHilerasAzules.SetActive(rondaAzul);
            panelGanaste.SetActive(false);
            panelPerdiste.SetActive(false);
            panelComienza.transform.SetAsLastSibling();
            panelComienza.SetActive(true);
            saltar.gameObject.SetActive(false);
            guia.SetActive(true);
            dialogoPanel.SetActive(true);
            if (vozGuia != null) dialogoVoz = vozGuia.Mostrar(dialogo, "¡VAMOS!", 3, segundosPorLetra);
            else
            {
                dialogo.text = "¡VAMOS!";
                dialogo.maxVisibleCharacters = int.MaxValue;
            }
            LimpiarFeedback();
            ReiniciarHileras();
            for (int i = 0; i < 4; i++) { destellos[i] = 0; receptores[i].rectTransform.localScale = escalasReceptores[i]; }
            ActualizarMarcador();
            Sonar(sonidoComienza);
        }

        private void CrearNota(int carril, double instante)
        {
            var nota = reglas.Agregar(carril, instante);
            if (nota == null) return;
            Image vista = pool.Find(imagen => !imagen.gameObject.activeSelf);
            if (vista == null) { vista = Instantiate(plantillaNota, contenedorNotas); pool.Add(vista); }
            vista.name = $"Nota_{nota.Id}_{carril}";
            vista.sprite = botones[carril];
            vista.raycastTarget = false;
            vista.rectTransform.anchoredPosition = new Vector2(CentroReceptor(carril).x, origenY);
            vista.gameObject.SetActive(true);
            animaciones.ActivarNota(vista);
            vistas.Add(nota.Id, vista);
        }

        // Derive the lane and hit position from the scene instead of fixed coordinates.
        // This also works when receivers and falling notes have different UI parents.
        private Vector2 CentroReceptor(int carril)
        {
            RectTransform receptor = receptores[carril].rectTransform;
            Vector3 mundo = receptor.TransformPoint(receptor.rect.center);
            Vector3 local = contenedorNotas.InverseTransformPoint(mundo);
            return new Vector2(local.x - contenedorNotas.rect.center.x, local.y - contenedorNotas.rect.center.y);
        }

        public void Oprimir(int carril)
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (estado != Estado.Jugando || pausado || carril < 0 || carril > 3) return;
            if (ProcesarPerdidas()) return;
            destellos[carril] = Mathf.Max(0.1f, ajustesVisuales.duracionReceptor);
            var nota = reglas.Oprimir(carril, reloj);
            if (nota == null) { MostrarFeedback("Espera a que se alinee"); return; }
            Retirar(nota.Id);
            Sonar(sonidoAcierto, volumenAcierto);
            MostrarFeedback("¡Bien!");
            ActualizarMarcador();
            if (reglas.Ganada)
            {
                if (vozGuia != null) vozGuia.Detener(dialogoVoz);
                estado = Estado.CompletandoHileras;
                LimpiarNotas();
                LimpiarFeedback();
            }
        }

        private bool ProcesarPerdidas()
        {
            reglas.Expirar(reloj, nota => { Retirar(nota.Id); MostrarFeedback("¡Sigue el ritmo!"); });
            ActualizarMarcador();
            if (!reglas.Perdida) return false;
            Terminar(false);
            return true;
        }

        private void ReiniciarHileras()
        {
            foreach (Image hilera in HilerasActuales)
            {
                hilera.gameObject.SetActive(true);
                hilera.type = Image.Type.Filled;
                hilera.fillMethod = Image.FillMethod.Horizontal;
                hilera.fillOrigin = 0;
                hilera.fillAmount = 0;
                hilera.raycastTarget = false;
            }
        }

        private bool AnimarHileras(float dt)
        {
            Image[] hileras = HilerasActuales;
            bool anteriorCompleta = true;
            bool todasCompletas = true;
            for (int i = 0; i < hileras.Length; i++)
            {
                float destino = anteriorCompleta
                    ? EnsartadoRitmicoReglas.RellenoHilera(reglas.Aciertos, reglas.Meta, i, hileras.Length) : 0;
                // Each earned portion unfolds over duracionRevelado seconds.
                int inicio = Mathf.CeilToInt((float)reglas.Meta * i / hileras.Length);
                int fin = Mathf.CeilToInt((float)reglas.Meta * (i + 1) / hileras.Length);
                float porAcierto = 1f / Mathf.Max(1, fin - inicio);
                hileras[i].fillAmount = Mathf.MoveTowards(hileras[i].fillAmount, destino,
                    dt * porAcierto / Mathf.Max(0.1f, duracionRevelado));
                anteriorCompleta = hileras[i].fillAmount >= 1;
                todasCompletas &= anteriorCompleta;
            }
            return todasCompletas;
        }

        private void Retirar(int id)
        {
            if (vistas.TryGetValue(id, out Image vista))
            { animaciones.DesactivarNota(vista); vista.gameObject.SetActive(false); vistas.Remove(id); }
        }
        private void LimpiarNotas()
        {
            foreach (Image vista in pool) if (vista != null)
            { animaciones.DesactivarNota(vista); vista.gameObject.SetActive(false); }
            vistas.Clear();
        }
        private void ActualizarMarcador()
        {
            contador.text = $"{reglas.Aciertos:00}/{metaAciertos:00}";
            perdidas.text = reglas.LimitePerdidas > 0
                ? $"PERDIDAS: {reglas.Perdidas}/{reglas.LimitePerdidas}" : $"PERDIDAS: {reglas.Perdidas}";
        }
        private void MostrarFeedback(string texto)
        {
            evaluacion.text = texto;
            evaluacion.maxVisibleCharacters = int.MaxValue;
            feedbackTiempo = 0.65f;
            if (panelEvaluacion != null) panelEvaluacion.SetActive(true);
            if (vozGuia != null && !vozGuia.VozEnCurso)
            {
                int numero = texto == "Espera a que se alinee" ? 8 : texto == "¡Bien!" ? 9 : 10;
                // Son avisos breves de juego: no bloquean las notas ni se superponen.
                // Los espacios sin grabación conservan su texto y permanecen silenciosos.
                if (vozGuia.TieneGrabacion(numero)) dialogoVoz = vozGuia.Mostrar(evaluacion, texto, numero, 0f);
            }
        }
        private void ActualizarReceptores(float dt)
        {
            float duracion = Mathf.Max(0.1f, ajustesVisuales.duracionReceptor);
            for (int i = 0; i < 4; i++)
            {
                destellos[i] = Mathf.Max(0, destellos[i] - dt);
                float progreso = 1 - Mathf.Clamp01(destellos[i] / duracion);
                float aumento = destellos[i] > 0 ? Mathf.Sin(Mathf.PI * progreso) * ajustesVisuales.amplitudReceptor : 0;
                receptores[i].rectTransform.localScale = escalasReceptores[i] * (1 + aumento);
            }
        }
        private void LimpiarFeedback()
        {
            evaluacion.text = "";
            feedbackTiempo = 0;
            if (panelEvaluacion != null) panelEvaluacion.SetActive(false);
        }
        private void Terminar(bool gano)
        {
            estado = gano ? Estado.Ganaste : Estado.Perdiste;
            tiempoEstado = 0;
            LimpiarFeedback();
            if (gano) LimpiarNotas();
            saltar.gameObject.SetActive(false);
            textoGanaste.text = mensajeGanaste;
            textoPerdiste.text = mensajePerdiste;
            textoMensajeDerrota.text = rondaAzul ? mensajeDerrotaAzul : mensajeDerrota;
            textoGanaste.maxVisibleCharacters = textoPerdiste.maxVisibleCharacters = textoMensajeDerrota.maxVisibleCharacters = int.MaxValue;
            (gano ? panelGanaste : panelPerdiste).transform.SetAsLastSibling();
            panelGanaste.SetActive(gano);
            panelPerdiste.SetActive(!gano);
            if (vozGuia != null)
            {
                vozGuia.Detener(dialogoVoz);
                if (!gano) dialogoVoz = vozGuia.Mostrar(textoMensajeDerrota,
                    rondaAzul ? mensajeDerrotaAzul : mensajeDerrota, rondaAzul ? 7 : 6, segundosPorLetra);
            }
            Sonar(gano ? sonidoGanar : sonidoPerder);
        }
        private void MostrarFinal()
        {
            LimpiarNotas();
            panelJuego.SetActive(false);
            marcador.SetActive(false);
            LimpiarFeedback();
            grupoHilerasBlancas.SetActive(false);
            grupoHilerasAzules.SetActive(false);
            composicionFinal.SetActive(true);
            Hablar(Estado.Final, felicitacionFinal, 5);
        }
        private void Sonar(AudioClip clip, float volumen = 1)
        { if (efectos != null && clip != null) efectos.PlayOneShot(clip, volumen); }
        private void ActualizarSuspension()
        {
            if (!configurado) return;
            bool suspender = pausaManual || !tieneFoco || aplicacionSuspendida;
            if (suspender == pausado) return;
            if (!suspender) descartarFrameTrasPausa = true;
            pausado = suspender;
            if (vozGuia != null) vozGuia.EstablecerSuspension(pausado);
            if (musica != null) { if (pausado) musica.Pause(); else musica.UnPause(); }
            if (efectos != null) { if (pausado) efectos.Pause(); else efectos.UnPause(); }
        }
        private void OnApplicationFocus(bool tieneFoco)
        { this.tieneFoco = tieneFoco; ActualizarSuspension(); }
        private void OnApplicationPause(bool suspendido)
        { aplicacionSuspendida = suspendido; ActualizarSuspension(); }
        private void OnDestroy()
        {
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            if (!configurado) return;
            animaciones.Restaurar();
            if (saltar != null) saltar.onClick.RemoveListener(Saltar);
            if (reintentar != null) reintentar.onClick.RemoveListener(IniciarCuenta);
        }
    }
}
