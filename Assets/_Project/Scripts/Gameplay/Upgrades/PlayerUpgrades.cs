using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Oyuncunun aldığı yükseltmeleri tutar ve değerleri can, hareket ve savaş bileşenlerine uygular.
    /// Temel değerler bileşenlerin kendi ayarlarından okunur.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerMovement), typeof(PlayerCombat))]
    public class PlayerUpgrades : MonoBehaviour
    {
        public const string WarriorClassId = "warrior";

        [SerializeField] private string classId = WarriorClassId;

        private readonly List<UpgradeDefinition> owned = new List<UpgradeDefinition>();
        private Health health;
        private PlayerMovement movement;
        private PlayerCombat combat;
        private PlayerStats stats;

        public event Action<UpgradeDefinition> UpgradeApplied;

        public string ClassId => classId;
        public IReadOnlyList<UpgradeDefinition> Owned => owned;
        public PlayerStats Stats => stats;

        public int CountOf(UpgradeDefinition upgrade)
        {
            var count = 0;
            foreach (var item in owned)
            {
                if (item.id == upgrade.id)
                    count++;
            }
            return count;
        }

        /// <summary>Bu oyuncuya uygun mu ve henüz sınıra ulaşmadı mı?</summary>
        public bool CanTake(UpgradeDefinition upgrade) =>
            upgrade != null && upgrade.IsAvailableFor(classId) && CountOf(upgrade) < Mathf.Max(1, upgrade.maxStacks);

        public bool Apply(UpgradeDefinition upgrade)
        {
            if (!CanTake(upgrade))
                return false;

            owned.Add(upgrade);
            stats.AddModifiers(upgrade.modifiers);
            Push();

            if (upgrade.healPercent > 0f)
                health.Heal(Mathf.RoundToInt(health.Max * upgrade.healPercent));

            AddEffect(upgrade.effect);

            UpgradeApplied?.Invoke(upgrade);
            return true;
        }

        /// <summary>Takılı ekipmanın (silah/kalkan) değer etkisini ayarlar; aynı yuvadaki eski etki kalkar.</summary>
        public void SetEquipmentModifiers(string slot, IEnumerable<StatModifier> modifiers)
        {
            stats.SetGroup("equipment:" + slot, modifiers);
            Push();
        }

        /// <summary>Özel etkinin bileşenini oyuncuya ekler (zaten varsa dokunmaz).</summary>
        private void AddEffect(UpgradeEffect effect)
        {
            switch (effect)
            {
                case UpgradeEffect.CounterAttack:
                    if (GetComponent<CounterAttack>() == null)
                        gameObject.AddComponent<CounterAttack>();
                    break;
                case UpgradeEffect.KillShield:
                    if (GetComponent<KillShield>() == null)
                        gameObject.AddComponent<KillShield>();
                    break;
            }
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();

            stats = new PlayerStats();
            stats.SetBase(PlayerStat.MaxHealth, health.Max);
            stats.SetBase(PlayerStat.MoveSpeed, movement.MoveSpeed);
            stats.SetBase(PlayerStat.AttackDamage, combat.BaseAttackDamage);
            stats.SetBase(PlayerStat.BlockReduction, combat.BaseBlockReduction);
        }

        private void Push()
        {
            var maxHealth = Mathf.RoundToInt(stats.Get(PlayerStat.MaxHealth));
            if (maxHealth != health.Max)
                health.SetMaxHealth(maxHealth);

            movement.MoveSpeed = stats.Get(PlayerStat.MoveSpeed);
            combat.ApplyStats(
                stats.Get(PlayerStat.AttackDamage),
                stats.Get(PlayerStat.AttackSpeed),
                stats.Get(PlayerStat.CritChance),
                stats.Get(PlayerStat.BlockReduction));
        }
    }
}
