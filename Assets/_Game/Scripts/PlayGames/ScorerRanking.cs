namespace FutebolDeBotao
{
    /// <summary>
    /// Rankings de artilheiros no Play Games (decidido em 05/12): Geral, da Semana e do Dia. Contam os gols de verdade
    /// das partidas contra a IA (qualquer nível, torneio e liga também); ficam de fora os gols da disputa de pênaltis,
    /// os 3 do W.O., o tutorial e a partida de dois jogadores. O Geral é o total das estatísticas (vale o que o jogador
    /// já fez antes); semana e dia são somados aqui e viram no horário do Pacífico, igual aos rankings do Google, que
    /// guardam só o maior valor de cada período (por isso cada um é um ranking próprio, mandado sempre com a soma).
    /// </summary>
    public static class ScorerRanking
    {
        // IDs dos rankings no Play Console. Vazio = ainda não criado (não manda).
        public const string AllTimeId = "";
        public const string WeekId = "";
        public const string DayId = "";

        private static SaveData.ScorerData Data => GameSave.Data.scorers;

        public static int WeekGoals
        {
            get
            {
                Roll();
                return Data.weekGoals;
            }
        }

        public static int DayGoals
        {
            get
            {
                Roll();
                return Data.dayGoals;
            }
        }

        /// <summary>Partida contra a IA terminada (chamado pelo <see cref="PlayerStats.Finish"/>, já com o total somado).</summary>
        public static void MatchFinished(int goals)
        {
            Roll();
            if (goals > 0)
            {
                Data.weekGoals += goals;
                Data.dayGoals += goals;
            }
            Report();
        }

        /// <summary>Manda os três rankings ao Google (com login e algum gol).</summary>
        public static void Report()
        {
            Roll();
            long total = GameSave.Data.stats.total.numbers.goals;
            if (total > 0) PlayGames.ReportScore(AllTimeId, total);
            if (Data.weekGoals > 0) PlayGames.ReportScore(WeekId, Data.weekGoals);
            if (Data.dayGoals > 0) PlayGames.ReportScore(DayId, Data.dayGoals);
        }

        // Semana ou dia novo: começa do zero.
        private static void Roll()
        {
            string week = WeeklyRanking.CurrentWeek();
            string day = WeeklyRanking.CurrentDay();
            if (Data.week == week && Data.day == day) return;
            if (Data.week != week)
            {
                Data.week = week;
                Data.weekGoals = 0;
            }
            if (Data.day != day)
            {
                Data.day = day;
                Data.dayGoals = 0;
            }
            GameSave.WriteOnly("artilheiros");
        }
    }
}
