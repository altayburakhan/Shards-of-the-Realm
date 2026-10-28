using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Kül takımı (ateş): Kül Kılıcı yeşilden itibaren ateş direnci verir (bütün ateş hasarı azalır, turuncuda hiç). Kül
    /// Kalkanı yanmaya karşı: yeşilde yanma hasarı yarıya iner, maviden itibaren yanma hasar vermez, mordan itibaren yanma
    /// hasar yerine aynı miktarda iyileştirir. Takımda her ateş hasarı (sıfırlansa da) oyuncuyu iyileştirir.
    /// </summary>
    public partial class EquipmentEffects : IOverTimeDamageFilter
    {
        /// <summary>Ateş hasarı: yanma tıkları ve ateş türündeki vuruşlar.</summary>
        public static bool IsFire(DamageKind kind) => kind == DamageKind.Burn;

        /// <summary>Süreli hasar (Health): ateşse direnç, yanma koruması ve takımın iyileşmesi.</summary>
        public int FilterOverTime(int amount, DamageKind kind, GameObject source) =>
            IsFire(kind) ? AshFire(amount, true) : amount;

        /// <summary>
        /// Ateş hasarı: takımda her ateş hasarı iyileştirir; yanmaysa önce kalkan (iyileşme ya da bağışıklık), sonra kılıcın
        /// direnci ve kalkanın yanma azaltması. Kalan hasarı döner.
        /// </summary>
        public int AshFire(int amount, bool burning)
        {
            if (amount <= 0)
                return amount;
            var setHeal = Mathf.RoundToInt(Equipment.SetEffect(EquipmentEffect.SetFireHeal));
            if (setHeal > 0)
                HealSelf(setHeal);
            if (burning && Equipment.Effect(EquipmentEffect.BurnHeals) > 0f)
            {
                HealSelf(amount);
                return 0;
            }
            if (burning && Equipment.Effect(EquipmentEffect.BurnImmunity) > 0f)
                return 0;
            var resist = Equipment.Effect(EquipmentEffect.FireResistance);
            if (resist >= 1f)
                return 0;
            amount = resist > 0f ? Mathf.RoundToInt(amount * (1f - resist)) : amount;
            var reduction = burning ? Equipment.Effect(EquipmentEffect.BurnDamageReduction) : 0f;
            return reduction > 0f ? Mathf.RoundToInt(amount * (1f - reduction)) : amount;
        }

        private void HealSelf(int amount)
        {
            if (TryGetComponent(out Health health) && !health.IsDead)
                health.Heal(amount);
        }
    }
}
