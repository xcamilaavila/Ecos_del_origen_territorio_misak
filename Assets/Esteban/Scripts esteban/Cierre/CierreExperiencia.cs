using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cierre de la experiencia (HU6.1.1, HU6.2.2 y HU6.3.3):
//
//   Panel final  --Continuar-->  Registro de nombre  --Registrar mi progreso-->  Clasificación  --Volver al menú
//
// Cómo usarlo:
//  1. Pon este componente en un objeto vacío de la escena final (por ejemplo "CierreExperiencia").
//  2. Arrastra los paneles, botones y textos a sus campos. Todo es opcional mientras pruebas:
//     si los paneles están vacíos, aparece una interfaz de prueba sencilla para revisar la lógica.
//  3. Llama a Mostrar() cuando termine la experiencia (o activa "Mostrar Al Iniciar").
public class CierreExperiencia : MonoBehaviour
{
    [Header("Inicio")]
    [Tooltip("Muestra el panel final apenas carga la escena.")]
    [SerializeField] private bool mostrarAlIniciar = false;

    [Header("HU6.1.1 · Panel final")]
    [SerializeField] private GameObject panelFinal;
    [SerializeField] private Button botonContinuar;
    [Tooltip("Opcional: texto donde se muestra el tiempo total de la partida.")]
    [SerializeField] private TMP_Text textoTiempoFinal;

    [Header("HU6.2.2 · Registro del nombre")]
    [SerializeField] private GameObject panelRegistro;
    [SerializeField] private TMP_InputField campoNombre;
    [SerializeField] private Button botonRegistrar;
    [Tooltip("Texto para los errores de validación (nombre vacío, muy largo...).")]
    [SerializeField] private TMP_Text textoError;
    [Tooltip("Opcional: muestra el tiempo también en el panel de registro.")]
    [SerializeField] private TMP_Text textoTiempoRegistro;
    [SerializeField] private int minimoCaracteres = 2;
    [SerializeField] private int maximoCaracteres = 15;

    [Header("HU6.3.3 · Clasificación")]
    [SerializeField] private GameObject panelClasificacion;
    [Tooltip("Objeto donde se crean las filas (idealmente con un Vertical Layout Group).")]
    [SerializeField] private Transform contenedorFilas;
    [Tooltip("Fila de plantilla, desactivada en la escena.")]
    [SerializeField] private FilaClasificacion plantillaFila;
    [SerializeField] private int puestosVisibles = 6;
    [SerializeField] private Button botonMenu;
    [Tooltip("Escena del menú principal. Si está vacío, carga la primera escena del Build Settings.")]
    [SerializeField] private string escenaMenu = "";

    [Header("Audio de la pantalla final")]
    [Tooltip("Música de fondo que suena en bucle mientras están los paneles finales.")]
    [SerializeField] private AudioClip musicaFondo;
    [SerializeField, Range(0f, 1f)] private float volumenMusica = 0.35f;
    [Tooltip("Segundos que tarda la música en subir al entrar y en bajar al salir.")]
    [SerializeField] private float fundidoMusica = 1.5f;
    [Tooltip("Sonido al tocar cualquier botón de los paneles finales.")]
    [SerializeField] private AudioClip sonidoBoton;
    [SerializeField, Range(0f, 1f)] private float volumenBoton = 0.8f;

    private AudioSource fuenteMusica;
    private AudioSource fuenteEfectos;
    private bool saliendo;

    private string idPartidaActual;
    private float tiempoPartida;
    private static bool consultaPendiente;
    private bool soloConsulta;
    private readonly List<GameObject> filasCreadas = new List<GameObject>();

    // Interfaz de prueba (solo si no hay paneles asignados)
    private enum Paso { Oculto, Final, Registro, Clasificacion }
    private Paso paso = Paso.Oculto;
    private string nombrePrueba = "";
    private string errorPrueba = "";

    private bool UsaInterfazDePrueba => panelFinal == null && panelRegistro == null && panelClasificacion == null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarConsulta() => consultaPendiente = false;

