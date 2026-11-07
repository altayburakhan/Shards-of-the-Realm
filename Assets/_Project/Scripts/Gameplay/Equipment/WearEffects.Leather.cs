using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Deri takımı.
    /// Deri Zırh, Av Kokusu: öldürmeler can yeniler, oda temizlenince ek can; mordan itibaren her öldürme bir Av Kokusu
    /// katı (saldırı hızı, HuntSeconds sürer, öldürmede yenilenir); turuncuda katlar doluyken ilk vuruş HuntEmpowered kat
    /// hasar verir ve katları sıfırlar. Takımda kat başına hız, oda temizlenince ek can.
    /// Deri Eldiven, Sıkı Kavrayış: kritik ihtimali (değer), kritik sersemletir, kritikle öldürme ek altın düşürebilir.
    /// Takımda kat başına kritik ihtimali.
    /// Deri Çizme, İz Sürücü: öldürünce kısa hız, tuzak hasarı az, turuncuda oda temizlenince sonraki odaya kadar hız.
    /// Takımda katlar uzun sürer.
    /// </summary>
    public partial class WearEffects
    {
        private int hunt;
        private float huntEndsAt;
        private int shownHunt = -1;

        public int HuntStacks => hunt;

        private float HuntSeconds => Wear(EquipmentEffect.HuntSeconds) + WearSet(EquipmentEffect.WearSetHuntSeconds);

        private void LeatherOnKill()
        {
            var heal = Mathf.RoundToInt(Wear(EquipmentEffect.HuntKillHeal));
            if (heal > 0 && health != null && !health.IsDead)
                health.Heal(heal);
            var max = Mathf.RoundToInt(Wear(EquipmentEffect.HuntMaxStacks));
            if (max > 0)
            {
                hunt = Mathf.Min(max, hunt + 1);
                huntEndsAt = Now + HuntSeconds;
            }
            var speed = Wear(EquipmentEffect.KillSpeedBoost);
            if (speed > 0f)
                Timed("kill-speed", StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed), Wear(EquipmentEffect.KillSpeedSeconds));
        }

        private void LeatherOnRoomCleared()
        {
            var heal = Mathf.RoundToInt(Wear(EquipmentEffect.HuntClearHeal) + WearSet(EquipmentEffect.WearSetHuntClearHeal));
            if (heal > 0 && health != null && !health.IsDead)
                health.Heal(heal);
            var speed = Wear(EquipmentEffect.ClearSpeedBoost);
            SetGroup("clear-speed", speed > 0f, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed));
        }

        private void LeatherOnRoomStarted() => SetGroup("clear-speed", false);

        private int HuntEmpower(int damage)
        {
            var multiplier = Wear(EquipmentEffect.HuntEmpowered);
            var max = Mathf.RoundToInt(Wear(EquipmentEffect.HuntMaxStacks));
            if (multiplier <= 0f || max <= 0 || hunt < max)
                return damage;
            hunt = 0;
            return Mathf.RoundToInt(damage * multiplier);
        }

        private void LeatherOnCrit(Health target)
        {
            var stun = Wear(EquipmentEffect.CritStun);
            if (stun > 0f && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                stagger.Apply(Vector2.zero, 0.05f, stun);
            var chance = Wear(EquipmentEffect.CritKillGoldChance);
            if (target.IsDead && target.CountsAsKill && chance > 0f && Roll() < chance)
                EarnGold(Mathf.RoundToInt(Wear(EquipmentEffect.CritKillGold)));
        }

        private int TrapFilter(DamageInfo hit, int amount)
        {
            var reduction = Wear(EquipmentEffect.TrapDamageReduction);
            if (reduction <= 0f || hit.Source == null || hit.Source.GetComponentInParent<IHazardZone>() == null)
                return amount;
            return EquipmentEffects.ReduceFraction(amount, reduction);
        }

        private void TickLeather()
        {
            if (hunt > 0 && Now >= huntEndsAt)
                hunt = 0;
            if (hunt == shownHunt)
                return;
            shownHunt = hunt;
            var attack = Wear(EquipmentEffect.HuntAttackSpeed);
            var move = WearSet(EquipmentEffect.WearSetHuntMoveSpeed);
            var crit = WearSet(EquipmentEffect.WearSetHuntCritChance);
            SetGroup("hunt", hunt > 0 && (attack > 0f || move > 0f || crit > 0f),
                StatModifier.Multiply(PlayerStat.AttackSpeed, 1f + attack * hunt),
                StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + move * hunt),
                StatModifier.Add(PlayerStat.CritChance, crit * hunt));
        }
    }
}
