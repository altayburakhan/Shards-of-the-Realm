using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Equipment;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Düşen eşyanın tieri, bölüme göre yedi dilim (SHA-69: tier bölüm bölüm artar; SHA-267: 12 bölümlük bölgeye göre
    /// yarıya sıkıştı): 1 beyaz %85, yeşil %12, mavi %3; 2 beyaz %70, yeşil %25, mavi %5; 3 beyaz %55, yeşil %32, mavi %12,
    /// mor %1; 4 beyaz %35, yeşil %40, mavi %22, mor %3; 5-6 beyaz yok, yeşil %55, mavi %33, mor %10, turuncu %2; 7-8 yeşil
    /// %35, mavi %40, mor %20, turuncu %5; 9 ve sonrası yeşil %20, mavi %40, mor %28, turuncu %12. Mor 3., turuncu 5.
    /// bölümden önce düşmez.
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
        /// <summary>
        /// Bu bölümden önce hiçbir kaynaktan (ödül şansı, Kamp şansı, lanetli sandık) mor / turuncu çıkmaz: tier bölüm
        /// bölüm açılır (SHA-69).
        /// </summary>
        public const int FirstPurpleRoom = 3;
        public const int FirstOrangeRoom = 5;

        /// <summary>Lanetli sandıkta erken / geç ayrımı.</summary>
        public const int EarlyRooms = 5;

        /// <summary>Dilimler: bu bölüme kadar (dahil) beyaz, yeşil, mavi, mor, turuncu ağırlıkları; sonuncusu sonrası için.</summary>
        public static readonly (int lastRoom, float[] weights)[] Brackets =
        {
            (1, new[] { 85f, 12f, 3f, 0f, 0f }),
            (2, new[] { 70f, 25f, 5f, 0f, 0f }),
            (3, new[] { 55f, 32f, 12f, 1f, 0f }),
            (4, new[] { 35f, 40f, 22f, 3f, 0f }),
            (6, new[] { 0f, 55f, 33f, 10f, 2f }),
            (8, new[] { 0f, 35f, 40f, 20f, 5f }),
            (int.MaxValue, new[] { 0f, 20f, 40f, 28f, 12f }),
        };

        /// <summary>
        /// Lanetli sandığın silahı: en az mavi, normal tablodan bir basamak iyi. 1-2. bölüm mavi (mor ve turuncu
        /// FirstPurpleRoom / FirstOrangeRoom sınırıyla kesilir), 3-4. bölüm mavi %70, mor %30; 5. bölüm mavi %70, mor %25,
        /// turuncu %5.
        /// </summary>
        public static readonly float[] CursedEarlyWeights = { 0f, 0f, 70f, 25f, 5f };
        /// <summary>EarlyRooms'tan (5) sonra: mavi %40, mor %40, turuncu %20.</summary>
        public static readonly float[] CursedLateWeights = { 0f, 0f, 40f, 40f, 20f };

        /// <summary>Ödül formülü: 1. bölümde ve RewardLuckEndRoom'da garanti parçanın luck'ı (arası doğrusal, sonrası sabit).</summary>
        public const float RewardLuckStart = 0.5f;
        public const float RewardLuckEnd = 1.8f;
        public const int RewardLuckEndRoom = 12;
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
            Roll(WeightsFor(roomNumber), seed, RewardLuck(roomNumber, grade) + bonusLuck, roomNumber);

        /// <summary>roomNumber'ıncı bölümde bu derecedeki ödülün tier olasılıkları (yüzde; araç ve belge için).</summary>
        public static float[] RewardWeights(int roomNumber, RewardGrade grade) =>
            Cap(Shift(WeightsFor(roomNumber), RewardLuck(roomNumber, grade)), roomNumber);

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
            Roll(WeightsFor(roomNumber), seed, luck, roomNumber);

        /// <summary>Lanetli sandıktan çıkan silahın tieri (en az mavi; bölüm sınırı aynen geçerli).</summary>
        public static EquipmentTier RollCursed(int roomNumber, ulong seed) =>
            Roll(roomNumber <= EarlyRooms ? CursedEarlyWeights : CursedLateWeights, seed, 0f, roomNumber);

        /// <summary>Bu bölümde çıkabilecek en iyi tier.</summary>
        public static EquipmentTier MaxTierFor(int roomNumber) =>
            roomNumber < FirstPurpleRoom ? EquipmentTier.Blue :
            roomNumber < FirstOrangeRoom ? EquipmentTier.Purple : EquipmentTier.Orange;

        /// <summary>Bölümün üst sınırının üstündeki ağırlıklar sınırdaki tiere iner (şans eşyayı sınırdan öteye taşımaz).</summary>
        public static float[] Cap(float[] weights, int roomNumber)
        {
            var max = (int)MaxTierFor(roomNumber);
            var result = (float[])weights.Clone();
            for (var i = max + 1; i < result.Length; i++)
            {
                result[max] += result[i];
                result[i] = 0f;
            }
            return result;
        }

        private static EquipmentTier Roll(float[] weights, ulong seed, float luck, int roomNumber)
        {
            var shifted = Cap(Shift(weights, luck), roomNumber);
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
