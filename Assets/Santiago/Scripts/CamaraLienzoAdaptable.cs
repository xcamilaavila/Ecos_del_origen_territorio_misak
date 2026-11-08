using UnityEngine;

namespace Santiago.Pantalla
{
    // El esquilado mezcla UI World Space y SpriteRenderer. Conserva ambos alineados
    // y amplía el encuadre solo cuando la pantalla es más estrecha que el diseño.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CamaraLienzoAdaptable : MonoBehaviour
    {
        [SerializeField] private float alturaOrtograficaReferencia = 5f;
        [SerializeField] private Vector2 resolucionReferencia = new Vector2(1920, 1080);
        private Camera camara;

        private void Awake()
        {
            camara = GetComponent<Camera>();
            Ajustar();
        }

        private void LateUpdate() => Ajustar();

        private void Ajustar()
        {
            if (camara == null || !camara.orthographic || camara.aspect <= 0 || resolucionReferencia.y <= 0) return;
            float aspectoReferencia = resolucionReferencia.x / resolucionReferencia.y;
            camara.orthographicSize = alturaOrtograficaReferencia * Mathf.Max(1f, aspectoReferencia / camara.aspect);
        }
    }
}
