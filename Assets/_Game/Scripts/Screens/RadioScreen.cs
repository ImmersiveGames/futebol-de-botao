using System.Collections;
using System.Collections.Generic;
using Immersive.Audio.Authoring;
using Immersive.Audio.Unity.Services;
using UnityEngine;
using UnityEngine.UI;

namespace FutebolDeBotao
{
    /// <summary>
    /// Tela da Rádio (botão do rádio no Menu): Aleatória ou Em sequência, e a lista das músicas com a caixa de marcar, as
    /// vezes que cada uma toca (1x a 5x), ♪ para ouvir um trecho e, Em sequência, ▲▼ para mudar a ordem. Trancadas aparecem
    /// com o que libera. A última marcada não desmarca. É o que toca na partida quando a linha Músicas das Configurações está
    /// em Rádio (<see cref="Radio"/>). Monta tudo sozinha num Canvas por cima; cada mudança grava na hora.
    /// </summary>
    public sealed class RadioScreen : MonoBehaviour
    {
        // Medidas num painel de 1160 (720x1280), como os Desafios: título, modo e dica presos em cima, Voltar embaixo e a
        // lista estica no meio. Vão de 24 entre os blocos.
        private const float PanelWidth = 660f;
        private const float PanelHeight = 1160f;
        private const float Gap = 24f;
        private const float TitleY = 530f;
        private const float ModeY = 440f;
        private const float ModeHeight = 70f;
        private const float HintY = ModeY - ModeHeight * 0.5f - 12f - 15f;
        private const float ListTop = HintY - 15f - 12f;
        private const float BackY = -500f;
        private const float BackHeight = 80f;
        private const float ListBottom = BackY + BackHeight * 0.5f + Gap;
        private const float ListWidth = 640f;
        private const float RowWidth = 620f;
        private const float RowHeight = 88f;
        private const float RowGap = 10f;
        private const float PreviewSeconds = 15f;
        private static readonly Color RowColor = new(0f, 0f, 0f, 0.45f);
        private static readonly Color OnRowColor = new(1f, 0.85f, 0.25f, 0.18f);
        private static readonly Color Gold = new(1f, 0.85f, 0.25f);
        private static readonly Color LockedText = new(1f, 1f, 1f, 0.45f);

        private static RadioScreen open;

        private readonly List<MenuNavigator> pausedNavigators = new();
        private readonly Dictionary<MenuEntry, (float top, float bottom)> spans = new();
        private RectTransform panel;
        private RectTransform content;
        private RectTransform page;
        private ScrollRect scroll;
        private Button randomTab, sequenceTab, back;
        private Text hint;
        private MenuNavigator navigator;
        private int navigatorIndex;

        private AudioBgmService service;
        private AudioBgmCueAsset menuCue;
        private RadioTrack previewing;
        private Coroutine previewRoutine;

        public static void Open()
        {
            if (open != null) return;
            var go = new GameObject("Rádio", typeof(RectTransform));
            go.SetActive(false);
            open = go.AddComponent<RadioScreen>();
            open.Build();
            go.SetActive(true);
            // Depois de ligar: com o objeto desligado o Attach não acha o Canvas.
            BannerSpace.Attach(open.panel);
        }

        private void Close()
        {
            StopPreview();
            OverlayUi.ResumeNavigators(pausedNavigators);
            if (open == this) open = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (open == this) open = null;
        }

        private void Update()
        {
            // Teclado/controle: a lista rola até a linha escolhida.
            if (PadMode.Active && navigator != null && navigator.Current != null && spans.TryGetValue(navigator.Current, out var span))
                ScrollTo(span.top, span.bottom);
        }

        // ---- UI ----

        private void Build()
        {
            var root = OverlayUi.CreateCanvas(gameObject, 500);
            panel = OverlayUi.CreatePanel(root, new Vector2(PanelWidth, PanelHeight));
            LocalizedText.Attach(OverlayUi.CreateText(panel, "Título", "Rádio", 48, FontStyle.Bold, Color.white,
                new Vector2(0f, TitleY), new Vector2(600f, 70f)));
            randomTab = OverlayUi.CreateButton(panel, "Aleatória", Txt.Get("Aleatória"), new Vector2(-155f, ModeY), new Vector2(290f, ModeHeight),
                () => SetSequence(false));
            sequenceTab = OverlayUi.CreateButton(panel, "Em sequência", Txt.Get("Em sequência"), new Vector2(155f, ModeY), new Vector2(290f, ModeHeight),
                () => SetSequence(true));
            hint = OverlayUi.CreateText(panel, "Dica", string.Empty, 20, FontStyle.Normal, OverlayUi.LabelColor,
                new Vector2(0f, HintY), new Vector2(620f, 30f));
            BuildList();
            back = OverlayUi.CreateButton(panel, "Voltar", Txt.Get("Voltar"), new Vector2(0f, BackY), new Vector2(420f, BackHeight), Close,
                ButtonStyle.Red);
            UiKit.StretchVertical(scroll.viewport, ListTop, ListBottom, PanelHeight);
            UiKit.PinChildren(panel, PanelHeight, 0f, -300f, scroll.viewport);
            UiKit.StretchVertical(panel, PanelHeight * 0.5f, -PanelHeight * 0.5f);

            pausedNavigators.AddRange(OverlayUi.PauseNavigators(gameObject));
            navigator = gameObject.AddComponent<MenuNavigator>();
            service = FindAnyObjectByType<AudioBgmService>(FindObjectsInactive.Include);
            Rebuild();
        }

