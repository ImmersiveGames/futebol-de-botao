using UnityEngine;

namespace FutebolDeBotao
{
    /// <summary>
    /// Escala o filho <see cref="Target"/> (sem mudar o tamanho dele) para caber neste retângulo, mantendo a proporção.
    /// Acompanha quando o retângulo muda de tamanho (telas mais altas, banner).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ScaleToFit : MonoBehaviour
    {
        public RectTransform Target { get; set; }

        /// <summary>Parte da área usada (o resto fica de folga em volta).</summary>
        public float Fill { get; set; } = 0.92f;

        public float MaxScale { get; set; } = 3f;

        private void OnEnable() => Fit();

        private void OnRectTransformDimensionsChange() => Fit();

        public void Fit()
        {
            if (Target == null) return;
            var area = ((RectTransform)transform).rect.size;
            var size = Target.rect.size;
            if (area.x <= 0f || area.y <= 0f || size.x <= 0f || size.y <= 0f) return;
            float scale = Mathf.Min(MaxScale, Fill * Mathf.Min(area.x / size.x, area.y / size.y));
            Target.anchorMin = Target.anchorMax = new Vector2(0.5f, 0.5f);
            Target.anchoredPosition = Vector2.zero;
            Target.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
