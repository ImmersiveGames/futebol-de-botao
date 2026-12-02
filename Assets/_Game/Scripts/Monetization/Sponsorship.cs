using System;

namespace FutebolDeBotao
{
    /// <summary>
    /// Patrocínio (botão no Menu e na aba Financeiro do Meu time): assistir <see cref="Needed"/> anúncios com prêmio liga
    /// o bônus por <see cref="BonusHours"/> horas, a partir do último anúncio. Com o bônus ativo, cada partida contra a
    /// IA e o prêmio final de torneio e liga pagam mais <see cref="BonusPercent"/>% do prêmio base (arredondado para
    /// cima); o Dobrar continua dobrando só o prêmio base. O progresso fica guardado até completar. Relógio do aparelho.
    /// </summary>
    public static class Sponsorship
    {
        public const int Needed = 3;
        public const int BonusHours = 24;
        public const int BonusPercent = 50;

        private static SaveData.AdsData Data => GameSave.Data.ads ??= new SaveData.AdsData();

        /// <summary>Bônus ligado agora.</summary>
        public static bool Active => Data.sponsorBonusUntil > DateTime.UtcNow.Ticks;

        /// <summary>Quanto falta para o bônus acabar (zero sem bônus).</summary>
        public static TimeSpan TimeLeft => Active ? TimeSpan.FromTicks(Data.sponsorBonusUntil - DateTime.UtcNow.Ticks) : TimeSpan.Zero;

        /// <summary>Anúncios já assistidos para o próximo bônus (0 a <see cref="Needed"/> - 1).</summary>
        public static int Progress => Active ? Needed : Math.Clamp(Data.sponsorProgress, 0, Needed - 1);

        /// <summary>O bônus sobre um prêmio base (sem olhar se está ativo): 50% arredondado para cima.</summary>
        public static int BonusFor(int baseCoins) => baseCoins <= 0 ? 0 : (baseCoins * BonusPercent + 99) / 100;

        /// <summary>O bônus sobre um prêmio base se estiver ativo; senão zero.</summary>
        public static int ActiveBonusFor(int baseCoins) => Active ? BonusFor(baseCoins) : 0;

        /// <summary>"18h 32min" (ou "32min" na última hora).</summary>
        public static string TimeLeftText()
        {
            var left = TimeLeft;
            int hours = (int)left.TotalHours;
            int minutes = Math.Max(left.Minutes, hours == 0 && left.Ticks > 0 ? 1 : 0);
            return hours > 0 ? Txt.Format("{0}h {1}min", hours, minutes) : Txt.Format("{0}min", minutes);
        }

        /// <summary>
        /// Mostra o anúncio e, se assistiu, soma no progresso; no último, liga o bônus. <paramref name="done"/> diz se o
        /// anúncio foi assistido até o fim.
        /// </summary>
        public static void Watch(Action<bool> done)
        {
            if (Active)
            {
                done?.Invoke(false);
                return;
            }
            Ads.ShowRewarded(rewarded =>
            {
                if (rewarded)
                {
                    var data = Data;
                    data.sponsorProgress = Math.Clamp(data.sponsorProgress, 0, Needed - 1) + 1;
                    if (data.sponsorProgress >= Needed)
                    {
                        data.sponsorProgress = 0;
                        data.sponsorBonusUntil = DateTime.UtcNow.AddHours(BonusHours).Ticks;
                        GameAnalytics.Log("sponsor_bonus", ("hours", (long)BonusHours), ("percent", (long)BonusPercent));
                    }
                    GameSave.WriteOnly("patrocínio");
                }
                done?.Invoke(rewarded);
            }, "patrocinio");
        }

        /// <summary>
        /// Paga o bônus de um prêmio base (partida ou prêmio final de torneio), se ativo, como patrocínio no Financeiro.
        /// Devolve o que pagou. Quem chama grava.
        /// </summary>
        public static int Pay(int baseCoins)
        {
            int bonus = ActiveBonusFor(baseCoins);
            if (bonus > 0) Finance.Earn(FinanceSource.Sponsor, Txt.Get("Bônus de patrocínio"), bonus);
            return bonus;
        }
    }
}
