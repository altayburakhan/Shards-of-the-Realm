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
    /// Hasarın tipi: canlıların dirençleri ve zayıflıkları (DamageResistances) buna göre işler. Zırh fiziksel hasara karşı
    /// direnç verir. DamageKind teslim biçimidir (doğrudan vuruş, yanma tıkı...), tip ondan ayrıdır: Magma Kılıcı'nın
    /// vuruşu Hit ama Ateş tipindedir. Asset'lerde sayı olarak saklanır: yenileri sona eklenir.
    /// </summary>
    public enum DamageType
    {
        Physical,
        Fire,
        Water,
        Lightning,
        Sound,
        Rot,
        Poison,
        Blood,
        /// <summary>Toprak (büyücünün dördüncü temel elementi): kaya, deprem; iskeletlerin kemiğini kırar.</summary>
        Earth,
    }

    public static class DamageTypes
    {
        public const int Count = 9;

        /// <summary>Teslim biçiminin varsayılan tipi: yanma Ateş, zehir Zehir, kanama Kan, yıldırım Yıldırım, çürüme Çürüme.</summary>
        public static DamageType FromKind(DamageKind kind) => kind switch
        {
            DamageKind.Burn => DamageType.Fire,
            DamageKind.Poison => DamageType.Poison,
            DamageKind.Bleed => DamageType.Blood,
            DamageKind.Lightning => DamageType.Lightning,
            DamageKind.Rot => DamageType.Rot,
            _ => DamageType.Physical,
        };

        /// <summary>Dil anahtarı (damage_type.fire ...).</summary>
        public static string Key(DamageType type) => "damage_type." + type.ToString().ToLowerInvariant();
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
        /// <summary>Hasar tipi (verilmezse teslim biçiminden: Hit fiziksel, Burn ateş...).</summary>
        public readonly DamageType Type;

        public DamageInfo(int amount, Vector2 direction, float knockback = 0f, GameObject source = null, bool critical = false,
            DamageKind kind = DamageKind.Hit, bool ignoresArmor = false)
            : this(amount, direction, knockback, source, critical, kind, ignoresArmor, DamageTypes.FromKind(kind))
        {
        }

        public DamageInfo(int amount, Vector2 direction, float knockback, GameObject source, bool critical,
            DamageKind kind, bool ignoresArmor, DamageType type)
        {
            Type = type;
            IgnoresArmor = ignoresArmor;
            IsCritical = critical;
            Kind = kind;
            Amount = Mathf.Max(0, amount);
            Direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.zero;
            Knockback = Mathf.Max(0f, knockback);
            Source = source;
        }

        public DamageInfo With(int amount, float knockback) =>
            new DamageInfo(amount, Direction, knockback, Source, IsCritical, Kind, IgnoresArmor, Type);

        /// <summary>Aynı vuruş, başka tipte (ör. Magma Kılıcı'nın vuruşu Ateş).</summary>
        public DamageInfo WithType(DamageType type) =>
            new DamageInfo(Amount, Direction, Knockback, Source, IsCritical, Kind, IgnoresArmor, type);
    }
}
