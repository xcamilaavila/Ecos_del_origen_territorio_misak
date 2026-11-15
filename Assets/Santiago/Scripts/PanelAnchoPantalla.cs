using UnityEngine;
using UnityEngine.UI;

namespace Santiago.Pantalla
{
    /// <summary>
    /// Extiende horizontalmente solo la malla de una imagen de fondo.
    /// Conserva su altura, UV, colores y todos los RectTransform, incluidos los hijos.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    [AddComponentMenu("UI/Ecos del origen/Panel ancho de pantalla")]
    public sealed class PanelAnchoPantalla : BaseMeshEffect
    {
        private int anchoAnterior, altoAnterior;
        private Matrix4x4 transformacionAnterior, vistaAnterior, proyeccionAnterior;

        private Camera CamaraDelLienzo()
        {
            Canvas canvas = graphic != null ? graphic.canvas : null;
            if (canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
            return canvas.rootCanvas.worldCamera != null ? canvas.rootCanvas.worldCamera : Camera.main;
        }

        private void LateUpdate()
        {
            if (graphic == null) return;
            Camera camara = CamaraDelLienzo();
            Matrix4x4 transformacion = graphic.rectTransform.localToWorldMatrix;
            Matrix4x4 vista = camara != null ? camara.worldToCameraMatrix : Matrix4x4.identity;
            Matrix4x4 proyeccion = camara != null ? camara.projectionMatrix : Matrix4x4.identity;
            if (anchoAnterior == Screen.width && altoAnterior == Screen.height &&
                transformacionAnterior.Equals(transformacion) && vistaAnterior.Equals(vista) &&
                proyeccionAnterior.Equals(proyeccion)) return;

            anchoAnterior = Screen.width;
            altoAnterior = Screen.height;
            transformacionAnterior = transformacion;
            vistaAnterior = vista;
            proyeccionAnterior = proyeccion;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper malla)
        {
            if (!IsActive() || !(graphic is Image) || graphic.canvas == null ||
                malla.currentVertCount == 0 || Screen.width <= 0 || Screen.height <= 0) return;

            Camera camara = CamaraDelLienzo();
            if (graphic.canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay && camara == null) return;

            RectTransform rect = graphic.rectTransform;
            float izquierda = float.PositiveInfinity, derecha = float.NegativeInfinity;
            UIVertex vertice = new UIVertex();
            for (int i = 0; i < malla.currentVertCount; i++)
            {
                malla.PopulateUIVertex(ref vertice, i);
                Vector2 pantalla = RectTransformUtility.WorldToScreenPoint(camara, rect.TransformPoint(vertice.position));
                izquierda = Mathf.Min(izquierda, pantalla.x);
                derecha = Mathf.Max(derecha, pantalla.x);
            }

            float ancho = derecha - izquierda;
            // Una animación puede comenzar con escala cero. Se espera a que tenga geometría visible.
            if (float.IsInfinity(ancho) || float.IsNaN(ancho) || ancho < 0.001f) return;
            // Los sprites tienen unos píxeles transparentes en los extremos.
            // Un pequeño desborde evita que ese margen deje una línea lateral visible.
            float margen = Screen.width * 0.01f;
            float destinoIzquierdo = Mathf.Min(-margen, izquierda);
            float destinoDerecho = Mathf.Max(Screen.width + margen, derecha);
            if (Mathf.Approximately(izquierda, destinoIzquierdo) && Mathf.Approximately(derecha, destinoDerecho)) return;

            for (int i = 0; i < malla.currentVertCount; i++)
            {
                malla.PopulateUIVertex(ref vertice, i);
                Vector2 pantalla = RectTransformUtility.WorldToScreenPoint(camara, rect.TransformPoint(vertice.position));
                float proporcion = (pantalla.x - izquierda) / ancho;
                pantalla.x = Mathf.LerpUnclamped(destinoIzquierdo, destinoDerecho, proporcion);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, pantalla, camara, out Vector2 local)) continue;
                vertice.position = new Vector3(local.x, local.y, vertice.position.z);
                malla.SetUIVertex(vertice, i);
            }
        }
    }
}
