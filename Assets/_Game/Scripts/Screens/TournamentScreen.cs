using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FutebolDeBotao
{
    /// <summary>
    /// Tela do Torneio (no Menu), com três páginas montadas aqui mesmo:
    /// <list type="bullet">
    /// <item>Torneio em andamento: Continuar, Novo torneio ou Voltar (Jogar → Torneio com um guardado).</item>
    /// <item>Chave: uma aba por fase (Quartas, Semi, Final...), os jogos empilhados (o de cima é o mandante), o jogo do
    /// jogador em destaque, e Jogar (o próximo jogo dele) ou Resultado (quando ele terminou).</item>
    /// <item>Fim do torneio: troféu, colocação e moedas (das partidas e o prêmio), Ver chave e Menu.</item>
    /// </list>
    /// Esquerda/direita na linha das abas (ou LB/RB) troca a fase; a lista rola como a das Estatísticas.
    /// Copa: a primeira aba é "Grupos" (tabela e jogos de cada grupo, o do jogador primeiro). Liga: abas "Tabela" e
    /// "Rodadas" (todas as rodadas, a lista abre na atual). A mesma tela serve o torneio e a liga
    /// (<see cref="Tournament.LeagueMode"/>).
    /// </summary>
    public sealed class TournamentScreen : MonoBehaviour
    {
        // Chave: título e situação presos em cima, Voltar/Jogar embaixo, a lista estica no meio; vão igual entre os blocos.
        private const float Gap = 24f;
        private const float StatusY = 475f;
        private const float StatusHeight = 70f;
        private const float TabY = StatusY - StatusHeight * 0.5f - Gap - 36f;
        private const float BracketButtonsY = -510f;
        private const float BracketButtonsHeight = 80f;
        private const float ListTop = TabY - 36f - Gap;
        private const float ListBottom = BracketButtonsY + BracketButtonsHeight * 0.5f + Gap;
        private const float TabSpacing = 176f;
        private static readonly Vector2 TabSize = new(164f, 72f);
        private static readonly Vector2 ListCenter = new(0f, -40f);
        private static readonly Vector2 ListSize = new(680f, 760f);
        private const float ListPadding = 18f;
        private const float CardHeight = 132f;
        private const float CardGap = 20f;
        private const float LabelHeight = 44f;
        private const float StickScrollSpeed = 900f;
        private const float LineHeight = 44f;
        private const float GroupGap = 30f;
        private static readonly Color HighlightColor = new(1f, 0.85f, 0.25f);
        private static readonly Color CardColor = new(1f, 1f, 1f, 0.08f);
        private static readonly Color PlayerCardColor = new(1f, 0.85f, 0.25f, 0.18f);
        private static readonly Color LoserColor = new(1f, 1f, 1f, 0.55f);
        private static readonly Color QualifiedColor = new(0.3f, 0.85f, 0.4f, 0.16f);
        private static readonly Color PanelColor = new(0f, 0f, 0f, 0.55f);
        private static readonly Color[] TrophyColors = { new(1f, 0.8f, 0.2f), new(0.82f, 0.84f, 0.9f), new(0.8f, 0.5f, 0.25f) };

        [SerializeField] private MenuScreen menu;
        [Tooltip("Som dos fogos (fim de torneio/liga com o título).")]
        [SerializeField] private Immersive.Audio.Authoring.AudioSfxCueAsset fireworksSound;
        private TitleFireworks fireworks;

        private bool built;
        private int tab;
        private int rounds;

        private enum TabKind { Groups, Table, Matchdays, Knockout }

        private readonly List<(TabKind kind, int round, string name)> tabInfos = new();
        private GameObject askPage, bracketPage, endPage;
        private Text askTitle, askQuestion, askNewLabel, endTitle, bracketLabel;
        private Text titleText, statusText;
        private readonly List<Button> tabs = new();
        private RectTransform tabRow;
        private MenuEntry tabEntry;
        private Button previousTab, nextTab;
        private ScrollRect scroll;
        private RectTransform content;
        private Button actionButton;
        private Text actionLabel;
        private MenuNavigator bracketNavigator;
        private Text endName, endPosition;
        private RectTransform endMiddle, endMoney;
        // Fim do torneio (720x1280 a partir do centro): título e nome presos em cima; troféu, colocação, tabela de moedas
        // e a linha de pontos no meio; Dobrar, Ver chave e Menu presos embaixo, com o mesmo vão (20) entre eles.
        private const float EndTableTop = 65f;
        private const float EndInfoGap = 10f;
        private const float EndInfoHeight = 56f;
        private Button doublePrize;
        private Image endTrophy;

        public void Configure(MenuScreen menuScreen, Immersive.Audio.Authoring.AudioSfxCueAsset fireworksCue = null)
        {
            menu = menuScreen;
            fireworksSound = fireworksCue;
        }

        /// <summary>Jogar → Torneio com um torneio em andamento: pergunta se continua ou começa outro.</summary>
        public void OpenAsk()
        {
            Build();
            bool league = Tournament.LeagueMode;
            askTitle.text = Txt.Get(league ? "Liga em andamento" : "Torneio em andamento");
            askQuestion.text = Txt.Get(league ? "Continuar a liga guardada ou começar outra?\nComeçar outra abandona a guardada."
                : "Continuar o torneio guardado ou começar outro?\nComeçar outro abandona o guardado.");
            askNewLabel.text = Txt.Get(league ? "Nova liga" : "Novo torneio");
            ShowPage(askPage);
        }

        /// <summary>
        /// Abre a chave na fase do próximo jogo do jogador; com o torneio terminado (e acabou de terminar, voltando do
        /// Resultado), abre o fim do torneio.
        /// </summary>
        public void Open()
        {
            Build();
            if (!Tournament.Run.exists)
            {
                Back();
                return;
            }
            if (!Tournament.InProgress) ShowEnd();
            else ShowBracket();
        }

        private void Back()
        {
            if (menu != null) menu.ShowMode();
        }

        private void Continue() => ShowBracket();

        private void NewTournament()
        {
            if (menu == null) return;
            if (Tournament.LeagueMode) menu.NewLeague();
            else menu.NewTournament();
        }

        private void Play()
        {
            if (menu != null) menu.PlayTournamentMatch();
        }

        private void Update()
        {
            if (!built || bracketPage == null || !bracketPage.activeSelf) return;
            float stick = 0f;
            foreach (var gamepad in Gamepad.all)
            {
                if (gamepad.leftShoulder.wasPressedThisFrame) ShowTab(tab - 1);
                if (gamepad.rightShoulder.wasPressedThisFrame) ShowTab(tab + 1);
                float y = gamepad.rightStick.y.ReadValue();
                if (Mathf.Abs(y) > Mathf.Abs(stick)) stick = y;
            }
            if (Mathf.Abs(stick) > 0.2f) ScrollBy(-stick * StickScrollSpeed * Time.unscaledDeltaTime);
        }

        private void ScrollBy(float amount)
        {
            float overflow = content.rect.height - scroll.viewport.rect.height;
            if (overflow <= 0f) return;
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(content.anchoredPosition.y + amount, 0f, overflow));
        }

        private void ShowPage(GameObject page)
        {
            foreach (var other in new[] { askPage, bracketPage, endPage })
                if (other != null) other.SetActive(other == page);
        }

        // ---- Chave ----

        private void ShowBracket()
        {
            ShowPage(bracketPage);
            var run = Tournament.Run;
            var config = Tournament.Config;
            rounds = Tournament.Rounds;
            titleText.text = Tournament.DisplayName;

            var next = Tournament.PlayerMatch();
            string level = Txt.Get(AiDifficulty.DisplayName((AiLevel)Mathf.Clamp(run.level, 0, AiDifficulty.LevelCount - 1)));
            if (next != null)
            {
                int opponent = next.home == Tournament.Player ? next.away : next.home;
                string id = next.home == Tournament.Player ? "{0} · {1}: contra {2} (em casa)" : "{0} · {1}: contra {2} (fora)";
                statusText.text = Txt.Format(id, level, Tournament.MatchName(next), Tournament.TeamName(opponent));
            }
            else statusText.text = $"{level} · {Tournament.PositionText(run)}";

            actionLabel.text = Txt.Get(next != null ? "Jogar" : "Resultado");
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(next != null ? (UnityAction)Play : ShowEnd);

            BuildTabs(config);
            int first = 0;
            if (config.IsLeague) first = 0;
            else if (next != null && next.groupStage) first = 0;
            else
            {
                int round = next != null ? next.round : Tournament.CurrentRound();
                // Copa com o mata-mata ainda sem jogos: fica nos grupos.
                if (config.HasGroups && Tournament.MatchesOf(0).Count == 0) round = -1;
                first = tabInfos.FindIndex(t => t.kind == TabKind.Knockout && t.round == round);
                if (first < 0) first = 0;
            }
            ShowTab(first);
        }

        private void BuildTabs(TournamentConfig config)
        {
            foreach (var old in tabs) Destroy(old.gameObject);
            tabs.Clear();
            tabInfos.Clear();
            if (config.IsLeague)
            {
                tabInfos.Add((TabKind.Table, 0, Txt.Get("Tabela")));
                tabInfos.Add((TabKind.Matchdays, 0, Txt.Get("Rodadas")));
            }
            else
            {
                if (config.HasGroups) tabInfos.Add((TabKind.Groups, 0, Txt.Get("Grupos")));
                for (int i = 0; i < rounds; i++) tabInfos.Add((TabKind.Knockout, i, Tournament.TabName(i, rounds)));
            }
            var areas = new List<RectTransform>();
            int count = tabInfos.Count;
            float spacing = Mathf.Min(TabSpacing, 680f / Mathf.Max(1, count));
            var size = new Vector2(Mathf.Min(TabSize.x, spacing - 8f), TabSize.y);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                float x = (i - (count - 1) * 0.5f) * spacing;
                var button = CreateButton(tabRow, $"Aba {i}", tabInfos[i].name, new Vector2(x, 0f), size, () => ShowTab(index));
                button.GetComponentInChildren<Text>().fontSize = 26;
                tabs.Add(button);
                areas.Add((RectTransform)button.transform);
            }
            tabEntry.Configure(null, previousTab, nextTab, areas.ToArray());
        }

        private void ShowTab(int index)
        {
            if (tabInfos.Count == 0) return;
            tab = Mathf.Clamp(index, 0, tabInfos.Count - 1);
            for (int i = 0; i < tabs.Count; i++)
                ButtonSkin.Apply(tabs[i], i == tab ? ButtonStyle.Yellow : ButtonStyle.Green);
            FillList();
        }

        private void FillList()
        {
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            var info = tabInfos[tab];
            float scrollTo = 0f;
            float y = info.kind switch
            {
                TabKind.Groups => FillGroups(),
                TabKind.Table => FillTable(0, 0f, false),
                TabKind.Matchdays => FillMatchdays(out scrollTo),
                _ => FillKnockout(info.round)
            };
            content.sizeDelta = new Vector2(0f, y);
            scroll.velocity = Vector2.zero;
            float overflow = Mathf.Max(0f, y - scroll.viewport.rect.height);
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrollTo, 0f, overflow));
        }

        private float FillKnockout(int round)
        {
            float width = ListSize.x - 2f * ListPadding;
            float y = 0f;
            var matches = Tournament.MatchesOf(round);
            if (matches.Count == 0)
            {
                var empty = CreateText(content, "Vazio", Txt.Get("Os jogos desta fase saem quando a fase anterior terminar."), 30,
                    FontStyle.Normal, Color.white, Vector2.zero, new Vector2(width - 40f, 200f));
                PlaceTop(empty.rectTransform, 0f, 200f);
                y = 200f;
            }

            bool finalRound = round == rounds - 1;
            foreach (var match in matches)
            {
                if (finalRound)
                {
                    var label = CreateText(content, "Nome do jogo", Txt.Get(match.third ? "Disputa de 3º lugar" : "Final"), 30,
                        FontStyle.Bold, HighlightColor, Vector2.zero, Vector2.zero);
                    label.alignment = TextAnchor.LowerLeft;
                    PlaceTop(label.rectTransform, y, LabelHeight);
                    y += LabelHeight;
                }
                BuildCard(match, y);
                y += CardHeight + CardGap;
            }
            return y;
        }

        /// <summary>Copa: cada grupo (o do jogador primeiro) com a tabela e os jogos.</summary>
        private float FillGroups()
        {
            float y = 0f;
            int groups = Tournament.GroupCount();
            int mine = Tournament.PlayerGroup();
            var order = new List<int>();
            if (mine >= 0) order.Add(mine);
            for (int g = 0; g < groups; g++)
                if (g != mine) order.Add(g);
            foreach (int g in order)
            {
                var label = CreateText(content, "Grupo", Tournament.GroupName(g), 32, FontStyle.Bold, HighlightColor, Vector2.zero, Vector2.zero);
                label.alignment = TextAnchor.LowerLeft;
                PlaceTop(label.rectTransform, y, LabelHeight);
                y += LabelHeight;
                y = FillTable(g, y, true);
                foreach (var match in Tournament.GroupMatches(g, -1)) y = BuildLine(match, y);
                y += GroupGap;
            }
            return y;
        }

        /// <summary>Liga: todas as rodadas; devolve em <paramref name="current"/> onde começa a rodada atual.</summary>
        private float FillMatchdays(out float current)
        {
            float y = 0f;
            current = 0f;
            int now = Tournament.CurrentMatchday();
            int days = Tournament.Matchdays();
            for (int day = 0; day < days; day++)
            {
                if (day == now) current = y;
                var label = CreateText(content, "Rodada", Txt.Format("Rodada {0}", day + 1), 30, FontStyle.Bold,
                    day == now ? HighlightColor : Color.white, Vector2.zero, Vector2.zero);
                label.alignment = TextAnchor.LowerLeft;
                PlaceTop(label.rectTransform, y, LabelHeight);
                y += LabelHeight;
                foreach (var match in Tournament.GroupMatches(-1, day)) y = BuildLine(match, y);
                y += GroupGap * 0.5f;
            }
            return y;
        }

        /// <summary>
        /// Tabela de um grupo (ou da liga): posição, cor, nome, J, V, E, D, SG e P; o jogador em destaque e, na copa, os
        /// classificados com fundo verde.
        /// </summary>
        private float FillTable(int group, float y, bool markQualifiers)
        {
            var table = Tournament.Table(group);
            int qualifiers = markQualifiers ? Tournament.Config.Qualifiers : 0;
            BuildTableRow(null, 0, y, false);
            y += LineHeight;
            for (int i = 0; i < table.Count; i++)
            {
                BuildTableRow(table[i], i + 1, y, i < qualifiers);
                y += LineHeight;
            }
            return y + 8f;
        }

        private static readonly string[] TableColumns = { "J", "V", "E", "D", "SG", "P" };
        private const float NumberWidth = 50f;

        /// <summary>Uma linha da tabela (<paramref name="row"/> nulo: o cabeçalho).</summary>
        private void BuildTableRow(Tournament.Standing row, int position, float top, bool qualified)
        {
            var line = CreateRect(content, row == null ? "Cabeçalho" : $"Linha {position}", Vector2.zero, Vector2.zero);
            PlaceTop(line, top, LineHeight);
            bool player = row != null && row.team == Tournament.Player;
            if (row != null && (player || qualified))
            {
                var background = line.gameObject.AddComponent<Image>();
                background.color = player ? PlayerCardColor : QualifiedColor;
                background.raycastTarget = false;
            }
            Color color = row == null ? LoserColor : player ? HighlightColor : Color.white;
            int size = 24;

            if (row != null)
            {
                var number = CreateText(line, "Posição", position.ToString(), size, FontStyle.Bold, color, Vector2.zero, Vector2.zero);
                Stretch(number.rectTransform, Vector2.zero, new Vector2(0f, 1f), 0f);
                number.rectTransform.offsetMax = new Vector2(40f, 0f);

                var data = Tournament.TeamOf(row.team);
                var chip = CreateRect(line, "Cor", Vector2.zero, new Vector2(26f, 26f));
                chip.anchorMin = chip.anchorMax = new Vector2(0f, 0.5f);
                chip.anchoredPosition = new Vector2(60f, 0f);
                var outer = chip.gameObject.AddComponent<Image>();
                int uniform = player ? MatchSession.UniformChoice(TeamSide.Bottom) : 0;
                outer.color = data.PrimaryOf(uniform);
                outer.raycastTarget = false;
                var inner = CreateRect(chip, "Cor 2", Vector2.zero, new Vector2(10f, 10f)).gameObject.AddComponent<Image>();
                inner.color = data.SecondaryOf(uniform);
                inner.raycastTarget = false;

                var name = CreateText(line, "Nome", data.TeamName, size, player ? FontStyle.Bold : FontStyle.Normal, color, Vector2.zero, Vector2.zero);
                name.alignment = TextAnchor.MiddleLeft;
                Stretch(name.rectTransform, Vector2.zero, Vector2.one, 0f);
                name.rectTransform.offsetMin = new Vector2(84f, 0f);
                name.rectTransform.offsetMax = new Vector2(-NumberWidth * TableColumns.Length, 0f);
            }

            int[] values = row == null ? null
                : new[] { row.played, row.won, row.drawn, row.lost, row.GoalDifference, row.Points };
            for (int i = 0; i < TableColumns.Length; i++)
            {
                string text = row == null ? Txt.Get(TableColumns[i]) : values[i].ToString();
                bool points = i == TableColumns.Length - 1;
                var cell = CreateText(line, TableColumns[i], text, size, points ? FontStyle.Bold : FontStyle.Normal, color,
                    Vector2.zero, Vector2.zero);
                cell.rectTransform.anchorMin = new Vector2(1f, 0f);
                cell.rectTransform.anchorMax = new Vector2(1f, 1f);
                cell.rectTransform.pivot = new Vector2(1f, 0.5f);
                cell.rectTransform.sizeDelta = new Vector2(NumberWidth, 0f);
                cell.rectTransform.anchoredPosition = new Vector2(-NumberWidth * (TableColumns.Length - 1 - i), 0f);
            }
        }

        /// <summary>Um jogo numa linha: "Mandante 2 x 1 Visitante" (sem jogar: "x"); o do jogador em destaque.</summary>
        private float BuildLine(SaveData.TournamentMatch match, float top)
        {
            var line = CreateRect(content, "Jogo", Vector2.zero, Vector2.zero);
            PlaceTop(line, top, LineHeight);
            bool player = match.Has(Tournament.Player);
            if (player)
            {
                var background = line.gameObject.AddComponent<Image>();
                background.color = PlayerCardColor;
                background.raycastTarget = false;
            }
            Color color = player ? HighlightColor : Color.white;
            const float scoreWidth = 110f;

            var home = CreateText(line, "Mandante", Tournament.TeamName(match.home), 24, FontStyle.Normal, color, Vector2.zero, Vector2.zero);
            home.alignment = TextAnchor.MiddleRight;
            Stretch(home.rectTransform, Vector2.zero, new Vector2(0.5f, 1f), 0f);
            home.rectTransform.offsetMax = new Vector2(-scoreWidth * 0.5f, 0f);

            string goals = match.played ? $"{match.homeGoals} x {match.awayGoals}" : "x";
            if (match.played && match.walkover) goals += " W.O.";
            var score = CreateText(line, "Placar", goals, 24, FontStyle.Bold, color, Vector2.zero, new Vector2(scoreWidth, LineHeight));
            score.rectTransform.anchorMin = score.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            var away = CreateText(line, "Visitante", Tournament.TeamName(match.away), 24, FontStyle.Normal, color, Vector2.zero, Vector2.zero);
            away.alignment = TextAnchor.MiddleLeft;
            Stretch(away.rectTransform, new Vector2(0.5f, 0f), Vector2.one, 0f);
            away.rectTransform.offsetMin = new Vector2(scoreWidth * 0.5f, 0f);
            return top + LineHeight;
        }

        /// <summary>Um jogo: mandante em cima, visitante embaixo, cada um com a cor do time, o nome e os gols.</summary>
        private void BuildCard(SaveData.TournamentMatch match, float top)
        {
            var card = CreateRect(content, $"Jogo {match.order + 1}", Vector2.zero, Vector2.zero);
            PlaceTop(card, top, CardHeight);
            var background = card.gameObject.AddComponent<Image>();
            background.color = match.Has(Tournament.Player) ? PlayerCardColor : CardColor;
            background.raycastTarget = false;

            float rowHeight = CardHeight * 0.5f;
            BuildTeamRow(card, match, true, 0f, rowHeight);
            BuildTeamRow(card, match, false, rowHeight, rowHeight);
        }

        private void BuildTeamRow(RectTransform card, SaveData.TournamentMatch match, bool home, float top, float height)
        {
            int team = home ? match.home : match.away;
            var data = Tournament.TeamOf(team);
            bool player = team == Tournament.Player;
            bool lost = match.played && match.Winner != team;

            var row = CreateRect(card, home ? "Mandante" : "Visitante", Vector2.zero, Vector2.zero);
            PlaceTop(row, top, height);

            // Cor do time: a principal com um miolo da segunda.
            var chip = CreateRect(row, "Cor", Vector2.zero, new Vector2(40f, 40f));
            chip.anchorMin = chip.anchorMax = new Vector2(0f, 0.5f);
            chip.anchoredPosition = new Vector2(36f, 0f);
            // Uniforme do jogo: o jogador com o que escolheu; os outros com o que não fica parecido com o adversário
            // (entre dois times da IA, o mandante de Uniforme 1).
            int opponentTeam = home ? match.away : match.home;
            var opponent = Tournament.TeamOf(opponentTeam);
            int playerUniform = MatchSession.UniformChoice(TeamSide.Bottom);
            int uniform = player ? playerUniform
                : opponentTeam == Tournament.Player ? data.AutoUniform(opponent.PrimaryOf(playerUniform))
                : home ? 0 : data.AutoUniform(opponent.PrimaryOf(0));
            var outer = chip.gameObject.AddComponent<Image>();
            outer.color = data.PrimaryOf(uniform);
            outer.raycastTarget = false;
            var inner = CreateRect(chip, "Cor 2", Vector2.zero, new Vector2(16f, 16f)).gameObject.AddComponent<Image>();
            inner.color = data.SecondaryOf(uniform);
            inner.raycastTarget = false;

            Color color = player ? HighlightColor : lost ? LoserColor : Color.white;
            var name = CreateText(row, "Nome", data.TeamName, 30, match.played && !lost ? FontStyle.Bold : FontStyle.Normal, color,
                Vector2.zero, Vector2.zero);
            name.alignment = TextAnchor.MiddleLeft;
            Stretch(name.rectTransform, Vector2.zero, new Vector2(0.75f, 1f), 0f);
            name.rectTransform.offsetMin = new Vector2(76f, 0f);

            string goals = "–";
            if (match.played)
            {
                goals = (home ? match.homeGoals : match.awayGoals).ToString();
                if (match.HasPenalties) goals += $" ({(home ? match.homePenalties : match.awayPenalties)})";
                if (match.walkover && lost) goals += " W.O.";
            }
            var score = CreateText(row, "Gols", goals, 30, FontStyle.Bold, color, Vector2.zero, Vector2.zero);
            score.alignment = TextAnchor.MiddleRight;
            Stretch(score.rectTransform, new Vector2(0.6f, 0f), Vector2.one, 0f);
            score.rectTransform.offsetMax = new Vector2(-20f, 0f);
        }

        // ---- Fim ----

        private void ShowEnd()
        {
            ShowPage(endPage);
            var run = Tournament.Run;
            var config = Tournament.Config;
            endTitle.text = Txt.Get(Tournament.LeagueMode ? "Fim da liga" : "Fim do torneio");
            bracketLabel.text = Txt.Get(config.IsLeague ? "Ver tabela" : config.HasGroups ? "Ver jogos" : "Ver chave");
            endName.text = Tournament.DisplayName;
            endPosition.text = Tournament.PositionText(run);

            var sprite = run.abandoned ? null : config.TrophyFor(run.position);
            if (sprite == null && !run.abandoned && run.position >= 1 && run.position <= TrophyColors.Length)
                sprite = PlaceholderTrophy(run.position);
            endTrophy.sprite = sprite;
            endTrophy.enabled = sprite != null;

            // Campeão: fogos subindo de baixo, nas cores do Meu time (uniforme 1), como na Abertura.
            bool champion = !run.abandoned && run.position == 1;
            if (champion)
            {
                var uniform = PlayerProfile.Uniform(0);
                fireworks.Colors = new[] { uniform.primary, uniform.secondary };
            }
            fireworks.enabled = champion;

            BuildEndMoney(run);
            bool canDouble = Ads.RewardedAvailable && Tournament.CanDoublePrize;
            doublePrize.gameObject.SetActive(canDouble);
            doublePrize.interactable = true;
        }

        /// <summary>"Dobrar": o pop-up explica; Assistir mostra o anúncio com prêmio e, assistindo, paga o prêmio de novo.</summary>
        private void DoublePrize()
        {
            MessageDialog.Open(Txt.Get("Dobrar prêmio"),
                Txt.Format(Tournament.LeagueMode ? "Assista a um anúncio e ganhe mais {0} moedas, o dobro do prêmio da liga."
                    : "Assista a um anúncio e ganhe mais {0} moedas, o dobro do prêmio do torneio.", Tournament.Run.prize),
                Txt.Get("Assistir"), WatchDoublePrize, Txt.Get("Agora não"));
        }

        private void WatchDoublePrize()
        {
            doublePrize.interactable = false;
            Ads.ShowRewarded(rewarded =>
            {
                if (this == null) return;
                if (rewarded) Tournament.DoublePrize();
                ShowEnd();
            }, Tournament.LeagueMode ? "dobrar_liga" : "dobrar_torneio");
        }

        private static readonly Dictionary<int, Sprite> placeholders = new();

        /// <summary>Taça simples em pixel art (ouro, prata ou bronze) até chegar a arte do troféu.</summary>
        private static Sprite PlaceholderTrophy(int position)
        {
            if (placeholders.TryGetValue(position, out var cached) && cached != null) return cached;
            string[] shape =
            {
                "................",
                "..############..",
                ".#.##########.#.",
                "#..##########..#",
                "#..##########..#",
                ".#.##########.#.",
                "..############..",
                "...##########...",
                "....########....",
                "......####......",
                ".......##.......",
                ".......##.......",
                "......####......",
                "....########....",
                "....########....",
                "................",
            };
            var color = TrophyColors[position - 1];
            var dark = Color.Lerp(color, Color.black, 0.35f);
            var light = Color.Lerp(color, Color.white, 0.45f);
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int row = 0; row < 16; row++)
                for (int x = 0; x < 16; x++)
                {
                    bool filled = shape[row][x] == '#';
                    // Luz à esquerda, sombra à direita (como a luz da mesa).
                    var pixel = !filled ? Color.clear : x == 4 || x == 5 ? light : x >= 10 ? dark : color;
                    texture.SetPixel(x, 15 - row, pixel);
                }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            sprite.name = $"Troféu {position} (provisório)";
            placeholders[position] = sprite;
            return sprite;
        }

        // ---- UI ----

        private void Build()
        {
            if (built) return;
            built = true;
            var root = (RectTransform)transform;
            BuildAsk(root);
            BuildBracket(root);
            BuildEnd(root);
        }

        private void BuildAsk(RectTransform root)
        {
            var page = CreateRect(root, "Torneio em andamento", Vector2.zero, Vector2.zero);
            Stretch(page, Vector2.zero, Vector2.one, 0f);
            askPage = page.gameObject;
            // Título preso em cima, Voltar embaixo (como no painel Jogar); pergunta e escolhas num bloco centrado, vão de 24.
            askTitle = CreateText(page, "Título", "Torneio em andamento", 52, FontStyle.Bold, Color.white, new Vector2(0f, 545f), new Vector2(680f, 90f));
            askQuestion = CreateText(page, "Pergunta", "-", 30, FontStyle.Normal, Color.white, new Vector2(0f, 114f), new Vector2(640f, 140f));
            var go = CreateButton(page, "Continuar", "Continuar", new Vector2(0f, -20f), new Vector2(420f, 90f), Continue, ButtonStyle.Yellow);
            var fresh = CreateButton(page, "Novo torneio", "Novo torneio", new Vector2(0f, -134f), new Vector2(420f, 90f), NewTournament);
            var back = CreateButton(page, "Voltar", "Voltar", new Vector2(0f, -500f), new Vector2(420f, 90f), () => menu.ShowPlay(), ButtonStyle.Red);
            UiKit.PinChildren(page, 300f, -450f);
            var navigator = page.gameObject.AddComponent<MenuNavigator>();
            foreach (var b in new[] { go, back }) LocalizedText.Attach(b.GetComponentInChildren<Text>());
            askNewLabel = fresh.GetComponentInChildren<Text>();
            navigator.Configure(new[] { Entry(go), Entry(fresh), Entry(back) }, back);
        }

        private void BuildBracket(RectTransform root)
        {
            var page = CreateRect(root, "Chave", Vector2.zero, Vector2.zero);
            Stretch(page, Vector2.zero, Vector2.one, 0f);
            bracketPage = page.gameObject;

            titleText = CreateText(page, "Título", "Torneio", 52, FontStyle.Bold, Color.white, new Vector2(0f, 545f), new Vector2(680f, 90f));
            statusText = CreateText(page, "Situação", "-", 28, FontStyle.Normal, HighlightColor, new Vector2(0f, StatusY), new Vector2(680f, StatusHeight));

            tabRow = CreateRect(page, "Abas", new Vector2(0f, TabY), new Vector2(680f, TabSize.y));
            previousTab = CreateHiddenButton(tabRow, "Aba anterior", () => ShowTab(tab - 1));
            nextTab = CreateHiddenButton(tabRow, "Próxima aba", () => ShowTab(tab + 1));
            tabEntry = tabRow.gameObject.AddComponent<MenuEntry>();
            tabEntry.Configure(null, previousTab, nextTab, tabRow);

            var panel = CreateRect(page, "Lista", ListCenter, ListSize).gameObject.AddComponent<Image>();
            var panelSprite = ButtonArt.Find(ButtonSkin.HudPanelName);
            if (panelSprite != null)
            {
                panel.sprite = panelSprite;
                panel.type = Image.Type.Sliced;
            }
            else panel.color = PanelColor;

            var viewport = CreateRect(panel.transform, "Área", Vector2.zero, Vector2.zero);
            Stretch(viewport, Vector2.zero, Vector2.one, ListPadding);
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = Color.clear;

            content = CreateRect(viewport, "Conteúdo", Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);

            scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            var buttonSize = new Vector2(280f, BracketButtonsHeight);
            var back = CreateButton(page, "Voltar", "Voltar", new Vector2(-160f, BracketButtonsY), buttonSize, Back, ButtonStyle.Red);
            actionButton = CreateButton(page, "Jogar", "Jogar", new Vector2(160f, BracketButtonsY), buttonSize, Play, ButtonStyle.Yellow);
            UiKit.StretchVertical((RectTransform)panel.transform, ListTop, ListBottom);
            UiKit.PinChildren(page, 300f, -450f);
            actionLabel = actionButton.GetComponentInChildren<Text>();
            LocalizedText.Attach(back.GetComponentInChildren<Text>());

            bracketNavigator = page.gameObject.AddComponent<MenuNavigator>();
            bracketNavigator.Configure(new[] { tabEntry, Entry(back), Entry(actionButton) }, back, 2);
        }

        /// <summary>Tabela de moedas do fim (partidas, prêmio, patrocínio, total e saldo) e, embaixo, pontos da semana e músicas novas.</summary>
        private void BuildEndMoney(SaveData.TournamentRun run)
        {
            if (endMoney != null) Destroy(endMoney.gameObject);
            endMoney = CreateRect(endMiddle, "Moedas", Vector2.zero, Vector2.zero);

            int prize = run.prizeDoubled ? run.prize * 2 : run.prize;
            var rows = new List<CoinTable.Row> { CoinTable.Line(Txt.Get("Moedas das partidas"), CoinTable.Plus(run.matchCoins)) };
            if (run.prize > 0)
                rows.Add(CoinTable.Line(Txt.Get(run.prizeDoubled ? "Prêmio em dobro" : "Prêmio"), CoinTable.Plus(prize)));
            if (run.prize > 0 && !run.abandoned)
                rows.Add(run.prizeBonus > 0 ? CoinTable.Line(Txt.Get("Bônus de patrocínio"), CoinTable.Plus(run.prizeBonus))
                    : CoinTable.Dim(Txt.Get("Patrocínio (não ativado)"), "0"));
            rows.Add(CoinTable.Separator());
            rows.Add(CoinTable.Strong(Txt.Get("Total ganho"), CoinTable.Plus(run.matchCoins + prize + run.prizeBonus), HighlightColor, CoinTable.TotalColor));
            rows.Add(CoinTable.Strong(Txt.Get("Saldo"), Shop.Coins.ToString(), Color.white, CoinTable.BalanceColor));
            var table = CoinTable.Build(endMoney, EndTableTop, rows);

            var info = new List<string> { Txt.Format("Pontos da semana: {0} ({1} torneios)", WeeklyRanking.Points, WeeklyRanking.Tournaments) };
            foreach (var song in Tournament.NewRadioSongs)
                info.Add(Txt.Format("Nova música no rádio: {0}!", Radio.NameOf(song)));
            float infoTop = EndTableTop - table.sizeDelta.y - EndInfoGap;
            CreateText(endMoney, "Pontos e novidades", string.Join("\n", info), 24, FontStyle.Normal, new Color(1f, 1f, 1f, 0.85f),
                new Vector2(0f, infoTop - EndInfoHeight * 0.5f), new Vector2(640f, EndInfoHeight));
        }

        private void BuildEnd(RectTransform root)
        {
            var page = CreateRect(root, "Fim do torneio", Vector2.zero, Vector2.zero);
            Stretch(page, Vector2.zero, Vector2.one, 0f);
            endPage = page.gameObject;

            endTitle = CreateText(page, "Título", "Fim do torneio", 56, FontStyle.Bold, Color.white, new Vector2(0f, 520f), new Vector2(680f, 100f));
            endName = CreateText(page, "Torneio", "-", 34, FontStyle.Normal, Color.white, new Vector2(0f, 445f), new Vector2(680f, 50f));
            // Bloco do meio: fica centrado (o topo e o fundo se afastam igual em telas mais altas).
            endMiddle = CreateRect(page, "Meio", Vector2.zero, Vector2.zero);
            var trophy = CreateRect(endMiddle, "Troféu", new Vector2(0f, 280f), new Vector2(260f, 260f));
            endTrophy = trophy.gameObject.AddComponent<Image>();
            endTrophy.preserveAspect = true;
            endTrophy.raycastTarget = false;
            endPosition = CreateText(endMiddle, "Colocação", "-", 56, FontStyle.Bold, HighlightColor, new Vector2(0f, 115f), new Vector2(680f, 64f));
            doublePrize = CreateButton(page, "Dobrar prêmio", "Dobrar prêmio", new Vector2(0f, -340f), new Vector2(420f, 80f), DoublePrize,
                ButtonStyle.Yellow);
            LocalizedText.Attach(doublePrize.GetComponentInChildren<Text>());

            var bracket = CreateButton(page, "Ver chave", "Ver chave", new Vector2(0f, -440f), new Vector2(420f, 80f), ShowBracket);
            var toMenu = CreateButton(page, "Menu", "Menu", new Vector2(0f, -540f), new Vector2(420f, 80f), Back, ButtonStyle.Yellow);
            UiKit.PinChildren(page, 400f, -300f);
            var navigator = page.gameObject.AddComponent<MenuNavigator>();
            bracketLabel = bracket.GetComponentInChildren<Text>();
            LocalizedText.Attach(toMenu.GetComponentInChildren<Text>());
            navigator.Configure(new[] { Entry(doublePrize), Entry(bracket), Entry(toMenu) }, toMenu, 2);

            fireworks = page.gameObject.AddComponent<TitleFireworks>();
            fireworks.Configure(fireworksSound);
            fireworks.enabled = false;
        }

        private static MenuEntry Entry(Button button)
        {
            var entry = button.gameObject.AddComponent<MenuEntry>();
            entry.Configure(button);
            return entry;
        }

        private static void PlaceTop(RectTransform rect, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(0f, height);
        }

        private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, float inset)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static RectTransform CreateRect(Transform parent, string objectName, Vector2 position, Vector2 size) =>
            UiKit.CreateRect(parent, objectName, position, size);

        private static Text CreateText(Transform parent, string objectName, string text, int size, FontStyle style, Color color,
            Vector2 position, Vector2 box) =>
            UiKit.CreateText(parent, objectName, text, size, style, color, position, box, bestFitMin: 14);

        private static Button CreateButton(Transform parent, string objectName, string label, Vector2 position, Vector2 size, UnityAction action,
            ButtonStyle style = ButtonStyle.Green) =>
            UiKit.CreateButton(parent, objectName, label, position, size, action, style, bestFitMin: 14);

        /// <summary>Botão sem imagem nem clique: só para o teclado/controle apertar (MenuEntry).</summary>
        private static Button CreateHiddenButton(Transform parent, string objectName, UnityAction action) =>
            UiKit.CreateHiddenButton(parent, objectName, action);
    }
}