        private void BuildList()
        {
            var viewport = OverlayUi.CreateRect(panel, "Lista", new Vector2(0f, (ListTop + ListBottom) * 0.5f),
                new Vector2(ListWidth, ListTop - ListBottom));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;

            content = OverlayUi.CreateRect(viewport, "Conteúdo", Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);

            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
        }

        /// <summary>Monta de novo o modo e a lista (depois de qualquer mudança); a rolagem fica onde estava.</summary>
        private void Rebuild()
        {
            if (this == null) return;
            if (navigator != null && navigator.Current != null) navigatorIndex = navigator.Index;
            bool sequence = Radio.Sequence;
            ButtonSkin.Apply(randomTab, sequence ? ButtonStyle.Green : ButtonStyle.Yellow);
            ButtonSkin.Apply(sequenceTab, sequence ? ButtonStyle.Yellow : ButtonStyle.Green);
            hint.text = Txt.Get(sequence ? "Toca as músicas marcadas nesta ordem." : "Toca as músicas marcadas, sorteando a ordem.");

            if (page != null) Destroy(page.gameObject);
            page = OverlayUi.CreateRect(content, "Músicas", Vector2.zero, Vector2.zero);
            page.anchorMin = page.anchorMax = new Vector2(0.5f, 1f);
            page.anchoredPosition = Vector2.zero;
            spans.Clear();

            var entries = new List<MenuEntry> { Entry(randomTab), Entry(sequenceTab) };
            float top = 4f;
            foreach (var slot in Radio.Slots())
            {
                var track = Radio.Find(slot.id);
                if (track == null) continue;
                BuildRow(track, slot, -(top + RowHeight * 0.5f), sequence, entries);
                top += RowHeight + RowGap;
            }
            content.sizeDelta = new Vector2(0f, top);
            entries.Add(Entry(back));
            navigator.Configure(entries.ToArray(), back, Mathf.Clamp(navigatorIndex, 0, entries.Count - 1));
        }

        private void BuildRow(RadioTrack track, SaveData.RadioSlot slot, float y, bool sequence, List<MenuEntry> entries)
        {
            bool unlocked = Radio.IsUnlocked(track);
            bool on = unlocked && slot.on;
            Box(page, track.id, new Vector2(0f, y), new Vector2(RowWidth, RowHeight), on ? OnRowColor : RowColor);
            const float left = -RowWidth * 0.5f;

            if (!unlocked)
            {
                OverlayUi.CreateText(page, "Trancada", "×", 34, FontStyle.Bold, LockedText, new Vector2(left + 36f, y), new Vector2(50f, 50f));
                Label(Radio.NameOf(track), 28, LockedText, new Vector2(left + 72f, y + 14f), 300f);
                Label(Radio.UnlockHint(track), 20, Gold, new Vector2(left + 72f, y - 20f), 420f, FontStyle.Normal);
                return;
            }

            var check = OverlayUi.CreateButton(page, "Marcar", on ? "✓" : string.Empty, new Vector2(left + 36f, y), new Vector2(52f, 52f),
                () => Toggle(track), on ? ButtonStyle.Green : ButtonStyle.Gray);
            Label(Radio.NameOf(track), 28, Color.white, new Vector2(left + 72f, y), 210f);

            // Vezes: < 2x > (só com a música marcada; o < e o > também respondem às setas do teclado/controle na linha).
            Button less = null, more = null;
            if (on)
            {
                less = OverlayUi.CreateButton(page, "Menos vezes", "<", new Vector2(10f, y), new Vector2(46f, 56f), () => StepPlays(track, -1));
                OverlayUi.CreateText(page, "Vezes", $"{slot.plays}x", 28, FontStyle.Bold, Gold, new Vector2(65f, y), new Vector2(64f, 40f));
                more = OverlayUi.CreateButton(page, "Mais vezes", ">", new Vector2(120f, y), new Vector2(46f, 56f), () => StepPlays(track, 1));
            }
            var row = check.gameObject.AddComponent<MenuEntry>();
            row.Configure(check, less, more);
            entries.Add(row);
            Track(row, y);

            bool playing = previewing == track;
            var listen = OverlayUi.CreateButton(page, "Ouvir", playing ? "■" : "♪", new Vector2(sequence ? 200f : 245f, y),
                new Vector2(64f, 60f), () => TogglePreview(track), ButtonStyle.Blue);
            var listenEntry = Entry(listen);
            entries.Add(listenEntry);
            Track(listenEntry, y);

            if (!sequence || !on) return;
            var up = OverlayUi.CreateButton(page, "Subir", "▲", new Vector2(275f, y + 21f), new Vector2(50f, 40f), () => Move(track, -1));
            var down = OverlayUi.CreateButton(page, "Descer", "▼", new Vector2(275f, y - 21f), new Vector2(50f, 40f), () => Move(track, 1));
            foreach (var button in new[] { up, down })
            {
                var entry = Entry(button);
                entries.Add(entry);
                Track(entry, y);
            }
        }

