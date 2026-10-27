using System;
using System.Collections.Generic;

namespace Santiago.Ensartado
{
    // Timing independent of UI: each note can be scored or missed exactly once.
    public sealed class EnsartadoRitmicoReglas
    {
        public sealed class Nota
        {
            public readonly int Id, Carril;
            public readonly double Instante;
            public Nota(int id, int carril, double instante)
            { Id = id; Carril = carril; Instante = instante; }
        }

        private readonly List<Nota> notas = new List<Nota>();
        private int siguienteId;
        public IReadOnlyList<Nota> Notas => notas;
        public int Aciertos { get; private set; }
        public int Perdidas { get; private set; }
        public double Ventana { get; }
        public int Meta { get; }
        public int LimitePerdidas { get; }
        public bool Ganada => Aciertos >= Meta;
        public bool Perdida => LimitePerdidas > 0 && Perdidas >= LimitePerdidas;
        public bool Terminada => Ganada || Perdida;
        public EnsartadoRitmicoReglas(double ventana, int meta = int.MaxValue, int limitePerdidas = 0)
        {
            if (ventana <= 0) throw new ArgumentOutOfRangeException(nameof(ventana));
            if (meta <= 0) throw new ArgumentOutOfRangeException(nameof(meta));
            if (limitePerdidas < 0) throw new ArgumentOutOfRangeException(nameof(limitePerdidas));
            Ventana = ventana;
            Meta = meta;
            LimitePerdidas = limitePerdidas;
        }
        public Nota Agregar(int carril, double instante)
        {
            if (carril < 0 || carril > 3) throw new ArgumentOutOfRangeException(nameof(carril));
            if (Terminada) return null;
            var nota = new Nota(siguienteId++, carril, instante);
            notas.Add(nota);
            return nota;
        }
        public Nota Oprimir(int carril, double ahora)
        {
            if (Terminada) return null;
            Nota elegida = null;
            double distancia = Ventana + 0.0000001;
            foreach (var nota in notas)
            {
                double error = Math.Abs(nota.Instante - ahora);
                if (nota.Carril == carril && error <= Ventana + 0.0000001 && error < distancia)
                { elegida = nota; distancia = error; }
            }
            if (elegida != null) { notas.Remove(elegida); Aciertos++; }
            return elegida;
        }
        public void Expirar(double ahora, Action<Nota> alPerder)
        {
            for (int i = 0; i < notas.Count && !Terminada;)
            {
                if (ahora <= notas[i].Instante + Ventana + 0.0000001) { i++; continue; }
                Nota nota = notas[i];
                notas.RemoveAt(i);
                Perdidas++;
                alPerder?.Invoke(nota);
            }
        }

        // 30 aciertos / 3 hileras: 0..10, 10..20 y 20..30.
        // Each row starts only after the preceding one is complete.
        public static float RellenoHilera(int aciertos, int meta, int hilera, int cantidad)
        {
            if (meta <= 0 || cantidad <= 0 || hilera < 0 || hilera >= cantidad)
                throw new ArgumentOutOfRangeException();
            int inicio = (int)Math.Ceiling((double)meta * hilera / cantidad);
            int fin = (int)Math.Ceiling((double)meta * (hilera + 1) / cantidad);
            if (fin == inicio) return aciertos >= fin ? 1 : 0;
            return Math.Max(0, Math.Min(1, (float)(aciertos - inicio) / (fin - inicio)));
        }
    }
}
