using System;

namespace FutebolDeBotao
{
    /// <summary>
    /// Google Play Games (login, save na nuvem, conquistas e ranking), registrado de fora pelo GooglePlayGamesBackend
    /// (Assets/_Game/Lojas, só no Android com PROGOL_PLAYGAMES). Sem ele (editor, web), o jogo segue sem nada disso.
    /// </summary>
    public interface IPlayGamesBackend
    {
        bool SignedIn { get; }

        /// <summary>Entra na conta do Play Games; <paramref name="manual"/> = o jogador pediu (pode abrir a tela do Google).</summary>
        void SignIn(bool manual, Action<bool> done);

        /// <summary>Lê o save da nuvem: ok e os bytes (vazio = ainda não há save na nuvem).</summary>
        void ReadSave(Action<bool, byte[]> done);

        /// <summary>Grava o save na nuvem (substitui o que havia).</summary>
        void WriteSave(byte[] data, string description, Action<bool> done);

        void ShowAchievements();
        void ShowLeaderboard(string leaderboardId);
        /// <summary>Lista de todos os rankings do jogo.</summary>
        void ShowAllLeaderboards();
        void Unlock(string achievementId);
        void SetStepsAtLeast(string achievementId, int steps);
        void ReportScore(string leaderboardId, long score);

        /// <summary>Primeiro colocado do ranking no período (null = não deu para ler).</summary>
        void LoadLeader(string leaderboardId, LeaderSpan span, Action<LeaderInfo> done);

        /// <summary>Posição do jogador no ranking no período (0 = fora do ranking ou não deu para ler).</summary>
        void LoadMyRank(string leaderboardId, LeaderSpan span, Action<int> done);
    }

    /// <summary>Período de um ranking do Google (vira no horário do Pacífico).</summary>
    public enum LeaderSpan { AllTime, Weekly, Daily }

    /// <summary>Primeiro colocado de um ranking: vazio = ninguém pontuou no período.</summary>
    public sealed class LeaderInfo
    {
        public bool empty;
        public string name;
        public long value;
        /// <summary>O líder é o próprio jogador.</summary>
        public bool me;
    }
}
