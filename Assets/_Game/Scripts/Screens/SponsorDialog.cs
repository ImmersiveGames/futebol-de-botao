using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FutebolDeBotao
{
    /// <summary>
    /// Pop-up do Patrocínio (botão do Menu): explica o bônus, mostra o progresso dos 3 anúncios em
    /// bolinhas e tem "Assistir anúncio (n/3)" e "Agora não". Com o bônus ativo, mostra quanto falta e só o OK.
    /// <paramref name="changed"/> é chamado depois de cada anúncio assistido (para quem abriu atualizar o botão).
    /// </summary>
    public sealed class SponsorDialog : MonoBehaviour
    {
        private const float PanelWidth = 620f;
        private const float Margin = 40f;
        private const float Gap = 24f;
        private static readonly Color DoneColor = new(0.18f, 0.62f, 0.31f);
        private static readonly Color DoneRing = new(0.56f, 0.88f, 0.64f);
        private static readonly Color TodoColor = new(0.23f, 0.23f, 0.23f);
        private static readonly Color TodoRing = new(0.42f, 0.42f, 0.42f);

        private List<MenuNavigator> paused;
        private Action changed;
        private bool closed;

        public static void Open(Action changed = null)
        {
            var go = new GameObject("Pop-up do patrocínio", typeof(RectTransform));
            var dialog = go.AddComponent<SponsorDialog>();
            dialog.changed = changed;
            dialog.Build();
        }

        private void Build()
        {
            var root = OverlayUi.CreateCanvas(gameObject, 700);
            bool active = Sponsorship.Active;
            int progress = Sponsorship.Progress;
            bool available = Ads.RewardedAvailable;

            // Blocos de cima para baixo: (altura, vão antes). A altura do painel sai da soma, com margem igual em cima e embaixo.
            float[] heights = active
                ? new[] { 70f, 50f, 44f, 80f, 80f }
                : new[] { 70f, 44f, 46f, 44f, 84f, 36f, 96f, 80f };
            float[] gaps = active
                ? new[] { 0f, Gap, 4f, Gap, Gap }
                : new[] { 0f, Gap, 2f, 2f, Gap, 10f, Gap, 16f };
            float height = 2f * Margin;
            for (int i = 0; i < heights.Length; i++) height += heights[i] + gaps[i];
            var panel = OverlayUi.CreatePanel(root, new Vector2(PanelWidth, height));
            var y = new float[heights.Length];
            float cursor = height * 0.5f - Margin;
            for (int i = 0; i < heights.Length; i++)
            {
                cursor -= gaps[i];
                y[i] = cursor - heights[i] * 0.5f;
                cursor -= heights[i];
            }

            OverlayUi.CreateText(panel, "Título", Txt.Get("Patrocínio"), 46, FontStyle.Bold, Color.white,
                new Vector2(0f, y[0]), new Vector2(560f, heights[0]));

            var entries = new List<MenuEntry>();
            Button back;
            if (active)
            {
                OverlayUi.CreateText(panel, "Ativo", Txt.Format("Bônus +{0}% ativo", Sponsorship.BonusPercent), 36, FontStyle.Bold,
                    OverlayUi.HighlightColor, new Vector2(0f, y[1]), new Vector2(560f, heights[1]));
                OverlayUi.CreateText(panel, "Tempo", Txt.Format("Termina em {0}", Sponsorship.TimeLeftText()), 30, FontStyle.Normal,
                    Color.white, new Vector2(0f, y[2]), new Vector2(560f, heights[2]));
                OverlayUi.CreateText(panel, "Onde vale", Txt.Get("Vale nas partidas contra a IA e nos prêmios de torneios e ligas."),
                    26, FontStyle.Normal, OverlayUi.LabelColor, new Vector2(0f, y[3]), new Vector2(540f, heights[3]));
                back = OverlayUi.CreateButton(panel, "OK", Txt.Get("OK"), new Vector2(0f, y[4]), new Vector2(260f, heights[4]),
                    () => Close(), ButtonStyle.Yellow);
                entries.Add(OverlayUi.Entry(back));
            }
            else
            {
                OverlayUi.CreateText(panel, "Linha 1", Txt.Format("Assista {0} anúncios e ganhe", Sponsorship.Needed), 30, FontStyle.Normal,
                    Color.white, new Vector2(0f, y[1]), new Vector2(560f, heights[1]));
                OverlayUi.CreateText(panel, "Linha 2", Txt.Format("+{0}% de moedas por {1} horas", Sponsorship.BonusPercent, Sponsorship.BonusHours),
                    32, FontStyle.Bold, OverlayUi.HighlightColor, new Vector2(0f, y[2]), new Vector2(560f, heights[2]));
                OverlayUi.CreateText(panel, "Linha 3", Txt.Get("nas partidas e nos prêmios de torneios e ligas"), 28, FontStyle.Normal,
                    Color.white, new Vector2(0f, y[3]), new Vector2(560f, heights[3]));

                for (int i = 0; i < Sponsorship.Needed; i++)
                {
                    bool done = i < progress;
                    var position = new Vector2((i - (Sponsorship.Needed - 1) / 2f) * 110f, y[4]);
                    OverlayUi.CreateImageOf(panel, "Anel", UiKit.Circle, done ? DoneRing : TodoRing, position, new Vector2(84f, 84f));
                    OverlayUi.CreateImageOf(panel, "Bolinha", UiKit.Circle, done ? DoneColor : TodoColor, position, new Vector2(72f, 72f));
                    OverlayUi.CreateText(panel, "Número", (i + 1).ToString(), 34, FontStyle.Bold, Color.white, position, new Vector2(72f, 72f));
                }
                OverlayUi.CreateText(panel, "Guardado", Txt.Get("O progresso fica guardado."), 24, FontStyle.Normal, OverlayUi.LabelColor,
                    new Vector2(0f, y[5]), new Vector2(560f, heights[5]));

                var watch = OverlayUi.CreateButton(panel, "Assistir",
                    available ? Txt.Format("Assistir anúncio ({0}/{1})", progress + 1, Sponsorship.Needed) : Txt.Get("Sem anúncio agora"),
                    new Vector2(0f, y[6]), new Vector2(500f, heights[6]), Watch, available ? ButtonStyle.Yellow : ButtonStyle.Gray);
                watch.interactable = available;
                back = OverlayUi.CreateButton(panel, "Agora não", Txt.Get("Agora não"), new Vector2(0f, y[7]), new Vector2(300f, heights[7]),
                    () => Close(), ButtonStyle.Red);
                if (available) entries.Add(OverlayUi.Entry(watch));
                entries.Add(OverlayUi.Entry(back));
            }

            paused = OverlayUi.PauseNavigators(gameObject);
            var navigator = gameObject.AddComponent<MenuNavigator>();
            navigator.Configure(entries.ToArray(), back, 0);
        }

        private void Watch()
        {
            if (closed) return;
            Sponsorship.Watch(rewarded =>
            {
                if (!rewarded) return;
                if (closed)
                {
                    OverlayUi.SafeInvoke(changed);
                    return;
                }
                // Abre de novo com o progresso novo (ou com o bônus ativo, no último).
                var after = changed;
                Close();
                OverlayUi.SafeInvoke(after);
                Open(after);
            });
        }

        private void Close()
        {
            if (closed) return;
            closed = true;
            OverlayUi.ResumeNavigators(paused);
            Destroy(gameObject);
        }
    }
}
