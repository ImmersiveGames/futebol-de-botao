using UnityEditor;
using UnityEngine;

namespace FutebolDeBotao.Editor
{
    /// <summary>Atalhos para testar a Loja com o jogo rodando (o save só é carregado no Play).</summary>
    public static class ShopCheats
    {
        [MenuItem("Futebol de Botão/Teste/Dar 100 moedas")]
        private static void GiveCoins()
        {
            Shop.AddCoins(100);
            GameSave.Save("teste: moedas");
            Debug.Log($"[Loja] +100 moedas (saldo: {Shop.Coins}).");
        }

        [MenuItem("Futebol de Botão/Teste/Zerar moedas")]
        private static void ClearCoins()
        {
            Shop.AddCoins(-Shop.Coins);
            GameSave.Save("teste: zerar moedas");
            Debug.Log("[Loja] Moedas zeradas.");
        }

        [MenuItem("Futebol de Botão/Teste/Zerar compras")]
        private static void ClearPurchases()
        {
            Shop.ResetPurchases();
            Debug.Log("[Loja] Compras apagadas.");
        }

        [MenuItem("Futebol de Botão/Teste/Patrocínio: zerar bônus e progresso")]
        private static void ClearSponsor()
        {
            var ads = GameSave.Data.ads ??= new SaveData.AdsData();
            ads.sponsorProgress = 0;
            ads.sponsorBonusUntil = 0;
            GameSave.Save("teste: patrocínio");
            Debug.Log("[Patrocínio] Bônus e progresso zerados.");
        }

        [MenuItem("Futebol de Botão/Teste/Patrocínio: bônus acabando (1 min)")]
        private static void SponsorEnding()
        {
            var ads = GameSave.Data.ads ??= new SaveData.AdsData();
            ads.sponsorProgress = 0;
            ads.sponsorBonusUntil = System.DateTime.UtcNow.AddMinutes(1).Ticks;
            GameSave.Save("teste: patrocínio");
            Debug.Log("[Patrocínio] Bônus ativo por mais 1 minuto.");
        }

        [MenuItem("Futebol de Botão/Teste/Patrocínio: zerar bônus e progresso", true)]
        [MenuItem("Futebol de Botão/Teste/Patrocínio: bônus acabando (1 min)", true)]
        [MenuItem("Futebol de Botão/Teste/Dar 100 moedas", true)]
        [MenuItem("Futebol de Botão/Teste/Zerar moedas", true)]
        [MenuItem("Futebol de Botão/Teste/Zerar compras", true)]
        private static bool OnlyPlaying() => Application.isPlaying;
    }
}
