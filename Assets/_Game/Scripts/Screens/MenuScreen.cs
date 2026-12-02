using Immersive.Framework.GameFlow;
using UnityEngine;
using UnityEngine.UI;

namespace FutebolDeBotao
{
    /// <summary>Opções da partida que aparecem no Menu, na ordem das linhas da tela.</summary>
    public enum MatchOptionKind
    {
        Duration,
        Difficulty,
        Discs,
        Goalkeeper,
        Touches,
        GoalAfterWall,
        AimAssist,
        Fouls,
        ExtraTime,
        Penalties,
        /// <summary>Saiu das Opções (agora na tela Configurações); a linha continua montada, mas fica escondida.</summary>
        Music,
        /// <summary>Só nas Opções do torneio: quantos times na chave (um asset de torneio por tamanho).</summary>
        TournamentSize,
        /// <summary>Só nas Opções da liga: 1 ou 2 turnos.</summary>
        LeagueLegs
    }

    /// <summary>
    /// Menu: a primeira tela tem Meu time, Loja, Configurações, Desafios, Ranking, Conquistas, Patrocínio, Jogar e Sair (Estatísticas na aba Carreira do Meu time). Jogar abre a escolha entre Torneio, Liga, Partida única
    /// (contra a IA), Dois jogadores e Tutorial. O Torneio (e a Liga) continua o guardado ou monta um novo (Controles, Opções do torneio e a
    /// chave, <see cref="TournamentScreen"/>); nas outras, escolhido o modo, abre os Controles (só com mais de um dispositivo), as Opções da partida (com a dificuldade da IA só em Um jogador), depois a Seleção de times, e
    /// "Jogar" põe os jogadores na sessão e pede a Route da Partida.
    /// As opções editam a cópia da sessão (MatchSession), não o asset padrão.
    /// </summary>
    public sealed class MenuScreen : MonoBehaviour
    {
        private static readonly int[] Durations = { 3, 5, 8, 10 };
        private static readonly int[] ExtraTimes = { 0, 50, 100 };
        /// <summary>Distância entre as linhas das Opções; sem a Dificuldade, as de baixo sobem uma linha.</summary>
        public const float OptionRowSpacing = 78f;
        /// <summary>Altura em que a linha 0 é montada no Criar telas (as outras descem um passo cada).</summary>
        public const float OptionFirstY = 300f;
        /// <summary>Centro do bloco de linhas das Opções: meio do espaço entre o modo (base em ~445) e os botões (topo em ~-470).</summary>
        private const float OptionsMiddleY = -15f;

        /// <summary>Ordem das linhas nas Opções: no torneio/liga, o tamanho e os turnos vêm primeiro.</summary>
        public static readonly MatchOptionKind[] OptionOrder =
        {
            MatchOptionKind.TournamentSize, MatchOptionKind.LeagueLegs, MatchOptionKind.Duration, MatchOptionKind.Difficulty,
            MatchOptionKind.Discs, MatchOptionKind.Goalkeeper, MatchOptionKind.Touches, MatchOptionKind.GoalAfterWall,
            MatchOptionKind.AimAssist, MatchOptionKind.Fouls, MatchOptionKind.ExtraTime, MatchOptionKind.Penalties, MatchOptionKind.Music
        };

        [SerializeField] private MatchOptions defaults;
        [SerializeField] private RouteRequestTrigger matchRoute;
        [SerializeField] private GameObject modePanel;
        [SerializeField] private GameObject optionsPanel;
        [Tooltip("Escolha entre Um jogador e Dois jogadores (botão Jogar). Vazio: os botões ficam na primeira tela.")]
        [SerializeField] private GameObject playPanel;
        [Tooltip("Tela Meu time (botão na primeira tela do Menu).")]
        [SerializeField] private ProfileScreen profile;