    // Consulta desde el menú: no termina una partida ni permite guardar tiempos nuevos.
    public static bool AbrirClasificacionDesdeMenu(string escena)
    {
        if (string.IsNullOrWhiteSpace(escena) || !Application.CanStreamedLevelBeLoaded(escena.Trim()))
        {
            Debug.LogError("Puntuación: asigna una escena válida y habilitada en la build.");
            return false;
        }

        consultaPendiente = true;
        try
        {
            SceneManager.LoadScene(escena.Trim());
            return true;
        }
        catch
        {
            consultaPendiente = false;
            throw;
        }
    }

    private void Awake()
    {
        soloConsulta = consultaPendiente;
        consultaPendiente = false;
        Ocultar(panelFinal);
        Ocultar(panelRegistro);
        Ocultar(panelClasificacion);
        if (plantillaFila != null) plantillaFila.gameObject.SetActive(false);
        if (textoError != null) textoError.text = "";

        // El sonido se conecta primero para que suene antes de que el botón cambie de panel
        PrepararAudio();
        ConectarSonidoBotones();

        if (botonContinuar != null) botonContinuar.onClick.AddListener(Continuar);
        if (botonRegistrar != null) botonRegistrar.onClick.AddListener(Registrar);
        if (botonMenu != null) botonMenu.onClick.AddListener(VolverAlMenu);
        if (campoNombre != null)
        {
            campoNombre.characterLimit = maximoCaracteres;
            campoNombre.onValueChanged.AddListener(_ => LimpiarError());
            campoNombre.onSubmit.AddListener(_ => Registrar());
        }
    }

    private void Start()
    {
        IniciarMusica();
        if (soloConsulta) MostrarClasificacion();
        else if (mostrarAlIniciar) Mostrar();
    }

    // ------------------------------------------------------------
    // HU6.1.1 · Panel final
    // ------------------------------------------------------------

    // Llamar cuando termina la experiencia
    public void Mostrar()
    {
        if (soloConsulta)
        {
            MostrarClasificacion();
            return;
        }
        CronometroPartida.Detener();
        tiempoPartida = CronometroPartida.Segundos;
        idPartidaActual = null;

        string tiempo = CronometroPartida.Formatear(tiempoPartida);
        if (textoTiempoFinal != null) textoTiempoFinal.text = tiempo;
        if (textoTiempoRegistro != null) textoTiempoRegistro.text = tiempo;

        Ocultar(panelRegistro);
        Ocultar(panelClasificacion);
        Mostrar(panelFinal);
        paso = Paso.Final;
    }

    // Botón "Continuar": pasa al registro del nombre
    public void Continuar()
    {
        if (soloConsulta) return;
        Ocultar(panelFinal);
        Mostrar(panelRegistro);
        paso = Paso.Registro;

        LimpiarError();
        if (campoNombre != null)
        {
            campoNombre.text = "";
            campoNombre.ActivateInputField();
        }
    }

    // ------------------------------------------------------------
    // HU6.2.2 · Registro del nombre
    // ------------------------------------------------------------

    // Botón "Registrar mi progreso"
    public void Registrar()
    {
        if (soloConsulta || idPartidaActual != null) return; // consulta o partida ya registrada

        string texto = UsaInterfazDePrueba ? nombrePrueba : (campoNombre != null ? campoNombre.text : "");
        if (!ValidarNombre(texto, out string nombre, out string error))
        {
            MostrarError(error);
            return;
        }

        // Tarea 3 y 4: unir nombre + tiempo y guardar en el dispositivo
        idPartidaActual = RegistroRanking.Guardar(nombre, tiempoPartida);

        Ocultar(panelRegistro);
        MostrarClasificacion();
    }

    // Tarea 2: validación del nombre
    public bool ValidarNombre(string entrada, out string nombre, out string error)
    {
        // Quita espacios al inicio/final y deja un solo espacio entre palabras
        nombre = Regex.Replace(entrada ?? "", @"\s+", " ").Trim();
        error = "";

        if (nombre.Length == 0)
        {
            error = "Escribe tu nombre para registrar tu progreso.";
            return false;
        }
        if (nombre.Length < minimoCaracteres)
        {
            error = $"Tu nombre debe tener al menos {minimoCaracteres} letras.";
            return false;
        }
        if (nombre.Length > maximoCaracteres)
        {
            error = $"Tu nombre puede tener máximo {maximoCaracteres} caracteres.";
            return false;
        }
        // Letras (con tildes y ñ), números y espacios
        if (!Regex.IsMatch(nombre, @"^[\p{L}0-9 ]+$"))
        {
            error = "Usa solo letras y números.";
            return false;
        }
        return true;
    }

