#if PROGOL_PLAYGAMES && UNITY_ANDROID
using System;
using FutebolDeBotao;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
using UnityEngine;

/// <summary>
/// Google Play Games pelo plugin oficial (2.x): login automático, save na nuvem (Jogos salvos, um arquivo só),
/// conquistas e ranking. Só no aparelho Android (no editor o plugin não faz nada); se registra em
/// <see cref="PlayGames"/> ao abrir o jogo. IDs em GPGSIds (gerado pelo Setup do plugin).
/// </summary>
public sealed class GooglePlayGamesBackend : IPlayGamesBackend
{
    private const string FileName = "progol";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Application.isEditor) return;
        try
        {
            PlayGamesPlatform.Activate();
            PlayGames.Register(new GooglePlayGamesBackend());
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[Play Games] Não consegui iniciar: {exception.Message}");
        }
    }

    public bool SignedIn => PlayGamesPlatform.Instance.IsAuthenticated();

    public void SignIn(bool manual, Action<bool> done)
    {
        Action<SignInStatus> callback = status => done?.Invoke(status == SignInStatus.Success);
        if (manual) PlayGamesPlatform.Instance.ManuallyAuthenticate(callback);
        else PlayGamesPlatform.Instance.Authenticate(callback);
    }

    public void ReadSave(Action<bool, byte[]> done)
    {
        Open((ok, metadata) =>
        {
            if (!ok)
            {
                done(false, null);
                return;
            }
            PlayGamesPlatform.Instance.SavedGame.ReadBinaryData(metadata,
                (status, bytes) => done(status == SavedGameRequestStatus.Success, bytes ?? Array.Empty<byte>()));
        });
    }

    public void WriteSave(byte[] data, string description, Action<bool> done)
    {
        Open((ok, metadata) =>
        {
            if (!ok)
            {
                done(false);
                return;
            }
            var update = new SavedGameMetadataUpdate.Builder().WithUpdatedDescription(description).Build();
            PlayGamesPlatform.Instance.SavedGame.CommitUpdate(metadata, update, data,
                (status, _) => done(status == SavedGameRequestStatus.Success));
        });
    }

    // Abre (ou cria) o arquivo; conflito entre aparelhos fica com o salvo por último (a pergunta ao jogador é do jogo).
    private static void Open(Action<bool, ISavedGameMetadata> done)
    {
        var client = PlayGamesPlatform.Instance.SavedGame;
        if (client == null)
        {
            done(false, null);
            return;
        }
        client.OpenWithAutomaticConflictResolution(FileName, DataSource.ReadNetworkOnly,
            ConflictResolutionStrategy.UseMostRecentlySaved,
            (status, metadata) => done(status == SavedGameRequestStatus.Success && metadata != null, metadata));
    }

    public void ShowAchievements() => PlayGamesPlatform.Instance.ShowAchievementsUI();

    public void ShowLeaderboard(string leaderboardId) => PlayGamesPlatform.Instance.ShowLeaderboardUI(leaderboardId);

    // Sem ranking padrão definido, o Google mostra a lista de todos.
    public void ShowAllLeaderboards() => PlayGamesPlatform.Instance.ShowLeaderboardUI();

    public void Unlock(string achievementId) => PlayGamesPlatform.Instance.UnlockAchievement(achievementId, _ => { });

    public void SetStepsAtLeast(string achievementId, int steps) =>
        PlayGamesPlatform.Instance.SetStepsAtLeast(achievementId, steps, _ => { });

    public void ReportScore(string leaderboardId, long score) =>
        PlayGamesPlatform.Instance.ReportScore(score, leaderboardId, _ => { });

    private static LeaderboardTimeSpan SpanOf(LeaderSpan span) => span switch
    {
        LeaderSpan.Weekly => LeaderboardTimeSpan.Weekly,
        LeaderSpan.Daily => LeaderboardTimeSpan.Daily,
        _ => LeaderboardTimeSpan.AllTime
    };

    public void LoadLeader(string leaderboardId, LeaderSpan span, Action<LeaderInfo> done)
    {
        var platform = PlayGamesPlatform.Instance;
        platform.LoadScores(leaderboardId, LeaderboardStart.TopScores, 1, LeaderboardCollection.Public, SpanOf(span), data =>
        {
            if (data == null || !data.Valid)
            {
                done(null);
                return;
            }
            if (data.Scores == null || data.Scores.Length == 0)
            {
                done(new LeaderInfo { empty = true });
                return;
            }
            var top = data.Scores[0];
            var info = new LeaderInfo { value = top.value, me = top.userID == platform.localUser.id };
            // O placar só traz o ID do jogador; o nome vem de outra consulta.
            platform.LoadUsers(new[] { top.userID }, users =>
            {
                info.name = users != null && users.Length > 0 && users[0] != null ? users[0].userName : string.Empty;
                if (string.IsNullOrEmpty(info.name) && info.me) info.name = platform.localUser.userName;
                done(info);
            });
        });
    }

    public void LoadMyRank(string leaderboardId, LeaderSpan span, Action<int> done)
    {
        var platform = PlayGamesPlatform.Instance;
        platform.LoadScores(leaderboardId, LeaderboardStart.PlayerCentered, 1, LeaderboardCollection.Public, SpanOf(span), data =>
        {
            int rank = 0;
            if (data != null && data.Valid && data.Scores != null)
                foreach (var score in data.Scores)
                    if (score != null && score.userID == platform.localUser.id) rank = score.rank;
            done(rank);
        });
    }
}
#endif
