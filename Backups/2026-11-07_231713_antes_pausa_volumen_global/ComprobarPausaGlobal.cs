#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using Santiago.Audio;
using Santiago.Ensartado;
using Santiago.Pausa;

[InitializeOnLoad]
public static class ComprobarPausaGlobal
{
    const string Running = "VerificarPausaVolumenGlobal";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    [Serializable] public class Caso
    {
        public string scene;
        public bool success;
        public string error;
        public int audioSources, videos;
        public float sliderValue, masterValue;
        public bool nativeRaycast, menuHiddenInitially, sourceVolumesPreserved, pausedSliderWorked;
    }
    [Serializable] public class Informe
    {
        public string engine;
        public int checks, pauseScenes;
        public bool success;
        public List<Caso> scenes = new List<Caso>();
        public List<string> runtimeErrors = new List<string>();
        public string menuDestination;
        public float finalMaster;
    }
    static Informe report;
    static string[] scenes;
    static int index = -1, step, frame;
    static double deadline;
    static float expectedMaster = 1;
    static PausaEnsartadoController controller;
    static Slider slider;
    static Caso current;
    static Dictionary<AudioSource, float> balances;
    static GameObject panel;

    static ComprobarPausaGlobal()
    {
        EditorApplication.playModeStateChanged += OnMode;
    }

    public static void Run()
    {
        if (Application.dataPath.IndexOf("ProyectoVerificacionUnity", StringComparison.OrdinalIgnoreCase) < 0)
            throw new InvalidOperationException("Solo se ejecuta en la copia temporal de verificación.");
        SessionState.SetBool(Running, true);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    static void OnMode(PlayModeStateChange mode)
    {
        if (mode != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
        report = new Informe { engine = Application.unityVersion };
        scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        expectedMaster = VolumenExperiencia.Valor;
        Application.logMessageReceived += Log;
        EditorApplication.update += Tick;
        deadline = EditorApplication.timeSinceStartup + 240;
        frame = -1; step = 0; index = -1;
    }

    static void Log(string condition, string trace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error)
            report.runtimeErrors.Add(SceneManager.GetActiveScene().name + ": " + condition + "\n" + trace);
    }

    static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, Private).GetValue(obj);
    static void Check(bool ok, string message)
    {
        report.checks++;
        if (!ok) throw new Exception(message);
    }
    static bool Close(float a, float b) => Mathf.Abs(a - b) < 0.025f;

