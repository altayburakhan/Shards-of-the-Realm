using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    public enum Faction
    {
        Player,
        Enemy,
    }

    /// <summary>Hasarın türü: hasar yazısı süreli hasarları (zehir, yanma) kendi renginde ve simgesiyle gösterir.</summary>
    public enum DamageKind
    {
        Hit,
        Bleed,
        Poison,
        Burn,
        /// <summary>Yıldırım (Şimşek takımı): zincirleme ve düşen yıldırım, bağlı düşmanlara yayılan hasar.</summary>
        Lightning,
        /// <summary>Çürüme (Paslı takımı).</summary>
        Rot,
    }

    /// <summary>
    /// Bir vuruşun bilgisi. Direction: saldırandan hedefe doğru (hedefin savrulacağı yön).
    /// </summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly Vector2 Direction;
        public readonly float Knockback;
        public readonly GameObject Source;
        /// <summary>Kritik vuruş (hasar yazısı kırmızı ve büyük çıkar).</summary>
        public readonly bool IsCritical;
        public readonly DamageKind Kind;
        /// <summary>Zırhı ve kalkanı yoksayar (Kristal Kılıç): hedefin IArmorFilter'ları atlanır.</summary>
        public readonly bool IgnoresArmor;

        public DamageInfo(int amount, Vector2 direction, float knockback = 0f, GameObject source = null, bool critical = false,
            DamageKind kind = DamageKind.Hit, bool ignoresArmor = false)
        {
            IgnoresArmor = ignoresArmor;
            IsCritical = critical;
            Kind = kind;
            Amount = Mathf.Max(0, amount);
            Direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.zero;
            Knockback = Mathf.Max(0f, knockback);
            Source = source;
        }

        public DamageInfo With(int amount, float knockback) => new DamageInfo(amount, Direction, knockback, Source, IsCritical, Kind, IgnoresArmor);
    }
}
