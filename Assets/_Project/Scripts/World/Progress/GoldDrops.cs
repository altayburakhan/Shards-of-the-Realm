using System.Collections.Generic;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Altın kaynakları: normal düşman %80 ihtimalle 1, %20 ihtimalle 2; elit 5, sandık 10 (gizli 20), bölüm geçme
    /// 2 × bölüm, boss 100 × seviye (Deli Asker 1, Minotor 2, Lanetli Şövalye 3). Yere düşen altın 5'lik ve 1'lik paralara bölünür.
    /// </summary>
    public static class GoldDrops
    {
        /// <summary>Normal düşman hep altın düşürür: EnemyDoubleGoldChance olasılıkla 2, yoksa 1; elit hep EliteGold.</summary>
        public const float EnemyDoubleGoldChance = 0.2f;
        public const int EnemyGold = 1;
        public const int EliteGold = 5;
        public const int ChestGold = 10;
        public const int HiddenChestGold = 20;
        public const int RoomClearPerRoom = 2;
        public const int BossGoldPerLevel = 100;
        /// <summary>Büyük paranın değeri.</summary>
        public const int BigCoin = 5;

        public static readonly ulong GoldStream = SeedHash.FromString("gold");

        /// <summary>Düşmanın düşürdüğü altın (aynı seed hep aynı miktar).</summary>
        public static int ForEnemy(bool elite, ulong seed)
        {
            if (elite)
                return EliteGold;
            return new SeededRandom(SeedHash.Combine(seed, GoldStream)).Chance(EnemyDoubleGoldChance) ? EnemyGold * 2 : EnemyGold;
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
