using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Equipment;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Düşen eşyanın tieri. İlk WhiteOnlyRooms bölümde yalnızca beyaz düşer; sonrasında Weights oranlarıyla.
    /// Weights yer tutucudur (asıl oranlar sonra belirlenecek). luck: ileride Kamp'tan gelecek "iyi tier şansı"
    /// (0 = yok); beyaz dışındaki tierlerin ağırlığını (1 + luck) ile çarpar. Aynı seed hep aynı tier.
    /// </summary>
    public static class EquipmentTierOdds
    {
        public const int WhiteOnlyRooms = 8;

        /// <summary>Beyaz, yeşil, mavi, mor, turuncu ağırlıkları (WhiteOnlyRooms'tan sonra). Yer tutucu.</summary>
        public static readonly float[] Weights = { 70f, 20f, 7f, 2.5f, 0.5f };

        public static readonly ulong TierStream = SeedHash.FromString("equip-tier");

        /// <summary>roomNumber'ıncı bölümde (1'den sayılır) düşen eşyanın tieri.</summary>
        public static EquipmentTier Roll(int roomNumber, ulong seed, float luck = 0f)
        {
            if (roomNumber <= WhiteOnlyRooms)
                return EquipmentTier.White;

            var total = 0f;
            for (var i = 0; i < Weights.Length; i++)
                total += WeightOf(i, luck);
            var roll = new SeededRandom(SeedHash.Combine(seed, TierStream)).NextFloat() * total;
            for (var i = 0; i < Weights.Length; i++)
            {
                roll -= WeightOf(i, luck);
                if (roll < 0f)
                    return (EquipmentTier)i;
            }
            return EquipmentTier.White;
        }

        private static float WeightOf(int index, float luck) =>
            index == 0 ? Weights[0] : Weights[index] * (1f + UnityEngine.Mathf.Max(0f, luck));
    }
}
