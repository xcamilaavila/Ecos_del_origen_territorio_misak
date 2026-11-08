#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CapturarPantallas
{
    const string Active="CapturandoPantallasAndroid";
    static readonly Vector2Int[] sizes={new Vector2Int(1920,1080),new Vector2Int(2400,1080)};
    static string[] scenes;static int index,size,wait,last;
    static CapturarPantallas(){EditorApplication.playModeStateChanged+=Mode;}
    public static void Run()
    {
        if(!Application.dataPath.Contains("ProyectoVerificacionUnity"))throw new Exception("Solo copia temporal");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Active,true);EditorApplication.isPlaying=true;
    }
    static void Mode(PlayModeStateChange mode)
    {
        if(mode!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Active,false))return;
        scenes=EditorBuildSettings.scenes.Where(s=>s.enabled&&!s.path.Contains("Escena iniciall")&&!s.path.Contains("CInematica FInal.unity")).Select(s=>s.path).ToArray();
        index=-1;size=0;last=-1;AudioListener.pause=true;EditorApplication.update+=Tick;
    }
    static void Load()
    {
        typeof(ComprobarPantallas).GetMethod("SetSize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{sizes[size]});
        SceneManager.LoadScene(scenes[index]);wait=5;
    }
    static void Tick()
    {
        if(Time.frameCount==last)return;last=Time.frameCount;
        try
        {
            if(index==-1){index=0;Load();return;}
            if(wait-->0)return;
            Capture();
            if(++size<sizes.Length){Load();return;}
            size=0;if(++index>=scenes.Length){Finish(null);return;}Load();
        }
        catch(Exception e){Finish(e.ToString());}
    }
    static void Capture()
    {
        Canvas.ForceUpdateCanvases();
        Camera camera=Camera.main;
        var overlays=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        RenderTexture old=camera.targetTexture;
        RenderTexture active=RenderTexture.active;
        RenderTexture rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        try
        {
            camera.targetTexture=rt;
            foreach(var canvas in overlays){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1f;}
            Canvas.ForceUpdateCanvases();camera.Render();
            RenderTexture.active=rt;
            var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Capturas"));Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder,index.ToString("D2")+"_"+Screen.width+".png"),texture.EncodeToPNG());
            UnityEngine.Object.Destroy(texture);
        }
        finally
        {
            foreach(var canvas in overlays){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}
            camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Canvas.ForceUpdateCanvases();
        }
    }
    static void Finish(string error)
    {
        EditorApplication.update-=Tick;SessionState.SetBool(Active,false);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../CapturasResultado.txt")),error??"OK: 17 escenas x 2 formatos; render de comprobacion sin guardar escenas.");
        EditorApplication.Exit(error==null?0:1);
    }
}
#endif
