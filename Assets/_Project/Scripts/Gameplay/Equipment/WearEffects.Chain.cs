using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Zincir takımı.
    /// Zincir Zırh, Halka Şıngırtısı: blok başına ek Gerilim; mordan itibaren kusursuz blok saldıranı sersemletir, turuncuda
    /// hasar da yansıtır. Takımda Gerilim en az yarı doluyken alınan hasar az.
    /// Zincir Eldiven, Karşı Vuruş: bloktan sonraki ilk vuruş ek hasar (kusursuz blokta daha çok); mordan itibaren
    /// isabette Gerilim, turuncuda Kalkan Darbesi beklemesi kısalır. Takımda sersemletir ve ek Gerilim.
    /// Zincir Çizme, Sağlam Duruş: blokta daha az yavaşlar, daha az savrulursun. Takımda blok başına ek Gerilim.
    /// </summary>
    public partial class WearEffects
    {
        private bool counterReady;
        private bool counterPerfect;
        private Health counterTarget;
        private float shownBlockSlow = -1f;

        public bool CounterReady => counterReady;

        private PlayerGrit Grit => TryGetComponent(out PlayerGrit grit) ? grit : null;

        private void ChainOnBlock(GameObject attacker, bool perfect)
        {
            var grit = Grit;
            var extra = Wear(EquipmentEffect.ChainBlockGrit) + WearSet(EquipmentEffect.WearSetChainBlockGrit);
            if (grit != null && extra > 0f)
                grit.Add(extra);
            if (Wear(EquipmentEffect.CounterDamage) > 0f)
            {
                counterReady = true;
                counterPerfect = perfect;
            }
            if (!perfect || attacker == null)
                return;
            var target = attacker.GetComponentInParent<Health>();
            if (target == null || target.IsDead)
                return;
            var reflect = Mathf.RoundToInt(Wear(EquipmentEffect.ChainPerfectReflect));
            if (reflect > 0)
                target.TakeDamage(new DamageInfo(reflect, (Vector2)(target.transform.position - transform.position), 0f, gameObject));
            Stun(target, Wear(EquipmentEffect.ChainPerfectStun));
        }

        private static void Stun(Health target, float seconds)
        {
            if (seconds > 0f && target != null && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                stagger.Apply(Vector2.zero, 0.05f, seconds);
        }

        private int CounterEmpower(Health target, int damage)
        {
            if (!counterReady)
                return damage;
            counterReady = false;
            counterTarget = target;
            var bonus = counterPerfect && Wear(EquipmentEffect.CounterPerfectDamage) > 0f
                ? Wear(EquipmentEffect.CounterPerfectDamage)
                : Wear(EquipmentEffect.CounterDamage);
            return Mathf.RoundToInt(damage * (1f + bonus));
        }

        private void CounterOnHit(Health target)
        {
            if (counterTarget == null || target != counterTarget)
                return;
            counterTarget = null;
            var grit = Grit;
            var gain = Wear(EquipmentEffect.CounterGrit) + WearSet(EquipmentEffect.WearSetCounterGrit);
            if (grit != null && gain > 0f)
                grit.Add(gain);
            var shorten = Wear(EquipmentEffect.CounterBashCooldown);
            if (shorten > 0f && TryGetComponent(out ShieldBash bash))
                bash.ShortenCooldown(shorten);
            Stun(target, WearSet(EquipmentEffect.WearSetCounterStun));
        }

        private int GritGuardFilter(int amount)
        {
            var guard = WearSet(EquipmentEffect.WearSetGritGuard);
            var grit = Grit;
            if (guard <= 0f || grit == null || grit.Fraction < 0.5f)
                return amount;
            return EquipmentEffects.ReduceFraction(amount, guard);
        }

        private float BlockKnockback(DamageInfo hit)
        {
            var reduction = Wear(EquipmentEffect.BlockKnockbackReduction);
            if (reduction <= 0f || hit.Knockback <= 0f || combat == null || !combat.Blocks(hit.Direction))
                return hit.Knockback;
            return hit.Knockback * Mathf.Clamp01(1f - reduction);
        }

        private void TickChain()
        {
            var reduction = Wear(EquipmentEffect.BlockSlowReduction);
            if (Mathf.Approximately(reduction, shownBlockSlow) || upgrades == null || upgrades.Stats == null)
                return;
            shownBlockSlow = reduction;
            // Blokta hız çarpanı m ise yavaşlama (1 - m); bunun reduction kadarı geri verilir.
            var baseMultiplier = upgrades.Stats.GetBase(PlayerStat.BlockMoveMultiplier);
            SetGroup("block-slow", reduction > 0f,
                StatModifier.Add(PlayerStat.BlockMoveMultiplier, (1f - baseMultiplier) * Mathf.Clamp01(reduction)));
        }
    }
}