        private void Label(string text, int size, Color color, Vector2 leftCenter, float width, FontStyle style = FontStyle.Bold)
        {
            var label = OverlayUi.CreateText(page, "Texto", text, size, style, color, leftCenter + new Vector2(width * 0.5f, 0f),
                new Vector2(width, size + 12f));
            label.alignment = TextAnchor.MiddleLeft;
        }

        // ---- Ações ----

        private void SetSequence(bool sequence)
        {
            Radio.Sequence = sequence;
            Changed();
        }

        private void Toggle(RadioTrack track)
        {
            var slot = Radio.Slots().Find(s => s.id == track.id);
            if (slot == null) return;
            // A última marcada não desmarca (a Rádio sempre tem uma música).
            if (!Radio.SetOn(track.id, !slot.on)) MessageDialog.Open(Txt.Get("Rádio"), Txt.Get("Deixe pelo menos uma música marcada."), Txt.Get("OK"), null);
            Changed();
        }

        private void StepPlays(RadioTrack track, int step)
        {
            Radio.StepPlays(track.id, step);
            Changed();
        }

        private void Move(RadioTrack track, int direction)
        {
            Radio.Move(track.id, direction);
            Changed();
        }

        /// <summary>Cada mudança já vai para o save (gravado no fim do quadro), sem esperar o Voltar.</summary>
        private void Changed()
        {
            GameSave.WriteOnly("Rádio");
            Rebuild();
        }

        // ---- Ouvir: troca a música do Menu por um trecho e volta depois ----

        private void TogglePreview(RadioTrack track)
        {
            if (previewing == track) StopPreview();
            else StartPreview(track);
            Rebuild();
        }

        private void StartPreview(RadioTrack track)
        {
            if (service == null || track.cue == null) return;
            if (previewing == null) menuCue = service.ActiveCue as AudioBgmCueAsset;
            previewing = track;
            service.Play(track.cue);
            if (previewRoutine != null) StopCoroutine(previewRoutine);
            previewRoutine = StartCoroutine(PreviewTimer());
        }

        private IEnumerator PreviewTimer()
        {
            yield return new WaitForSecondsRealtime(PreviewSeconds);
            previewRoutine = null;
            StopPreview();
            Rebuild();
        }

        private void StopPreview()
        {
            if (previewRoutine != null) StopCoroutine(previewRoutine);
            previewRoutine = null;
            if (previewing == null) return;
            previewing = null;
            if (service == null) return;
            if (menuCue != null) service.Play(menuCue);
            else service.Stop();
        }

        // ---- Rolagem ----

        private void Track(MenuEntry entry, float centerY) =>
            spans[entry] = (-centerY - RowHeight * 0.5f, -centerY + RowHeight * 0.5f);

        /// <summary>Rola o mínimo para mostrar a faixa [top, bottom] (distância do topo do conteúdo).</summary>
        private void ScrollTo(float top, float bottom)
        {
            float view = scroll.viewport.rect.height;
            float overflow = Mathf.Max(0f, content.rect.height - view);
            float y = content.anchoredPosition.y;
            if (top < y) y = top;
            else if (bottom > y + view) y = bottom - view;
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, 0f, overflow));
        }

        private static MenuEntry Entry(Button button)
        {
            if (!button.TryGetComponent<MenuEntry>(out var entry)) entry = OverlayUi.Entry(button);
            return entry;
        }

        private static RectTransform Box(Transform parent, string objectName, Vector2 position, Vector2 size, Color color)
        {
            var image = OverlayUi.CreateImageOf(parent, objectName, null, color, position, size);
            image.raycastTarget = false;
            return image.rectTransform;
        }
    }
}
