using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Santiago.Voces;

namespace EcosDelOrigen.Remedios
{
    // Vive fuera de los paneles. Maneja las 3 plantas en orden, reutilizando los mismos paneles:
    //   agua lista -> (por cada planta) tomar la planta de la bolsa -> soltarla en un vaso LIBRE
    //   -> confirmacion y beneficios (Momento4) -> batido (Momento5) -> siguiente planta.
    // La primera planta es la caléndula (campos de siempre). Menta y siempreviva van en "Siguientes Plantas".
    public class RemediosCalendulaController : MonoBehaviour
    {
        [Serializable]
        public class Planta
        {
            [Tooltip("Como se llama en los dialogos, ej. 'menta'.")]
            public string nombre = "menta";
            [Tooltip("Imagen de la planta (la que se arrastra y la que se ve sobre el vaso).")]
            public Sprite flor;
            [Tooltip("Imagen del vaso con el agua de esta planta ya preparada.")]
            public Sprite agua;
            [Tooltip("Opacidad de la planta dentro del vaso (1 = la que pusiste en el Inspector, 0.5 = la mitad).")]
            [Range(0f, 1f)] public float opacidad = 1f;
            [Tooltip("Tamaño de la planta dentro del vaso (1 = el del Inspector, 0.8 = mas pequeña).")]
            [Range(0.3f, 2f)] public float escala = 1f;
            [TextArea(2, 6)]
            public string instruccion =
                "¡Ahora sigue la menta! Mantén presionada la bolsa, arrastra la menta y suéltala sobre un vaso libre.";
            [TextArea(2, 6)]
            public string confirmacion =
                "¡Muy bien! Ya colocaste la menta en el vaso.";
            [TextArea(2, 6)]
            public string explicacion =
                "El agua de menta ayuda a aliviar el dolor de garganta y a apoyar la higiene bucal.";
            [TextArea(2, 6)]
            public string avisoBatido =
                "Ahora tienes que sacudir la pantalla para poder revolver el vaso una vez agregada la menta...";
        }

        [Header("Conexion con agua y boton compartido")]
        [SerializeField] private RemediosAguaController controladorAgua;
        [SerializeField] private GameObject panelAgua;
        [SerializeField] private Button botonSaltar;
        [SerializeField] private RemediosVozGuia vozGuia;
        private DialogoGuia dialogoVoz;

        [Header("Momento 3: seleccionar y colocar la planta")]
        [SerializeField] private GameObject panelSeleccion;
        [SerializeField] private TMP_Text textoSeleccion;
        [SerializeField] private Button botonBolsa;
        [Tooltip("Los 3 vasos de Momento3, de izquierda a derecha. Cualquiera LIBRE puede recibir la planta.")]
        [SerializeField] private Image[] vasosDestino = new Image[3];
        [Tooltip("Image de la planta junto a la bolsa, visible mientras se arrastra.")]
        [SerializeField] private Image plantaSeleccionada;

        [Header("Momento 4: planta en el vaso")]
        [SerializeField] private GameObject panelResultado;
        [SerializeField] private TMP_Text textoResultado;
        [Tooltip("Una Image de planta dentro de cada vaso de Momento4, en el MISMO orden que Vasos Destino.")]
        [SerializeField] private Image[] plantasSobreVaso = new Image[3];

