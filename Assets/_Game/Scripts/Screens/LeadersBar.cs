using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FutebolDeBotao
{
    /// <summary>
    /// Faixa do Menu entre a grade e o Jogar (05/12) com os líderes dos rankings (<see cref="Leaders"/>), uma linha por vez,
    /// trocando a cada <see cref="LineSeconds"/> segundos deslizando. Sem login mostra o convite para entrar; tocar abre o
    /// Ranking (entrando antes, se precisar). No editor (sem Play Games) mostra linhas de exemplo; sem Play Games fora do
    /// editor (web) some. O Criar telas põe o objeto com a imagem e o botão; o resto se monta aqui.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(Button))]
    public sealed class LeadersBar : MonoBehaviour
    {
        private const float LineSeconds = 4f;
        private const float SlideSeconds = 0.25f;
        private const float SlideDistance = 40f;
        private const float Padding = 20f;
        private const float IconBox = 64f;
        private static readonly Color Yellow = new(1f, 0.84f, 0.25f);
        private static readonly Color DotOff = new(1f, 1f, 1f, 0.3f);

        private RectTransform content;
        private CanvasGroup contentGroup;
        private Image icon;
        private Text label;
        private Text nameText;
        private Text valueText;
        private RectTransform dotsRow;
        private readonly List<Image> dots = new();

        private List<Leaders.Line> lines = new();
        private int index;
        private float shownAt;
        private float slideStart = -1f;
        private bool swapped;
        private int seenVersion = -1;
        private int seenState = -1;
        private float nextPoll;

        private void Awake()
        {
            var background = GetComponent<Image>();
            if (background.sprite == null)
            {
                var sprite = ButtonArt.Find(ButtonSkin.HudPanelName);
                if (sprite != null)
                {
                    background.sprite = sprite;
                    background.type = Image.Type.Sliced;
                }
                else background.color = OverlayUi.PanelColor;
            }
            var button = GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(OpenRanking);
            Build();
        }

        private void Start()
        {
            if (!PlayGames.Supported && !Application.isEditor) gameObject.SetActive(false);
        }

        private void Build()
        {
            var rect = (RectTransform)transform;
            float width = rect.rect.width, height = rect.rect.height;
            content = UiKit.CreateRect(transform, "Conteúdo", Vector2.zero, new Vector2(width, height));
            contentGroup = content.gameObject.AddComponent<CanvasGroup>();
            contentGroup.blocksRaycasts = false;
            float left = -width * 0.5f + Padding;
            icon = UiKit.CreateRect(content, "Ícone", new Vector2(left + IconBox * 0.5f, 4f), new Vector2(IconBox, IconBox)).gameObject.AddComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            float textLeft = left + IconBox + 18f;
            float textWidth = width * 0.5f - Padding - textLeft;
            float textCenter = textLeft + textWidth * 0.5f;
            label = UiKit.CreateText(content, "Rótulo", string.Empty, 20, FontStyle.Bold, Yellow, new Vector2(textCenter, 25f), new Vector2(textWidth, 28f));
            label.alignment = TextAnchor.MiddleLeft;
            nameText = UiKit.CreateText(content, "Nome", string.Empty, 30, FontStyle.Bold, Color.white, new Vector2(textCenter, -7f), new Vector2(textWidth, 40f),
                bestFitMin: 18);
            nameText.alignment = TextAnchor.MiddleLeft;
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            valueText = UiKit.CreateText(content, "Valor", string.Empty, 30, FontStyle.Bold, Yellow, new Vector2(textCenter, -7f), new Vector2(textWidth, 40f));
            valueText.alignment = TextAnchor.MiddleRight;
            dotsRow = UiKit.CreateRect(transform, "Bolinhas", new Vector2(0f, -height * 0.5f + 14f), new Vector2(width, 10f));
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextPoll)
            {
                nextPoll = Time.unscaledTime + 1f;
                Poll();
            }
            Animate();
        }

        // 0 = exemplo do editor, 1 = sem login, 2 = carregando, 3 = líderes.
        private int State()
        {
            if (!PlayGames.Supported) return 0;
            if (!PlayGames.SignedIn) return 1;
            return Leaders.Loaded ? 3 : 2;
        }

        private void Poll()
        {
            if (PlayGames.SignedIn) Leaders.RefreshIfStale();
            int state = State();
            if (state == seenState && (state != 3 || Leaders.Version == seenVersion)) return;
            bool first = seenState < 0;
            seenState = state;
            seenVersion = Leaders.Version;
            var fresh = state switch
            {
                0 => Leaders.EditorSample(),
                1 => new List<Leaders.Line> { Single(Txt.Get("Entre para ver os líderes")) },
                2 => new List<Leaders.Line> { Single(Txt.Get("Carregando líderes...")) },
                _ => Leaders.Lines()
            };
            if (fresh.Count == 0) fresh.Add(Single(Txt.Get("Toque para ver os rankings")));
            lines = fresh;
            if (index >= lines.Count || first) index = 0;
            BuildDots();
            Show(lines[index]);
        }

        private static Leaders.Line Single(string text) =>
            new() { icon = Leaders.Icon.Crown, label = "PLAY GAMES", name = text, value = string.Empty };

        private void Animate()
        {
            if (lines.Count > 1 && slideStart < 0f && Time.unscaledTime - shownAt >= LineSeconds)
            {
                slideStart = Time.unscaledTime;
                swapped = false;
            }
            if (slideStart < 0f) return;
            float t = (Time.unscaledTime - slideStart) / SlideSeconds;
            if (t < 1f)
            {
                // Sai pela esquerda.
                content.anchoredPosition = new Vector2(-SlideDistance * t, 0f);
                contentGroup.alpha = 1f - t;
                return;
            }
            if (!swapped)
            {
                swapped = true;
                index = (index + 1) % lines.Count;
                Show(lines[index]);
                shownAt = slideStart + SlideSeconds * 2f;
            }
            t = Mathf.Clamp01(t - 1f);
            // Entra pela direita.
            content.anchoredPosition = new Vector2(SlideDistance * (1f - t), 0f);
            contentGroup.alpha = t;
            if (t >= 1f) slideStart = -1f;
        }

        private void Show(Leaders.Line line)
        {
            if (slideStart < 0f)
            {
                content.anchoredPosition = Vector2.zero;
                contentGroup.alpha = 1f;
                shownAt = Time.unscaledTime;
            }
            icon.sprite = IconOf(line.icon);
            if (icon.sprite != null)
            {
                // Múltiplo inteiro da arte, para os pixels ficarem iguais.
                float art = Mathf.Max(icon.sprite.rect.width, icon.sprite.rect.height);
                float size = Mathf.Max(1f, Mathf.Floor(IconBox / art)) * art;
                icon.rectTransform.sizeDelta = new Vector2(size, size);
            }
            label.text = line.label.ToUpperInvariant();
            nameText.text = line.name;
            valueText.text = line.value;
            // Com valor, o nome não passa por baixo dele.
            float full = label.rectTransform.sizeDelta.x;
            float nameWidth = string.IsNullOrEmpty(line.value) ? full : full - valueText.preferredWidth - 16f;
            var nameRect = nameText.rectTransform;
            nameRect.sizeDelta = new Vector2(nameWidth, nameRect.sizeDelta.y);
            nameRect.anchoredPosition = new Vector2(label.rectTransform.anchoredPosition.x - (full - nameWidth) * 0.5f, nameRect.anchoredPosition.y);
            for (int i = 0; i < dots.Count; i++) dots[i].color = i == index ? Color.white : DotOff;
        }

        private void BuildDots()
        {
            foreach (var dot in dots)
                if (dot != null) Destroy(dot.gameObject);
            dots.Clear();
            if (lines.Count < 2) return;
            const float size = 8f, step = 16f;
            float start = -(lines.Count - 1) * step * 0.5f;
            for (int i = 0; i < lines.Count; i++)
            {
                var dot = UiKit.CreateRect(dotsRow, "Bolinha", new Vector2(start + i * step, 0f), new Vector2(size, size)).gameObject.AddComponent<Image>();
                dot.raycastTarget = false;
                dots.Add(dot);
            }
        }

        private static void OpenRanking()
        {
            var menu = FindAnyObjectByType<MenuScreen>();
            if (menu != null) menu.ShowRanking();
        }

        // ---- Ícones: coroa do Ranking e chuteiras desenhadas aqui nas cores de cada ranking ----

        private static readonly Dictionary<Leaders.Icon, Sprite> icons = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetIcons() => icons.Clear();

        // r = cor, R = sombra, w = cadarço, k = sola, g = travas. Contorno preto em volta, posto no desenho.
        private static readonly string[] Boot =
        {
            "...rrrrr..........",
            "...rRrrr..........",
            "...rRrrrr.........",
            "...rRrrwrr........",
            "...rRrrrwrr.......",
            "...rRrrrrwrrr.....",
            "...rRrrrrrwrrrrr..",
            "..rrRrrrrrrrrrrrrr",
            "..rrrrrrrrrrrrrrrr",
            "..kkkkkkkkkkkkkkkk",
            "...gg..gg...gg.gg."
        };

        private static Sprite IconOf(Leaders.Icon kind)
        {
            if (icons.TryGetValue(kind, out var sprite) && sprite != null) return sprite;
            sprite = kind switch
            {
                Leaders.Icon.Crown => MenuIcons.Get(MenuIcons.Ranking),
                Leaders.Icon.GoldBoot => DrawBoot(new Color32(255, 214, 64, 255), new Color32(220, 160, 30, 255), Color.white),
                Leaders.Icon.SilverBoot => DrawBoot(new Color32(215, 220, 230, 255), new Color32(140, 145, 160, 255), new Color32(70, 130, 220, 255)),
                _ => DrawBoot(new Color32(205, 127, 50, 255), new Color32(140, 75, 25, 255), Color.white)
            };
            icons[kind] = sprite;
            return sprite;
        }

        private static Sprite DrawBoot(Color32 main, Color32 shade, Color32 lace)
        {
            int rows = Boot.Length, cols = Boot[0].Length;
            int w = cols + 2, h = rows + 2;
            var cells = new char[w, h];
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                    cells[x + 1, y + 1] = Boot[y][x];
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Chuteira",
                hideFlags = HideFlags.DontSave
            };
            var black = new Color32(6, 6, 8, 255);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char c = cells[x, y];
                    Color32 color = c switch
                    {
                        'r' => main,
                        'R' => shade,
                        'w' => lace,
                        'k' => new Color32(30, 30, 36, 255),
                        'g' => new Color32(160, 160, 170, 255),
                        _ => Filled(cells, x, y) ? black : new Color32(0, 0, 0, 0)
                    };
                    // A textura começa embaixo; o desenho, em cima.
                    texture.SetPixel(x, h - 1 - y, color);
                }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        // Vazio encostado em algo desenhado vira contorno.
        private static bool Filled(char[,] cells, int x, int y)
        {
            int w = cells.GetLength(0), h = cells.GetLength(1);
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + dx, ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < w && ny < h && cells[nx, ny] != '\0' && cells[nx, ny] != '.') return true;
            }
            return false;
        }
    }
}
