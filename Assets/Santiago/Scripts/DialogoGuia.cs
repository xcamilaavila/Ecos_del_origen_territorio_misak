using System;

namespace Santiago.Voces
{
    // Estado independiente de Unity: espera a la escritura Y a la voz antes de contar la pausa final.
    public sealed class DialogoGuia
    {
        private readonly int total;
        private readonly float segundosPorLetra, pausaFinal;
        private float letrasAcumuladas, espera;
        private bool contandoEspera;

        public int CaracteresVisibles { get; private set; }
        public bool Escribiendo => CaracteresVisibles < total;
        public bool VozPendiente { get; private set; }
        public bool Cancelado { get; private set; }
        public bool AvanceSolicitado { get; private set; }
        public bool PuedeContinuar => !Cancelado && (AvanceSolicitado || (contandoEspera && espera >= pausaFinal));

        public DialogoGuia(int caracteres, float ritmo, bool tieneAudio, float segundosDeEspera)
        {
            total = Math.Max(0, caracteres);
            segundosPorLetra = Math.Max(0f, ritmo);
            pausaFinal = Math.Max(0f, segundosDeEspera);
            VozPendiente = tieneAudio;
            if (segundosPorLetra == 0f) CaracteresVisibles = total;
        }

        public void Actualizar(float deltaTime, bool vozPendiente)
        {
            if (Cancelado) return;
            float dt = Math.Max(0f, deltaTime);
            VozPendiente = vozPendiente;
            if (Escribiendo)
            {
                letrasAcumuladas += dt / segundosPorLetra;
                CaracteresVisibles = (int)Math.Min(total, Math.Floor(letrasAcumuladas));
            }
            if (Escribiendo || VozPendiente) return;
            if (!contandoEspera) contandoEspera = true;
            else espera += dt;
        }

        // false: primer toque completa y corta; true: con el texto completo, avanza ya.
        public bool Saltar()
        {
            if (Cancelado) return false;
            bool completando = Escribiendo || VozPendiente;
            CaracteresVisibles = total;
            VozPendiente = false;
            contandoEspera = true;
            espera = 0f;
            if (!completando) AvanceSolicitado = true;
            return !completando;
        }

        public void Cancelar() => Cancelado = true;
    }
}