        [Header("Planta 1: caléndula")]
        [SerializeField] private Sprite spriteCalendula;
        [Tooltip("Imagen del vaso con el agua de calendula lista. Aparece poco a poco al sacudir.")]
        [SerializeField] private Sprite spriteAguaCalendula;
        [Tooltip("Opacidad de la calendula dentro del vaso (1 = la del Inspector).")]
        [SerializeField, Range(0f, 1f)] private float opacidadCalendula = 1f;
        [Tooltip("Tamaño de la calendula dentro del vaso (1 = el del Inspector).")]
        [SerializeField, Range(0.3f, 2f)] private float escalaCalendula = 1f;
        [TextArea(2, 6)]
        [SerializeField]
        private string instruccion =
            "¡Listo! Mantén presionada la bolsa, arrastra la caléndula y suéltala sobre el vaso que quieras.";
        [TextArea(2, 6)]
        [SerializeField]
        private string confirmacion =
            "¡Muy bien! Ya colocaste la caléndula en el vaso.";
        [TextArea(2, 6)]
        [SerializeField]
        private string explicacion =
            "Los beneficios que tiene el agua de caléndula son para desinflamar y cicatrizar heridas.";
        [TextArea(2, 6)]
        [Tooltip("Primer mensaje que dice el guia en el Momento5 (acercamiento), antes de '¡COMIENZA!'.")]
        [SerializeField]
        private string avisoBatido =
            "Antes de seguir a la siguiente planta tienes que sacudir la pantalla para poder revolver el vaso una vez agregada la caléndula...";

        [Header("Plantas 2 y 3: menta y siempreviva (en orden)")]
        [SerializeField] private Planta[] siguientesPlantas = new Planta[0];

        [Header("Sonido al poner la planta (opcional)")]
        [Tooltip("Suena cuando el jugador suelta la planta dentro de un vaso libre.")]
        [SerializeField] private AudioClip sonidoPonerPlanta;
        [Tooltip("Si esta vacio, el script agrega uno solo.")]
        [SerializeField] private AudioSource fuenteAudio;
        [SerializeField, Range(0f, 1f)] private float volumenPonerPlanta = 1f;
        [Tooltip("Segundos maximos que suena (por si el audio es largo).")]
        [SerializeField, Range(0.1f, 3f)] private float duracionPonerPlanta = 1f;

        [Header("Batido (sacudir el celular)")]
        [Tooltip("Si esta vacio, cada planta pasa directo a la siguiente sin minijuego.")]
        [SerializeField] private RemediosBatidoController batido;

        [Header("Dialogos generales")]
        [TextArea(2, 6)]
        [SerializeField]
        private string mensajeVasoOcupado =
            "Ese vaso ya tiene una planta. Elige un vaso que esté libre.";
        [TextArea(2, 6)]
        [SerializeField]
        private string mensajeFinal =
            "¡Excelente! Lograste preparar todas las aguas medicinales y ahora sabes para qué las usan los misak.";
        [SerializeField, Min(0)] private float segundosPorLetra = 0.03f;
        [SerializeField, Min(0)] private float retrasoSaltar = 1f;
        [Tooltip("Segundos que se deja leer cada dialogo despues de escribirse.")]
        [SerializeField, Min(0)] private float pausaEntreDialogos = 3f;

        [Header("Avance automatico")]
        [Tooltip("Segundos que se muestra el mensaje de 'vasos llenos' antes de pasar solo " +
                 "al momento de la calendula. Saltar sigue funcionando para no esperar.")]
        [SerializeField, Min(0)] private float pausaTrasAgua = 4f;

        [Header("Al terminar las 3 plantas (opcional, ej. mostrar el trofeo)")]
        [SerializeField] private UnityEvent alTerminarTodo = new UnityEvent();
        [Tooltip("ControladorCierre: muestra Momento6 y Momento7 despues del mensaje final.")]
        [SerializeField] private RemediosCierreController cierre;

        private enum Estado { EsperandoAgua, AguaLista, Seleccion, PlantaTomada, Resultado, Final }
        private Estado estado;
        private TMP_Text textoActual;
        private bool preparada;
        private bool escribiendo;
        private bool esperandoLectura;
        private bool saltoPedido;
        private Coroutine escritura;
        private Coroutine esperaBoton;
        private Coroutine esperaAvance;
        private Coroutine secuencia;

        private readonly List<Planta> plantas = new List<Planta>();
        private int plantaActual;
        private int vasoElegido = -1;
        private bool[] vasoListo;
        private Sprite[] aguaDeVaso;

