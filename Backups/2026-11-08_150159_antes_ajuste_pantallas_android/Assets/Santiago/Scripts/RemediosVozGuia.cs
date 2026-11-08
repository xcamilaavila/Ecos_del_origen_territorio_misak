using System;
using System.Collections;
using TMPro;
using UnityEngine;
using Santiago.Pausa;

namespace Santiago.Voces
{
    // Un único canal de voz por escena. No utiliza las fuentes de música ni de efectos.
    [DefaultExecutionOrder(-90)]
    public sealed class RemediosVozGuia : MonoBehaviour
    {
        [Serializable]
        public sealed class Grabacion
        {
            public int numero;
            public string momento;
            [TextArea(2, 6)] public string textoReferencia;
            public AudioClip audio;
        }

        [SerializeField] private AudioSource fuenteVoz;
        [SerializeField] private Grabacion[] grabaciones = new Grabacion[0];
        [SerializeField, Min(0f)] private float pausaTrasDialogo = 2f;
        private DialogoGuia actual;
        private TMP_Text textoActual;
        private bool preparandoAudio, audioIniciado;
        private float esperaCarga;
        private int ultimoFrameSaltar = -1;
        private int frameInicio;
        private bool suspensionLocal;

        public bool VozEnCurso => actual != null && !actual.Cancelado && actual.VozPendiente;
        public bool TieneGrabacion(int numero) => Buscar(numero) != null;

        // El ensartado también suspende su experiencia al perder el foco en Android/PC.
        // Los otros niveles no necesitan llamar a esta API: conservan su pausa global.
        public void EstablecerSuspension(bool suspender)
        {
            if (suspensionLocal == suspender) return;
            suspensionLocal = suspender;
            if (fuenteVoz == null) return;
            if (suspender) fuenteVoz.Pause();
            else fuenteVoz.UnPause();
        }

        private void Awake()
        {
            if (fuenteVoz == null) fuenteVoz = GetComponent<AudioSource>();
            if (fuenteVoz == null) fuenteVoz = gameObject.AddComponent<AudioSource>();
            fuenteVoz.playOnAwake = false;
            fuenteVoz.loop = false;
            fuenteVoz.ignoreListenerPause = false;
            fuenteVoz.spatialBlend = 0f;
            fuenteVoz.Stop();
        }

        public DialogoGuia Mostrar(TMP_Text texto, string contenido, int numero, float ritmo = 0.03f)
        {
            Detener(actual);
            textoActual = texto;
            texto.text = contenido;
            texto.maxVisibleCharacters = 0;
            texto.ForceMeshUpdate(true);
            int cantidad = texto.textInfo.characterCount;
            if (cantidad == 0 && !string.IsNullOrEmpty(contenido)) cantidad = contenido.Length;
            AudioClip clip = Buscar(numero);
            actual = new DialogoGuia(cantidad, ritmo, clip != null, pausaTrasDialogo);
            frameInicio = Time.frameCount;
            texto.maxVisibleCharacters = actual.CaracteresVisibles;
            fuenteVoz.clip = clip;
            preparandoAudio = clip != null;
            audioIniciado = false;
            esperaCarga = 0f;
            if (clip != null)
            {
                clip.LoadAudioData();
                IntentarReproducir();
            }
            else Debug.LogWarning($"Voz del guía: falta la grabación {numero:00}. El texto continúa sin voz.", this);
            return actual;
        }

        private AudioClip Buscar(int numero)
        {
            foreach (Grabacion grabacion in grabaciones)
                if (grabacion != null && grabacion.numero == numero) return grabacion.audio;
            return null;
        }

        private void IntentarReproducir()
        {
            if (suspensionLocal || !preparandoAudio || fuenteVoz.clip == null) return;
            if (fuenteVoz.clip.loadState == AudioDataLoadState.Loaded)
            {
                preparandoAudio = false;
                audioIniciado = true;
                fuenteVoz.Play();
            }
            else if (fuenteVoz.clip.loadState == AudioDataLoadState.Failed || esperaCarga >= 10f)
            {
                Debug.LogWarning("Voz del guía: no se pudo cargar " + fuenteVoz.clip.name + ". El texto continúa.", this);
                preparandoAudio = false;
            }
        }

        private void Update()
        {
            if (suspensionLocal || PausaGlobal.Suspendido || AudioListener.pause || actual == null || actual.Cancelado || Time.frameCount == frameInicio) return;
            // La carga inicial y el regreso de Android no deben revelar de golpe todo el diálogo.
            float dt = Mathf.Min(0.1f, PausaGlobal.DeltaTime);
            if (preparandoAudio)
            {
                esperaCarga += dt;
                IntentarReproducir();
            }
            actual.Actualizar(dt, preparandoAudio || (audioIniciado && fuenteVoz.isPlaying));
            if (textoActual != null) textoActual.maxVisibleCharacters = actual.Escribiendo
                ? actual.CaracteresVisibles : int.MaxValue;
        }

        public bool EsActual(DialogoGuia dialogo) => dialogo != null && ReferenceEquals(actual, dialogo) && !dialogo.Cancelado;

        public bool IntentarSaltar(DialogoGuia dialogo, out bool avanzar)
        {
            avanzar = false;
            if (suspensionLocal || PausaGlobal.Suspendido || !EsActual(dialogo) || ultimoFrameSaltar == Time.frameCount) return false;
            // El botón es compartido por varios controladores: un clic no debe saltar dos momentos.
            ultimoFrameSaltar = Time.frameCount;
            fuenteVoz.Stop();
            preparandoAudio = audioIniciado = false;
            avanzar = dialogo.Saltar();
            textoActual.maxVisibleCharacters = int.MaxValue;
            return true;
        }

        public IEnumerator Esperar(DialogoGuia dialogo)
        {
            while (dialogo != null && !dialogo.Cancelado && !dialogo.PuedeContinuar)
                yield return PausaGlobal.Esperar(null);
        }

        public void Detener(DialogoGuia dialogo)
        {
            if (!EsActual(dialogo)) return;
            dialogo.Cancelar();
            fuenteVoz.Stop();
            preparandoAudio = audioIniciado = false;
            actual = null;
        }

        private void OnDisable() => Detener(actual);
    }
}
