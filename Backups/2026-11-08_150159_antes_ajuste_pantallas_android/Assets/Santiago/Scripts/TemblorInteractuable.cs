using System;
using UnityEngine;

namespace EcosDelOrigen.Santiago.Hilado
{
    [RequireComponent(typeof(RectTransform))]
    public class TemblorInteractuable : MonoBehaviour
    {
        [Header("Indicacion de objeto arrastrable")]
        [SerializeField, Min(0f)] private float amplitudPosicion = 2f;
        [SerializeField, Range(0f, 15f)] private float amplitudRotacion = 6f;
        [SerializeField, Min(0.1f)] private float frecuencia = 7f;

        private RectTransform rect;
        private Func<bool> puedeTemblar;
        private Vector3 posicionBase;
        private Quaternion rotacionBase;
        private float inicio;
        private bool temblando;
        private bool conFoco = true;
        private bool enPausa;

        public void Inicializar(Func<bool> condicion)
        {
            Detener();
            rect = GetComponent<RectTransform>();
            puedeTemblar = condicion;
        }

        private void LateUpdate()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            if (rect == null || !conFoco || enPausa || puedeTemblar == null || !puedeTemblar())
            {
                Detener();
                return;
            }
            if (!temblando)
            {
                // Tomar la posicion actual; no imponer coordenadas sobre los ajustes de la escena.
                posicionBase = rect.localPosition;
                rotacionBase = rect.localRotation;
                inicio = global::Santiago.Pausa.PausaGlobal.Tiempo;
                temblando = true;
            }
            float fase = (global::Santiago.Pausa.PausaGlobal.Tiempo - inicio) * Mathf.PI * 2f * frecuencia;
            rect.localPosition = posicionBase + new Vector3(
                Mathf.Sin(fase) * amplitudPosicion,
                Mathf.Sin(fase * 1.37f) * amplitudPosicion * 0.4f, 0f);
            rect.localRotation = rotacionBase * Quaternion.Euler(0f, 0f,
                Mathf.Sin(fase * 0.83f) * amplitudRotacion);
        }

        public void Detener()
        {
            if (!temblando || rect == null) return;
            rect.localPosition = posicionBase;
            rect.localRotation = rotacionBase;
            temblando = false;
        }

        private void OnDisable() => Detener();
        private void OnApplicationFocus(bool foco)
        {
            conFoco = foco;
            if (!foco) Detener();
        }
        private void OnApplicationPause(bool pausa)
        {
            enPausa = pausa;
            if (pausa) Detener();
        }
    }
}
