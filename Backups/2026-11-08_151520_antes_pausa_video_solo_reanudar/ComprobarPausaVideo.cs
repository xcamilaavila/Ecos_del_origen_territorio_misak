#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using Santiago.Ensartado;
using Santiago.Audio;

[InitializeOnLoad]
public static class ComprobarPausaVideo
{
    const string Flag="ComprobarPausaVideoInicial";
    static int stage,last,wait,checks;static double deadline,position;
    static VideoPlayer video;static PausaEnsartadoController pause;
    static readonly List<string> errors=new List<string>();
    [Serializable] public class Report{public int checks;public string error;public string[] runtimeErrors;}
    static ComprobarPausaVideo(){EditorApplication.playModeStateChanged+=Mode;}
    public static void Run()
    {
        if(!Application.dataPath.Contains("ProyectoVerificacionUnity"))throw new Exception("Solo copia temporal");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void Mode(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Flag,false))return;
        stage=0;last=-1;wait=0;checks=0;errors.Clear();deadline=EditorApplication.timeSinceStartup+60;
        Application.logMessageReceived+=Log;EditorApplication.update+=Tick;
    }
    static void Log(string message,string trace,LogType type)
    {
        if((type==LogType.Error||type==LogType.Exception)&&!trace.Contains("UnityEditor.Search"))errors.Add(message+"\n"+trace);
    }
    static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
    static T Field<T>(object obj,string field)=>(T)obj.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(obj);
    static void Tick()
    {
        if(last==Time.frameCount)return;last=Time.frameCount;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout at stage "+stage);
            if(wait-->0)return;
            switch(stage)
            {
                case 0:
                    SceneManager.LoadScene("Escena iniciall");stage=1;wait=3;break;
                case 1:
                    video=UnityEngine.Object.FindAnyObjectByType<VideoPlayer>();if(!video.isPrepared)return;
                    pause=UnityEngine.Object.FindAnyObjectByType<PausaEnsartadoController>();
                    Check(pause.enabled,"Pause controller should accept resume-only configuration");
                    Check(Field<Button>(pause,"botonMenuPrincipal")==null,"Intro must not have a return-to-menu button");
                    Check(SceneManager.GetActiveScene().name=="Escena iniciall","Still showing intro");
                    Field<Button>(pause,"botonPausa").onClick.Invoke();
                    Check(pause.EnPausa&&Time.timeScale==0&&AudioListener.pause&&!video.isPlaying,"Pause button stops video and audio");
                    Check(Field<GameObject>(pause,"panelPausa").activeSelf,"Pause panel opens");
                    position=video.time;stage=2;wait=8;break;
                case 2:
                    Check(video.time==position&&!video.isPlaying,"Paused video does not advance");
                    pause.VolverAlMenuPrincipal();
                    Check(pause.EnPausa&&SceneManager.GetActiveScene().name=="Escena iniciall","Optional menu action cannot bypass intro");
                    VolumenExperiencia.Establecer(.35f);
                    Check(Mathf.Abs(video.GetDirectAudioVolume(0)-.35f)<.001f,"Paused slider still controls video volume");
                    VolumenExperiencia.Establecer(.8f);
                    Field<Button>(pause,"botonReanudar").onClick.Invoke();
                    Check(!pause.EnPausa&&Time.timeScale==1&&!AudioListener.pause,"Resume restores playback state");
                    Check(!Field<GameObject>(pause,"panelPausa").activeSelf,"Resume closes pause panel");
                    stage=3;wait=4;break;
                case 3:
                    Check(video.isPlaying,"Video resumes");
                    Check(video.time>=position,"Video resumes at saved position");
                    video.time=Math.Max(0,video.clip.length-.3);stage=4;break;
                case 4:
                    if(SceneManager.GetActiveScene().name=="Escena iniciall")return;
                    Check(SceneManager.GetActiveScene().name=="N1 - 1Juanfe","Actual video completion loads main menu");
                    stage=5;wait=3;break;
                case 5:
                    pause=UnityEngine.Object.FindAnyObjectByType<PausaEnsartadoController>();
                    Check(Field<GameObject>(pause,"panelMenuPrincipal").activeInHierarchy,"Main menu is initially visible");
                    Check(!Field<Button>(pause,"botonPausa").gameObject.activeSelf,"Pause hidden on main menu");
                    var start=GameObject.Find("Button_Inicio").GetComponent<Button>();start.onClick.Invoke();
                    stage=6;wait=3;break;
                case 6:
                    Check(!Field<GameObject>(pause,"panelMenuPrincipal").activeInHierarchy,"Start button hides menu");
                    Check(Field<Button>(pause,"botonPausa").gameObject.activeSelf,"Pause available during gameplay intro");
                    SceneManager.LoadScene("N3 - 2Santiago");stage=7;wait=3;break;
                case 7:
                    pause=UnityEngine.Object.FindAnyObjectByType<PausaEnsartadoController>();
                    Check(pause.enabled&&Field<Button>(pause,"botonMenuPrincipal")!=null,"Other levels keep return-to-menu option");
                    Field<Button>(pause,"botonPausa").onClick.Invoke();Check(pause.EnPausa,"Other level can pause");
                    Field<Button>(pause,"botonMenuPrincipal").onClick.Invoke();stage=8;wait=3;break;
                case 8:
                    Check(SceneManager.GetActiveScene().name=="N1 - 1Juanfe","Other level can return to menu");
                    Check(Time.timeScale==1&&!AudioListener.pause,"Return to menu releases pause");
                    Check(errors.Count==0,"No game runtime errors: "+string.Join(";",errors));
                    Finish(null);break;
            }
        }
        catch(Exception e){Finish(e.ToString());}
    }
    static void Finish(string error)
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;SessionState.SetBool(Flag,false);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../InformePausaVideo.json")),JsonUtility.ToJson(new Report{checks=checks,error=error,runtimeErrors=errors.ToArray()},true));
        EditorApplication.Exit(error==null?0:1);
    }
}
#endif
