using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FutebolDeBotao
{
    /// <summary>
    /// Tabelinha de moedas (fim de torneio/liga e Premiação da partida): painel da HUD com uma linha por valor, nome à
    /// esquerda e valor alinhado à direita, linhas zebradas, um traço antes do total e o saldo embaixo.
    /// </summary>
    public static class CoinTable
    {
        public const float Width = 600f;
        public const float RowHeight = 46f;
        private const float Padding = 14f;
        private const float SeparatorHeight = 12f;
        private const float Inset = 24f;
        public static readonly Color TotalColor = new(0.47f, 0.9f, 0.47f);
        public static readonly Color BalanceColor = new(1f, 0.85f, 0.25f);
        private static readonly Color DimColor = new(1f, 1f, 1f, 0.5f);
        private static readonly Color StripeColor = new(1f, 1f, 1f, 0.07f);
        private static readonly Color LineColor = new(1f, 1f, 1f, 0.35f);
        private static readonly Color PanelColor = new(0f, 0f, 0f, 0.55f);

        public struct Row
        {
            public string label, value;
            public Color labelColor, valueColor;
            public bool bold, separator;
        }

        public static Row Line(string label, string value) =>
            new() { label = label, value = value, labelColor = Color.white, valueColor = Color.white };

        public static Row Dim(string label, string value) =>
            new() { label = label, value = value, labelColor = DimColor, valueColor = DimColor };

        public static Row Strong(string label, string value, Color labelColor, Color valueColor) =>
            new() { label = label, value = value, labelColor = labelColor, valueColor = valueColor, bold = true };

        public static Row Separator() => new() { separator = true };

        /// <summary>Altura do painel com essas linhas.</summary>
        public static float HeightOf(IReadOnlyList<Row> rows)
        {
            float height = 2f * Padding;
            foreach (var row in rows) height += row.separator ? SeparatorHeight : RowHeight;
            return height;
        }

        /// <summary>Monta o painel com o topo em <paramref name="top"/> (a partir do centro do pai). Textos já traduzidos.</summary>
        public static RectTransform Build(Transform parent, float top, IReadOnlyList<Row> rows)
        {
            float height = HeightOf(rows);
            var panel = UiKit.CreateRect(parent, "Tabela de moedas", new Vector2(0f, top - height * 0.5f), new Vector2(Width, height));
            var background = panel.gameObject.AddComponent<Image>();
            background.raycastTarget = false;
            var sprite = ButtonArt.Find(ButtonSkin.HudPanelName);
            if (sprite != null)
            {
                background.sprite = sprite;
                background.type = Image.Type.Sliced;
            }
            else background.color = PanelColor;

            float y = height * 0.5f - Padding;
            float inner = Width - 2f * Padding;
            int stripe = 0;
            foreach (var row in rows)
            {
                if (row.separator)
                {
                    var line = UiKit.CreateRect(panel, "Traço", new Vector2(0f, y - SeparatorHeight * 0.5f), new Vector2(inner - 2f * Inset + 20f, 2f))
                        .gameObject.AddComponent<Image>();
                    line.color = LineColor;
                    line.raycastTarget = false;
                    y -= SeparatorHeight;
                    stripe = 0;
                    continue;
                }
                var rect = UiKit.CreateRect(panel, row.label, new Vector2(0f, y - RowHeight * 0.5f), new Vector2(inner, RowHeight));
                if (stripe++ % 2 == 1)
                {
                    var band = rect.gameObject.AddComponent<Image>();
                    band.color = StripeColor;
                    band.raycastTarget = false;
                }
                var style = row.bold ? FontStyle.Bold : FontStyle.Normal;
                var label = UiKit.CreateText(rect, "Nome", row.label, 28, style, row.labelColor, Vector2.zero, Vector2.zero);
                label.alignment = TextAnchor.MiddleLeft;
                Fill(label.rectTransform, new Vector2(0f, 0f), new Vector2(0.72f, 1f));
                var value = UiKit.CreateText(rect, "Valor", row.value, 28, FontStyle.Bold, row.valueColor, Vector2.zero, Vector2.zero);
                value.alignment = TextAnchor.MiddleRight;
                Fill(value.rectTransform, new Vector2(0.6f, 0f), Vector2.one);
                y -= RowHeight;
            }
            return panel;
        }

        private static void Fill(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = new Vector2(Inset - Padding + 10f, 0f);
            rect.offsetMax = new Vector2(-(Inset - Padding + 10f), 0f);
        }

        /// <summary>"+12" (ou "0").</summary>
        public static string Plus(int coins) => coins > 0 ? $"+{coins}" : "0";
    }
}
