using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Ametist takımı (uçan yaratıklar): Ametist Kılıç uçanlara fazla hasar verir; yeşilden itibaren bütün uçanlar (uzaklık
    /// fark etmez) yavaşlar, maviden itibaren uçanlar fazladan altın düşürür. Ametist Kalkan uçanlardan gelen hasarı oranla ve
    /// sabit azaltır; mordan itibaren uçanlar olasılıkla güç küresi düşürür (alınınca 15 sn rastgele güçlenme). Takımda
    /// uçanların hasarı çok azalır.
    /// </summary>
    public partial class EquipmentEffects
    {
        public const float PowerOrbSeconds = 15f;
        public const float PowerOrbBoost = 0.2f;
        public const int PowerOrbHeal = 15;
        public const string PowerOrbKey = "power-orb";

        [Tooltip("Güç küresi (döngü; yerde döner, çapa ortada).")]
        [SerializeField] private Sprite[] powerOrbFrames = new Sprite[0];

        public Sprite[] PowerOrbFrames => powerOrbFrames;

        public void SetAmethystFrames(Sprite[] orb) => powerOrbFrames = orb ?? new Sprite[0];

        /// <summary>Ölen düşmanın fazladan düşürdüğü altın (World bağlar: SpawnDirector); oyuncunun eşyası ayarlar.</summary>
        public static System.Func<Health, int> BonusGoldFor;

        /// <summary>Son verilen güçlenme (0 hasar, 1 hız, 2 saldırı hızı, 3 can; testler ve HUD için).</summary>
        public int LastPowerOrbKind { get; private set; } = -1;

        public static bool IsFlying(Health health) =>
            health != null && health.TryGetComponent(out EnemyController enemy) && enemy.IsFlying;

        private static Health AttackerOf(DamageInfo hit) => hit.Source != null ? hit.Source.GetComponentInParent<Health>() : null;

        /// <summary>Uçanlara giden kılıç hasarı artar (en az 1).</summary>
        private int AmethystOutgoing(Health target, int damage)
        {
            var bonus = Equipment.Effect(EquipmentEffect.FlyingDamageBonus);
            if (bonus <= 0f || damage <= 0 || !IsFlying(target))
                return damage;
            return damage + Mathf.Max(1, Mathf.RoundToInt(damage * bonus));
        }

        /// <summary>Uçanlardan gelen hasar: oranla, sonra sabit azalır, takımda bir kez daha (en az 1).</summary>
        private int AmethystFilter(DamageInfo hit, int amount)
        {
            if (amount <= 0 || !IsFlying(AttackerOf(hit)))
                return amount;
            amount = ReduceFraction(amount, Equipment.Effect(EquipmentEffect.FlyingDamageReduction));
            amount = ReduceFlat(amount, Equipment.Effect(EquipmentEffect.FlyingFlatReduction));
            return ReduceFraction(amount, Equipment.SetEffect(EquipmentEffect.SetFlyingDamageReduction));
        }

        /// <summary>Uçanların yürüme hızı çarpanı (EnemyController.SpeedModifier).</summary>
        public float AmethystSpeedFactor(EnemyController enemy)
        {
            var slow = Equipment.Effect(EquipmentEffect.FlyingSlow);
            return slow > 0f && enemy != null && enemy.IsFlying ? Mathf.Max(0f, 1f - slow) : 1f;
        }

        /// <summary>Ölen uçanın fazladan altını.</summary>
        public int AmethystBonusGold(Health dead) =>
            IsFlying(dead) ? Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.FlyingExtraGold)) : 0;

        /// <summary>Uçan bir düşman öldü: olasılıkla güç küresi düşer (Health.AnyDamaged).</summary>
        private void AmethystOnAnyDamage(Health target, DamageInfo hit, int dealt)
        {
            if (dealt > 0 && target != null && target.IsDead && target.Faction == Faction.Enemy && IsFlying(target))
                TryDropPowerOrb(target.transform.position);
        }

        /// <summary>Olasılığı tutarsa at'e güç küresi bırakır.</summary>
        public PowerOrb TryDropPowerOrb(Vector2 at)
        {
            var chance = Equipment.Effect(EquipmentEffect.PowerOrbChance);
            if (chance <= 0f || Roll() >= chance)
                return null;
            return PowerOrb.Spawn(this, at, powerOrbFrames, EffectMaterial);
        }

        /// <summary>Güç küresi alındı: 15 sn hasar, hız ya da saldırı hızı %20 artar, ya da 15 can.</summary>
        public void GrantPowerOrb()
        {
            LastPowerOrbKind = Mathf.Clamp(Mathf.FloorToInt(Roll() * 4f), 0, 3);
            switch (LastPowerOrbKind)
            {
                case 0:
                    TemporaryStat(PowerOrbKey, StatModifier.Multiply(PlayerStat.AttackDamage, 1f + PowerOrbBoost), PowerOrbSeconds);
                    break;
                case 1:
                    TemporaryStat(PowerOrbKey, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + PowerOrbBoost), PowerOrbSeconds);
                    break;
                case 2:
                    TemporaryStat(PowerOrbKey, StatModifier.Multiply(PlayerStat.AttackSpeed, 1f + PowerOrbBoost), PowerOrbSeconds);
                    break;
                default:
                    if (TryGetComponent(out Health health))
                        health.Heal(PowerOrbHeal);
                    break;
            }
        }
    }
}