    private void MostrarError(string error)
    {
        if (textoError != null) textoError.text = error;
        errorPrueba = error;
    }

    private void LimpiarError()
    {
        if (textoError != null) textoError.text = "";
        errorPrueba = "";
    }

    // ------------------------------------------------------------
    // HU6.3.3 · Clasificación
    // ------------------------------------------------------------

    public void MostrarClasificacion()
    {
        Ocultar(panelFinal);
        Ocultar(panelRegistro);
        Mostrar(panelClasificacion);
        paso = Paso.Clasificacion;
        ConstruirTabla();
    }

    private void ConstruirTabla()
    {
        foreach (GameObject f in filasCreadas) Destroy(f);
        filasCreadas.Clear();
        if (plantillaFila == null || contenedorFilas == null) return;

        List<RegistroRanking.Registro> lista = RegistroRanking.ObtenerOrdenados();
        int visibles = Mathf.Min(puestosVisibles, lista.Count);
        for (int i = 0; i < visibles; i++)
            CrearFila(i + 1, lista[i], lista[i].id == idPartidaActual);
    }

    private void CrearFila(int posicion, RegistroRanking.Registro r, bool esJugador)
    {
        FilaClasificacion fila = Instantiate(plantillaFila, contenedorFilas);
        fila.gameObject.SetActive(true);
        fila.Configurar(posicion, r.nombre, r.segundos, esJugador);
        filasCreadas.Add(fila.gameObject);
    }

    // Botón "Volver al menú principal"
    public void VolverAlMenu()
    {
        if (saliendo) return;
        saliendo = true;
        CronometroPartida.Reiniciar();
        StartCoroutine(SalirAlMenu());
    }

    // Deja sonar el clic y baja la música antes de cambiar de escena
    private IEnumerator SalirAlMenu()
    {
        float espera = sonidoBoton != null ? Mathf.Min(sonidoBoton.length, 0.6f) : 0f;
        espera = Mathf.Max(espera, Mathf.Min(fundidoMusica, 0.6f));
        float volumenInicial = fuenteMusica != null ? fuenteMusica.volume : 0f;
        float t = 0f;
        while (t < espera)
        {
            t += Time.unscaledDeltaTime;
            if (fuenteMusica != null) fuenteMusica.volume = Mathf.Lerp(volumenInicial, 0f, t / espera);
            yield return null;
        }

        if (!string.IsNullOrEmpty(escenaMenu)) SceneManager.LoadScene(escenaMenu);
        else SceneManager.LoadScene(0);
    }

    // ------------------------------------------------------------
    // Audio: música de fondo y sonido de los botones
    // ------------------------------------------------------------

#if UNITY_EDITOR
    // Si los audios quedan vacíos en la escena, se asignan solos en el editor
    private const string RutaMusica = "Assets/OST/MUSICA/Himno Pueblo Misak.mp3";
    private const string RutaBoton = "Assets/OST/SONIDOS/sonidoBoton.mp3";

    private void Reset() => AsignarAudiosPorDefecto();
    private void OnValidate() => AsignarAudiosPorDefecto();

    private void AsignarAudiosPorDefecto()
    {
        if (musicaFondo == null) musicaFondo = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(RutaMusica);
        if (sonidoBoton == null) sonidoBoton = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(RutaBoton);
    }
#endif

    private void PrepararAudio()
    {
        if (musicaFondo == null) Debug.LogWarning("[Cierre] No hay música asignada en CierreExperiencia.", this);
        if (sonidoBoton == null) Debug.LogWarning("[Cierre] No hay sonido de botón asignado en CierreExperiencia.", this);

        fuenteMusica = gameObject.AddComponent<AudioSource>();
        fuenteMusica.playOnAwake = false;
        fuenteMusica.loop = true;
        fuenteMusica.spatialBlend = 0f;
        fuenteMusica.volume = 0f;

        fuenteEfectos = gameObject.AddComponent<AudioSource>();
        fuenteEfectos.playOnAwake = false;
        fuenteEfectos.loop = false;
        fuenteEfectos.spatialBlend = 0f;
    }

