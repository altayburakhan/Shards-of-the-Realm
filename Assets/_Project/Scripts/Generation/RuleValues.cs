using ShardsOfTheRealm.Core.Localization;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Kuralların, parşömenlerin ve sinerjilerin açıklamada geçen değerleri tek yerde. Oyunu yöneten kod (World:
    /// RoomRuleDirector, RelicHunt, ChallengeShrine, ShadowHunter) bu değerleri buradan alır; açıklamalar da ArgsFor ile
    /// aynı değerlerden dolar. Değer değişince yazı da değişir.
    /// </summary>
    public static class RuleValues
    {
        /// <summary>Karanlık: düşmanların altın çarpanı.</summary>
        public const float DarknessGold = 2f;
        /// <summary>Kan Ayı: düşmanların hasar ve hız çarpanı.</summary>
        public const float BloodMoonDamage = 1.25f;
        public const float BloodMoonSpeed = 1.25f;
        /// <summary>Keşif: bölgedeki yadigâr sayısı.</summary>
        public const int RelicCount = 3;
        /// <summary>Gizem: Kehanet Taşı'yla gelen kuralın ödül katı.</summary>
        public const int OracleRewardMultiplier = 2;
        /// <summary>Saklı Zenginlik: her harita parçasının altını.</summary>
        public const int FragmentGold = 10;
        /// <summary>Tehlikeli Labirent: Gölge Avcı bu kadar vuruşta püskürür.</summary>
        public const int HunterHitsToRepel = 3;
        /// <summary>Tehlikeli Gizem: Lanetli Arena'nın dalgaları (düşman sayıları) ve ödül altını.</summary>
        public static readonly int[] CursedArenaWaveSizes = { 3, 4, 5 };
        public const int CursedArenaGold = 40;

        /// <summary>Dil dosyasındaki metnin {0}, {1}... değerleri (anahtara göre); değeri olmayan metinde boş.</summary>
        public static object[] ArgsFor(string key)
        {
            switch (key)
            {
                case "rule.description.darkness":
                case "scroll.darkness.description":
                    return new object[] { Loc.Number(DarknessGold) };
                case "rule.description.blood_moon":
                case "scroll.blood_moon.description":
                    return new object[] { Loc.Percent(BloodMoonSpeed - 1f), Loc.Percent(BloodMoonDamage - 1f) };
                case "rule.description.relics":
                case "scroll.exploration.description":
                    return new object[] { Loc.Number(RelicCount) };
                case "rule.description.mystery":
                case "scroll.mystery.description":
                    return new object[] { Loc.Number(OracleRewardMultiplier) };
                case "synergy.dangerous_labyrinth.description":
                    return new object[] { Loc.Number(HunterHitsToRepel) };
                case "synergy.dangerous_mystery.description":
                    return new object[] { Loc.Number(CursedArenaWaveSizes.Length), Loc.Number(CursedArenaGold) };
                case "synergy.hidden_riches.description":
                    return new object[] { Loc.Number(FragmentGold) };
                default:
                    return new object[0];
            }
        }

        /// <summary>Anahtarın metni (yoksa fallbackText), değerleri doldurulmuş.</summary>
        public static string Text(string key, string fallbackText = null) =>
            Loc.Fill(fallbackText == null ? Loc.Get(key) : Loc.GetOr(key, fallbackText), ArgsFor(key));
    }
}
