using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Equipment;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Düşen eşyanın tieri (Dusman_Listesi.txt): EarlyRooms'a kadar (dahil) beyaz %80, yeşil %15, mavi %5; sonrasında
    /// beyaz %50, yeşil %30, mavi %15, mor %4, turuncu %1. luck: ileride Kamp'tan gelecek "iyi tier şansı" (0 = yok);
    /// beyaz dışındaki tierlerin ağırlığını (1 + luck) ile çarpar. Aynı seed hep aynı tier.
    /// </summary>
    public static class EquipmentTierOdds
    {
        public const int EarlyRooms = 9;

        /// <summary>Beyaz, yeşil, mavi, mor, turuncu ağırlıkları: 1-9. bölüm.</summary>
        public static readonly float[] EarlyWeights = { 80f, 15f, 5f, 0f, 0f };
        /// <summary>10-16. bölüm.</summary>
        public static readonly float[] LateWeights = { 50f, 30f, 15f, 4f, 1f };

        /// <summary>Lanetli sandığın silahı: en az mavi. 1-9. bölüm mavi %70, mor %25, turuncu %5.</summary>
        public static readonly float[] CursedEarlyWeights = { 0f, 0f, 70f, 25f, 5f };
        /// <summary>10-16. bölüm: mavi %40, mor %40, turuncu %20.</summary>
        public static readonly float[] CursedLateWeights = { 0f, 0f, 40f, 40f, 20f };

        public static readonly ulong TierStream = SeedHash.FromString("equip-tier");

        /// <summary>roomNumber'ıncı bölümün (1'den sayılır) tier ağırlıkları.</summary>
        public static float[] WeightsFor(int roomNumber) => roomNumber <= EarlyRooms ? EarlyWeights : LateWeights;

        /// <summary>roomNumber'ıncı bölümde (1'den sayılır) düşen eşyanın tieri.</summary>
        public static EquipmentTier Roll(int roomNumber, ulong seed, float luck = 0f) =>
            Roll(WeightsFor(roomNumber), seed, luck);

        /// <summary>Lanetli sandıktan çıkan silahın tieri (en az mavi).</summary>
        public static EquipmentTier RollCursed(int roomNumber, ulong seed) =>
            Roll(roomNumber <= EarlyRooms ? CursedEarlyWeights : CursedLateWeights, seed, 0f);

        private static EquipmentTier Roll(float[] weights, ulong seed, float luck)
        {
            var total = 0f;
            for (var i = 0; i < weights.Length; i++)
                total += WeightOf(weights, i, luck);
            var roll = new SeededRandom(SeedHash.Combine(seed, TierStream)).NextFloat() * total;
            for (var i = 0; i < weights.Length; i++)
            {
                roll -= WeightOf(weights, i, luck);
                if (roll < 0f)
                    return (EquipmentTier)i;
            }
            // Kayan nokta artığı: ağırlığı olan son tier.
            for (var i = weights.Length - 1; i >= 0; i--)
            {
                if (WeightOf(weights, i, luck) > 0f)
                    return (EquipmentTier)i;
            }
            return EquipmentTier.White;
        }

        private static float WeightOf(float[] weights, int index, float luck) =>
            index == 0 ? weights[0] : weights[index] * (1f + UnityEngine.Mathf.Max(0f, luck));
    }
}
