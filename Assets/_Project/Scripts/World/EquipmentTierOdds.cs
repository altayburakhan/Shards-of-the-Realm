using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Equipment;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Düşen eşyanın tieri (Dusman_Listesi.txt), bölüme göre beş dilim: 1-2 beyaz %85, yeşil %12, mavi %3; 3-6 beyaz %60,
    /// yeşil %25, mavi %12, mor %2, turuncu %1; 7-9 beyaz %50, yeşil %30, mavi %17, mor %2, turuncu %1; 10-16 beyaz %30,
    /// yeşil %30, mavi %25, mor %12, turuncu %3; 17-24 beyaz %20, yeşil %30, mavi %28, mor %16, turuncu %6. luck: ileride Kamp'tan gelecek "iyi tier şansı" (0 = yok);
    /// beyaz dışındaki tierlerin ağırlığını (1 + luck) ile çarpar. Aynı seed hep aynı tier.
    /// </summary>
    public static class EquipmentTierOdds
    {
        /// <summary>Lanetli sandıkta erken / geç ayrımı.</summary>
        public const int EarlyRooms = 9;

        /// <summary>Dilimler: bu bölüme kadar (dahil) beyaz, yeşil, mavi, mor, turuncu ağırlıkları; sonuncusu sonrası için.</summary>
        public static readonly (int lastRoom, float[] weights)[] Brackets =
        {
            (2, new[] { 85f, 12f, 3f, 0f, 0f }),
            (6, new[] { 60f, 25f, 12f, 2f, 1f }),
            (9, new[] { 50f, 30f, 17f, 2f, 1f }),
            (16, new[] { 30f, 30f, 25f, 12f, 3f }),
            (int.MaxValue, new[] { 20f, 30f, 28f, 16f, 6f }),
        };

        /// <summary>Lanetli sandığın silahı: en az mavi. 1-9. bölüm mavi %70, mor %25, turuncu %5.</summary>
        public static readonly float[] CursedEarlyWeights = { 0f, 0f, 70f, 25f, 5f };
        /// <summary>10. bölümden sonra: mavi %40, mor %40, turuncu %20.</summary>
        public static readonly float[] CursedLateWeights = { 0f, 0f, 40f, 40f, 20f };

        public static readonly ulong TierStream = SeedHash.FromString("equip-tier");

        /// <summary>roomNumber'ıncı bölümün (1'den sayılır) tier ağırlıkları.</summary>
        public static float[] WeightsFor(int roomNumber)
        {
            foreach (var (lastRoom, weights) in Brackets)
            {
                if (roomNumber <= lastRoom)
                    return weights;
            }
            return Brackets[Brackets.Length - 1].weights;
        }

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
