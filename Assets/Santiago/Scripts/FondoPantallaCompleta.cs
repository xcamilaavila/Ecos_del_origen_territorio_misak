using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Santiago.Pantalla
{
    /// <summary>
    /// Extiende solo el dibujo del fondo hasta los bordes de la pantalla.
    /// Conserva sus proporciones y los RectTransform de los objetos y sus hijos.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Graphic))]
    public sealed class FondoPantallaCompleta : BaseMeshEffect
    {
        private readonly Vector2[] esquinas = new Vector2[4];
        private int anchoAnterior, altoAnterior;

        private void LateUpdate()
        {
            if (anchoAnterior == Screen.width && altoAnterior == Screen.height) return;
            anchoAnterior = Screen.width;
            altoAnterior = Screen.height;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper malla)
        {
            if (!IsActive() || graphic == null || graphic.canvas == null ||
                Screen.width <= 0 || Screen.height <= 0) return;

            Vector4 uv;
            float aspecto;
            if (graphic is Image imagen)
            {
                Sprite sprite = imagen.overrideSprite;
                if (sprite == null || sprite.rect.height <= 0) return;
                uv = DataUtility.GetOuterUV(sprite);
                aspecto = sprite.rect.width / sprite.rect.height;
            }
            else if (graphic is RawImage video && video.texture != null)
            {
                Rect region = video.uvRect;
                uv = new Vector4(region.xMin, region.yMin, region.xMax, region.yMax);
                aspecto = video.texture.width * Mathf.Abs(region.width) /
                    Mathf.Max(1f, video.texture.height * Mathf.Abs(region.height));
            }
            else return;

            Canvas canvas = graphic.canvas.rootCanvas;
            Camera camara = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && camara == null) camara = Camera.main;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && camara == null) return;

            RectTransform rect = graphic.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, Vector2.zero, camara, out esquinas[0]) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, new Vector2(0, Screen.height), camara, out esquinas[1]) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, new Vector2(Screen.width, Screen.height), camara, out esquinas[2]) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, new Vector2(Screen.width, 0), camara, out esquinas[3])) return;

            // Recorte centrado de la ilustración: cubre sin deformar personajes ni UI.
            float aspectoPantalla = (float)Screen.width / Screen.height;
            if (aspectoPantalla > aspecto)
            {
                float margen = (uv.w - uv.y) * (1f - aspecto / aspectoPantalla) * .5f;
                uv.y += margen;
                uv.w -= margen;
            }
            else
            {
                float margen = (uv.z - uv.x) * (1f - aspectoPantalla / aspecto) * .5f;
                uv.x += margen;
                uv.z -= margen;
            }

            malla.Clear();
            Color32 color = graphic.color;
            malla.AddVert(esquinas[0], color, new Vector2(uv.x, uv.y));
            malla.AddVert(esquinas[1], color, new Vector2(uv.x, uv.w));
            malla.AddVert(esquinas[2], color, new Vector2(uv.z, uv.w));
            malla.AddVert(esquinas[3], color, new Vector2(uv.z, uv.y));
            malla.AddTriangle(0, 1, 2);
            malla.AddTriangle(2, 3, 0);
        }
    }
}