        private Planta Actual => plantas[plantaActual];
        private float[] alfaBaseVaso4;
        private Vector3[] escalaBaseVaso4;

        public bool PuedeTomarPlanta => preparada && isActiveAndEnabled &&
            panelSeleccion.activeInHierarchy && estado == Estado.Seleccion;

        private void Awake()
        {
            if (!Validar())
            {
                Debug.LogError("Remedios plantas: asigna todas las referencias. Los tres paneles " +
                    "deben ser hermanos distintos; el controlador y Saltar deben estar fuera de ellos. " +
                    "Vasos Destino (3) deben estar dentro de Momento3 y Plantas Sobre Vaso (3) dentro de Momento4, " +
                    "sin repetir ninguno.", this);
                enabled = false;
                return;
            }

            // Arma la lista: caléndula (campos de siempre) + las siguientes plantas.
            plantas.Clear();
            plantas.Add(new Planta
            {
                nombre = "caléndula",
                flor = spriteCalendula,
                agua = spriteAguaCalendula,
                opacidad = opacidadCalendula,
                escala = escalaCalendula,
                instruccion = instruccion,
                confirmacion = confirmacion,
                explicacion = explicacion,
                avisoBatido = avisoBatido
            });
            foreach (Planta p in siguientesPlantas)
            {
                if (p == null || p.flor == null || p.agua == null)
                {
                    Debug.LogError("Remedios plantas: en 'Siguientes Plantas' cada planta necesita su imagen de flor y de agua.", this);
                    continue;
                }
                plantas.Add(p);
            }
            if (plantas.Count > vasosDestino.Length)
                Debug.LogWarning("Remedios plantas: hay mas plantas que vasos; solo se usaran las primeras 3.", this);

            vasoListo = new bool[vasosDestino.Length];
            aguaDeVaso = new Sprite[vasosDestino.Length];

            // No toca el boton compartido durante la introduccion existente.
            panelSeleccion.SetActive(false);
            panelResultado.SetActive(false);

            plantaSeleccionada.preserveAspect = true;
            plantaSeleccionada.raycastTarget = false;
            plantaSeleccionada.gameObject.SetActive(false);

            // Guarda la opacidad y el tamaño que pusiste en el Inspector a las flores de Momento4.
            alfaBaseVaso4 = new float[plantasSobreVaso.Length];
            escalaBaseVaso4 = new Vector3[plantasSobreVaso.Length];
            for (int i = 0; i < plantasSobreVaso.Length; i++)
            {
                alfaBaseVaso4[i] = plantasSobreVaso[i].color.a;
                escalaBaseVaso4[i] = plantasSobreVaso[i].rectTransform.localScale;
            }

            foreach (Image planta in plantasSobreVaso)
            {
                planta.preserveAspect = true;
                planta.raycastTarget = false;
                planta.gameObject.SetActive(false);
            }

            controladorAgua.AlCompletarAgua.AddListener(AguaTerminada);
            botonSaltar.onClick.AddListener(Saltar);

            // La bolsa se arrastra; cada vaso recibe la planta y sabe cual es su numero.
            var arrastre = botonBolsa.GetComponent<RemediosCalendulaDrag>();
            if (arrastre == null) arrastre = botonBolsa.gameObject.AddComponent<RemediosCalendulaDrag>();
            arrastre.Inicializar(this, plantaSeleccionada);

            for (int i = 0; i < vasosDestino.Length; i++)
            {
                var destino = vasosDestino[i].GetComponent<RemediosCalendulaDrop>();
                if (destino == null) destino = vasosDestino[i].gameObject.AddComponent<RemediosCalendulaDrop>();
                destino.Inicializar(this, i);
                vasosDestino[i].raycastTarget = true;
            }

            botonBolsa.GetComponent<Image>().raycastTarget = true;
            preparada = true;
        }

