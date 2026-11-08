using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace Santiago.Audio
{
    // Multiplica la salida general; conserva el balance y las ganancias de cada fuente.
    public static class VolumenExperiencia
    {
        private const string Clave = "EcosDelOrigen_VolumenGeneral";
        private static bool iniciado, pendienteGuardar;
        private static float valor = 1f;
        private static readonly Dictionary<VideoPlayer, float[]> videos = new Dictionary<VideoPlayer, float[]>();

        public static float Valor { get { Inicializar(); return valor; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reiniciar()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            foreach (VideoPlayer video in videos.Keys)
                if (video != null) video.prepareCompleted -= AlPrepararVideo;
            videos.Clear();
            iniciado = pendienteGuardar = false;
            valor = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Inicializar()
        {
            if (iniciado) return;
            iniciado = true;
            valor = Normalizar(PlayerPrefs.GetFloat(Clave, 1f));
            AudioListener.volume = valor;
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneLoaded += AlCargarEscena;
            RegistrarVideos();
        }

        public static void Establecer(float volumen)
        {
            Inicializar();
            float nuevo = Normalizar(volumen);
            if (valor != nuevo)
            {
                valor = nuevo;
                PlayerPrefs.SetFloat(Clave, valor);
                pendienteGuardar = true;
            }
            AudioListener.volume = valor;
            foreach (VideoPlayer video in new List<VideoPlayer>(videos.Keys)) AplicarVideo(video);
        }

        public static void Guardar()
        {
            if (!pendienteGuardar) return;
            PlayerPrefs.Save();
            pendienteGuardar = false;
        }

        private static float Normalizar(float volumen)
        {
            return float.IsNaN(volumen) || float.IsInfinity(volumen) ? 1f : Mathf.Clamp01(volumen);
        }

        private static void AlCargarEscena(Scene escena, LoadSceneMode modo) => RegistrarVideos();

        private static void RegistrarVideos()
        {
            foreach (VideoPlayer anterior in new List<VideoPlayer>(videos.Keys))
                if (anterior == null) videos.Remove(anterior);
            foreach (VideoPlayer video in Object.FindObjectsByType<VideoPlayer>(FindObjectsInactive.Include))
            {
                if (video.audioOutputMode != VideoAudioOutputMode.Direct) continue;
                if (!videos.ContainsKey(video)) videos.Add(video, new float[0]);
                video.prepareCompleted -= AlPrepararVideo;
                video.prepareCompleted += AlPrepararVideo;
                AplicarVideo(video);
            }
        }

        private static void AlPrepararVideo(VideoPlayer video) => AplicarVideo(video);

        private static void AplicarVideo(VideoPlayer video)
        {
            // Las cinemáticas actuales usan salida Direct, que no pasa por AudioListener.
            // Antes de prepareCompleted, Unity puede devolver cero aunque la pista tenga volumen.
            // Esperamos a la preparación para guardar su nivel real y aplicar el volumen actual.
            if (video == null || video.audioOutputMode != VideoAudioOutputMode.Direct || !video.isPrepared || !video.canSetDirectAudioVolume) return;
            if (!videos.TryGetValue(video, out float[] originales)) return;
            int cantidad = video.controlledAudioTrackCount;
            if (originales.Length < cantidad)
            {
                float[] ampliados = new float[cantidad];
                System.Array.Copy(originales, ampliados, originales.Length);
                for (ushort i = (ushort)originales.Length; i < cantidad; i++) ampliados[i] = video.GetDirectAudioVolume(i);
                originales = ampliados;
                videos[video] = originales;
            }
            for (ushort i = 0; i < cantidad; i++) video.SetDirectAudioVolume(i, originales[i] * valor);
        }
    }
}
