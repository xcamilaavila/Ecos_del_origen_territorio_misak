using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcosDelOrigen.Santiago.Hilado
{
    public class HiladoGameManager : MonoBehaviour
    {
        [SerializeField] private HiladoAudioController audioNivel;
        [Header("Conexion y UI")]
        [SerializeField] private HiladoTutorialManager tutorial;
        [SerializeField] private RectTransform areaBotones;
        [SerializeField] private GameObject marcador;
        [SerializeField] private TMP_Text textoAciertos;
        [SerializeField] private TMP_Text textoPerdidos;
        [SerializeField] private GameObject panelComienza;
        [SerializeField] private TMP_Text textoComienza;
        [SerializeField] private GameObject[] ocultarDurantePartida;
        [SerializeField] private GameObject lanaSeleccionada;

        [Header("Cartel de victoria")]
        [SerializeField] private GameObject panelGanaste;
        [SerializeField] private TMP_Text textoGanaste;
        [SerializeField, Min(0f)] private float duracionGanaste = 2f;
        [SerializeField] private string mensajeGanaste = "itapik kor!\n(¡BIEN HECHO!)";

        [Header("Derrota")]
        [SerializeField] private GameObject panelPerdiste;
        [SerializeField] private Button botonReintentar;
        [SerializeField] private TMP_Text textoDerrota;
        [SerializeField] private TMP_Text textoMensajeDerrota;
        [SerializeField] private TMP_Text textoReintentar;
        [SerializeField, TextArea(2, 4)] private string mensajeDerrota =
            "Se perdieron 7 botones. Vuelve a intentarlo para hilar la lana.";

        [Header("Huso: vacio, parcial, medio y completo")]
        [SerializeField] private Image imagenHuso;
        [SerializeField] private Sprite husoVacio;
        [SerializeField] private Sprite husoParcial;
        [SerializeField] private Sprite husoMedio;
        [SerializeField] private Sprite husoCompleto;

        [Header("Botones temporales")]
        [SerializeField] private Sprite spriteBoton;
        [SerializeField] private Vector2 tamanoBoton = new Vector2(70f, 70f);
        [SerializeField, Min(0f)] private float margenInterior = 20f;
        [SerializeField, Min(0f)] private float separacion = 12f;
        [SerializeField, Min(0.1f)] private float intervaloAparicion = 0.65f;
        [SerializeField, Min(0.1f)] private float tiempoVisible = 1.5f;
        [SerializeField, Min(1)] private int maximoSimultaneos = 3;
        [SerializeField, Min(0f)] private float duracionComienza = 3f;
        [SerializeField] private Vector2 posicionAreaDurantePartida = new Vector2(70f, 116f);

        private const int Meta = 20;
        private const int LimitePerdidos = 7;
        private enum Estado { Inactivo, Preparando, Jugando, Terminado, Celebrando }
        private Estado estado;
        private int aciertos;
        private int perdidos;
        private float siguienteAparicion;
        private Coroutine preparacion;
        private Vector2 posicionAreaOriginal;
        private bool[] visibilidadOriginal;
        private readonly List<BotonTemporal> botones = new List<BotonTemporal>();

        private class BotonTemporal
        {
            public Button boton;
            public Vector2 posicion;
            public float vence;
        }

        public bool EnCurso => estado == Estado.Preparando || estado == Estado.Jugando || estado == Estado.Celebrando;

        private void Awake()
        {
            if (marcador != null) marcador.SetActive(false);
            if (panelComienza != null) panelComienza.SetActive(false);
            if (panelPerdiste != null) panelPerdiste.SetActive(false);
            if (panelGanaste != null) panelGanaste.SetActive(false);
            if (botonReintentar != null) botonReintentar.onClick.AddListener(Reintentar);
        }

        public bool Iniciar()
        {
            if (!isActiveAndEnabled || estado != Estado.Inactivo) return false;
            if (tutorial == null || areaBotones == null || marcador == null ||
                textoAciertos == null || textoPerdidos == null || panelComienza == null ||
                textoComienza == null || imagenHuso == null || spriteBoton == null ||
                panelPerdiste == null || botonReintentar == null || textoDerrota == null ||
                textoMensajeDerrota == null || textoReintentar == null ||
                panelGanaste == null || textoGanaste == null ||
                husoVacio == null || husoParcial == null || husoMedio == null || husoCompleto == null ||
                tamanoBoton.x <= 0f || tamanoBoton.y <= 0f ||
                areaBotones.rect.width < tamanoBoton.x + margenInterior * 2f ||
                areaBotones.rect.height < tamanoBoton.y + margenInterior * 2f)
            {
                Debug.LogError("Hilado: revisa la UI, los cuatro sprites del huso y el tamaño del recuadro.", this);
                return false;
            }

            estado = Estado.Preparando;
            tutorial.IniciarMinijuego();
            aciertos = perdidos = 0;
            ActualizarMarcador();
            imagenHuso.sprite = husoVacio;
            imagenHuso.preserveAspect = true;
            posicionAreaOriginal = areaBotones.anchoredPosition;
            areaBotones.anchoredPosition = posicionAreaDurantePartida;
            areaBotones.gameObject.SetActive(true);
            // Los ejemplos del tutorial se sustituyen por botones reales durante la partida.
            foreach (Transform hijo in areaBotones) hijo.gameObject.SetActive(false);
            if (lanaSeleccionada != null) lanaSeleccionada.SetActive(false);

            visibilidadOriginal = new bool[ocultarDurantePartida == null ? 0 : ocultarDurantePartida.Length];
            for (int i = 0; i < visibilidadOriginal.Length; i++)
            {
                GameObject objeto = ocultarDurantePartida[i];
                if (objeto == null) continue;
                visibilidadOriginal[i] = objeto.activeSelf;
                objeto.SetActive(false);
            }

            marcador.SetActive(true);
            textoComienza.text = "¡COMIENZA!";
            textoComienza.maxVisibleCharacters = int.MaxValue;
            panelComienza.transform.SetAsLastSibling();
            panelComienza.SetActive(true);
            if (audioNivel != null) audioNivel.Comienza();
            preparacion = StartCoroutine(PrepararPartida());
            return true;
        }

        private IEnumerator PrepararPartida()
        {
            yield return new WaitForSecondsRealtime(duracionComienza);
            panelComienza.SetActive(false);
            estado = Estado.Jugando;
            if (audioNivel != null) audioNivel.IniciarHilado();
            siguienteAparicion = Time.unscaledTime;
            preparacion = null;
        }

        private void Update()
        {
            if (estado != Estado.Jugando) return;
            float ahora = Time.unscaledTime;
            for (int i = botones.Count - 1; i >= 0; i--)
            {
                BotonTemporal temporal = botones[i];
                if (ahora >= temporal.vence) ResolverBoton(temporal, false);
                // La derrota limpia la lista: detener tambien este recorrido inmediatamente.
                if (estado != Estado.Jugando) return;
            }

            if (ahora >= siguienteAparicion)
            {
                siguienteAparicion = ahora + Mathf.Max(0.1f, intervaloAparicion);
                if (botones.Count < Mathf.Max(1, maximoSimultaneos)) CrearBoton();
            }
        }

        private void CrearBoton()
        {
            if (!ElegirPosicion(out Vector2 posicion)) return;
            var objeto = new GameObject("BotonHilado", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var rect = objeto.GetComponent<RectTransform>();
            rect.SetParent(areaBotones, false);
            rect.anchorMin = rect.anchorMax = areaBotones.pivot;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = tamanoBoton;
            rect.anchoredPosition = posicion;
            var imagen = objeto.GetComponent<Image>();
            imagen.sprite = spriteBoton;
            imagen.preserveAspect = true;
            imagen.raycastTarget = true;
            var boton = objeto.GetComponent<Button>();
            boton.targetGraphic = imagen;
            Navigation navegacion = boton.navigation;
            navegacion.mode = Navigation.Mode.None;
            boton.navigation = navegacion;

            var temporal = new BotonTemporal
            {
                boton = boton,
                posicion = posicion,
                vence = Time.unscaledTime + Mathf.Max(0.1f, tiempoVisible)
            };
            botones.Add(temporal);
            boton.onClick.AddListener(() => ResolverBoton(temporal, Time.unscaledTime < temporal.vence));
        }

        private bool ElegirPosicion(out Vector2 posicion)
        {
            Rect area = areaBotones.rect;
            Vector2 borde = tamanoBoton * 0.5f + Vector2.one * margenInterior;
            for (int intento = 0; intento < 50; intento++)
            {
                posicion = new Vector2(Random.Range(area.xMin + borde.x, area.xMax - borde.x),
                    Random.Range(area.yMin + borde.y, area.yMax - borde.y));
                bool libre = true;
                foreach (BotonTemporal temporal in botones)
                {
                    Vector2 distancia = posicion - temporal.posicion;
                    if (Mathf.Abs(distancia.x) < tamanoBoton.x + separacion &&
                        Mathf.Abs(distancia.y) < tamanoBoton.y + separacion)
                    {
                        libre = false;
                        break;
                    }
                }
                if (libre) return true;
            }
            posicion = Vector2.zero;
            return false;
        }

        private void ResolverBoton(BotonTemporal temporal, bool acierto)
        {
            // Retirar primero evita contar dos veces un toque o un boton vencido.
            if (estado != Estado.Jugando || !botones.Remove(temporal)) return;
            temporal.boton.interactable = false;
            temporal.boton.gameObject.SetActive(false);
            Destroy(temporal.boton.gameObject);
            if (acierto) aciertos++;
            else perdidos++;
            ActualizarMarcador();
            imagenHuso.sprite = aciertos >= Meta ? husoCompleto :
                aciertos >= 15 ? husoMedio : aciertos >= 8 ? husoParcial : husoVacio;
            if (audioNivel != null)
            {
                if (acierto)
                {
                    audioNivel.Acierto();
                    audioNivel.MarcarProgreso(aciertos);
                }
                else if (perdidos < LimitePerdidos) audioNivel.BotonPerdido();
            }
            if (perdidos >= LimitePerdidos) PerderPartida();
            else if (aciertos >= Meta) TerminarPartida();
        }

        private void ActualizarMarcador()
        {
            textoAciertos.text = $"BOTONES: {aciertos} de {Meta}";
            textoPerdidos.text = $"PERDIDOS: {perdidos}";
            textoAciertos.maxVisibleCharacters = textoPerdidos.maxVisibleCharacters = int.MaxValue;
        }

        private void TerminarPartida()
        {
            estado = Estado.Celebrando;
            LimpiarBotones();
            areaBotones.gameObject.SetActive(false);
            textoGanaste.text = mensajeGanaste;
            textoGanaste.maxVisibleCharacters = int.MaxValue;
            panelGanaste.transform.SetAsLastSibling();
            panelGanaste.SetActive(true);
            if (audioNivel != null) audioNivel.Ganar();
            preparacion = StartCoroutine(TerminarVictoria());
        }

        private IEnumerator TerminarVictoria()
        {
            yield return new WaitForSecondsRealtime(duracionGanaste);
            panelGanaste.SetActive(false);
            estado = Estado.Terminado;
            preparacion = null;
            RestaurarGuia();
            tutorial.MostrarResultadoHilado();
        }

        public void OcultarResultado()
        {
            if (estado != Estado.Terminado) return;
            marcador.SetActive(false);
        }

        private void PerderPartida()
        {
            // Como en el nivel anterior, el estado detiene la partida sin pausar toda la escena.
            estado = Estado.Terminado;
            LimpiarBotones();
            textoDerrota.text = "PERDISTE";
            textoMensajeDerrota.text = mensajeDerrota;
            textoReintentar.text = "Reintentar";
            textoDerrota.maxVisibleCharacters = int.MaxValue;
            textoMensajeDerrota.maxVisibleCharacters = int.MaxValue;
            textoReintentar.maxVisibleCharacters = int.MaxValue;
            panelPerdiste.transform.SetAsLastSibling();
            panelPerdiste.SetActive(true);
            if (audioNivel != null) audioNivel.Perder();
        }

        public void Reintentar()
        {
            if (estado != Estado.Terminado || panelPerdiste == null || !panelPerdiste.activeSelf) return;
            panelPerdiste.SetActive(false);
            RestaurarGuia();
            estado = Estado.Inactivo;
            Iniciar();
        }

        private void LimpiarBotones()
        {
            foreach (BotonTemporal temporal in botones)
                if (temporal.boton != null)
                {
                    temporal.boton.gameObject.SetActive(false);
                    Destroy(temporal.boton.gameObject);
                }
            botones.Clear();
        }

        private void RestaurarGuia()
        {
            if (visibilidadOriginal == null) return;
            for (int i = 0; i < visibilidadOriginal.Length; i++)
                if (ocultarDurantePartida[i] != null)
                    ocultarDurantePartida[i].SetActive(visibilidadOriginal[i]);
            if (areaBotones != null) areaBotones.anchoredPosition = posicionAreaOriginal;
        }

        private void OnDisable()
        {
            if (!EnCurso && (panelPerdiste == null || !panelPerdiste.activeSelf)) return;
            if (audioNivel != null) audioNivel.DetenerHilado();
            if (preparacion != null) StopCoroutine(preparacion);
            preparacion = null;
            estado = Estado.Inactivo;
            LimpiarBotones();
            if (panelComienza != null) panelComienza.SetActive(false);
            if (panelPerdiste != null) panelPerdiste.SetActive(false);
            if (panelGanaste != null) panelGanaste.SetActive(false);
            RestaurarGuia();
            if (tutorial != null) tutorial.FinalizarMinijuego();
        }

        private void OnDestroy()
        {
            if (botonReintentar != null) botonReintentar.onClick.RemoveListener(Reintentar);
        }
    }
}
