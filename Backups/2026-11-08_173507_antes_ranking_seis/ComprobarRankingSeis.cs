#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ComprobarRankingSeis
{
    const string Flag="ComprobarRankingSeis";
    static int stage,wait,last,checks;static double deadline;static CierreExperiencia controller;
    static readonly List<string> errors=new List<string>();
    [Serializable] public class Report { public int checks;public string error;public string[] runtimeErrors,finalNames; }
    static ComprobarRankingSeis(){EditorApplication.playModeStateChanged+=Mode;}
    public static void Run()
    {
        if(!Application.dataPath.Contains("ProyectoVerificacionUnity"))throw new Exception("Solo copia temporal");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),"Assets/BootstrapPrueba.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Puntuacion.unity",true)};
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void Mode(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Flag,false))return;
        checks=0;stage=0;wait=0;last=-1;errors.Clear();deadline=EditorApplication.timeSinceStartup+120;
        Application.logMessageReceived+=Log;EditorApplication.update+=Tick;
    }
    static void Log(string message,string trace,LogType type){if((type==LogType.Exception||type==LogType.Error)&&!trace.Contains("UnityEditor.Search"))errors.Add(message+"\n"+trace);}
    static void Check(bool value,string label){checks++;if(!value)throw new Exception(label);}
    static T Field<T>(object obj,string field)=>(T)obj.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
    static void SetField(object obj,string field,object value)=>obj.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(obj,value);
    static void Validate(string[] expected,int total)
    {
        var container=Field<Transform>(controller,"contenedorFilas");
        var rows=container.GetComponentsInChildren<FilaClasificacion>(false);
        Check(rows.Length==expected.Length,"Visible row count: "+rows.Length+" expected "+expected.Length);
        Check(rows.Length<=6,"No seventh row even for current player");
        var records=RegistroRanking.ObtenerOrdenados();Check(records.Count==total,"Hidden records must remain saved");
        for(int i=0;i<rows.Length;i++)
        {
            Check(Field<TMPro.TMP_Text>(rows[i],"textoNombre").text==expected[i],"Incorrect name at rank "+(i+1));
            Check(Field<TMPro.TMP_Text>(rows[i],"textoPosicion").text==(i+1).ToString(),"Incorrect rank label");
            Check(Field<TMPro.TMP_Text>(rows[i],"textoTiempo").text==CronometroPartida.Formatear(records[i].segundos),"Time label not linked to sorted record");
            if(i>0)Check(records[i-1].segundos<=records[i].segundos,"Numeric time order");
        }
    }
    static void Tick()
    {
        if(last==Time.frameCount)return;last=Time.frameCount;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout");
            if(wait-->0)return;
            switch(stage++)
            {
                case 0:RegistroRanking.BorrarTodo();SceneManager.LoadScene("Puntuacion");wait=3;break;
                case 1:
                    controller=UnityEngine.Object.FindAnyObjectByType<CierreExperiencia>();
                    Check(Field<int>(controller,"puestosVisibles")==6,"Saved scene must use six slots");
                    controller.MostrarClasificacion();wait=2;break;
                case 2:
                    Validate(new string[0],0);
                    RegistroRanking.Guardar("Lento",300);RegistroRanking.Guardar("Rapido",60);RegistroRanking.Guardar("Medio",120);
                    controller.MostrarClasificacion();wait=2;break;
                case 3:
                    Validate(new[]{"Rapido","Medio","Lento"},3);
                    RegistroRanking.BorrarTodo();
                    string[] names={"Lento","Ana","Luis","Eva","Raul","Sara","Mia","Leo"};
                    float[] times={300,120,60,90,180,45,90,240};
                    for(int i=0;i<names.Length;i++)RegistroRanking.Guardar(names[i],times[i]);
                    controller.MostrarClasificacion();wait=2;break;
                case 4:
                    Validate(new[]{"Sara","Luis","Eva","Mia","Ana","Raul"},8);
                    controller.Continuar();Field<TMPro.TMP_InputField>(controller,"campoNombre").text="Jugador";
                    SetField(controller,"tiempoPartida",600f);controller.Registrar();wait=2;break;
                case 5:
                    Validate(new[]{"Sara","Luis","Eva","Mia","Ana","Raul"},9);
                    controller.Mostrar();controller.Continuar();Field<TMPro.TMP_InputField>(controller,"campoNombre").text="Nueva";
                    SetField(controller,"tiempoPartida",30.25f);controller.Registrar();wait=2;break;
                case 6:
                    Validate(new[]{"Nueva","Sara","Luis","Eva","Mia","Ana"},10);
                    SceneManager.LoadScene("Puntuacion");wait=3;break;
                case 7:controller=UnityEngine.Object.FindAnyObjectByType<CierreExperiencia>();controller.MostrarClasificacion();wait=2;break;
                case 8:
                    Validate(new[]{"Nueva","Sara","Luis","Eva","Mia","Ana"},10);
                    Check(errors.Count==0,"Runtime errors: "+string.Join(";",errors));Finish(null);break;
            }
        }
        catch(Exception e){Finish(e.ToString());}
    }
    static void Finish(string error)
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;SessionState.SetBool(Flag,false);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../InformeRanking.json")),JsonUtility.ToJson(new Report{checks=checks,error=error,runtimeErrors=errors.ToArray(),finalNames=RegistroRanking.ObtenerOrdenados().Take(6).Select(r=>r.nombre).ToArray()},true));
        EditorApplication.Exit(error==null?0:1);
    }
}
#endif
