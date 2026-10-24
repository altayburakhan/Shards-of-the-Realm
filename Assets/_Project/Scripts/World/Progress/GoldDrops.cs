using System.Collections.Generic;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Altın kaynakları (Altin_ve_Kalici_Gelisim.txt): normal düşman 1-3, elit 5-10, sandık 10 (gizli 20), bölüm geçme
    /// 2 × bölüm, boss 25 × 2 × seviye (Deli Asker 1, Minotor 2). Yere düşen altın 5'lik ve 1'lik paralara bölünür.
    /// </summary>
    public static class GoldDrops
    {
        public const int EnemyMin = 1;
        public const int EnemyMax = 3;
        public const int EliteMin = 5;
        public const int EliteMax = 10;
        public const int ChestGold = 10;
        public const int HiddenChestGold = 20;
        public const int RoomClearPerRoom = 2;
        public const int BossGoldPerLevel = 25 * 2;
        /// <summary>Büyük paranın değeri.</summary>
        public const int BigCoin = 5;

        public static readonly ulong GoldStream = SeedHash.FromString("gold");

        /// <summary>Düşmanın düşürdüğü altın (aynı seed hep aynı miktar).</summary>
        public static int ForEnemy(bool elite, ulong seed)
        {
            var random = new SeededRandom(SeedHash.Combine(seed, GoldStream));
            return elite ? random.Range(EliteMin, EliteMax + 1) : random.Range(EnemyMin, EnemyMax + 1);
        }

        public static int ForChest(bool hidden) => hidden ? HiddenChestGold : ChestGold;

        /// <summary>roomNumber'ıncı bölümü (1'den sayılır) geçince verilen altın.</summary>
        public static int ForRoomClear(int roomNumber) => RoomClearPerRoom * roomNumber;

        /// <summary>Boss altını; bossLevel: ara boss 1, son boss 2.</summary>
        public static int ForBoss(int bossLevel) => BossGoldPerLevel * bossLevel;

        /// <summary>Altını paralara böler: önce 5'likler, kalanı 1'likler (7 -> 5, 1, 1).</summary>
        public static List<int> Coins(int amount)
        {
            var coins = new List<int>();
            for (; amount >= BigCoin; amount -= BigCoin)
                coins.Add(BigCoin);
            for (; amount > 0; amount--)
                coins.Add(1);
            return coins;
        }
    }
}
