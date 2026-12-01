using System.Collections.Generic;
using UnityEngine;

namespace FutebolDeBotao
{
    /// <summary>Jogos dos outros times sorteados (placar e pênaltis) e embaralhar. Parte do <see cref="Tournament"/>.</summary>
    public static partial class Tournament
    {
        private static void Simulate(SaveData.TournamentMatch match)
        {
            var config = Config;
            var scores = config.Scores;
            match.homeGoals = scores.Roll();
            match.awayGoals = scores.Roll();
            if (config.IsLeague && match.groupStage) ApplyConfidence(match, config, scores);
            if (match.homeGoals == match.awayGoals && !match.groupStage) SimulateShootout(out match.homePenalties, out match.awayPenalties);
            else match.homePenalties = match.awayPenalties = -1;
            match.played = true;
        }

        /// <summary>
        /// Liga: o time mais confiante (<see cref="Confidence"/>) tem chance de sortear de novo e ficar com o maior placar,
        /// e o outro, de sortear de novo e ficar com o menor. A chance cresce com a diferença e tem teto, então a zebra
        /// continua possível.
        /// </summary>
        private static void ApplyConfidence(SaveData.TournamentMatch match, TournamentConfig config, SimulatedScores scores)
        {
            float diff = Confidence(match.home, match.round, config) - Confidence(match.away, match.round, config);
            float chance = Mathf.Min(config.confidenceMax, Mathf.Abs(diff) * config.confidenceScale);
            if (chance <= 0f) return;
            bool betterRolls = Random.value < chance, worseRolls = Random.value < chance;
            if (diff > 0f)
            {
                if (betterRolls) match.homeGoals = Mathf.Max(match.homeGoals, scores.Roll());
                if (worseRolls) match.awayGoals = Mathf.Min(match.awayGoals, scores.Roll());
            }
            else
            {
                if (betterRolls) match.awayGoals = Mathf.Max(match.awayGoals, scores.Roll());
                if (worseRolls) match.homeGoals = Mathf.Min(match.homeGoals, scores.Roll());
            }
        }

        /// <summary>
        /// Confiança de um time na liga antes da rodada <paramref name="beforeRound"/> (0 a 1; sem jogos, 0,5): parte do
        /// aproveitamento (pontos por jogo) e parte da série dos últimos jogos (vitória 1, empate 0,5). Conta os jogos do
        /// jogador também.
        /// </summary>
        private static float Confidence(int team, int beforeRound, TournamentConfig config)
        {
            var results = new List<float>();
            foreach (var match in Run.matches)
            {
                if (!match.groupStage || !match.played || match.round >= beforeRound || !match.Has(team)) continue;
                int mine = match.home == team ? match.homeGoals : match.awayGoals;
                int theirs = match.home == team ? match.awayGoals : match.homeGoals;
                results.Add(mine > theirs ? 1f : mine == theirs ? 0.5f : 0f);
            }
            if (results.Count == 0) return 0.5f;
            // Aproveitamento: pontos (3/1/0) sobre o máximo.
            float points = 0f;
            foreach (float result in results) points += result >= 1f ? 3f : result > 0f ? 1f : 0f;
            float table = points / (3f * results.Count);
            int recent = Mathf.Min(Mathf.Max(1, config.confidenceFormGames), results.Count);
            float form = 0f;
            for (int i = results.Count - recent; i < results.Count; i++) form += results[i];
            form /= recent;
            float weight = Mathf.Clamp01(config.confidenceTableWeight);
            return weight * table + (1f - weight) * form;
        }

        /// <summary>Disputa sorteada: 5 cobranças para cada lado (para antes quando não dá mais) e morte súbita.</summary>
        private static void SimulateShootout(out int home, out int away)
        {
            home = away = 0;
            for (int kick = 0; kick < 5; kick++)
            {
                if (Random.value < SimulatedPenaltyChance) home++;
                if (home > away + (5 - kick) || away > home + (4 - kick)) return;
                if (Random.value < SimulatedPenaltyChance) away++;
                int left = 4 - kick;
                if (home > away + left || away > home + left) return;
            }
            while (home == away)
            {
                if (Random.value < SimulatedPenaltyChance) home++;
                if (Random.value < SimulatedPenaltyChance) away++;
            }
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
