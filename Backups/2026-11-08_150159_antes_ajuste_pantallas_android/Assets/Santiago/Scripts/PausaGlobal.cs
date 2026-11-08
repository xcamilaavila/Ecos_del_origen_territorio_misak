using System;
using System.Collections;
using UnityEngine;

namespace Santiago.Pausa
{
    // Reloj compartido: las esperas y los plazos sin escala conservan el tiempo restante.
    public static class PausaGlobal
    {
        private static object propietario;
        private static float inicioPausa, segundosPausados;
        private static int frameReanudado = -1;

        public static bool Detenida => propietario != null;
        // No deja que el clic de Reanudar alcance también el diálogo o el minijuego.
        public static bool Suspendido => Detenida || Time.frameCount == frameReanudado;
        public static float Tiempo => (Detenida ? inicioPausa : Time.unscaledTime) - segundosPausados;
        public static float DeltaTime => Suspendido ? 0f : Time.unscaledDeltaTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reiniciar()
        {
            propietario = null;
            inicioPausa = segundosPausados = 0f;
            frameReanudado = -1;
        }

        public static bool Pausar(object solicitante)
        {
            if (solicitante == null || Detenida) return false;
            propietario = solicitante;
            inicioPausa = Time.unscaledTime;
            return true;
        }

        public static void Reanudar(object solicitante)
        {
            if (!ReferenceEquals(propietario, solicitante) || !Detenida) return;
            segundosPausados += Time.unscaledTime - inicioPausa;
            propietario = null;
            frameReanudado = Time.frameCount;
        }

        // Unity continúa las corrutinas aunque timeScale sea cero. Se intercepta cada
        // espera para detener también yield null, WaitUntil y WaitForSecondsRealtime.
        public static IEnumerator Esperar(object espera)
        {
            if (espera is WaitForSecondsRealtime segundos)
            {
                float restante = segundos.waitTime;
                do
                {
                    yield return null;
                    while (Suspendido) yield return null;
                    restante -= DeltaTime;
                } while (restante > 0f);
            }
            else if (espera is CustomYieldInstruction condicion)
            {
                while (true)
                {
                    while (Suspendido) yield return null;
                    if (!condicion.keepWaiting) break;
                    yield return null;
                }
            }
            else if (espera is IEnumerator rutina)
            {
                try
                {
                    while (true)
                    {
                        while (Suspendido) yield return null;
                        if (!rutina.MoveNext()) break;
                        yield return Esperar(rutina.Current);
                    }
                }
                finally { (rutina as IDisposable)?.Dispose(); }
            }
            else
            {
                yield return espera;
            }
            while (Suspendido) yield return null;
        }
    }
}
