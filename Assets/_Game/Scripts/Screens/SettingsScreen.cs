using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FutebolDeBotao
{
    /// <summary>
    /// Tela Configurações (Menu e pausa): Idioma (<see cref="Txt"/>), Volume geral, Música e Efeitos de 0% a 100%
    /// (<see cref="GameVolume"/>), Músicas da partida (<see cref="Radio"/>: Rádio, uma música ou Desligado; as trancadas
    /// aparecem em cinza com o que libera), mais o botão da política de privacidade (abre o site). Monta a UI
    /// sozinha num Canvas próprio por cima de tudo, com o fundo escurecido; enquanto aberta, os outros menus não respondem ao
    /// teclado/controle. Mudar um volume vale na hora (o clique das setas já sai no volume novo); Voltar grava e fecha.
    /// </summary>
    public sealed class SettingsScreen : MonoBehaviour
    {
        // Distâncias a partir do topo do painel (negativo = para baixo) e o passo entre linhas e botões.
        private const float TitleFromTop = -80f;
        private const float FirstRowFromTop = -200f;
        private const float Step = 90f;
        /// <summary>Respiro a mais entre a última linha e o primeiro botão.</summary>
        private const float SectionGap = 100f;
        private const float ButtonHeight = 70f;
        private const float BottomPadding = 55f;
        private static readonly Vector2 ReferenceResolution = new(720f, 1280f);
        private static readonly Color DimColor = new(0f, 0f, 0f, 0.6f);
        private static readonly Color PanelColor = new(0f, 0f, 0f, 0.85f);
        private static readonly Color LabelColor = new(1f, 1f, 1f, 0.85f);
        private const float LabelX = -150f;
        private const float LabelWidth = 240f;
        private const float ValueX = 150f;
        private const float ValueWidth = 300f;
        private const float ArrowSize = 70f;

        /// <summary>Página da política de privacidade no site da Immersive.</summary>
        public const string PrivacyPolicyUrl = "https://immersivegames.com.br/politica-de-privacidade-progol.html";

        private static SettingsScreen open;

        private readonly List<MenuNavigator> pausedNavigators = new();
        private Action onClose;
        private bool fromPause;
        private Text languageLabel, masterLabel, musicLabel, radioLabel, radioHint, effectsLabel, joystickLabel;
        private List<string> radioOptions;
        private int radioIndex;
        private Button restoreButton;

        /// <summary>Abre a tela (se já estiver aberta, nada muda). <paramref name="followPauser"/>: só quem pausou navega.</summary>
        public static void Open(bool followPauser = false, Action closed = null)
        {
            if (open != null) return;
            var go = new GameObject("Configurações", typeof(RectTransform));
            go.SetActive(false);
            open = go.AddComponent<SettingsScreen>();
            open.onClose = closed;
            open.fromPause = followPauser;
            open.Build(followPauser);
            go.SetActive(true);
            // Com o banner à mostra, o painel desce para baixo dele (depois de ligar: desligado, o Attach não acha o Canvas).
            BannerSpace.Attach(open);
        }

        private void Close()
        {
            GameSave.WriteOnly("configurações");
            foreach (var navigator in pausedNavigators)
                if (navigator != null) navigator.enabled = true;
            pausedNavigators.Clear();
            if (open == this) open = null;
            var closed = onClose;
            Destroy(gameObject);
            closed?.Invoke();
        }

        // Aberta na pausa: se a partida voltar (pausa tirada por outro botão), fecha junto.
        private void Update()
        {
            if (fromPause && Time.timeScale > 0f) Close();
        }

        private void OnDestroy()
        {
            if (open == this) open = null;
        }

        /// <summary>Automático, depois os idiomas com tradução (dá a volta).</summary>
        private void ChangeLanguage(int step)
        {
            var options = new List<string> { string.Empty };
            options.AddRange(Txt.Available());
            int index = Mathf.Max(0, options.IndexOf(Txt.Choice));
            Txt.Choice = options[((index + step) % options.Count + options.Count) % options.Count];
            Refresh();
        }

        private void ChangeMaster(int step)
        {
            GameVolume.Master = Mathf.Clamp(GameVolume.Master + step, 0, GameVolume.MaxLevel);
            Refresh();
        }

        private void ChangeMusic(int step)
        {
            GameVolume.Music = Mathf.Clamp(GameVolume.Music + step, 0, GameVolume.MaxLevel);
            Refresh();
        }

        /// <summary>Músicas: Rádio, as músicas, Desligado (dá a volta). Música trancada só aparece; a escolha gravada não muda.</summary>
        private void ChangeRadio(int step)
        {
            int count = radioOptions.Count;
            radioIndex = ((radioIndex + step) % count + count) % count;
            string option = radioOptions[radioIndex];
            if (!Radio.IsLockedOption(option))
            {
                Radio.Choice = option;
                MatchRadio.SettingsChanged();
            }
            Refresh();
        }

        private void ChangeEffects(int step)
        {
            GameVolume.Effects = Mathf.Clamp(GameVolume.Effects + step, 0, GameVolume.MaxLevel);
            Refresh();
        }

        private void ChangeJoystick(int step)
        {
            GameSave.Data.settings.touchJoystick = !GameSave.Data.settings.touchJoystick;
            Refresh();
        }

        /// <summary>"Restaurar compras": pede à loja as compras já feitas e diz no próprio botão como foi.</summary>
        private void RestorePurchases()
        {
            restoreButton.interactable = false;
            var label = restoreButton.GetComponentInChildren<Text>();
            label.text = Txt.Get("Restaurando...");
            Purchases.Restore(ok =>
            {
                if (this == null) return;
                restoreButton.interactable = true;
                label.text = Txt.Get(ok ? "Compras restauradas" : "Não deu para restaurar");
            });
        }

        private void Refresh()
        {
            languageLabel.text = string.IsNullOrEmpty(Txt.Choice) ? Txt.Get("Automático") : Txt.NativeName(Txt.Choice);
            masterLabel.text = GameVolume.Percent(GameVolume.Master);
            musicLabel.text = GameVolume.Percent(GameVolume.Music);
            string radioOption = radioOptions[radioIndex];
            bool locked = Radio.IsLockedOption(radioOption);
            radioLabel.text = Radio.OptionLabel(radioOption);
            radioLabel.color = locked ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            radioHint.text = locked ? Radio.UnlockHint(Radio.Find(radioOption)) : string.Empty;
            effectsLabel.text = GameVolume.Percent(GameVolume.Effects);
            joystickLabel.text = Txt.Get(GameSave.Data.settings.touchJoystick ? "Ligado" : "Desligado");
        }

        // ---- UI ----

        private void Build(bool followPauser)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)transform;

            var dim = CreateRect(root, "Fundo", Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.color = DimColor;

            // Tudo no mesmo passo (Step) de cima para baixo: título, 6 linhas, um respiro e os botões (política, os extras
            // que existirem e Voltar). O painel tem a altura que isso pede.
            bool restoreShown = Purchases.Supported;
            bool adPrivacyShown = Ads.PrivacyOptionsRequired;
            int buttons = 2 + (restoreShown ? 1 : 0) + (adPrivacyShown ? 1 : 0);
            const int rows = 6;
            float lastButton = FirstRowFromTop - Step * (rows - 1) - SectionGap - Step * (buttons - 1);
            float height = -lastButton + ButtonHeight * 0.5f + BottomPadding;
            float top = height * 0.5f;
            var panel = CreateRect(root, "Painel", Vector2.zero, new Vector2(660f, height));
            var background = panel.gameObject.AddComponent<Image>();
            var panelSprite = ButtonArt.Find(ButtonSkin.HudPanelName);
            if (panelSprite != null)
            {
                background.sprite = panelSprite;
                background.type = Image.Type.Sliced;
            }
            else background.color = PanelColor;

            LocalizedText.Attach(CreateText(panel, "Título", "Configurações", 48, FontStyle.Bold, Color.white, new Vector2(0f, top + TitleFromTop), new Vector2(600f, 80f)));
            float row = top + FirstRowFromTop;
            var language = CreateArrowRow(panel, "Idioma", row, ChangeLanguage, out languageLabel);
            var master = CreateArrowRow(panel, "Volume geral", row -= Step, ChangeMaster, out masterLabel);
            var music = CreateArrowRow(panel, "Música", row -= Step, ChangeMusic, out musicLabel);
            radioOptions = Radio.Options();
            radioIndex = Mathf.Max(0, radioOptions.IndexOf(Radio.Choice));
            var radio = CreateArrowRow(panel, "Músicas", row -= Step, ChangeRadio, out radioLabel);
            radioHint = CreateText(panel, "Rádio: como liberar", string.Empty, 18, FontStyle.Normal, LabelColor,
                new Vector2(ValueX, row - Step * 0.5f), new Vector2(ValueWidth + 40f, 22f));
            var effects = CreateArrowRow(panel, "Efeitos", row -= Step, ChangeEffects, out effectsLabel);
            var joystick = CreateArrowRow(panel, "Joystick na tela", row -= Step, ChangeJoystick, out joystickLabel);
            float y = row - SectionGap;
            var privacy = CreateButton(panel, "Política de privacidade", "Política de privacidade", new Vector2(0f, y),
                new Vector2(460f, ButtonHeight), () => Application.OpenURL(PrivacyPolicyUrl), ButtonStyle.Brown);
            LocalizedText.Attach(privacy.GetComponentInChildren<Text>());
            var privacyEntry = privacy.gameObject.AddComponent<MenuEntry>();
            privacyEntry.Configure(privacy);
            var entries = new List<MenuEntry> { language, master, music, radio, effects, joystick, privacyEntry };
            if (adPrivacyShown)
            {
                // Europa, Reino Unido...: o jogador pode rever o consentimento dos anúncios a qualquer momento.
                y -= Step;
                Button adPrivacy = null;
                adPrivacy = CreateButton(panel, "Privacidade dos anúncios", "Privacidade dos anúncios", new Vector2(0f, y),
                    new Vector2(460f, ButtonHeight), () =>
                    {
                        adPrivacy.interactable = false;
                        Ads.ShowPrivacyOptions(() =>
                        {
                            if (adPrivacy != null) adPrivacy.interactable = true;
                        });
                    }, ButtonStyle.Brown);
                LocalizedText.Attach(adPrivacy.GetComponentInChildren<Text>());
                var adPrivacyEntry = adPrivacy.gameObject.AddComponent<MenuEntry>();
                adPrivacyEntry.Configure(adPrivacy);
                entries.Add(adPrivacyEntry);
            }
            if (restoreShown)
            {
                y -= Step;
                restoreButton = CreateButton(panel, "Restaurar compras", "Restaurar compras", new Vector2(0f, y), new Vector2(460f, ButtonHeight),
                    RestorePurchases, ButtonStyle.Brown);
                // Troca junto quando o idioma muda com a tela aberta (como os outros botões).
                LocalizedText.Attach(restoreButton.GetComponentInChildren<Text>());
                var restoreEntry = restoreButton.gameObject.AddComponent<MenuEntry>();
                restoreEntry.Configure(restoreButton);
                entries.Add(restoreEntry);
            }
            var back = CreateButton(panel, "Voltar", "Voltar", new Vector2(0f, y - Step), new Vector2(460f, ButtonHeight), Close, ButtonStyle.Red);
            LocalizedText.Attach(back.GetComponentInChildren<Text>());
            var backEntry = back.gameObject.AddComponent<MenuEntry>();
            backEntry.Configure(back);

            // Os outros menus param enquanto esta tela está aberta (senão a mesma tecla mexe nos dois).
            foreach (var other in FindObjectsByType<MenuNavigator>())
            {
                if (!other.enabled) continue;
                other.enabled = false;
                pausedNavigators.Add(other);
            }
            var navigator = gameObject.AddComponent<MenuNavigator>();
            if (followPauser) navigator.FollowPauser();
            entries.Add(backEntry);
            navigator.Configure(entries.ToArray(), back);
            Refresh();
        }

        /// <summary>Linha com setas "&lt;" e "&gt;" e o volume no meio; esquerda/direita mudam o valor.</summary>
        private MenuEntry CreateArrowRow(Transform parent, string label, float y, UnityAction<int> change, out Text value)
        {
            var line = CreateRect(parent, label, Vector2.zero, Vector2.zero);
            var caption = CreateText(line, "Rótulo", label, 30, FontStyle.Bold, LabelColor, new Vector2(LabelX, y), new Vector2(LabelWidth, 70f));
            caption.alignment = TextAnchor.MiddleLeft;
            LocalizedText.Attach(caption);
            float leftX = ValueX - ValueWidth * 0.5f + ArrowSize * 0.5f;
            float rightX = ValueX + ValueWidth * 0.5f - ArrowSize * 0.5f;
            var previous = CreateButton(line, "Anterior", "<", new Vector2(leftX, y), Vector2.one * ArrowSize, () => change(-1));
            var next = CreateButton(line, "Próxima", ">", new Vector2(rightX, y), Vector2.one * ArrowSize, () => change(1));
            value = CreateText(line, "Valor", string.Empty, 30, FontStyle.Bold, Color.white, new Vector2(ValueX, y),
                new Vector2(ValueWidth - 2f * ArrowSize - 20f, 60f));
            var entry = line.gameObject.AddComponent<MenuEntry>();
            entry.Configure(null, previous, next, (RectTransform)previous.transform, (RectTransform)next.transform);
            return entry;
        }

        private static RectTransform CreateRect(Transform parent, string objectName, Vector2 position, Vector2 size) =>
            UiKit.CreateRect(parent, objectName, position, size);

        private static Text CreateText(Transform parent, string objectName, string content, int size, FontStyle style, Color color,
            Vector2 position, Vector2 box) =>
            UiKit.CreateText(parent, objectName, content, size, style, color, position, box);

        private static Button CreateButton(Transform parent, string objectName, string label, Vector2 position, Vector2 size, UnityAction action,
            ButtonStyle style = ButtonStyle.Green) =>
            UiKit.CreateButton(parent, objectName, label, position, size, action, style);
    }
}