        /// <summary>Artes da prévia da mesa (as do Meu time), para as miniaturas da Loja.</summary>
        public Sprite[] TableSprites => profile != null ? profile.TableSprites : null;
        [Tooltip("Tela Loja (botão na primeira tela do Menu).")]
        [SerializeField] private ShopScreen shop;
        [SerializeField] private TeamSelectionScreen selection;
        [Tooltip("Tela Controles: cada jogador escolhe o dispositivo. Vazio: pula direto para as Opções.")]
        [SerializeField] private DeviceSelectionScreen devices;
        [Tooltip("Tela do Torneio: a chave e o fim do torneio.")]
        [SerializeField] private TournamentScreen tournament;
        [Tooltip("Mostra nas Opções o modo escolhido.")]
        [SerializeField] private Text modeLabel;
        [Tooltip("Acerta quem está na sessão (Jogador 1 contra a IA). Vazio: a partida lê o mouse/teclado direto.")]
        [SerializeField] private MenuPlayers players;
        [Tooltip("Um texto de valor por opção, na ordem de MatchOptionKind.")]
        [SerializeField] private Text[] valueLabels = new Text[0];
        [Tooltip("Uma linha por opção, na ordem de MatchOptionKind.")]
        [SerializeField] private RectTransform[] optionRows = new RectTransform[0];

        [Tooltip("Botão Desafios da primeira tela (ganha a bolinha de aviso quando há prêmio para pegar).")]
        [SerializeField] private Button challengesButton;

        [Tooltip("Patrocínio da primeira tela (textos e bônus atualizados pelo MenuScreen).")]
        [SerializeField] private Button sponsorButton;
        [Tooltip("Botões só com ícone da primeira tela: Loja, Configurações, Ranking e Conquistas.")]
        [SerializeField] private Button[] iconButtons = new Button[0];

        [Tooltip("Pergunta \"Quer aprender a jogar?\" no primeiro Jogar (Sim abre o tutorial).")]
        [SerializeField] private GameObject tutorialAsk;

        private bool devicesShown;
        /// <summary>O caminho dos Controles termina no tutorial (sem Opções nem Seleção de times).</summary>
        private bool tutorialFlow;

        public void Configure(MatchOptions defaultOptions, RouteRequestTrigger match, GameObject modeRoot, GameObject optionsRoot,
            Text mode, Text[] values, RectTransform[] rows)
        {
            optionRows = rows;
            defaults = defaultOptions;
            matchRoute = match;
            modePanel = modeRoot;
            optionsPanel = optionsRoot;
            modeLabel = mode;
            valueLabels = values;
        }

        private void Start()
        {
            // Voltou de uma partida: as opções voltam a ser as da sessão; torneio que ficou no meio vira abandono.
            Tutorial.Leave();
            MatchSession.LeaveTournament();
            MatchSession.TournamentSetup = false;
            Tournament.ResolveLeftover();
            if (MatchSession.OpenTournament && tournament != null)
            {
                MatchSession.OpenTournament = false;
                ShowTournament();
            }
            else ShowMode();
            Refresh();
            // Primeira abertura (onde há anúncios): pergunta o ano de nascimento, por cima do Menu.
            AgeScreen.Open();
            Ads.ShowBanner(this);
            BannerSpace.Attach(this);
            CreateVersionLabel();
            CreateChallengesBadge();
            CreateMenuIcons();
            CreateSponsorTexts();
            Challenges.Changed += UpdateChallengesBadge;
        }

        private void OnDestroy()
        {
            Ads.HideBanner(this);
            Challenges.Changed -= UpdateChallengesBadge;
        }

        /// <summary>"v1.0.0" no canto de baixo à esquerda (versão do Player Settings). Criado depois do BannerSpace, para
        /// ficar sempre no canto da tela.</summary>
        private Text versionLabel;

        private void CreateVersionLabel()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var text = versionLabel = UiKit.CreateText(canvas.rootCanvas.transform, "Versão", "v" + Application.version, 18, FontStyle.Normal,
                Color.white, Vector2.zero, new Vector2(200f, 26f));
            text.alignment = TextAnchor.LowerLeft;
            text.raycastTarget = false;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(14f, 10f);
        }

        // ---- Patrocínio, Ranking e Conquistas ----

        private Text sponsorTitle;
        private Button quitButton;
        /// <summary>Lugar do Sair ao lado do Patrocínio (sem Patrocínio ele vai para o meio).</summary>
        private float quitX;
        private float sponsorRefresh;

        public void SetMenuButtons(Button sponsor, Button quit, Button shop, Button settings, Button ranking, Button achievements)
        {
            sponsorButton = sponsor;
            quitButton = quit;
            iconButtons = new[] { shop, settings, ranking, achievements };
        }

