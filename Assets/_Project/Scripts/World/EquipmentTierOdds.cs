using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Equipment;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Düşen eşyanın tieri (Dusman_Listesi.txt), bölüme göre beş dilim: 1-2 beyaz %85, yeşil %12, mavi %3; 3-6 beyaz %60,
    /// yeşil %25, mavi %12, mor %2, turuncu %1; 7-9 beyaz %50, yeşil %30, mavi %17, mor %2, turuncu %1; 10-16 beyaz %30,
    /// yeşil %30, mavi %25, mor %12, turuncu %3; 17-24 beyaz %20, yeşil %30, mavi %28, mor %16, turuncu %6.
    /// luck ("iyi tier şansı") basamak basamak yukarı iter: 0-1 arası beyazın luck kadarı yeşile geçer; 1-2 arası
    /// beyazın hepsi yeşil olur, yeşilin (luck - 1) kadarı maviye geçer; 2-3 arası maviden mora... Önce alttaki tier
    /// boşalır, böylece ödül yeşil görmeden maviye atlamaz.
    /// Ödüllerin luck'ı bölümle büyür (RewardLuck): Taban(bölüm) = RewardLuckStart + (RewardLuckEnd - RewardLuckStart) ×
    /// (bölüm - 1) / (RewardLuckEndRoom - 1). Küçük ödül Taban × SmallRewardScale, garanti parça Taban, büyük ödül
    /// en az 1 olmak üzere Taban + GreatRewardBonus (beyaz çıkmaz). Aynı seed hep aynı tier.
    /// </summary>
    public enum RewardGrade
    {
        /// <summary>Kemik Ordusu.</summary>
        Small,
        /// <summary>Dev Avı, Altın Ateşi, Meydan Okuma.</summary>
        Guaranteed,
        /// <summary>Gizem Sandığı, Korunan Hazine, Lanetli Arena, gizem laneti: en az yeşil.</summary>
        Great,
    }

    /// <summary>Düşen eşyanın tieri: bölüm dilimleri ve bölümle büyüyen ödül formülü (yukarıdaki RewardGrade açıklaması).</summary>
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

        /// <summary>Ödül formülü: 1. bölümde ve RewardLuckEndRoom'da garanti parçanın luck'ı (arası doğrusal, sonrası sabit).</summary>
        public const float RewardLuckStart = 0.5f;
        public const float RewardLuckEnd = 1.8f;
        public const int RewardLuckEndRoom = 24;
        /// <summary>Küçük ödül tabanın bu katı; büyük ödül tabanın bu kadar üstü (en az 1: beyaz yok).</summary>
        public const float SmallRewardScale = 0.5f;
        public const float GreatRewardBonus = 0.3f;

        /// <summary>roomNumber'ıncı bölümde bu derecedeki ödülün luck'ı.</summary>
        public static float RewardLuck(int roomNumber, RewardGrade grade)
        {
            var t = UnityEngine.Mathf.Clamp01((roomNumber - 1) / (float)(RewardLuckEndRoom - 1));
            var baseLuck = RewardLuckStart + (RewardLuckEnd - RewardLuckStart) * t;
            switch (grade)
            {
                case RewardGrade.Small:
                    return baseLuck * SmallRewardScale;
                case RewardGrade.Great:
                    return UnityEngine.Mathf.Max(1f, baseLuck + GreatRewardBonus);
                default:
                    return baseLuck;
            }
        }

        /// <summary>Ödül eşyasının tieri (bonusLuck: Kamp'tan gelecek ek şans).</summary>
        public static EquipmentTier RollReward(int roomNumber, ulong seed, RewardGrade grade, float bonusLuck = 0f) =>
            Roll(WeightsFor(roomNumber), seed, RewardLuck(roomNumber, grade) + bonusLuck);

        /// <summary>roomNumber'ıncı bölümde bu derecedeki ödülün tier olasılıkları (yüzde; araç ve belge için).</summary>
        public static float[] RewardWeights(int roomNumber, RewardGrade grade) =>
            Shift(WeightsFor(roomNumber), RewardLuck(roomNumber, grade));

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
            var shifted = Shift(weights, luck);
            var total = 0f;
            foreach (var weight in shifted)
                total += weight;
            var roll = new SeededRandom(SeedHash.Combine(seed, TierStream)).NextFloat() * total;
            for (var i = 0; i < shifted.Length; i++)
            {
                roll -= shifted[i];
                if (roll < 0f)
                    return (EquipmentTier)i;
            }
            // Kayan nokta artığı: ağırlığı olan son tier.
            for (var i = shifted.Length - 1; i >= 0; i--)
            {
                if (shifted[i] > 0f)
                    return (EquipmentTier)i;
            }
            return EquipmentTier.White;
        }

        /// <summary>luck uygulanmış ağırlıklar: alttan başlayarak her tierin bir payı bir üstüne geçer (sınıf açıklaması).</summary>
        public static float[] Shift(float[] weights, float luck)
        {
            var result = (float[])weights.Clone();
            for (var i = 0; i < result.Length - 1; i++)
            {
                var fraction = UnityEngine.Mathf.Clamp01(luck - i);
                if (fraction <= 0f)
                    break;
                var moved = result[i] * fraction;
                result[i] -= moved;
                result[i + 1] += moved;
            }
            return result;
        }
    }
}
