using UnityEngine;

namespace EcosDelOrigen.Santiago.Hilado
{
    // Amplifica solo el AudioSource de este objeto, sin modificar el archivo original.
    [RequireComponent(typeof(AudioSource))]
    public class HiladoGananciaAudio : MonoBehaviour
    {
        [SerializeField, Range(1f, 4f)]
        [Tooltip("1 = volumen original; 2 = doble amplitud antes del limitador suave.")]
        private float ganancia = 1f;

        public float Ganancia
        {
            get => ganancia;
            set => ganancia = Mathf.Max(1f, value);
        }

        private void OnAudioFilterRead(float[] datos, int canales)
        {
            float ganancia = Ganancia;
            for (int i = 0; i < datos.Length; i++) datos[i] = Amplificar(datos[i], ganancia);
        }

        internal static float Amplificar(float muestra, float ganancia)
        {
            float valor = muestra * ganancia;
            // Redondear los picos suavemente en lugar de recortarlos de golpe.
            if (valor > 0.9f)
            {
                float exceso = valor - 0.9f;
                return 0.9f + 0.08f * exceso / (0.08f + exceso);
            }
            if (valor < -0.9f)
            {
                float exceso = -valor - 0.9f;
                return -(0.9f + 0.08f * exceso / (0.08f + exceso));
            }
            return valor;
        }
    }
}