    private void IniciarMusica()
    {
        if (musicaFondo == null || fuenteMusica == null) return;
        fuenteMusica.clip = musicaFondo;
        fuenteMusica.Play();
        StartCoroutine(SubirMusica());
    }

    private IEnumerator SubirMusica()
    {
        float t = 0f;
        while (t < fundidoMusica && !saliendo)
        {
            t += Time.unscaledDeltaTime;
            fuenteMusica.volume = Mathf.Lerp(0f, volumenMusica, t / fundidoMusica);
            yield return null;
        }
        if (!saliendo) fuenteMusica.volume = volumenMusica;
    }

    // Todos los botones de los tres paneles suenan, incluidos los que se agreguen después
    private void ConectarSonidoBotones()
    {
        var conectados = new HashSet<Button>();
        void Conectar(Button b)
        {
            if (b == null || !conectados.Add(b)) return;
            b.onClick.AddListener(SonarBoton);
        }

        Conectar(botonContinuar);
        Conectar(botonRegistrar);
        Conectar(botonMenu);
        foreach (GameObject panel in new[] { panelFinal, panelRegistro, panelClasificacion })
        {
            if (panel == null) continue;
            foreach (Button b in panel.GetComponentsInChildren<Button>(true)) Conectar(b);
        }
    }

    public void SonarBoton()
    {
        if (sonidoBoton == null || fuenteEfectos == null) return;
        fuenteEfectos.PlayOneShot(sonidoBoton, volumenBoton);
    }

    // ------------------------------------------------------------
    // Utilidades
    // ------------------------------------------------------------

    private static void Mostrar(GameObject panel)
    {
        if (panel == null) return;
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
    }

    private static void Ocultar(GameObject panel)
    {
        if (panel != null) panel.SetActive(false);
    }

    [ContextMenu("Borrar todos los registros (pruebas)")]
    private void BorrarRegistros()
    {
        RegistroRanking.BorrarTodo();
    }

    // ------------------------------------------------------------
    // Interfaz de prueba: solo aparece si no hay paneles asignados
    // ------------------------------------------------------------

    private void OnGUI()
    {
        if (!UsaInterfazDePrueba || paso == Paso.Oculto) return;

        float escala = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1f));
        GUILayout.BeginArea(new Rect(20, 20, 520, 680), GUI.skin.box);

        switch (paso)
        {
            case Paso.Final:
                GUILayout.Label("[PRUEBA] Panel final");
                GUILayout.Label("¡Completaste la experiencia!");
                GUILayout.Label("Tiempo: " + CronometroPartida.Formatear(tiempoPartida));
                if (GUILayout.Button("Continuar", GUILayout.Height(40))) Continuar();
                break;

            case Paso.Registro:
                GUILayout.Label("[PRUEBA] Registro del nombre");
                GUILayout.Label("Tiempo: " + CronometroPartida.Formatear(tiempoPartida));
                nombrePrueba = GUILayout.TextField(nombrePrueba, maximoCaracteres + 5, GUILayout.Height(30));
                if (!string.IsNullOrEmpty(errorPrueba)) GUILayout.Label(errorPrueba);
                if (GUILayout.Button("Registrar mi progreso", GUILayout.Height(40))) Registrar();
                break;

            case Paso.Clasificacion:
                GUILayout.Label("[PRUEBA] Clasificación");
                List<RegistroRanking.Registro> lista = RegistroRanking.ObtenerOrdenados();
                for (int i = 0; i < Mathf.Min(puestosVisibles, lista.Count); i++)
                    GUILayout.Label(FilaTexto(i + 1, lista[i]));
                if (GUILayout.Button("Volver al menú principal", GUILayout.Height(40))) VolverAlMenu();
                if (GUILayout.Button("Borrar registros (pruebas)")) BorrarRegistros();
                break;
        }

        GUILayout.EndArea();
    }

    private string FilaTexto(int posicion, RegistroRanking.Registro r)
    {
        string marca = r.id == idPartidaActual ? "  <-- tú" : "";
        return $"{posicion}.  {r.nombre}  -  {CronometroPartida.Formatear(r.segundos)}{marca}";
    }
}