        /// <summary>"Patrocínio": o pop-up do bônus (progresso dos 3 anúncios ou o tempo que falta).</summary>
        public void ShowSponsor() => SponsorDialog.Open(RefreshSponsor);

        /// <summary>Coroa: o ranking semanal do Play Games (entra antes, se precisar).</summary>
        public void ShowRanking() => OpenPlayGames(PlayGames.ShowLeaderboard);

        /// <summary>Troféu: as conquistas do Play Games (entra antes, se precisar).</summary>
        public void ShowAchievements() => OpenPlayGames(PlayGames.ShowAchievements);

        private static void OpenPlayGames(System.Action show)
        {
            const string title = "Google Play Games";
            if (!PlayGames.Supported)
            {
                MessageDialog.Open(title, Txt.Get("O Play Games não está disponível neste aparelho."), Txt.Get("OK"), null);
                return;
            }
            if (PlayGames.SignedIn)
            {
                show();
                return;
            }
            PlayGames.SignIn(true, ok =>
            {
                if (ok) show();
                else MessageDialog.Open(title, Txt.Get("Não deu para entrar"), Txt.Get("OK"), null);
            });
        }

        /// <summary>Ícones dos botões pequenos (provisórios até a arte; ver <see cref="MenuIcons"/>).</summary>
        private void CreateMenuIcons()
        {
            if (iconButtons == null) return;
            string[] names = { MenuIcons.Shop, MenuIcons.Settings, MenuIcons.Ranking, MenuIcons.Achievements };
            for (int i = 0; i < iconButtons.Length && i < names.Length; i++)
            {
                var button = iconButtons[i];
                var sprite = MenuIcons.Get(names[i]);
                if (button == null || sprite == null) continue;
                var rect = (RectTransform)button.transform;
                // Múltiplo exato do tamanho da arte (32 → 64), para os pixels ficarem todos iguais.
                float art = sprite.rect.height;
                float size = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(rect.rect.width, rect.rect.height) * 0.6f / art)) * art;
                var icon = UiKit.CreateImage(button.transform, "Ícone", sprite, Color.white, Vector2.zero, new Vector2(size, size));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                // O ícone afunda e escurece junto com a face, como o texto dos outros botões.
                if (button.TryGetComponent<ButtonSkinText>(out var skin)) skin.UseContent(icon.rectTransform, Color.white);
                else icon.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            }
        }

        /// <summary>O texto do botão vira o título (em cima) e ganha uma linha embaixo.</summary>
        /// <summary>O texto do Patrocínio: uma linha curta (progresso ou tempo do bônus), escrita pelo <see cref="RefreshSponsor"/>.</summary>
        private void CreateSponsorTexts()
        {
            if (quitButton != null) quitX = ((RectTransform)quitButton.transform).anchoredPosition.x;
            if (sponsorButton == null) return;
            sponsorTitle = OverlayUi.Label(sponsorButton);
            if (sponsorTitle == null) return;
            var localized = sponsorTitle.GetComponent<LocalizedText>();
            if (localized != null) Destroy(localized);
            RefreshSponsor();
        }

        private void Update()
        {
            if (sponsorButton == null || !modePanel.activeInHierarchy) return;
            sponsorRefresh -= Time.unscaledDeltaTime;
            if (sponsorRefresh <= 0f) RefreshSponsor();
        }

        /// <summary>Some sem anúncio com prêmio (web); senão "Patrocínio n/3" ou "Bônus +50% ativo" com o tempo que falta.</summary>
        private void RefreshSponsor()
        {
            sponsorRefresh = 1f;
            if (sponsorButton == null || sponsorTitle == null) return;
            bool active = Sponsorship.Active;
            bool shown = active || Ads.RewardedAvailable;
            if (sponsorButton.gameObject.activeSelf != shown) sponsorButton.gameObject.SetActive(shown);
            // Sem Patrocínio, o Sair fica sozinho no meio da linha.
            if (quitButton != null)
            {
                var quit = (RectTransform)quitButton.transform;
                quit.anchoredPosition = new Vector2(shown ? quitX : 0f, quit.anchoredPosition.y);
            }
            if (!shown) return;
            if (active)
            {
                var left = Sponsorship.TimeLeft;
                int hours = (int)left.TotalHours;
                string time = hours > 0 ? Txt.Format("{0}h", hours) : Txt.Format("{0}min", System.Math.Max(1, left.Minutes));
                sponsorTitle.text = Txt.Format("Bônus {0}", time);
            }
            else sponsorTitle.text = Txt.Format("Patrocínio  {0}/{1}", Sponsorship.Progress, Sponsorship.Needed);
        }

        // ---- Desafios ----

        private GameObject challengesBadge;

        public void SetChallengesButton(Button button) => challengesButton = button;

        /// <summary>"Desafios" na primeira tela: abre por cima do Menu.</summary>
        public void ShowChallenges() => ChallengesScreen.Open(UpdateChallengesBadge);

        /// <summary>Bolinha vermelha com "!" no canto do botão Desafios (prêmio esperando o "Pegar").</summary>
        private void CreateChallengesBadge()
        {
            if (challengesButton == null) return;
            var rect = UiKit.CreateRect(challengesButton.transform, "Aviso", Vector2.zero, new Vector2(40f, 40f));
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-6f, -6f);
            UiKit.CreateImage(rect, "Borda", UiKit.Circle, Color.white, Vector2.zero, new Vector2(40f, 40f));
            UiKit.CreateImage(rect, "Bolinha", UiKit.Circle, new Color(0.9f, 0.2f, 0.18f), Vector2.zero, new Vector2(32f, 32f));
            UiKit.CreateText(rect, "!", "!", 24, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(32f, 32f), shadow: false);
            challengesBadge = rect.gameObject;
            UpdateChallengesBadge();
        }

        private void UpdateChallengesBadge()
        {
            if (challengesBadge != null) challengesBadge.SetActive(Challenges.HasRewardToClaim);
        }

        /// <summary>Partida única: contra a IA (nível nas Opções). Você joga com o time de baixo. Abre as Opções.</summary>
        public void PlayOnePlayer()
        {
            tutorialFlow = false;
            MatchSession.VsAi = true;
            MatchSession.TournamentSetup = false;
            OpenDevices();
        }

        /// <summary>Torneio: com um em andamento, a tela dele pergunta se continua; senão monta um novo.</summary>
        public void PlayTournament() => OpenCompetition(false);

        /// <summary>Liga: save separado do torneio; com uma em andamento, a tela pergunta se continua; senão monta uma nova.</summary>
        public void PlayLeague() => OpenCompetition(true);

        private void OpenCompetition(bool league)
        {
            tutorialFlow = false;
            MatchSession.VsAi = true;
            Tournament.LeagueMode = league;
            if (Tournament.InProgress && tournament != null)
            {
                Show(tournament.gameObject);
                tournament.OpenAsk();
            }
            else if (league) NewLeague();
            else NewTournament();
        }

        /// <summary>Liga nova: Controles e as Opções da liga; o "Avançar" sorteia a tabela de jogos.</summary>
        public void NewLeague()
        {
            Tournament.LeagueMode = true;
            MatchSession.VsAi = true;
            MatchSession.TournamentSetup = true;
            OpenDevices();
        }

        /// <summary>Torneio novo: Controles e as Opções do torneio; o "Avançar" sorteia a chave.</summary>
        public void NewTournament()
        {
            Tournament.LeagueMode = false;
            MatchSession.VsAi = true;
            MatchSession.TournamentSetup = true;
            OpenDevices();
        }

        /// <summary>A chave do torneio guardado (ou o fim dele).</summary>
        public void ShowTournament()
        {
            if (tournament == null) return;
            Show(tournament.gameObject);
            tournament.Open();
        }

        /// <summary>"Jogar" na chave: prepara o jogo do jogador e abre a Seleção de times (só esquema e camisas).</summary>
        public void PlayTournamentMatch()
        {
            if (!Tournament.PrepareMatch(defaults)) return;
            ShowSelection();
        }

        public void SetTournament(TournamentScreen tournamentScreen) => tournament = tournamentScreen;

        private bool quitting;

        /// <summary>
        /// Sair: primeiro vira a tela de abertura com "Encerrando..." (some botões, banner e versão), silencia todo o
        /// áudio e grava o save; depois de a tela ser desenhada, fecha. Antes a janela sumia na hora e a música seguia
        /// tocando enquanto o Unity encerrava.
        /// </summary>
        public void QuitApp()
        {
            if (quitting) return;
            quitting = true;
            ShowClosing();
            // Para tudo na hora (o volume geral é reaplicado a cada quadro pelo GameVolume, então não adianta zerar).
            AudioListener.pause = true;
            foreach (var source in FindObjectsByType<AudioSource>()) source.Stop();
            GameSave.Flush();
            StartCoroutine(QuitAfterDraw());
        }

        /// <summary>Esconde os botões da primeira tela (fica título, ícone e logo, como na Abertura) e escreve "Encerrando...".</summary>
        private void ShowClosing()
        {
            Ads.HideBanner(this);
            if (versionLabel != null) versionLabel.gameObject.SetActive(false);
            if (modePanel == null) return;
            foreach (var navigator in modePanel.GetComponentsInChildren<MenuNavigator>()) navigator.enabled = false;
            foreach (var button in modePanel.GetComponentsInChildren<Button>()) button.gameObject.SetActive(false);
            var text = UiKit.CreateText(modePanel.transform, "Encerrando", Txt.Get("Encerrando..."), 36, FontStyle.Normal, Color.white,
                new Vector2(0f, -200f), new Vector2(680f, 120f));
            text.raycastTarget = false;
        }

        /// <summary>Espera a tela "Encerrando..." aparecer (2 quadros) e fecha o aplicativo.</summary>
        private System.Collections.IEnumerator QuitAfterDraw()
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            CloseApp();
        }

        /// <summary>
        /// Fecha o aplicativo (no editor, para o Play). No Android também tira o jogo da lista de apps recentes
        /// (finishAndRemoveTask); sem isso o cartão ficava lá e, tocando nele, o jogo abria do zero.
        /// No navegador o botão nem aparece.
        /// </summary>
        private static void CloseApp()
        {
#if UNITY_EDITOR
            // No editor o Play para, mas o áudio do editor tem de voltar.
            AudioListener.pause = false;
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_ANDROID
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("finishAndRemoveTask");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Futebol de Botão] finishAndRemoveTask falhou: {e.Message}");
            }
            Application.Quit();
