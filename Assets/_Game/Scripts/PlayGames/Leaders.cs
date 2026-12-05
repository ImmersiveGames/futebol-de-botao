using System;
using System.Collections.Generic;
using UnityEngine;

namespace FutebolDeBotao
{
    /// <summary>
    /// Líderes dos rankings para a faixa do Menu (<see cref="LeadersBar"/>), decidido em 05/12: líder dos Pontos da semana,
    /// artilheiro geral, da semana e do dia, e a posição do jogador nos artilheiros da semana. Lidos do Play Games ao abrir o
    /// Menu e guardados por <see cref="CacheSeconds"/> segundos, para não consultar o Google toda hora.
    /// </summary>
    public static class Leaders
    {
        public const float CacheSeconds = 300f;

        public enum Icon { Crown, GoldBoot, SilverBoot, BronzeBoot }

        /// <summary>Uma linha da faixa. Textos já traduzidos.</summary>
        public sealed class Line
        {
            public Icon icon;
            public string label;
            public string name;
            public string value;
        }

        private sealed class Source
        {
            public Icon icon;
            public string label;
            public string id;
            public LeaderSpan span;
            public bool points;
        }

        private static readonly Source[] Sources =
        {
            new() { icon = Icon.Crown, label = "Líder da semana", id = GPGSIds.leaderboard_weekly_points, span = LeaderSpan.Weekly, points = true },
            new() { icon = Icon.GoldBoot, label = "Artilheiro geral", id = ScorerRanking.AllTimeId, span = LeaderSpan.AllTime },
            new() { icon = Icon.SilverBoot, label = "Artilheiro da semana", id = ScorerRanking.WeekId, span = LeaderSpan.Weekly },
            new() { icon = Icon.BronzeBoot, label = "Artilheiro do dia", id = ScorerRanking.DayId, span = LeaderSpan.Daily }
        };

        private static LeaderInfo[] results = new LeaderInfo[Sources.Length];
        private static int myRank;
        private static float loadedAt = -999f;
        private static int pending;
        private static int batch;
        private static int version;
        // Resposta que não volta (Google fora do ar) não trava a faixa: depois disso lê de novo.
        private const float GiveUpSeconds = 20f;

        /// <summary>Muda a cada leitura terminada (a faixa refaz as linhas).</summary>
        public static int Version => version;

        public static bool Loading => pending > 0;

        /// <summary>Já leu alguma vez com login.</summary>
        public static bool Loaded { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            results = new LeaderInfo[Sources.Length];
            myRank = 0;
            loadedAt = -999f;
            pending = 0;
            version = 0;
            Loaded = false;
        }

        /// <summary>Lê de novo se passou do tempo do cache (com login).</summary>
        public static void RefreshIfStale()
        {
            if (!PlayGames.SignedIn) return;
            float age = Time.realtimeSinceStartup - loadedAt;
            if (pending > 0 && age < GiveUpSeconds) return;
            if (pending == 0 && Loaded && age < CacheSeconds) return;
            loadedAt = Time.realtimeSinceStartup;
            var fresh = new LeaderInfo[Sources.Length];
            pending = Sources.Length + 1;
            int current = ++batch;
            for (int i = 0; i < Sources.Length; i++)
            {
                int index = i;
                PlayGames.LoadLeader(Sources[i].id, Sources[i].span, info =>
                {
                    fresh[index] = info;
                    Done(current, fresh);
                });
            }
            PlayGames.LoadMyRank(ScorerRanking.WeekId, LeaderSpan.Weekly, rank =>
            {
                if (current == batch) myRank = rank;
                Done(current, fresh);
            });
        }

        private static void Done(int from, LeaderInfo[] fresh)
        {
            if (from != batch || --pending > 0) return;
            results = fresh;
            Loaded = true;
            version++;
        }

        /// <summary>As linhas da faixa com o que foi lido (rankings que não deu para ler ficam de fora).</summary>
        public static List<Line> Lines()
        {
            var lines = new List<Line>();
            for (int i = 0; i < Sources.Length; i++)
            {
                var info = results[i];
                if (info == null) continue;
                var source = Sources[i];
                lines.Add(info.empty
                    ? new Line { icon = source.icon, label = Txt.Get(source.label), name = Txt.Get("Ninguém ainda. Seja o 1º!"), value = string.Empty }
                    : new Line { icon = source.icon, label = Txt.Get(source.label), name = info.name, value = ValueText(info.value, source.points) });
            }
            if (myRank > 0)
                lines.Add(new Line
                {
                    icon = Icon.SilverBoot, label = Txt.Get("Sua posição"), name = Txt.Format("Você é o {0}º artilheiro da semana", myRank),
                    value = string.Empty
                });
            return lines;
        }

        /// <summary>Linhas de exemplo para ver a faixa no editor (sem Play Games).</summary>
        public static List<Line> EditorSample() => new()
        {
            new Line { icon = Icon.Crown, label = Txt.Get("Líder da semana"), name = "Exemplo FC", value = ValueText(340, true) },
            new Line { icon = Icon.GoldBoot, label = Txt.Get("Artilheiro geral"), name = "Exemplo", value = ValueText(1250, false) },
            new Line { icon = Icon.SilverBoot, label = Txt.Get("Artilheiro da semana"), name = "Exemplo", value = ValueText(85, false) },
            new Line { icon = Icon.BronzeBoot, label = Txt.Get("Artilheiro do dia"), name = Txt.Get("Ninguém ainda. Seja o 1º!"), value = string.Empty },
            new Line { icon = Icon.SilverBoot, label = Txt.Get("Sua posição"), name = Txt.Format("Você é o {0}º artilheiro da semana", 8), value = string.Empty }
        };

        private static string ValueText(long value, bool points)
        {
            string number = value.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
            if (Txt.Language != "en") number = number.Replace(',', '.');
            if (points) return Txt.Format("{0} pts", number);
            return value == 1 ? Txt.Format("{0} gol", number) : Txt.Format("{0} gols", number);
        }
    }
}
