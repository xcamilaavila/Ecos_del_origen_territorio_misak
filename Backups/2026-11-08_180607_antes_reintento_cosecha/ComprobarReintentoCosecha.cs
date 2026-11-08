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
using Santiago.Ensartado;
using Santiago.Audio;

[InitializeOnLoad]
public static class ComprobarReintentoCosecha
{
    const string Flag="VerificarReintentoCosecha";
    static int stage,last,wait,checks;
    static Scene originalScene;
    static double deadline,readyAt;
    static float moonDuration,elapsedBefore;
    static DiaNochePrueba flow;static CorteManager cuts;static Tijeras scissors;
    static LunaRecorrido moon;static ResultadoNivel result;static YatulCortable[] plants;
    static PausaEnsartadoController pause;
    static readonly List<string> errors=new List<string>();
    static readonly Dictionary<YatulCortable,(Sprite sprite,Color color,bool enabled,bool raycast)> initial=new Dictionary<YatulCortable,(Sprite,Color,bool,bool)>();
    [Serializable] public class Report{public int checks;public string error;public string[] runtimeErrors;}
    static ComprobarReintentoCosecha(){EditorApplication.playModeStateChanged+=Mode;}
    public static void Run()
    {
        if(!Application.dataPath.Contains("ProyectoVerificacionUnity"))throw new Exception("Solo copia temporal");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),"Assets/BootstrapPrueba.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Nivel 1 - escenas/N1 - 4Esteban.unity",true)};
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void Mode(PlayModeStateChange mode)
    {
        if(mode!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Flag,false))return;
        stage=0;last=-1;wait=0;checks=0;errors.Clear();initial.Clear();deadline=EditorApplication.timeSinceStartup+90;
        VolumenExperiencia.Establecer(0);Application.logMessageReceived+=Log;EditorApplication.update+=Tick;
    }
    static void Log(string message,string trace,LogType type){if((type==LogType.Error||type==LogType.Exception)&&!trace.Contains("UnityEditor.Search"))errors.Add(message+"\n"+trace);}
    static T Field<T>(object obj,string name)=>(T)obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(obj);
    static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(obj,value);
    static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
    static bool Lost=>Field<GameObject>(result,"panelPerdiste").activeSelf;
    static bool Banner=>Field<GameObject>(flow,"cartelComienza").activeSelf;
    static void CheckReset()
    {
        Check(SceneManager.GetActiveScene()==originalScene&&flow!=null,"Scene and manager must not reload");
        Check(Banner&&!Lost&&!Field<GameObject>(result,"panelGanaste").activeSelf,"Retry goes directly to Comienza");
        Check(!Field<Button>(flow,"botonSaltar").gameObject.activeSelf&&!Field<DialogueController>(flow,"dialogo").Activo,"No intro or tutorial replay");
        Check(!cuts.Activo&&cuts.Cortados==0&&!cuts.HuboCorteIncorrecto&&!cuts.TodosCortados,"Counters and mistake reset before banner");
        Check(!moon.EnCurso&&!moon.Llego&&moon.Progreso==0,"Moon reset and held until banner finishes");
        Check(Vector3.Distance(moon.transform.localPosition,Field<Transform>(moon,"puntoA").localPosition)<.01f,"Moon returns to point A");
        Check(Field<DayNightTransition>(flow,"diaNoche").ValorActual==1,"Retry restores night");
        Check(scissors.Visibles&&!scissors.Tomadas,"Scissors must be picked up again");
        Check(((RectTransform)scissors.transform).anchoredPosition==Field<Vector2>(scissors,"posicionInicial"),"Scissors return to their starting position");
        Check(!Field<AudioSource>(result,"fuenteVoz").isPlaying,"Defeat narration stopped");
        Check(CronometroPartida.Segundos>=elapsedBefore,"Whole-game timer is not reset");
        int marked=0;
        foreach(var plant in plants)
        {
            var image=plant.GetComponent<Image>();var before=initial[plant];
            Check(!plant.Cortado,"Plant cut state cleared");
            Check(image.sprite==before.sprite&&image.color==before.color&&image.enabled==before.enabled&&image.raycastTarget==before.raycast,"Plant appearance and interaction restored");
            if(plant.Marcado)marked++;
        }
        Check(marked==1,"Only initial example mark is shown");
    }
    static void Tick()
    {
        if(last==Time.frameCount)return;last=Time.frameCount;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout at stage "+stage);
            if(wait-->0)return;
            switch(stage)
            {
                case 0:SceneManager.LoadScene("N1 - 4Esteban");stage=1;wait=3;break;
                case 1:
                    flow=UnityEngine.Object.FindAnyObjectByType<DiaNochePrueba>();cuts=Field<CorteManager>(flow,"corteManager");
                    scissors=Field<Tijeras>(flow,"tijeras");moon=Field<LunaRecorrido>(flow,"lunaRecorrido");result=Field<ResultadoNivel>(flow,"resultado");
                    pause=UnityEngine.Object.FindAnyObjectByType<PausaEnsartadoController>();plants=cuts.GetComponentsInChildren<YatulCortable>(true);
                    originalScene=SceneManager.GetActiveScene();moonDuration=Field<float>(moon,"duracion");
                    Check(!Field<bool>(flow,"introTerminada"),"Original intro still runs on first scene entry");
                    Check(Field<DiaNochePrueba>(result,"flujoNivel")==flow,"Retry references the current flow");
                    foreach(var plant in plants){var image=plant.GetComponent<Image>();initial[plant]=(image.sprite,image.color,image.enabled,image.raycastTarget);Set(plant,"duracionCaida",5f);}
                    Set(flow,"duracionCartel",.25f);Set(flow,"duracionAmanecerAlGanar",.05f);Set(scissors,"duracionAparicion",.03f);
                    CronometroPartida.Iniciar();Field<Button>(flow,"botonSaltar").onClick.Invoke();stage=2;break;
                case 2:
                    if(!cuts.Activo)return;
                    Check(moon.EnCurso&&scissors.Disponibles&&cuts.Total>1,"Original minigame starts after banner");
                    scissors.OnPointerClick(new PointerEventData(EventSystem.current));Check(scissors.Tomadas,"Scissors can be picked up");
                    cuts.IntentarCortar(plants.First(p=>p.Marcado));Check(cuts.Cortados==1,"Correct cut counted");
                    cuts.IntentarCortar(plants.First(p=>!p.Marcado&&!p.Cortado));Check(cuts.HuboCorteIncorrecto,"Wrong plant triggers loss");
                    stage=3;break;
                case 3:if(!Lost)return;readyAt=Time.unscaledTime+.4;stage=4;break;
                case 4:
                    if(Time.unscaledTime<readyAt)return;
                    elapsedBefore=CronometroPartida.Segundos;
                    Check(UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Any(t=>t.name=="PiezaCortada"),"Cleanup tested while cut fragments were still animating");
                    Field<Button>(result,"botonReintentar").onClick.Invoke();CheckReset();
                    pause.Pausar();Check(pause.EnPausa,"Pause works during restart banner");readyAt=Time.unscaledTime+.5;stage=5;break;
                case 5:
                    if(Time.unscaledTime<readyAt)return;
                    Check(Banner&&!cuts.Activo&&!moon.EnCurso,"Banner and mechanics remain paused");
                    pause.Reanudar();stage=6;break;
                case 6:
                    if(!cuts.Activo)return;
                    Check(!UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Any(t=>t.name=="PiezaCortada"),"No falling fragments survive retry");
                    Set(moon,"duracion",.08f);stage=7;break;
                case 7:
                    if(!Lost)return;
                    Check(moon.Llego,"Timeout defeat reached");Set(moon,"duracion",moonDuration);elapsedBefore=CronometroPartida.Segundos;
                    Field<Button>(result,"botonReintentar").onClick.Invoke();CheckReset();readyAt=Time.unscaledTime+1.3;stage=8;break;
                case 8:
                    if(Time.unscaledTime<readyAt||!cuts.Activo)return;
                    var sounds=UnityEngine.Object.FindAnyObjectByType<SonidosNivel>();
                    var music=Field<AudioSource>(sounds,"fuenteMusica");var ambient=Field<AudioSource>(sounds,"fuenteAmbiente");
                    if(Field<AudioClip>(sounds,"musicaFondo")!=null)Check(music.isPlaying&&Mathf.Abs(music.volume-Field<float>(sounds,"volumenMusica"))<.001f,"Old defeat fade cannot stop restarted music");
                    if(Field<AudioClip>(sounds,"ambienteNoche")!=null)Check(ambient.isPlaying&&Mathf.Abs(ambient.volume-Field<float>(sounds,"volumenAmbiente"))<.001f,"Night ambience resumes at configured volume");
                    Check(!Lost&&!Field<AudioSource>(result,"fuenteVoz").isPlaying,"Canceled defeat animation cannot restart old narration");
                    scissors.OnPointerClick(new PointerEventData(EventSystem.current));Check(scissors.Tomadas,"Scissors remain usable after repeated retries");
                    foreach(var target in Field<List<YatulCortable>>(cuts,"objetivos")){target.Marcar();cuts.IntentarCortar(target);}
                    Check(cuts.TodosCortados&&!cuts.HuboCorteIncorrecto,"Can complete the minigame after repeated retries");stage=9;break;
                case 9:
                    if(!Field<GameObject>(result,"panelGanaste").activeSelf)return;
                    Check(!Lost&&!cuts.Activo&&!moon.EnCurso,"Victory stops mechanics and shows only victory result");
                    Check(Field<string>(result,"escenaSiguiente")=="N1 - 5 Camila-Santiago","Next-scene destination preserved");
                    Check(SceneManager.GetActiveScene()==originalScene,"No scene reload across wrong-cut defeat, timeout and victory");
                    Check(errors.Count==0,"Runtime errors: "+string.Join(";",errors));Finish(null);break;
            }
        }
        catch(Exception e){Finish(e.ToString());}
    }
    static void Finish(string error)
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;SessionState.SetBool(Flag,false);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../../ReintentoCosecha/InformeUnity.json")),JsonUtility.ToJson(new Report{checks=checks,error=error,runtimeErrors=errors.ToArray()},true));
        EditorApplication.Exit(error==null?0:1);
    }
}
#endif