#else
            Application.Quit();
#endif
        }

        /// <summary>2 jogadores: cada um no seu dispositivo ou revezando o mesmo. Abre os Controles ou as Opções.</summary>
        public void PlayTwoPlayers()
        {
            tutorialFlow = false;
            MatchSession.VsAi = false;
            MatchSession.TournamentSetup = false;
            OpenDevices();
        }

        /// <summary>Controles, quando há mais de um dispositivo; senão o único fica escolhido e vai para as Opções.</summary>
        private void OpenDevices()
        {
            devicesShown = devices != null && devices.Open();
            if (devicesShown) Show(devices.gameObject);
            else if (tutorialFlow) StartTutorial();
            else ShowOptions();
        }

        /// <summary>Os Controles terminaram: segue para as Opções (ou abre o tutorial).</summary>
        public void ShowOptionsFromDevices()
        {
            if (tutorialFlow) StartTutorial();
            else ShowOptions();
        }

        /// <summary>
        /// "Tutorial" no Jogar (ou "Sim" na pergunta): Controles, se houver mais de um dispositivo, e a partida do
        /// tutorial na primeira lição que falta.
        /// </summary>
        public void PlayTutorial()
        {
            Tutorial.MarkAsked();
            MatchSession.VsAi = true;
            MatchSession.TournamentSetup = false;
            tutorialFlow = true;
            OpenDevices();
        }

        /// <summary>"Agora não" na pergunta do tutorial: não pergunta mais e mostra o Jogar.</summary>
        public void SkipTutorialAsk()
        {
            Tutorial.MarkAsked();
            Show(playPanel != null ? playPanel : modePanel);
        }

        public void SetTutorialAsk(GameObject panel) => tutorialAsk = panel;

        private void StartTutorial()
        {
            tutorialFlow = false;
            Tutorial.Prepare(Tutorial.FirstPending());
            Play();
        }

        /// <summary>"Voltar" nas Opções: volta aos Controles se eles apareceram, senão à escolha do modo.</summary>
        public void BackFromOptions()
        {
            if (devicesShown) OpenDevices();
            else ShowPlay();
        }

        /// <summary>"Jogar" na Seleção de times: põe os jogadores na sessão (com os dispositivos) e vai para a Partida.</summary>
        public void Play()
        {
            if (players != null) players.Prepare(RequestMatch);
            else RequestMatch();
        }

        public void SetDevices(DeviceSelectionScreen deviceSelection) => devices = deviceSelection;


        public void SetPlayPanel(GameObject panel) => playPanel = panel;

        public void SetProfile(ProfileScreen profileScreen) => profile = profileScreen;

        public void SetShop(ShopScreen shopScreen) => shop = shopScreen;

        /// <summary>"Loja" na primeira tela.</summary>
        public void ShowShop()
        {
            if (shop == null) return;
            Show(shop.gameObject);
            shop.Open();
        }

        /// <summary>"Jogar" na primeira tela: a escolha entre Torneio, Partida única e Dois jogadores.</summary>
        public void ShowPlay()
        {
            MatchSession.TournamentSetup = false;
            // Primeira vez: pergunta se quer aprender a jogar.
            if (tutorialAsk != null && Tutorial.ShouldAsk)
            {
                Show(tutorialAsk);
                return;
            }
            Show(playPanel != null ? playPanel : modePanel);
        }

        /// <summary>"Configurações" na primeira tela: abre por cima do Menu.</summary>
        public void ShowSettings() => SettingsScreen.Open();

        /// <summary>"Meu time" na primeira tela.</summary>
        public void ShowProfile()
        {
            if (profile == null) return;
            Show(profile.gameObject);
            profile.Open();
        }

        public void SetPlayers(MenuPlayers menuPlayers) => players = menuPlayers;

        public void SetSelection(TeamSelectionScreen teamSelection) => selection = teamSelection;

        /// <summary>"Avançar" nas Opções: abre a Seleção de times (sem ela, vai direto para a Partida).</summary>
        public void ShowSelection()
        {
            // Opções do torneio novo: sorteia a chave e mostra.
            if (MatchSession.TournamentSetup)
            {
                MatchSession.TournamentSetup = false;
                GameSave.Save("opcoes");
                bool league = Tournament.LeagueMode;
                var config = TournamentConfig.FindAvailable(league ? MatchSession.LeagueId : MatchSession.TournamentId, league)
                             ?? TournamentConfig.Find(MatchSession.TournamentId);
                Tournament.StartNew(config, MatchSession.Options(defaults), MatchSession.AiLevel);
                ShowTournament();
                return;
            }
            if (selection == null)
            {
                Play();
                return;
            }
            Show(selection.gameObject);
            selection.Open();
        }

        private void RequestMatch()
        {
            if (matchRoute != null) matchRoute.RequestRoute();
        }

        public void ShowOptions()
        {
            Show(optionsPanel);
            LayoutRows();
            Refresh();
        }

        /// <summary>"Como jogar": a primeira tela do Menu.</summary>
        public void ShowMode() => Show(modePanel);

        private void Show(GameObject panel)
        {
            foreach (var other in new[] { modePanel, playPanel, optionsPanel, selection != null ? selection.gameObject : null,
                         devices != null ? devices.gameObject : null, profile != null ? profile.gameObject : null, shop != null ? shop.gameObject : null,
                         tournament != null ? tournament.gameObject : null, tutorialAsk })
                if (other != null) other.SetActive(other == panel);
        }

        /// <summary>A Dificuldade só aparece contra a IA; as linhas visíveis ficam uma embaixo da outra.</summary>
        private void LayoutRows()
        {
            bool vsAi = MatchSession.VsAi == true;
            bool tournamentSetup = MatchSession.TournamentSetup;
            // Primeiro decide quais aparecem; depois põe uma embaixo da outra, com o bloco centrado.
            var visible = new System.Collections.Generic.List<int>();
            foreach (var kind in OptionOrder)
            {
                int i = (int)kind;
                if (i >= optionRows.Length) continue;
                var row = optionRows[i];
                if (row == null) continue;
                // Dificuldade só contra a IA; Pênaltis só com goleiro.
                // Torneio: goleiro, prorrogação e pênaltis sempre ligados (não aparecem).
                bool shown = kind != MatchOptionKind.Music &&
                             (vsAi || kind != MatchOptionKind.Difficulty) &&
                             (tournamentSetup || kind != MatchOptionKind.TournamentSize) &&
                             ((tournamentSetup && Tournament.LeagueMode) || kind != MatchOptionKind.LeagueLegs) &&
                             (kind != MatchOptionKind.Penalties || MatchSession.Options(defaults).hasGoalkeeper) &&
                             !(tournamentSetup && kind is MatchOptionKind.Goalkeeper or MatchOptionKind.ExtraTime or MatchOptionKind.Penalties);
                row.gameObject.SetActive(shown);
                if (shown) visible.Add(i);
            }
            // As linhas foram montadas em OptionFirstY - índice * passo; aqui cada uma vai para o seu lugar no bloco.
            float first = OptionsMiddleY + (visible.Count - 1) * OptionRowSpacing * 0.5f;
            for (int slot = 0; slot < visible.Count; slot++)
            {
                int i = visible[slot];
                float built = OptionFirstY - i * OptionRowSpacing;
                optionRows[i].anchoredPosition = new Vector2(0f, first - slot * OptionRowSpacing - built);
            }
        }

        public void Previous(int kind) => Change((MatchOptionKind)kind, -1);

        public void Next(int kind) => Change((MatchOptionKind)kind, 1);

        private void Change(MatchOptionKind kind, int step)
        {
            var options = MatchSession.Options(defaults);
            switch (kind)
            {
                case MatchOptionKind.Duration:
                    int index = System.Array.IndexOf(Durations, options.durationMinutes);
                    if (index < 0) index = 1;
                    options.durationMinutes = Durations[Wrap(index + step, Durations.Length)];
                    break;
                case MatchOptionKind.Difficulty:
                    MatchSession.AiLevel = (AiLevel)Wrap((int)MatchSession.AiLevel + step, AiDifficulty.LevelCount);
                    break;
                case MatchOptionKind.Discs:
                    options.discsPerTeam = options.discsPerTeam == 5 ? 3 : 5;
                    break;
                case MatchOptionKind.Goalkeeper:
                    options.hasGoalkeeper = !options.hasGoalkeeper;
                    LayoutRows();
                    break;
                case MatchOptionKind.ExtraTime:
                    int extra = System.Array.IndexOf(ExtraTimes, options.extraTimePercent);
                    if (extra < 0) extra = 0;
                    options.extraTimePercent = ExtraTimes[Wrap(extra + step, ExtraTimes.Length)];
                    break;
                case MatchOptionKind.Penalties:
                    options.penalties = !options.penalties;
                    break;
                case MatchOptionKind.Touches:
                    options.touchesPerTurn = Wrap(options.touchesPerTurn - 1 + step, 3) + 1;
                    break;
                case MatchOptionKind.GoalAfterWall:
                    options.goalAfterWallIsValid = !options.goalAfterWallIsValid;
                    break;
                case MatchOptionKind.AimAssist:
                    options.aimAssist = (AimAssistMode)Wrap((int)options.aimAssist + step, 3);
                    break;
                case MatchOptionKind.Fouls:
                    options.fouls = !options.fouls;
                    break;
                case MatchOptionKind.TournamentSize:
                    // Só os do tipo (torneios ou ligas) que o catálogo tem times para montar.
                    bool league = Tournament.LeagueMode;
                    var list = TournamentConfig.Available(league);
                    if (list.Count > 0)
                    {
                        int current = list.IndexOf(TournamentConfig.FindAvailable(league ? MatchSession.LeagueId : MatchSession.TournamentId, league));
                        string id = list[Wrap(Mathf.Max(0, current) + step, list.Count)].id;
                        if (league) MatchSession.LeagueId = id;
                        else MatchSession.TournamentId = id;
                    }
                    break;
                case MatchOptionKind.LeagueLegs:
                    MatchSession.LeagueLegs = ChosenLeagueLegs() >= 2 ? 1 : 2;
                    break;
            }
            GameSave.Save("opcoes");
            Refresh();
        }

        private void OnEnable() => Txt.Changed += Refresh;

        private void OnDisable() => Txt.Changed -= Refresh;

        private void Refresh()
        {
            if (modeLabel != null)
                modeLabel.text = Txt.Get(MatchSession.TournamentSetup ? Tournament.LeagueMode ? "Liga" : "Torneio"
                    : MatchSession.VsAi == true ? "Partida única" : "Dois jogadores");
            RefreshCompetitionLabel();
            var options = MatchSession.Options(defaults);
            for (int i = 0; i < valueLabels.Length; i++)
                if (valueLabels[i] != null) valueLabels[i].text = Value(options, (MatchOptionKind)i);
        }

        /// <summary>A linha da escolha do torneio diz "Torneio" ou "Liga" (o texto do Criar telas é fixo).</summary>
        private void RefreshCompetitionLabel()
        {
            int index = (int)MatchOptionKind.TournamentSize;
            if (optionRows == null || index >= optionRows.Length || optionRows[index] == null) return;
            var name = optionRows[index].Find("Nome");
            if (name == null || !name.TryGetComponent<Text>(out var text)) return;
            if (name.TryGetComponent<LocalizedText>(out var localized)) Destroy(localized);
            text.text = Txt.Get(Tournament.LeagueMode ? "Liga" : "Torneio");
        }

        public static string Label(MatchOptionKind kind) => kind switch
        {
            MatchOptionKind.Duration => "Duração",
            MatchOptionKind.Difficulty => "Dificuldade",
            MatchOptionKind.Discs => "Botões por time",
            MatchOptionKind.Goalkeeper => "Goleiro",
            MatchOptionKind.Touches => "Toques por vez",
            MatchOptionKind.GoalAfterWall => "Gol após parede",
            MatchOptionKind.AimAssist => "Ajuda de mira",
            MatchOptionKind.Fouls => "Faltas",
            MatchOptionKind.ExtraTime => "Prorrogação",
            MatchOptionKind.Penalties => "Pênaltis",
            MatchOptionKind.Music => "Música",
            MatchOptionKind.TournamentSize => "Torneio",
            MatchOptionKind.LeagueLegs => "Turnos",
            _ => kind.ToString()
        };

        public static string Value(MatchOptions options, MatchOptionKind kind) => kind switch
        {
            MatchOptionKind.Duration => $"{options.durationMinutes} min",
            MatchOptionKind.Difficulty => Txt.Get(AiDifficulty.DisplayName(MatchSession.AiLevel)),
            MatchOptionKind.Discs => options.discsPerTeam.ToString(),
            MatchOptionKind.Goalkeeper => OnOff(options.hasGoalkeeper),
            MatchOptionKind.Touches => options.touchesPerTurn.ToString(),
            MatchOptionKind.GoalAfterWall => Txt.Get(options.goalAfterWallIsValid ? "Válido" : "Anulado"),
            MatchOptionKind.AimAssist => Txt.Get(options.aimAssist switch
            {
                AimAssistMode.Full => "Completa",
                AimAssistMode.Short => "Curta",
                _ => "Desligada"
            }),
            MatchOptionKind.Fouls => OnOff(options.fouls),
            MatchOptionKind.ExtraTime => options.extraTimePercent > 0 ? $"{options.extraTimePercent}%" : Txt.Get("Desligado"),
            MatchOptionKind.Penalties => OnOff(options.penalties),
            MatchOptionKind.Music => GameVolume.Percent(GameVolume.Music),
            MatchOptionKind.TournamentSize => CompetitionName(),
            MatchOptionKind.LeagueLegs => Txt.Get(ChosenLeagueLegs() >= 2 ? "2 turnos" : "1 turno"),
            _ => string.Empty
        };

        /// <summary>Turnos da liga escolhida nas Opções: o da linha Turnos, senão o padrão do asset.</summary>
        private static int ChosenLeagueLegs()
        {
            var config = TournamentConfig.FindAvailable(MatchSession.LeagueId, true);
            return config != null ? config.LegsFor(MatchSession.LeagueLegs) : Mathf.Clamp(MatchSession.LeagueLegs, 1, 2);
        }

        /// <summary>Nome do torneio (ou liga) escolhido nas Opções.</summary>
        private static string CompetitionName()
        {
            bool league = Tournament.LeagueMode;
            var config = TournamentConfig.FindAvailable(league ? MatchSession.LeagueId : MatchSession.TournamentId, league);
            return config != null ? Txt.Get(config.displayName) : "-";
        }

        public static string OnOff(bool value) => Txt.Get(value ? "Ligado" : "Desligado");

        private static int Wrap(int value, int count) => ((value % count) + count) % count;
    }
}
