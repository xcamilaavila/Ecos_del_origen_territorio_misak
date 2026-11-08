#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using Santiago.Audio;
using Santiago.Ensartado;

[InitializeOnLoad]
public static class RegresionVolumenVideo
{
    const string Active = "RegresionVolumenVideoActiva";
    static int stage, checks;
    static double started;
    static readonly string[] scenes = { "Escena iniciall", "CInematica FInal" };
    static readonly List<string> observations = new List<string>();
    [Serializable] public class Report { public int checks; public string[] observations; public string error; }
    static RegresionVolumenVideo() { EditorApplication.playModeStateChanged += OnMode; }
    public static void Run()
    {
        if (!Application.dataPath.Contains("ProyectoVerificacionUnity")) throw new Exception("Solo copia temporal");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        PlayerPrefs.SetFloat("EcosDelOrigen_VolumenGeneral", .8f); PlayerPrefs.Save();
        SessionState.SetBool(Active, true);
        EditorApplication.isPlaying = true;
    }
    static void OnMode(PlayModeStateChange mode)
    {
        if (mode != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Active, false)) return;
        stage = -1; checks = 0; observations.Clear();
        EditorApplication.update += Advance;
    }
    static Dictionary<VideoPlayer, float[]> Cache => (Dictionary<VideoPlayer, float[]>)typeof(VolumenExperiencia).GetField("videos", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
    static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    static void Equal(float actual, float expected, string message) => Check(Mathf.Abs(actual - expected) < .0001f, message + ": " + actual + " != " + expected);
    static void Advance()
    {
        try
        {
            if (stage == -1) { Load(0); return; }
            var video = UnityEngine.Object.FindAnyObjectByType<VideoPlayer>();
            Check(video != null, "Video present: " + scenes[stage]);
            if (!video.isPrepared)
            {
                Check(Cache[video].Length == 0, "Unprepared volume not captured");
                if (EditorApplication.timeSinceStartup - started > 35) throw new Exception("Video preparation timed out: " + scenes[stage]);
                return;
            }
            float baseline = Cache[video][0];
            Check(baseline > 0, "Prepared track has nonzero baseline");
            Equal(video.GetDirectAudioVolume(0), baseline * VolumenExperiencia.Valor, "Prepared video uses retained master");
            observations.Add(scenes[stage] + ": prepared base=" + baseline + ", master=" + VolumenExperiencia.Valor + ", native=" + video.GetDirectAudioVolume(0));
            var pause = UnityEngine.Object.FindAnyObjectByType<PausaEnsartadoController>();
            Check(pause != null, "Existing pause controller present");
            pause.Pausar();
            Check(pause.EnPausa && !video.isPlaying, "Pause stops video");
            double position = video.time;
            foreach (float value in new[] { .6f, 0f, 1f, .25f, .8f })
            {
                VolumenExperiencia.Establecer(value);
                Equal(video.GetDirectAudioVolume(0), baseline * value, "Paused slider controls video");
                Check(!video.isPlaying && video.time == position, "Slider does not restart paused video");
            }
            pause.Reanudar(); Check(!pause.EnPausa, "Resume releases pause");
            observations.Add(scenes[stage] + ": slider .6/0/1/.25/.8 passed during actual pause; resumed");
            if (stage == 0) { Load(1); return; }
            Finish(null);
        }
        catch (Exception e) { Finish(e.ToString()); }
    }
    static void Load(int index)
    {
        stage = index;
        SceneManager.LoadScene(scenes[index]);
        started = EditorApplication.timeSinceStartup;
    }
    static void Finish(string error)
    {
        EditorApplication.update -= Advance;
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../RegresionVolumenVideo.json"));
        File.WriteAllText(path, JsonUtility.ToJson(new Report { checks = checks, observations = observations.ToArray(), error = error }, true));
        SessionState.SetBool(Active, false);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
#endif
