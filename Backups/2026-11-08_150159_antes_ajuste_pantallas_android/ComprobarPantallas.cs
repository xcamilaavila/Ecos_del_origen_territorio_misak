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
using UnityEngine.Sprites;
using UnityEngine.UI;
using Santiago.Pantalla;

[InitializeOnLoad]
public static class ComprobarPantallas
{
    const string Active = "VerificandoPantallasAndroid";
    static readonly Vector2Int[] sizes = { new Vector2Int(1920,1080), new Vector2Int(1280,720), new Vector2Int(2400,1080), new Vector2Int(2340,1080), new Vector2Int(1600,1200) };
    static readonly BindingFlags All = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static int sceneIndex, sizeIndex, wait, lastFrame, checks;
    static string[] scenes;
    static double deadline;
    static EditorWindow view;
    static Report report;
    [Serializable] public class Case { public string scene; public int width,height,backgrounds,canvases; public string error; public string[] outsideButtons; }
    [Serializable] public class Report { public string unity; public int checks; public List<Case> cases=new List<Case>(); public List<string> runtimeErrors=new List<string>(); public string fatal; }
    static ComprobarPantallas(){EditorApplication.playModeStateChanged+=OnMode;}
    public static void Run()
    {
        if(!Application.dataPath.Contains("ProyectoVerificacionUnity"))throw new Exception("Solo copia temporal");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity",OpenSceneMode.Single);
        SessionState.SetBool(Active,true);EditorApplication.isPlaying=true;
    }
    static void OnMode(PlayModeStateChange mode)
    {
        if(mode!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Active,false))return;
        report=new Report{unity=Application.unityVersion};checks=0;
        scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        sceneIndex=-1;sizeIndex=0;lastFrame=-1;wait=0;deadline=EditorApplication.timeSinceStartup+600;
        AudioListener.pause=true;
        Application.logMessageReceived+=Log;
        EditorApplication.update+=Tick;
    }
    static void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception)report.runtimeErrors.Add(SceneManager.GetActiveScene().name+": "+message+"\n"+trace);}
    static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
    static void SetSize(Vector2Int size)
    {
        var assembly=typeof(Editor).Assembly;
        var sizeType=assembly.GetType("UnityEditor.GameViewSize");
        var sizeEnum=assembly.GetType("UnityEditor.GameViewSizeType");
        var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var instance=singleton.GetProperty("instance",All).GetValue(null);
        var groupEnum=assembly.GetType("UnityEditor.GameViewSizeGroupType");
        var group=sizesType.GetMethod("GetGroup",All).Invoke(instance,new[]{Enum.Parse(groupEnum,"Standalone")});
        var item=Activator.CreateInstance(sizeType,All,null,new object[]{Enum.Parse(sizeEnum,"FixedResolution"),size.x,size.y,"Audit "+size.x+"x"+size.y},null);
        group.GetType().GetMethod("AddCustomSize",All).Invoke(group,new[]{item});
        int count=(int)group.GetType().GetMethod("GetTotalCount",All).Invoke(group,null);
        var viewType=assembly.GetType("UnityEditor.GameView");
        if(view==null)view=EditorWindow.GetWindow(viewType);
        viewType.GetProperty("selectedSizeIndex",All).SetValue(view,count-1);
        view.Repaint();
    }
    static void Tick()
    {
        if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
        if(EditorApplication.timeSinceStartup>deadline){Finish("Timeout");return;}
        try
        {
            if(sceneIndex==-1){sceneIndex=0;sizeIndex=0;SetSize(sizes[0]);SceneManager.LoadScene(scenes[0]);wait=5;return;}
            if(wait-->0)return;
            if(Screen.width!=sizes[sizeIndex].x||Screen.height!=sizes[sizeIndex].y)throw new Exception("GameView resolution was not applied: "+Screen.width+"x"+Screen.height);
            Canvas.ForceUpdateCanvases();
            var row=new Case{scene=scenes[sceneIndex],width=Screen.width,height=Screen.height};
            report.cases.Add(row);
            try{Inspect(row);}catch(Exception e){row.error=e.ToString();}
            if(++sizeIndex<sizes.Length){SetSize(sizes[sizeIndex]);wait=4;return;}
            sizeIndex=0;if(++sceneIndex>=scenes.Length){Finish(null);return;}
            SetSize(sizes[0]);SceneManager.LoadScene(scenes[sceneIndex]);wait=5;
        }
        catch(Exception e){Finish(e.ToString());}
    }
    static Camera CameraFor(Graphic graphic)
    {
        Canvas canvas=graphic.canvas.rootCanvas;
        return canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera!=null?canvas.worldCamera:Camera.main;
    }
    static void Inspect(Case row)
    {
        Check(SceneManager.sceneCount==1,"Unexpected additive scene");
        foreach(Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if(!canvas.isRootCanvas)continue;row.canvases++;
            var scaler=canvas.GetComponent<CanvasScaler>();
            Check(scaler!=null,"Missing scaler: "+canvas.name);
            Check(scaler.referenceResolution==new Vector2(1920,1080),"Wrong reference resolution: "+canvas.name);
            if(canvas.renderMode==RenderMode.WorldSpace)continue;
            Check(scaler.uiScaleMode==CanvasScaler.ScaleMode.ScaleWithScreenSize,"Wrong scale mode: "+canvas.name);
            Check(scaler.screenMatchMode==CanvasScaler.ScreenMatchMode.Expand,"Wrong fit mode: "+canvas.name);
            if(canvas.isActiveAndEnabled)
            {
                float scale=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
                Check(Mathf.Abs(canvas.scaleFactor-scale)<.002f,"Incorrect actual scale: "+canvas.name+" "+canvas.scaleFactor);
            }
        }
        var outside=new List<string>();var corners=new Vector3[4];
        foreach(Button button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude))
        {
            if(!button.isActiveAndEnabled||!button.interactable)continue;
            var rect=button.transform as RectTransform;if(rect==null)continue;
            var graphic=button.targetGraphic;if(graphic==null)continue;
            rect.GetWorldCorners(corners);Camera cam=CameraFor(graphic);
            bool clipped=corners.Select(p=>RectTransformUtility.WorldToScreenPoint(cam,p)).Any(p=>p.x < -1 || p.y < -1 || p.x > Screen.width+1 || p.y > Screen.height+1);
            if(clipped)outside.Add(button.name);
        }
        row.outsideButtons=outside.ToArray();
        foreach(var effect in UnityEngine.Object.FindObjectsByType<FondoPantallaCompleta>(FindObjectsInactive.Include))
        {
            var image=effect.GetComponent<Graphic>();var rect=image.rectTransform;
            Vector2 position=rect.anchoredPosition,size=rect.sizeDelta;Vector3 scale=rect.localScale;
            var disabled=new List<GameObject>();
            for(Transform tr=effect.transform;tr!=null;tr=tr.parent)if(!tr.gameObject.activeSelf){disabled.Add(tr.gameObject);tr.gameObject.SetActive(true);}
            Canvas.ForceUpdateCanvases();
            try
            {
                using(var mesh=new VertexHelper())
                {
                    effect.ModifyMesh(mesh);Check(mesh.currentVertCount==4,"Background quad missing: "+effect.name);
                    Camera cam=CameraFor(image);float u0=0,v0=0,u1=0,v1=0;
                    for(int i=0;i<4;i++)
                    {
                        UIVertex vertex=new UIVertex();mesh.PopulateUIVertex(ref vertex,i);
                        Vector2 screen=RectTransformUtility.WorldToScreenPoint(cam,rect.TransformPoint(vertex.position));
                        Vector2 expected=new Vector2(i>=2?Screen.width:0,i==1||i==2?Screen.height:0);
                        Check(Vector2.Distance(screen,expected)<1.5f,"Background gap: "+effect.name+" "+screen+" expected "+expected);
                        if(i==0){u0=vertex.uv0.x;v0=vertex.uv0.y;}if(i==2){u1=vertex.uv0.x;v1=vertex.uv0.y;}
                    }
                    float contentAspect;
                    if(image is Image ui){var sprite=ui.overrideSprite;var uv=DataUtility.GetOuterUV(sprite);contentAspect=sprite.rect.width/sprite.rect.height*((u1-u0)/(uv.z-uv.x))/((v1-v0)/(uv.w-uv.y));}
                    else {var raw=(RawImage)image;contentAspect=raw.texture.width/(float)raw.texture.height*(u1-u0)/(v1-v0);}
                    Check(Mathf.Abs(contentAspect-Screen.width/(float)Screen.height)<.003f,"Distorted background: "+effect.name);
                }
                Check(rect.anchoredPosition==position&&rect.sizeDelta==size&&rect.localScale==scale,"Effect changed layout: "+effect.name);
                row.backgrounds++;
            }
            finally{foreach(var go in disabled)go.SetActive(false);}
        }
    }
    static void Finish(string error)
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
        report.fatal=error;report.checks=checks;
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../InformeUnity.json")),JsonUtility.ToJson(report,true));
        SessionState.SetBool(Active,false);
        EditorApplication.Exit(error==null&&report.cases.All(c=>string.IsNullOrEmpty(c.error))?0:1);
    }
}
#endif
