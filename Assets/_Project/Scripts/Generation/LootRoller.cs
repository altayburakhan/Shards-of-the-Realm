using System.Collections.Generic;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Parşömen ganimetlerini seçer (yerdeki parşömenler ve düşman düşürmeleri). Bölümün harita seed'inden türetilen kendi akışını ("loot") kullanır:
    /// aynı bölüm her zaman aynı ganimeti verir; yerleşim değişse bile akışlar karışmaz.
    /// </summary>
    public static class LootRoller
    {
        public static readonly ulong LootStream = SeedHash.FromString("loot");
        public static readonly ulong DropStream = SeedHash.FromString("drop");
        // SHA-257: parşömenler azaldı (her biri daha değerli): normal %6 -> %3, elit %50 -> %25, boss 4 -> 2.
        public const float NormalDropChance = 0.03f;
        public const float EliteDropChance = 0.25f;
        /// <summary>Boss ölünce düşen parşömen sayısı.</summary>
        public const int BossScrollCount = 2;
        public static readonly ulong BossScrollStream = SeedHash.FromString("boss-scrolls");
        /// <summary>Elitin özellik küresi (yükseltme seçimi) düşürme olasılığı; normal düşman düşürmez, boss hep düşürür.</summary>
        public const float EliteUpgradeOrbChance = 0.05f;
        public static readonly ulong UpgradeOrbStream = SeedHash.FromString("upgrade-orb");

        /// <summary>Can iksiri düşme olasılıkları: normal düşman, elit, sandık, kırılabilir nesne (boss her zaman BossPotionCount).</summary>
        public const float PotionChance = 0.02f;
        public const float ElitePotionChance = 0.15f;
        public const float ChestPotionChance = 0.3f;
        public const float BreakablePotionChance = 0.05f;
        public const int BossPotionCount = 2;
        /// <summary>Kırılabilir nesnenin parşömen düşürme olasılığı.</summary>
        public const float BreakableScrollChance = 0.02f;
        public static readonly ulong BreakableStream = SeedHash.FromString("breakable-loot");

        /// <summary>Kırılabilir nesne (seed: hücresi) parşömen düşürür mü? Düşürürse hangisini (yoksa null).</summary>
        public static ScrollDefinition RollBreakableScroll(IReadOnlyList<ScrollDefinition> pool, ulong seed)
        {
            var random = new SeededRandom(SeedHash.Combine(seed, BreakableStream));
            return random.Chance(BreakableScrollChance) ? RollScrolls(1, pool, SeedHash.Combine(seed, BreakableStream))[0] : null;
        }

        /// <summary>Kırılabilir nesne iksir düşürür mü?</summary>
        public static bool RollBreakablePotion(ulong seed) =>
            new SeededRandom(SeedHash.Combine(seed, BreakableStream, PotionStream)).Chance(BreakablePotionChance);
        public static readonly ulong PotionStream = SeedHash.FromString("potion");

        /// <summary>key'inci kaynak (düşman sırası ya da sandık) iksir düşürür mü? Aynı seed hep aynı.</summary>
        public static bool RollPotion(ulong mapSeed, int key, float chance) =>
            new SeededRandom(SeedHash.Combine(mapSeed, PotionStream, (ulong)key)).Chance(chance);

        /// <summary>Mimik sandık bu bölümden itibaren çıkar: normal sandıkların MimicChance'ı (Korunan Hazine'de GuardedMimicChance).</summary>
        public const int MimicFromRoom = 2;
        public const float MimicChance = 0.2f;
        public const float GuardedMimicChance = 0.35f;
        public static readonly ulong MimicStream = SeedHash.FromString("mimic");

        /// <summary>Bölümün chestIndex'inci (normal) sandığı mimik mi? Aynı seed hep aynı.</summary>
        public static bool RollMimic(ulong mapSeed, int chestIndex, int roomNumber, bool guarded, float minChance = 0f) =>
            (roomNumber >= MimicFromRoom || minChance > 0f) &&
            new SeededRandom(SeedHash.Combine(mapSeed, MimicStream, (ulong)chestIndex)).Chance(
                System.Math.Max(minChance, roomNumber >= MimicFromRoom ? (guarded ? GuardedMimicChance : MimicChance) : 0f));

        /// <summary>Bölümün enemyIndex'inci düşmanı ölünce özellik küresi düşürür mü (yalnızca elit)?</summary>
        public static bool RollUpgradeOrb(ulong mapSeed, int enemyIndex, bool elite) =>
            elite && new SeededRandom(SeedHash.Combine(mapSeed, UpgradeOrbStream, (ulong)enemyIndex)).Chance(EliteUpgradeOrbChance);

        /// <summary>Boss'un düşürdüğü parşömenler (BossScrollCount adet).</summary>
        public static List<ScrollDefinition> RollBossScrolls(IReadOnlyList<ScrollDefinition> pool, ulong seed) =>
            RollScrolls(BossScrollCount, pool, SeedHash.Combine(seed, BossScrollStream));

        /// <summary>
        /// Bölümün enemyIndex'inci düşmanı ölünce parşömen düşürür mü? Düşürürse hangisini (yoksa null).
        /// </summary>
        public static ScrollDefinition RollDrop(IReadOnlyList<ScrollDefinition> pool, ulong mapSeed, int enemyIndex, bool elite)
        {
            var random = new SeededRandom(SeedHash.Combine(mapSeed, DropStream, (ulong)enemyIndex));
            if (!random.Chance(elite ? EliteDropChance : NormalDropChance))
                return null;
            var rolled = RollScrolls(1, pool, SeedHash.Combine(mapSeed, DropStream, (ulong)enemyIndex));
            return rolled[0];
        }

        /// <summary>count adet parşömen seçer (plan sırasıyla). Havuz boşsa her biri null.</summary>
        public static List<ScrollDefinition> RollScrolls(int count, IReadOnlyList<ScrollDefinition> pool, ulong mapSeed)
        {
            var valid = new List<ScrollDefinition>();
            if (pool != null)
            {
                foreach (var scroll in pool)
                {
                    if (scroll != null)
                        valid.Add(scroll);
                }
            }

            var random = new SeededRandom(SeedHash.Combine(mapSeed, LootStream));
            var result = new List<ScrollDefinition>(count);
            for (var i = 0; i < count; i++)
                result.Add(valid.Count > 0 ? random.Pick(valid) : null);
            return result;
        }
    }
}
