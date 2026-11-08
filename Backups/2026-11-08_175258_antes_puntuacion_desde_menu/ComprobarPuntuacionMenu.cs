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
using TMPro;
using Santiago.UI;

[InitializeOnLoad]
public static class ComprobarPuntuacionMenu
{
    const string Flag="VerificarPuntuacionDesdeMenu",Key="EcosDelOrigen_Ranking";
    static int stage,wait,last,checks;
    static double deadline;
    static string originalJson;
    static CierreExperiencia cierre;
    static readonly List<string> errors=new List<string>();
    [Serializable] public class Report{public int checks;public string error;public string[] runtimeErrors;}
    static ComprobarPuntuacionMenu(){EditorApplication.playModeStateChanged+=Mode;}
    public static void Run()
    {
        if(!Application.dataPath.Contains("ProyectoVerificacionUnity")||PlayerSettings.companyName!="VerificacionRanking")throw new Exception("Solo copia temporal aislada");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),"Assets/BootstrapPrueba.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Nivel 1 - escenas/N1 - 1Juanfe.unity",true),new EditorBuildSettingsScene("Assets/Scenes/Puntuacion.unity",true)};
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void Mode(PlayModeStateChange mode)
    {
        if(mode!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Flag,false))return;
        stage=0;wait=0;last=-1;checks=0;errors.Clear();deadline=EditorApplication.timeSinceStartup+150;
        Application.logMessageReceived+=Log;EditorApplication.update+=Tick;
    }
    static void Log(string message,string trace,LogType type){if((type==LogType.Error||type==LogType.Exception)&&!trace.Contains("UnityEditor.Search"))errors.Add(message+"\n"+trace);}
    static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
    static T Field<T>(object obj,string name)=>(T)obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(obj);
    static void CheckPanels(bool final,bool registro,bool tabla)
    {
        Check(Field<GameObject>(cierre,"panelFinal").activeSelf==final,"Final panel state");
        Check(Field<GameObject>(cierre,"panelRegistro").activeSelf==registro,"Registration panel state");
        Check(Field<GameObject>(cierre,"panelClasificacion").activeSelf==tabla,"Ranking panel state");
    }
    static void CheckRows(string[] names)
    {
        var rows=Field<Transform>(cierre,"contenedorFilas").GetComponentsInChildren<FilaClasificacion>(false);
        Check(rows.Length==names.Length&&rows.Length<=6,"At most six rows");
        for(int i=0;i<names.Length;i++)
        {
            Check(Field<TMP_Text>(rows[i],"textoNombre").text==names[i],"Sorted name at "+i);
            Check(Field<TMP_Text>(rows[i],"textoPosicion").text==(i+1).ToString(),"Position label at "+i);
        }
    }
    static void ClickMenuRanking()
    {
        Check(SceneManager.GetActiveScene().name=="N1 - 1Juanfe","Main menu loaded");
        var binding=UnityEngine.Object.FindAnyObjectByType<BotonPuntuacionMenu>();
        Check(binding!=null&&binding.isActiveAndEnabled,"Existing menu button has active binding");
        var button=binding.GetComponent<Button>();
        var rect=(RectTransform)button.transform;
        Canvas.ForceUpdateCanvases();
        var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        var pointer=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
        Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"Pointer raycast reaches score button");
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
    }
    static void Tick()
    {
        if(last==Time.frameCount)return;last=Time.frameCount;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout at "+stage);
            if(wait-->0)return;
            switch(stage++)
            {
                case 0:
                    RegistroRanking.BorrarTodo();
                    string[] names={"Lento","Ana","Luis","Eva","Raul","Sara","Mia","Leo"};
                    float[] times={300,120,60,90,180,45,90,240};
                    for(int i=0;i<names.Length;i++)RegistroRanking.Guardar(names[i],times[i]);
                    originalJson=PlayerPrefs.GetString(Key,"");SceneManager.LoadScene("N1 - 1Juanfe");wait=3;break;
                case 1:ClickMenuRanking();wait=3;break;
                case 2:
                    Check(SceneManager.GetActiveScene().name=="Puntuacion","Menu button loads score scene");
                    cierre=UnityEngine.Object.FindAnyObjectByType<CierreExperiencia>();
                    Check(Field<bool>(cierre,"soloConsulta"),"Menu opens read-only mode");CheckPanels(false,false,true);
                    CheckRows(new[]{"Sara","Luis","Eva","Mia","Ana","Raul"});
                    Check(!CronometroPartida.Detenido,"Browsing does not finish a game");
                    Field<TMP_InputField>(cierre,"campoNombre").text="NoDebeGuardarse";
                    cierre.Continuar();cierre.Registrar();cierre.Mostrar();wait=2;break;
                case 3:
                    CheckPanels(false,false,true);Check(PlayerPrefs.GetString(Key,"")==originalJson,"Browsing cannot write a score or modify saved data");
                    Field<Button>(cierre,"botonMenu").onClick.Invoke();wait=3;break;
                case 4:ClickMenuRanking();wait=3;break;
                case 5:
                    cierre=UnityEngine.Object.FindAnyObjectByType<CierreExperiencia>();CheckPanels(false,false,true);
                    CheckRows(new[]{"Sara","Luis","Eva","Mia","Ana","Raul"});
                    Field<Button>(cierre,"botonMenu").onClick.Invoke();wait=3;break;
                case 6:
                    Check(SceneManager.GetActiveScene().name=="N1 - 1Juanfe","Return button goes to original menu");
                    SceneManager.LoadScene("Puntuacion");wait=3;break;
                case 7:
                    cierre=UnityEngine.Object.FindAnyObjectByType<CierreExperiencia>();
                    Check(!Field<bool>(cierre,"soloConsulta"),"Read-only flag is consumed; regular completion still works");
                    CheckPanels(true,false,false);Field<Button>(cierre,"botonContinuar").onClick.Invoke();
                    CheckPanels(false,true,false);Field<TMP_InputField>(cierre,"campoNombre").text="Finalista";
                    typeof(CierreExperiencia).GetField("tiempoPartida",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(cierre,15f);
                    Field<Button>(cierre,"botonRegistrar").onClick.Invoke();wait=2;break;
                case 8:
                    CheckPanels(false,false,true);CheckRows(new[]{"Finalista","Sara","Luis","Eva","Mia","Ana"});
                    Check(RegistroRanking.ObtenerOrdenados().Count==9,"Normal completion saves one new record");
                    RegistroRanking.BorrarTodo();Field<Button>(cierre,"botonMenu").onClick.Invoke();wait=3;break;
                case 9:ClickMenuRanking();wait=3;break;
                case 10:
                    cierre=UnityEngine.Object.FindAnyObjectByType<CierreExperiencia>();CheckPanels(false,false,true);CheckRows(new string[0]);
                    Check(RegistroRanking.ObtenerOrdenados().Count==0,"Empty ranking does not invent scores");
                    Field<Button>(cierre,"botonMenu").onClick.Invoke();wait=3;break;
                case 11:
                    Check(SceneManager.GetActiveScene().name=="N1 - 1Juanfe","Empty ranking can return to menu");
                    Check(errors.Count==0,"Runtime errors: "+string.Join(";",errors));Finish(null);break;
            }
        }
        catch(Exception e){Finish(e.ToString());}
    }
    static void Finish(string error)
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;SessionState.SetBool(Flag,false);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../../PuntuacionMenu/InformeUnity.json")),JsonUtility.ToJson(new Report{checks=checks,error=error,runtimeErrors=errors.ToArray()},true));
        EditorApplication.Exit(error==null?0:1);
    }
}
#endif
