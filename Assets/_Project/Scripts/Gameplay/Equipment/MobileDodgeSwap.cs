using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Telefonda takla yok (SHA-226); eşyalardaki takla değerleri başka değerlere döner (SHA-246). PC'de hiçbir şey
    /// değişmez. Takla bekleme süresi saldırı hızına, ek takla hakkı blok şansına, takla sonrası hız ve takla mesafesi
    /// kalıcı yürüme hızına, dolgunun takla iadesi azami cana çevrilir. Dönen etkiler telefonda 0 okunur (kartta
    /// görünmez, çalışmaz); yerine geçen değerler eşyanın değerlerine eklenir.
    /// </summary>
    public static class MobileDodgeSwap
    {
        /// <summary>Ek takla hakkı başına blok şansı.</summary>
        public const float BlockChancePerCharge = 0.05f;
        /// <summary>Takla sonrası hızın kalıcı yürüme hızı karşılığı (yarısı; hep açık olduğu için).</summary>
        public const float DodgeSpeedToMoveSpeed = 0.5f;
        /// <summary>Takla mesafesinin kalıcı yürüme hızı karşılığı (üçte biri).</summary>
        public const float DodgeDistanceToMoveSpeed = 1f / 3f;
        /// <summary>Dolgunun takla iadesi yerine azami can.</summary>
        public const float PaddingRefundHealth = 15f;
        /// <summary>Nöbetçi zırhının "kusursuz blok taklayı yeniler" özelliği yerine kusursuz blok şansı.</summary>
        public const float DodgeResetToPerfectChance = 0.15f;

        public static bool Active => Core.MobileTuning.Active;

        /// <summary>Telefonda yerini başka değere bırakan (0 okunan) etki mi?</summary>
        public static bool Replaces(EquipmentEffect effect) => Active && IsSwapped(effect);

        public static bool IsSwapped(EquipmentEffect effect) =>
            effect == EquipmentEffect.ExtraDodgeCharges || effect == EquipmentEffect.DodgeSpeedBoost ||
            effect == EquipmentEffect.DodgeSpeedSeconds || effect == EquipmentEffect.DodgeDistance ||
            effect == EquipmentEffect.PaddingDodgeRefund;

        /// <summary>
        /// Tek değerin telefondaki karşılığı: takla bekleme süresi kısalması aynı oranda saldırı hızı; kusursuz bloğun
        /// taklayı yenilemesi kusursuz blok şansı.
        /// </summary>
        public static StatModifier Swap(StatModifier modifier)
        {
            if (Active && modifier.stat == PlayerStat.PerfectBlockDodgeReset && modifier.value > 0f)
                return StatModifier.Add(PlayerStat.PerfectBlockChance, DodgeResetToPerfectChance);
            if (!Active || modifier.stat != PlayerStat.DodgeCooldown)
                return modifier;
            if (modifier.operation == StatOperation.Multiply && modifier.value < 1f)
                return StatModifier.Multiply(PlayerStat.AttackSpeed, 2f - modifier.value);
            return modifier;
        }

        /// <summary>
        /// Telefonda değerlerin karşılıklarını uygular: takla bekleme satırlarını çevirir, dönen etkilerin karşılığını
        /// ekler. effectOf etkinin ham (dönmemiş) toplamını verir.
        /// </summary>
        public static void Apply(List<StatModifier> modifiers, System.Func<EquipmentEffect, float> effectOf)
        {
            if (!Active)
                return;
            for (var i = 0; i < modifiers.Count; i++)
                modifiers[i] = Swap(modifiers[i]);
            var charges = effectOf(EquipmentEffect.ExtraDodgeCharges);
            if (charges > 0f)
                modifiers.Add(StatModifier.Add(PlayerStat.AutoBlockChance, charges * BlockChancePerCharge));
            var speed = effectOf(EquipmentEffect.DodgeSpeedBoost) * DodgeSpeedToMoveSpeed +
                        effectOf(EquipmentEffect.DodgeDistance) * DodgeDistanceToMoveSpeed;
            if (speed > 0f)
                modifiers.Add(StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed));
            if (effectOf(EquipmentEffect.PaddingDodgeRefund) > 0f)
                modifiers.Add(StatModifier.Add(PlayerStat.MaxHealth, PaddingRefundHealth));
        }
    }
}