    static void Tick()
    {
        if (Time.frameCount == frame) return;
        frame = Time.frameCount;
        if (EditorApplication.timeSinceStartup > deadline) { Finish("Tiempo máximo de la prueba"); return; }
        try
        {
            if (step == 0)
            {
                index++;
                if (index == scenes.Length)
                {
                    // The last scene is Puntuacion; use SampleScene to verify the actual menu button.
                    SceneManager.LoadScene("SampleScene"); step = 8; return;
                }
                current = new Caso { scene = scenes[index] }; report.scenes.Add(current);
                SceneManager.LoadScene(Path.GetFileNameWithoutExtension(scenes[index]));
                step = 1; return;
            }
            if (step == 1) { step = 2; return; } // let Start and UI layout finish
            if (step == 2)
            {
                Check(Close(AudioListener.volume, expectedMaster), "El cambio de escena restableció el volumen general");
                controller = UnityEngine.Object.FindAnyObjectByType<PausaEnsartadoController>();
                var sources = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include);
                current.audioSources = sources.Length;
                current.videos = UnityEngine.Object.FindObjectsByType<VideoPlayer>(FindObjectsInactive.Include).Length;
                Check(sources.All(s => !s.ignoreListenerVolume), "Hay una fuente que ignora el volumen general");
                if (controller == null)
                {
                    Check(Path.GetFileNameWithoutExtension(scenes[index]) == "Puntuacion", "Falta el menú de pausa");
                    current.success = true; step = 0; return;
                }
                report.pauseScenes++;
                slider = controller.GetComponentsInChildren<Slider>(true).Single();
                Check(slider.GetComponent<VolumenPausaSlider>() != null, "Falta el enlace del slider");
                panel = Field<GameObject>(controller, "panelPausa");
                Check(!panel.activeSelf, "El menú de pausa se mostró al iniciar");
                if (SceneManager.GetActiveScene().name == "N1 - 1Juanfe")
                {
                    var menu = Field<GameObject>(controller, "panelMenuPrincipal");
                    Check(menu != null && menu.activeInHierarchy, "Se perdió la referencia del menú principal");
                    Check(!Field<Button>(controller, "botonPausa").gameObject.activeSelf, "Pausa visible sobre el menú inicial");
                    controller.Pausar(); Check(!controller.EnPausa, "Se pudo pausar el menú inicial");
                    current.menuHiddenInitially = true;
                    UnityEngine.Object.FindAnyObjectByType<CinematicManager>().IniciarCinematica();
                    step = 3; return;
                }
                step = 3; return;
            }
            if (step == 3)
            {
                Check(Field<Button>(controller, "botonPausa").gameObject.activeInHierarchy, "Botón de pausa oculto durante la experiencia");
                Field<Button>(controller, "botonPausa").onClick.Invoke();
                Check(controller.EnPausa && PausaGlobal.Detenida, "El botón de pausa no pausó");
                Check(Time.timeScale == 0 && AudioListener.pause, "Tiempo o sonido siguen activos");
                Check(panel.activeInHierarchy && slider.isActiveAndEnabled && slider.IsInteractable(), "Slider bloqueado en pausa");
                Check(Close(slider.value, expectedMaster), "El panel no recuperó el volumen actual");
                Canvas.ForceUpdateCanvases(); step = 4; return;
            }
            if (step == 4)
            {
                balances = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include).ToDictionary(s => s, s => s.volume);
                RectTransform target = slider.fillRect.parent as RectTransform;
                Vector3 local = new Vector3(Mathf.Lerp(target.rect.xMin, target.rect.xMax, .27f), target.rect.center.y, 0);
                var canvas = slider.GetComponentInParent<Canvas>();
                Vector2 point = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, target.TransformPoint(local));
                var pointer = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left };
                var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
                current.nativeRaycast = hits.Any(h => h.gameObject == slider.gameObject || h.gameObject.transform.IsChildOf(slider.transform));
                Check(current.nativeRaycast, "La barra no recibe raycasts nativos");
                slider.OnPointerDown(pointer);
                Check(Close(slider.value, .27f), "El clic nativo no mueve el deslizador a su posición");
                Check(Close(AudioListener.volume, slider.value), "El clic no actualizó el volumen general");
                current.pausedSliderWorked = Time.timeScale == 0 && AudioListener.pause;
                Check(current.pausedSliderWorked, "La barra reanudó el juego al cambiar el volumen");
                current.sourceVolumesPreserved = balances.All(k => k.Key == null || Close(k.Key.volume, k.Value));
                Check(current.sourceVolumesPreserved, "Se sobrescribió el balance individual de una fuente");
                slider.value = index % 2 == 0 ? .64f : .39f;
                ((IPointerUpHandler)slider.GetComponent<VolumenPausaSlider>()).OnPointerUp(pointer);
                expectedMaster = slider.value;
                current.sliderValue = slider.value; current.masterValue = AudioListener.volume;
                Check(Close(PlayerPrefs.GetFloat("EcosDelOrigen_VolumenGeneral", -1), expectedMaster), "El valor no se guardó");
                step = 5; return;
            }
            if (step == 5)
            {
                Field<Button>(controller, "botonReanudar").onClick.Invoke();
                Check(!controller.EnPausa && !PausaGlobal.Detenida && !panel.activeSelf, "Reanudar no cerró y restauró el juego");
                Check(Time.timeScale == 1 && !AudioListener.pause, "Reanudar dejó la experiencia pausada");
                Check(Close(AudioListener.volume, expectedMaster), "Reanudar restableció el volumen");
                controller.Pausar(); Check(Close(slider.value, expectedMaster), "Reabrir pausa perdió el ajuste");
                controller.Reanudar(); current.success = true; step = 0; return;
            }
            if (step == 8) { step = 9; return; }
            if (step == 9)
            {
                controller = UnityEngine.Object.FindAnyObjectByType<PausaEnsartadoController>();
                controller.Pausar(); Field<Button>(controller, "botonMenuPrincipal").onClick.Invoke();
                step = 10; return;
            }
            if (step == 10)
            {
                report.menuDestination = SceneManager.GetActiveScene().name;
                Check(report.menuDestination == "N1 - 1Juanfe", "Volver al menú carga una escena incorrecta");
                Check(Close(AudioListener.volume, expectedMaster) && Time.timeScale == 1 && !AudioListener.pause, "Volver al menú perdió el volumen o conservó la pausa");
                Finish(null);
            }
        }
        catch (Exception e)
        {
            if (current != null) { current.success = false; current.error = e.ToString(); }
            try { if (controller != null) controller.Reanudar(); } catch { }
            Time.timeScale = 1; AudioListener.pause = false;
            if (step >= 8) Finish(e.ToString()); else step = 0;
        }
    }

    static void Finish(string error)
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Log;
        if (!string.IsNullOrEmpty(error)) report.runtimeErrors.Add(error);
        report.finalMaster = AudioListener.volume;
        report.success = report.scenes.Count == 20 && report.pauseScenes == 19 && report.scenes.All(c => c.success) && string.IsNullOrEmpty(error);
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../InformeUnity.json"));
        File.WriteAllText(output, JsonUtility.ToJson(report, true));
        SessionState.SetBool(Running, false);
        Debug.Log("PAUSA_GLOBAL_RESULT " + output + " success=" + report.success + " checks=" + report.checks);
        EditorApplication.Exit(report.success ? 0 : 1);
    }
}
#endif
