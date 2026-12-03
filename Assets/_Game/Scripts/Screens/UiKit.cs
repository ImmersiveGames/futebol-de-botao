using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FutebolDeBotao
{
    /// <summary>
    /// Fábrica das peças de interface montadas por código (telas e HUD): retângulo, texto, botão, botão escondido e
    /// imagem, com a fonte do jogo (<see cref="GameFont"/>), o encolher do texto (<see cref="TextFit"/>), a tradução
    /// (<see cref="LocalizedText"/>) e a arte dos botões (<see cref="ButtonSkin"/>). Mudou o estilo? Muda aqui e vale
    /// para todas as telas. O "Criar telas" (editor) tem a sua própria, porque grava os objetos na cena.
    /// </summary>
    internal static class UiKit
    {
        /// <summary>Sombra preta dos textos.</summary>
        public static readonly Color ShadowColor = new(0f, 0f, 0f, 0.6f);
        /// <summary>Tamanho da fonte dos botões.</summary>
        public const int ButtonFontSize = 30;

        /// <summary>Retângulo com âncora e pivô no meio do pai.</summary>
        public static RectTransform CreateRect(Transform parent, string objectName, Vector2 position, Vector2 size)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>Estica o retângulo para ocupar o pai inteiro.</summary>
        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Texto centralizado que quebra linha, sem receber toque. <paramref name="bestFitMin"/> 0: a fonte diminui
        /// pelo <see cref="TextFit"/> se não couber; maior que 0: o "Best Fit" do Unity, até esse tamanho.
        /// </summary>
        public static Text CreateText(Transform parent, string objectName, string content, int size, FontStyle style, Color color,
            Vector2 position, Vector2 box, bool shadow = true, int bestFitMin = 0)
        {
            var text = CreateRect(parent, objectName, position, box).gameObject.AddComponent<Text>();
            text.font = GameFont.Get();
            text.text = content;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            if (shadow) text.gameObject.AddComponent<Shadow>().effectColor = ShadowColor;
            if (bestFitMin > 0)
            {
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = bestFitMin;
                text.resizeTextMaxSize = size;
            }
            else TextFit.Shrink(text);
            return text;
        }

        /// <summary>
        /// Botão com a arte do estilo e o texto esticado por dentro. <paramref name="localize"/>: o texto troca junto
        /// com o idioma. Sem navegação automática (os menus usam o <see cref="MenuNavigator"/>).
        /// </summary>
        public static Button CreateButton(Transform parent, string objectName, string label, Vector2 position, Vector2 size, UnityAction action,
            ButtonStyle style = ButtonStyle.Green, bool localize = false, int bestFitMin = 0)
        {
            var rect = CreateRect(parent, objectName, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (action != null) button.onClick.AddListener(action);
            var text = CreateText(rect, "Texto", label, ButtonFontSize, FontStyle.Bold, ButtonSkin.TextColor(style), Vector2.zero, size,
                shadow: false, bestFitMin: bestFitMin);
            if (localize) LocalizedText.Attach(text);
            Stretch(text.rectTransform);
            ButtonSkin.Apply(button, style);
            return button;
        }

        /// <summary>Botão sem imagem nem clique: só para o teclado/controle apertar (MenuEntry).</summary>
        public static Button CreateHiddenButton(Transform parent, string objectName, UnityAction action)
        {
            var button = CreateRect(parent, objectName, Vector2.zero, Vector2.zero).gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            return button;
        }

        private static Sprite circle;

        /// <summary>Círculo branco liso (64 px, borda suave), para pintar com a cor da imagem: avisos e bolinhas.</summary>
        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Círculo", wrapMode = TextureWrapMode.Clamp };
                float radius = size * 0.5f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - distance)));
                }
                texture.Apply();
                circle = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
                return circle;
            }
        }

        /// <summary>Imagem que não recebe toque.</summary>
        public static Image CreateImage(Transform parent, string objectName, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            var image = CreateRect(parent, objectName, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ---- Telas que acompanham a altura ----
        // As telas são desenhadas em 720x1280 com posições a partir do centro. Em telas mais altas (Expand), o que é do topo
        // fica preso em cima, o que é do fundo fica preso embaixo e as listas esticam no meio.

        private static float HalfReference => OverlayUi.ReferenceResolution.y * 0.5f;

        /// <summary>
        /// Prende <paramref name="rect"/> (âncora no centro do pai, que tem a altura da tela) em cima (1), embaixo (0) ou no
        /// meio (0,5), no mesmo lugar em 720x1280. <paramref name="parentHeight"/>: altura do pai em 720x1280 quando ele não
        /// é a tela inteira (um painel com margem); 0 = a tela.
        /// </summary>
        public static void PinVertical(RectTransform rect, float anchorY, float parentHeight = 0f)
        {
            float half = parentHeight > 0f ? parentHeight * 0.5f : HalfReference;
            var position = rect.anchoredPosition;
            rect.anchorMin = new Vector2(rect.anchorMin.x, anchorY);
            rect.anchorMax = new Vector2(rect.anchorMax.x, anchorY);
            rect.anchoredPosition = new Vector2(position.x, position.y - (anchorY - 0.5f) * 2f * half);
        }

        /// <summary>
        /// Estica <paramref name="rect"/> na altura: a borda de cima fica presa ao topo do pai e a de baixo ao fundo, nos
        /// lugares <paramref name="top"/> e <paramref name="bottom"/> de 720x1280 (a partir do centro). Largura e x não mudam.
        /// </summary>
        public static void StretchVertical(RectTransform rect, float top, float bottom, float parentHeight = 0f)
        {
            float half = parentHeight > 0f ? parentHeight * 0.5f : HalfReference;
            float x = rect.anchoredPosition.x, width = rect.sizeDelta.x;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(x - width * 0.5f, bottom + half);
            rect.offsetMax = new Vector2(x + width * 0.5f, top - half);
        }

        /// <summary>
        /// Prende os filhos diretos de <paramref name="parent"/>: acima de <paramref name="topFrom"/> em cima, abaixo de
        /// <paramref name="bottomFrom"/> embaixo, o resto no meio. Filho sem tamanho (linha que só agrupa) vale pela altura do
        /// primeiro filho dele; vazio, fica como está. Pula <paramref name="skip"/> e quem já está esticado.
        /// </summary>
        public static void PinChildren(RectTransform parent, float topFrom, float bottomFrom, params RectTransform[] skip) =>
            PinChildren(parent, 0f, topFrom, bottomFrom, skip);

        /// <summary><see cref="PinChildren(RectTransform, float, float, RectTransform[])"/> num pai de altura
        /// <paramref name="parentHeight"/> (em 720x1280; 0 = a tela).</summary>
        public static void PinChildren(RectTransform parent, float parentHeight, float topFrom, float bottomFrom, params RectTransform[] skip)
        {
            foreach (Transform child in parent)
            {
                if (child is not RectTransform rect || System.Array.IndexOf(skip, rect) >= 0) continue;
                if (!Mathf.Approximately(rect.anchorMin.y, rect.anchorMax.y)) continue;
                float y = rect.anchoredPosition.y;
                if (rect.sizeDelta == Vector2.zero)
                {
                    if (rect.childCount == 0 || rect.GetChild(0) is not RectTransform first) continue;
                    y += first.anchoredPosition.y;
                }
                if (y > topFrom) PinVertical(rect, 1f, parentHeight);
                else if (y < bottomFrom) PinVertical(rect, 0f, parentHeight);
            }
        }
    }
}
