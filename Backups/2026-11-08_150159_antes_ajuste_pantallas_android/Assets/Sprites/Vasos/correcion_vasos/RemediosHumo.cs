using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcosDelOrigen.Remedios
{
    // Humo animado para un vaso de la UI.
    // Se pone en el MISMO objeto del vaso (el que tiene la Image).
    // Crea solo varias "volutas" de humo que suben, se mecen de lado a lado,
    // crecen y se desvanecen, una detras de otra, para que el humo nunca pare.
    // Si el vaso se esta desvaneciendo (por ejemplo durante el batido),
    // el humo se desvanece con el.
    [RequireComponent(typeof(RectTransform))]
    public class RemediosHumo : MonoBehaviour
    {
        [Header("Imagen del humo")]
        [Tooltip("Arrastra aqui la imagen 'Humo'.")]
        [SerializeField] private Sprite spriteHumo;

        [Header("Cantidad y ritmo")]
        [Tooltip("Cuantas volutas de humo hay al mismo tiempo.")]
        [SerializeField, Range(1, 5)] private int cantidad = 3;
        [Tooltip("Segundos que tarda cada voluta en subir y desaparecer.")]
        [SerializeField, Min(0.5f)] private float duracion = 2.6f;

        [Header("Donde nace el humo (0 = abajo del vaso, 1 = arriba)")]
        [SerializeField, Range(0f, 1.2f)] private float alturaInicio = 0.62f;
        [Tooltip("0 = borde izquierdo del vaso, 0.5 = centro, 1 = borde derecho.")]
        [SerializeField, Range(0f, 1f)] private float centroX = 0.5f;

        [Header("Movimiento (en proporcion al tamaño del vaso)")]
        [Tooltip("Cuanto sube cada voluta.")]
        [SerializeField, Range(0f, 1f)] private float subida = 0.35f;
        [Tooltip("Cuanto se mece de lado a lado.")]
        [SerializeField, Range(0f, 0.3f)] private float vaiven = 0.06f;
        [Tooltip("Tamaño de cada voluta (ancho, en proporcion al ancho del vaso).")]
        [SerializeField, Range(0.05f, 1f)] private float tamano = 0.3f;

        [Header("Transparencia")]
        [SerializeField, Range(0f, 1f)] private float opacidadMaxima = 0.85f;

        private readonly List<RectTransform> volutas = new List<RectTransform>();
        private readonly List<Image> imagenes = new List<Image>();
        private RectTransform rect;
        private Image imagenVaso;
        private Image aguaDeColor; // la capa "AguaPreparada" que crea el batido dentro del vaso

        private void Awake()
        {
            rect = (RectTransform)transform;
            imagenVaso = GetComponent<Image>();
            if (spriteHumo == null)
            {
                Debug.LogWarning("Remedios humo: asigna la imagen 'Humo' en Sprite Humo.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < cantidad; i++)
            {
                var go = new GameObject("Humo_" + (i + 1),
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(transform, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);

                var img = go.GetComponent<Image>();
                img.sprite = spriteHumo;
                img.preserveAspect = true;
                img.raycastTarget = false; // no estorba al arrastrar plantas o el jarron
                img.color = new Color(1f, 1f, 1f, 0f);

                volutas.Add(rt);
                imagenes.Add(img);
            }
        }

        private void Update()
        {
            if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
            Vector2 tam = rect.rect.size;
            float ancho = tam.x * tamano;
            float alto = ancho * spriteHumo.rect.height / spriteHumo.rect.width;

            // El humo sigue la transparencia del vaso (si el vaso se desvanece, el humo tambien).
            // Si dentro del vaso aparece el agua de color (batido), el humo sigue a la que mas se vea.
            float alfaVaso = imagenVaso != null ? imagenVaso.color.a : 1f;
            if (aguaDeColor == null)
            {
                Transform t = transform.Find("AguaPreparada");
                if (t != null) aguaDeColor = t.GetComponent<Image>();
            }
            if (aguaDeColor != null && aguaDeColor.gameObject.activeInHierarchy)
                alfaVaso = Mathf.Max(alfaVaso, aguaDeColor.color.a);

            for (int i = 0; i < volutas.Count; i++)
            {
                // Cada voluta va desfasada para que el humo salga seguido.
                float t = Mathf.Repeat(global::Santiago.Pausa.PausaGlobal.Tiempo / duracion + (float)i / volutas.Count, 1f);

                float x = (centroX - 0.5f) * tam.x
                          + Mathf.Sin((t * 2f + i * 0.37f) * Mathf.PI) * vaiven * tam.x;
                float y = (alturaInicio - 0.5f) * tam.y + t * subida * tam.y;

                RectTransform rt = volutas[i];
                rt.sizeDelta = new Vector2(ancho, alto);
                rt.anchoredPosition = new Vector2(x, y);
                rt.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.3f, t);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin((t + i) * Mathf.PI) * 8f);

                // Aparece suave, se mantiene y se desvanece al subir.
                float aparecer = Mathf.SmoothStep(0f, 1f, t / 0.25f);
                float desaparecer = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f);
                imagenes[i].color = new Color(1f, 1f, 1f,
                    opacidadMaxima * aparecer * desaparecer * alfaVaso);
            }
        }

        private void OnDisable()
        {
            foreach (Image img in imagenes)
                if (img != null) img.color = new Color(1f, 1f, 1f, 0f);
        }
    }
}