        private void Start()
        {
            if (preparada && controladorAgua.AguaCompletada) AguaTerminada();
        }

        private void AguaTerminada()
        {
            if (!preparada || estado != Estado.EsperandoAgua) return;
            estado = Estado.AguaLista;
            // Saltar queda visible por si el jugador no quiere esperar.
            botonSaltar.gameObject.SetActive(true);
            botonSaltar.interactable = true;
            // Deja leer el mensaje de "vasos llenos" y luego avanza solo.
            if (esperaAvance != null) StopCoroutine(esperaAvance);
            esperaAvance = StartCoroutine(AvanzarSoloTrasAgua());
        }

        private IEnumerator AvanzarSoloTrasAgua()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            if (vozGuia != null)
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(vozGuia.Esperar(controladorAgua.DialogoVozActual));
            else yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(pausaTrasAgua));
            esperaAvance = null;
            IrASeleccion();
        }

        // Paso compartido: lo usa el avance automatico y tambien el boton Saltar.
        private void IrASeleccion()
        {
            if (!preparada || estado != Estado.AguaLista) return;
            if (esperaAvance != null)
            {
                StopCoroutine(esperaAvance);
                esperaAvance = null;
            }
            panelAgua.SetActive(false);
            EmpezarPlanta(0);
        }

        // Muestra el Momento3 listo para la planta numero "indice".
        private void EmpezarPlanta(int indice)
        {
            plantaActual = indice;
            if (batido != null) batido.Ocultar();
            panelResultado.SetActive(false);
            panelSeleccion.SetActive(true);

            plantaSeleccionada.sprite = Actual.flor;
            plantaSeleccionada.gameObject.SetActive(false);
            MostrarVasosListos();

            estado = Estado.Seleccion;
            botonBolsa.interactable = true;
            MostrarDialogo(textoSeleccion, Actual.instruccion, NumeroDialogo(0));
        }

        private void Saltar()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (cierreIniciado) return;
            if (!preparada || estado == Estado.EsperandoAgua ||
                !botonSaltar.isActiveAndEnabled || !botonSaltar.interactable) return;
            if (estado == Estado.AguaLista)
            {
                if (vozGuia != null && (!vozGuia.IntentarSaltar(controladorAgua.DialogoVozActual, out bool avanzar) || !avanzar)) return;
                IrASeleccion();
                return;
            }
            if (vozGuia != null)
            {
                if (vozGuia.IntentarSaltar(dialogoVoz, out bool avanzar) && avanzar && !esperandoLectura)
                    botonSaltar.gameObject.SetActive(false);
                return;
            }
            // 1er clic mientras escribe: muestra todo el texto.
            if (escribiendo)
            {
                CompletarTexto();
                return;
            }
            // 2do clic mientras el guia espera que leas: pasa al siguiente dialogo.
            if (esperandoLectura)
            {
                saltoPedido = true;
                return;
            }
            // No omite la accion requerida (arrastrar la planta).
            botonSaltar.gameObject.SetActive(false);
        }

        public void TomarPlanta()
        {
            if (!PuedeTomarPlanta) return;
            estado = Estado.PlantaTomada;
            MostrarDialogo(textoSeleccion, $"Arrastra la {Actual.nombre} y suéltala sobre un vaso libre.", NumeroDialogo(1));
        }

        public void CancelarPlanta()
        {
            if (estado != Estado.PlantaTomada) return;
            estado = Estado.Seleccion;
            plantaSeleccionada.gameObject.SetActive(false);
            if (isActiveAndEnabled && panelSeleccion.activeInHierarchy)
                MostrarDialogo(textoSeleccion, $"Vuelve a tomar la {Actual.nombre} de la bolsa y suéltala sobre un vaso libre.", NumeroDialogo(2));
        }

        // true si el vaso existe y todavia no tiene agua preparada.
        public bool VasoLibre(int indice) =>
            vasoListo != null && indice >= 0 && indice < vasoListo.Length && !vasoListo[indice];

        public void ColocarPlanta(int indice)
        {
            if (!isActiveAndEnabled || !panelSeleccion.activeInHierarchy || estado != Estado.PlantaTomada) return;
            if (indice < 0 || indice >= plantasSobreVaso.Length) return;

            // Vaso ocupado: la planta vuelve a la bolsa y el guia avisa.
            if (!VasoLibre(indice))
            {
                estado = Estado.Seleccion;
                plantaSeleccionada.gameObject.SetActive(false);
                MostrarDialogo(textoSeleccion, mensajeVasoOcupado, 26);
                return;
            }

            vasoElegido = indice;
            SonarPonerPlanta();
            estado = Estado.Resultado;
            plantaSeleccionada.gameObject.SetActive(false);
            panelSeleccion.SetActive(false);
            panelResultado.SetActive(true);
            MostrarVasosListos();

            // Muestra la planta solo en el vaso donde el jugador la solto.
            for (int i = 0; i < plantasSobreVaso.Length; i++)
            {
                plantasSobreVaso[i].sprite = Actual.flor;
                Color c = plantasSobreVaso[i].color;
                c.a = alfaBaseVaso4[i] * Actual.opacidad;
                plantasSobreVaso[i].color = c;
                plantasSobreVaso[i].rectTransform.localScale = escalaBaseVaso4[i] * Actual.escala;
                plantasSobreVaso[i].gameObject.SetActive(i == indice);
            }

            MostrarDialogo(textoResultado, Actual.confirmacion, NumeroDialogo(3));

            if (secuencia != null) StopCoroutine(secuencia);
            secuencia = StartCoroutine(IrAlBatido());
        }

        // Momento4: confirmacion -> beneficios.  Momento5 (acercamiento): aviso -> ¡COMIENZA! -> minijuego.
        private IEnumerator IrAlBatido()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(EsperarLectura());
            MostrarDialogo(textoResultado, Actual.explicacion, NumeroDialogo(4));
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(EsperarLectura());

            // Durante el minijuego no se usa Saltar.
            OcultarSaltar();
            secuencia = null;

            if (batido == null)
            {
                BatidoTerminado();
                yield break;
            }
            if (Actual.agua == null)
            {
                Debug.LogError($"Remedios plantas: falta la imagen del agua de {Actual.nombre}.", this);
                yield break;
            }

            // Cambia al acercamiento usando el MISMO numero de vaso que eligio el jugador.
            panelResultado.SetActive(false);
            batido.Iniciar(vasoElegido, Actual.agua, Actual.flor, Actual.avisoBatido, BatidoTerminado,
                Actual.opacidad, Actual.escala, NumeroDialogo(5));
        }

        private void BatidoTerminado()
        {
            // Este vaso queda listo con su agua preparada: ya no recibe mas plantas.
            vasoListo[vasoElegido] = true;
            aguaDeVaso[vasoElegido] = Actual.agua;

            if (secuencia != null) StopCoroutine(secuencia);
            secuencia = StartCoroutine(PasarALaSiguiente());
        }

        private IEnumerator PasarALaSiguiente()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            // Deja ver el vaso terminado y el "¡Muy bien!" del acercamiento.
            if (vozGuia == null)
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(pausaEntreDialogos));
            secuencia = null;

            int siguiente = plantaActual + 1;
            if (siguiente < plantas.Count && siguiente < vasosDestino.Length)
            {
                EmpezarPlanta(siguiente);
                yield break;
            }
            Terminar();
        }

        private void Terminar()
        {
            estado = Estado.Final;
            if (batido != null) batido.Ocultar();
            panelSeleccion.SetActive(false);
            panelResultado.SetActive(true);
            MostrarVasosListos();
            foreach (Image planta in plantasSobreVaso) planta.gameObject.SetActive(false);
            MostrarDialogo(textoResultado, mensajeFinal, 31);
            alTerminarTodo.Invoke();

            if (secuencia != null) StopCoroutine(secuencia);
            secuencia = StartCoroutine(PasarAlCierre());
        }

        private bool cierreIniciado;

        // Deja leer el mensaje final (o Saltar) y luego le pasa el control al cierre (Momento6 y 7).
        private IEnumerator PasarAlCierre()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(EsperarLectura());
            secuencia = null;
            if (cierre == null)
            {
                Debug.LogWarning("Remedios plantas: asigna ControladorCierre en el campo Cierre para pasar a Momento6.", this);
                yield break;
            }
            // Este controlador suelta el boton Saltar para que lo use el cierre.
            cierreIniciado = true;
            if (escritura != null) StopCoroutine(escritura);
            OcultarSaltar();
            panelResultado.SetActive(false);
            if (!cierre.Iniciar())
                Debug.LogError("Remedios plantas: el cierre no pudo iniciar. Revisa que ControladorCierre este activo y sin errores rojos.", this);
        }

        // En Momento3 y Momento4, los vasos ya preparados muestran su agua de color.
        private void MostrarVasosListos()
        {
            for (int i = 0; i < vasoListo.Length; i++)
            {
                if (!vasoListo[i] || aguaDeVaso[i] == null) continue;
                CambiarImagen(vasosDestino[i], aguaDeVaso[i]);
                Image vaso4 = plantasSobreVaso[i].transform.parent.GetComponent<Image>();
                if (vaso4 != null) CambiarImagen(vaso4, aguaDeVaso[i]);
            }
        }

        private static void CambiarImagen(Image imagen, Sprite sprite)
        {
            imagen.sprite = sprite;
            imagen.preserveAspect = true;
        }

        // Espera a que termine de escribirse el texto y deja unos segundos para leerlo.
        // Termina antes si el jugador oprime Saltar con el texto ya completo.
        private IEnumerator EsperarLectura()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            esperandoLectura = true;
            saltoPedido = false;
            if (vozGuia != null)
            {
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(vozGuia.Esperar(dialogoVoz));
                esperandoLectura = false;
                yield break;
            }
            while (escribiendo && !saltoPedido) yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            float espera = 0f;
            while (espera < pausaEntreDialogos && !saltoPedido)
            {
                espera += global::Santiago.Pausa.PausaGlobal.DeltaTime;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
            }
            saltoPedido = false;
            esperandoLectura = false;
        }

        private void OcultarSaltar()
        {
            if (esperaBoton != null) StopCoroutine(esperaBoton);
            esperaBoton = null;
            botonSaltar.gameObject.SetActive(false);
            botonSaltar.interactable = false;
        }

        private int NumeroDialogo(int posicion) => (plantaActual == 0 ? 8 : plantaActual == 1 ? 14 : 20) + posicion;

        private void MostrarDialogo(TMP_Text texto, string contenido, int numero)
        {
            if (escritura != null) StopCoroutine(escritura);
            if (esperaBoton != null) StopCoroutine(esperaBoton);
            textoActual = texto;
            if (vozGuia != null)
            {
                dialogoVoz = vozGuia.Mostrar(texto, contenido, numero, segundosPorLetra);
                escribiendo = false;
                botonSaltar.gameObject.SetActive(false);
                botonSaltar.interactable = false;
                esperaBoton = StartCoroutine(MostrarSaltar());
                return;
            }
            texto.text = contenido;
            texto.maxVisibleCharacters = 0;
            texto.ForceMeshUpdate();
            escribiendo = true;
            botonSaltar.gameObject.SetActive(false);
            botonSaltar.interactable = false;
            escritura = StartCoroutine(Escribir());
            esperaBoton = StartCoroutine(MostrarSaltar());
        }

        private IEnumerator Escribir()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            int total = textoActual.textInfo.characterCount;
            for (int i = 1; i <= total; i++)
            {
                textoActual.maxVisibleCharacters = i;
                yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(segundosPorLetra));
            }
            escribiendo = false;
            escritura = null;
        }

        private IEnumerator MostrarSaltar()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(retrasoSaltar));
            esperaBoton = null;
            botonSaltar.gameObject.SetActive(true);
            botonSaltar.interactable = true;
        }

        private void CompletarTexto()
        {
            if (escritura != null) StopCoroutine(escritura);
            escritura = null;
            textoActual.maxVisibleCharacters = int.MaxValue;
            escribiendo = false;
        }

        private Coroutine cortarSonido;

        private void SonarPonerPlanta()
        {
            if (sonidoPonerPlanta == null) return;
            if (fuenteAudio == null)
            {
                fuenteAudio = gameObject.AddComponent<AudioSource>();
                fuenteAudio.playOnAwake = false;
            }
            fuenteAudio.loop = false;
            fuenteAudio.Stop();
            fuenteAudio.clip = sonidoPonerPlanta;
            fuenteAudio.volume = volumenPonerPlanta;
            fuenteAudio.Play();
            if (cortarSonido != null) StopCoroutine(cortarSonido);
            cortarSonido = StartCoroutine(CortarSonido());
        }

        private IEnumerator CortarSonido()
        {
            while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
            yield return global::Santiago.Pausa.PausaGlobal.Esperar(new WaitForSecondsRealtime(duracionPonerPlanta));
            if (fuenteAudio != null) fuenteAudio.Stop();
            cortarSonido = null;
        }

        private bool Validar()
        {
            if (controladorAgua == null || panelAgua == null || botonSaltar == null ||
                panelSeleccion == null || textoSeleccion == null || botonBolsa == null ||
                plantaSeleccionada == null || panelResultado == null ||
                textoResultado == null || spriteCalendula == null) return false;
            if (botonBolsa.GetComponent<Image>() == null ||
                plantaSeleccionada.gameObject == botonBolsa.gameObject) return false;
            if (panelSeleccion == panelResultado || panelAgua == panelSeleccion || panelAgua == panelResultado ||
                panelSeleccion.transform.parent != panelAgua.transform.parent ||
                panelResultado.transform.parent != panelAgua.transform.parent) return false;
            foreach (GameObject panel in new[] { panelAgua, panelSeleccion, panelResultado })
                if (transform.IsChildOf(panel.transform) || botonSaltar.transform.IsChildOf(panel.transform)) return false;

            if (!ListaValida(vasosDestino, panelSeleccion.transform)) return false;
            if (!ListaValida(plantasSobreVaso, panelResultado.transform)) return false;
            if (vasosDestino.Length != plantasSobreVaso.Length) return false;

            return textoSeleccion.transform.IsChildOf(panelSeleccion.transform) &&
                botonBolsa.transform.IsChildOf(panelSeleccion.transform) &&
                plantaSeleccionada.transform.IsChildOf(panelSeleccion.transform) &&
                textoResultado.transform.IsChildOf(panelResultado.transform);
        }

        // Revisa que la lista tenga 3 elementos, sin vacios, sin repetidos y dentro del panel correcto.
        private static bool ListaValida(Image[] lista, Transform panel)
        {
            if (lista == null || lista.Length != 3) return false;
            for (int i = 0; i < lista.Length; i++)
            {
                if (lista[i] == null || !lista[i].transform.IsChildOf(panel)) return false;
                for (int j = 0; j < i; j++)
                    if (lista[i] == lista[j]) return false;
            }
            return true;
        }

        private void OnDestroy()
        {
            if (vozGuia != null) vozGuia.Detener(dialogoVoz);
            if (controladorAgua != null) controladorAgua.AlCompletarAgua.RemoveListener(AguaTerminada);
            if (botonSaltar != null) botonSaltar.onClick.RemoveListener(Saltar);
        }
    }
}
