#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Santiago.Pantalla;

[InitializeOnLoad]
public static class ComprobarAnchoPaneles
{
    const string Flag = "ComprobarAnchoPanelesEnCopia";
    static readonly BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static Vector2Int[] Sizes = {new Vector2Int(1920,1080),new Vector2Int(2400,1080),new Vector2Int(2340,1080),new Vector2Int(2560,1080),new Vector2Int(1600,1200)};
    static readonly MethodInfo Populate = typeof(Image).GetMethod("OnPopulateMesh", All, null, new[]{typeof(VertexHelper)},null);
    static readonly MethodInfo Late = typeof(PanelAnchoPantalla).GetMethod("LateUpdate", All);
    static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
    static string[] scenes;
    static int sceneIndex, sizeIndex, wait, lastFrame, captureWidth;
    static double deadline;
    static EditorWindow view;
    static Report report;
    static IEnumerator captureRoutine;
    [Serializable] public class Case { public string scene,panel,error; public int width,height,vertices; public float beforeLeft,beforeRight,afterLeft,afterRight; }
    [Serializable] public class Report { public string unity,fatal; public int checks; public List<Case> cases=new List<Case>(); public List<string> runtimeErrors=new List<string>(); }
    struct Layout
    {
        public RectTransform rect;
        public Vector2 position,size,min,max,pivot;
        public Vector3 scale;
        public Quaternion rotation;
        public Layout(RectTransform r){rect=r;position=r.anchoredPosition;size=r.sizeDelta;min=r.anchorMin;max=r.anchorMax;pivot=r.pivot;scale=r.localScale;rotation=r.localRotation;}
        public bool Same => rect!=null&&rect.anchoredPosition==position&&rect.sizeDelta==size&&rect.anchorMin==min&&rect.anchorMax==max&&rect.pivot==pivot&&rect.localScale==scale&&rect.localRotation==rotation;
    }
    static ComprobarAnchoPaneles(){EditorApplication.playModeStateChanged+=OnMode;}
    public static void Run()
    {
        SessionState.SetInt("AnchoCapturasPaneles",0);Begin();
    }
    public static void RunCapturas1920(){SessionState.SetInt("AnchoCapturasPaneles",1920);Begin();}
    public static void RunCapturas2400(){SessionState.SetInt("AnchoCapturasPaneles",2400);Begin();}
    static void Begin()
    {
        if(!Application.dataPath.Contains("AjusteAnchoPaneles/ProyectoVerificacionUnity"))throw new Exception("Solo proyecto de prueba aislado");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),"Assets/BootstrapPrueba.unity");
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void OnMode(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Flag,false))return;
        report=new Report{unity=Application.unityVersion};
        scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        captureWidth=SessionState.GetInt("AnchoCapturasPaneles",0);
        if(captureWidth>0)
        {
            Sizes=new[]{new Vector2Int(captureWidth,1080)};
            scenes=scenes.Where(s=>s.EndsWith("4- Santiago.unity")||s.EndsWith("N3 - 2Santiago.unity")||s.EndsWith("5- Camila.unity")).ToArray();
            captureRoutine=CaptureSequence();
        }
        sceneIndex=-1;sizeIndex=0;wait=0;lastFrame=-1;deadline=EditorApplication.timeSinceStartup+600;
        Application.logMessageReceived+=Log;SceneManager.sceneLoaded+=Freeze;
        AudioListener.volume=0f;EditorApplication.update+=Tick;
    }
    static void Freeze(Scene scene,LoadSceneMode mode)
    {
        foreach(var behaviour in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            if(behaviour.GetType().Assembly.GetName().Name=="Assembly-CSharp"&&!(behaviour is PanelAnchoPantalla)&&!(behaviour is FondoPantallaCompleta)&&!(behaviour is CamaraLienzoAdaptable))behaviour.enabled=false;
        foreach(var audio in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))audio.Stop();
        foreach(var video in UnityEngine.Object.FindObjectsByType<UnityEngine.Video.VideoPlayer>(FindObjectsInactive.Include))video.Stop();
    }
    static void Log(string message,string trace,LogType kind)
    {
        if(kind!=LogType.Error&&kind!=LogType.Exception)return;
        if(trace.Contains("UnityEditor.Search."))return;
        report.runtimeErrors.Add(SceneManager.GetActiveScene().name+": "+message+"\n"+trace);
    }
    static void Check(bool condition,string message){report.checks++;if(!condition)throw new Exception(message);}
    static void SetSize(Vector2Int size)
    {
        var assembly=typeof(Editor).Assembly;
        var sizeType=assembly.GetType("UnityEditor.GameViewSize");var enumType=assembly.GetType("UnityEditor.GameViewSizeType");
        var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var instance=singleton.GetProperty("instance",All).GetValue(null);
        var groupEnum=assembly.GetType("UnityEditor.GameViewSizeGroupType");
        var group=sizesType.GetMethod("GetGroup",All).Invoke(instance,new[]{Enum.Parse(groupEnum,"Standalone")});
        var item=Activator.CreateInstance(sizeType,All,null,new object[]{Enum.Parse(enumType,"FixedResolution"),size.x,size.y,"Paneles "+size.x+"x"+size.y},null);
        group.GetType().GetMethod("AddCustomSize",All).Invoke(group,new[]{item});
        int count=(int)group.GetType().GetMethod("GetTotalCount",All).Invoke(group,null);
        if(view==null)view=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        view.GetType().GetProperty("selectedSizeIndex",All).SetValue(view,count-1);view.Repaint();
    }
    static void Tick()
    {
        if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout");
            if(captureWidth>0){if(!captureRoutine.MoveNext())Finish(null);return;}
            if(sceneIndex==-1){sceneIndex=0;SetSize(Sizes[0]);SceneManager.LoadScene(scenes[0]);wait=4;return;}
            if(wait-->0)return;
            Check(Screen.width==Sizes[sizeIndex].x&&Screen.height==Sizes[sizeIndex].y,"Resolucion de GameView incorrecta: "+Screen.width+"x"+Screen.height+" frente a "+Sizes[sizeIndex]);
            var effects=UnityEngine.Object.FindObjectsByType<PanelAnchoPantalla>(FindObjectsInactive.Include).OrderBy(e=>ObjectPath(e.transform)).ToArray();
            foreach(var effect in effects)Inspect(effect);
            if(++sizeIndex<Sizes.Length){SetSize(Sizes[sizeIndex]);wait=3;return;}
            sizeIndex=0;if(++sceneIndex>=scenes.Length){Finish(null);return;}
            SetSize(Sizes[0]);SceneManager.LoadScene(scenes[sceneIndex]);wait=4;
        }
        catch(Exception error){Finish(error.ToString());}
    }
    static string ObjectPath(Transform t)=>t.parent==null?t.name:ObjectPath(t.parent)+"/"+t.name;
    static Camera CameraFor(Graphic image)
    {
        var canvas=image.canvas.rootCanvas;
        return canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera!=null?canvas.worldCamera:Camera.main;
    }
    static Vector2 ScreenPoint(Image image,UIVertex vertex,Camera camera)=>RectTransformUtility.WorldToScreenPoint(camera,image.rectTransform.TransformPoint(vertex.position));
    static void Inspect(PanelAnchoPantalla effect)
    {
        var entry=new Case{scene=SceneManager.GetActiveScene().name,panel=ObjectPath(effect.transform),width=Screen.width,height=Screen.height};
        report.cases.Add(entry);
        var activated=new List<GameObject>();
        for(Transform t=effect.transform;t!=null;t=t.parent)if(!t.gameObject.activeSelf){activated.Add(t.gameObject);t.gameObject.SetActive(true);}
        try
        {
            Canvas.ForceUpdateCanvases();
            var image=effect.GetComponent<Image>();var camera=CameraFor(image);
            var layouts=UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include).Select(r=>new Layout(r)).ToArray();
            using(var mesh=new VertexHelper())
            {
                Populate.Invoke(image,new object[]{mesh});
                int count=mesh.currentVertCount;entry.vertices=count;Check(count>0,"Imagen sin geometria");
                var original=new UIVertex[count];var points=new Vector2[count];
                entry.beforeLeft=float.PositiveInfinity;entry.beforeRight=float.NegativeInfinity;
                for(int i=0;i<count;i++)
                {
                    mesh.PopulateUIVertex(ref original[i],i);points[i]=ScreenPoint(image,original[i],camera);
                    entry.beforeLeft=Mathf.Min(entry.beforeLeft,points[i].x);entry.beforeRight=Mathf.Max(entry.beforeRight,points[i].x);
                }
                effect.ModifyMesh(mesh);Check(mesh.currentVertCount==count,"Cambio del numero de vertices");
                entry.afterLeft=float.PositiveInfinity;entry.afterRight=float.NegativeInfinity;
                for(int i=0;i<count;i++)
                {
                    UIVertex vertex=new UIVertex();mesh.PopulateUIVertex(ref vertex,i);var p=ScreenPoint(image,vertex,camera);
                    Check(Mathf.Abs(p.y-points[i].y)<0.1f,"Cambio de altura del cartel");
                    Check(vertex.uv0==original[i].uv0&&vertex.color.Equals(original[i].color),"Cambio de UV o transparencia");
                    entry.afterLeft=Mathf.Min(entry.afterLeft,p.x);entry.afterRight=Mathf.Max(entry.afterRight,p.x);
                }
                Check(entry.afterLeft<=0.75f&&entry.afterRight>=Screen.width-0.75f,"El cartel no cubre ambos lados");
                foreach(var layout in layouts)Check(layout.Same,"Cambio de RectTransform: "+layout.rect.name);
            }
            // Comprobar también la malla que recibe CanvasRenderer tras los modificadores de UI.
            {
                Late.Invoke(effect,null);image.SetVerticesDirty();Canvas.ForceUpdateCanvases();image.Rebuild(CanvasUpdate.PreRender);
                var rendered=image.canvasRenderer.GetMesh();
                Check(rendered!=null&&rendered.vertexCount>0,"CanvasRenderer sin malla");
                float left=float.PositiveInfinity,right=float.NegativeInfinity;
                foreach(var vertex in rendered.vertices){var p=RectTransformUtility.WorldToScreenPoint(camera,image.rectTransform.TransformPoint(vertex));left=Mathf.Min(left,p.x);right=Mathf.Max(right,p.x);}
                Check(left<=0.75f&&right>=Screen.width-0.75f,"El render real conserva un hueco lateral");
            }
            // Una animación de aparición o un cambio de padre debe invalidar la geometría sin tocar hijos.
            Vector3 scale=image.rectTransform.localScale;
            try
            {
                foreach(float factor in new[]{0.65f,1.12f})
                {
                    image.rectTransform.localScale=scale*factor;Late.Invoke(effect,null);
                    using(var mesh=new VertexHelper())
                    {
                        Populate.Invoke(image,new object[]{mesh});effect.ModifyMesh(mesh);
                        float left=float.PositiveInfinity,right=float.NegativeInfinity;
                        for(int i=0;i<mesh.currentVertCount;i++){UIVertex v=new UIVertex();mesh.PopulateUIVertex(ref v,i);var p=ScreenPoint(image,v,camera);left=Mathf.Min(left,p.x);right=Mathf.Max(right,p.x);}
                        Check(left<=0.75f&&right>=Screen.width-0.75f,"Hueco con escala animada");
                    }
                }
            }
            finally{image.rectTransform.localScale=scale;Late.Invoke(effect,null);}
        }
        catch(Exception error){entry.error=error.ToString();}
        finally{foreach(var go in activated)go.SetActive(false);}
    }
    static IEnumerator CaptureSequence()
    {
        SetSize(new Vector2Int(captureWidth,1080));
        foreach(string scene in scenes)
        {
            SceneManager.LoadScene(scene);
            for(int i=0;i<5;i++)yield return null;
            foreach(var effect in UnityEngine.Object.FindObjectsByType<PanelAnchoPantalla>(FindObjectsInactive.Include).OrderBy(e=>ObjectPath(e.transform)))
            {
                var activated=new List<GameObject>();
                for(Transform t=effect.transform;t!=null;t=t.parent)if(!t.gameObject.activeSelf){activated.Add(t.gameObject);t.gameObject.SetActive(true);}
                for(int i=0;i<3;i++)yield return null;
                foreach(var text in effect.GetComponentsInChildren<TMPro.TMP_Text>())text.ForceMeshUpdate(true,true);
                Canvas.ForceUpdateCanvases();
                var entry=new Case{scene=SceneManager.GetActiveScene().name,panel=ObjectPath(effect.transform),width=Screen.width,height=Screen.height};
                Check(Screen.width==captureWidth&&Screen.height==1080,"Captura con resolucion inesperada");
                foreach(var text in effect.GetComponentsInChildren<TMPro.TMP_Text>())
                {
                    Debug.Log("Texto de captura: "+text.name+" / "+text.text+" / activo="+text.isActiveAndEnabled+" / font="+(text.font!=null?text.font.name:"NULL")+" / caracteres="+text.textInfo.characterCount+" / rect="+text.rectTransform.rect+" / escala="+text.transform.lossyScale);
                    if(!string.IsNullOrEmpty(text.text))Check(text.textInfo.characterCount>0,"Cartel sin texto generado");
                    Debug.Log("Captura "+entry.scene+" / "+text.name+": "+text.text+" | vertices="+text.mesh.vertexCount);
                }
                Capture(effect,entry);report.cases.Add(entry);
                foreach(var go in activated)go.SetActive(false);
                yield return null;
            }
        }
    }
    static void Capture(PanelAnchoPantalla effect,Case entry)
    {
        Camera camera=Camera.main;if(camera==null)return;
        var overlays=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var previous=camera.targetTexture;var active=RenderTexture.active;
        var texture=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        try
        {
            camera.targetTexture=texture;
            foreach(var c in overlays){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1;}
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=texture;
            var pixels=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);pixels.Apply();
            var folder=Path.Combine(Folder,"Capturas");Directory.CreateDirectory(folder);
            string name=entry.scene.Replace(" ","_")+"_"+effect.name+"_"+Screen.width+".png";
            File.WriteAllBytes(Path.Combine(folder,name),pixels.EncodeToPNG());UnityEngine.Object.Destroy(pixels);
        }
        finally
        {
            foreach(var c in overlays){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}
            camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(texture);Canvas.ForceUpdateCanvases();
        }
    }
    static void Finish(string error)
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;SceneManager.sceneLoaded-=Freeze;
        report.fatal=error;SessionState.SetBool(Flag,false);
        File.WriteAllText(Path.Combine(Folder,captureWidth>0?"InformeCapturas"+captureWidth+".json":"InformeUnity.json"),JsonUtility.ToJson(report,true));
        bool ok=error==null&&report.runtimeErrors.Count==0&&report.cases.All(c=>string.IsNullOrEmpty(c.error));
        EditorApplication.Exit(ok?0:1);
    }
}
#endif
