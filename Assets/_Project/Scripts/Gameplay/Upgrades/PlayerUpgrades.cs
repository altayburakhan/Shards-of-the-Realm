using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Oyuncunun aldığı yükseltmeleri tutar ve değerleri can, hareket ve savaş bileşenlerine uygular.
    /// Temel değerler bileşenlerin kendi ayarlarından okunur. Tier'lı yükseltmede yalnızca son alınan tier'ın değerleri
    /// geçerlidir ("upgrade:{id}" değer grubu her alışta yeni tier'la değiştirilir).
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerMovement), typeof(PlayerCombat))]
    public class PlayerUpgrades : MonoBehaviour
    {
        public const string WarriorClassId = Core.PlayerClasses.Warrior;
        public const string MageClassId = Core.PlayerClasses.Mage;

        [SerializeField] private string classId = WarriorClassId;

        private readonly List<UpgradeDefinition> owned = new List<UpgradeDefinition>();
        private Health health;
        private PlayerMovement movement;
        private PlayerCombat combat;
        private PlayerDodge dodge;
        private PlayerStats stats;

        public event Action<UpgradeDefinition> UpgradeApplied;
        /// <summary>Bütün yükseltmeler silindi (cheat paneli).</summary>
        public event Action UpgradesCleared;

        public string ClassId => classId;

        /// <summary>Sınıfı değiştirir (PlayerClassLoadout, run başında): teklifler bu sınıfa göre gelir.</summary>
        public void SetClassId(string id) => classId = string.IsNullOrEmpty(id) ? WarriorClassId : id;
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
            upgrade != null && upgrade.IsAvailableFor(classId) && CountOf(upgrade) < upgrade.MaxLevel;

        /// <summary>Tier'lı yükseltmenin şu an geçerli tier'ı (alınmadıysa 0).</summary>
        public int LevelOf(UpgradeDefinition upgrade) => CountOf(upgrade);

        /// <summary>Son tier'ı alınmış ve bu efekti veren bir yükseltme var mı?</summary>
        public bool HasMastery(MasteryVisual visual)
        {
            if (visual == MasteryVisual.None)
                return false;
            foreach (var upgrade in owned)
            {
                if (upgrade.masteryVisual == visual && upgrade.IsTiered && CountOf(upgrade) >= upgrade.tiers.Count)
                    return true;
            }
            return false;
        }

        public bool Apply(UpgradeDefinition upgrade)
        {
            if (!CanTake(upgrade))
                return false;

            owned.Add(upgrade);
            if (upgrade.IsTiered)
                stats.SetGroup(PlayerStats.UpgradeGroupPrefix + upgrade.id, MobileBlockCards.ModifiersAt(upgrade, CountOf(upgrade)));
            else
                stats.AddModifiers(upgrade.modifiers);
            Push();

            if (upgrade.healPercent > 0f)
                health.Heal(Mathf.RoundToInt(health.Max * upgrade.healPercent));

            AddEffect(upgrade.effect);

            UpgradeApplied?.Invoke(upgrade);
            return true;
        }

        /// <summary>Bütün yükseltmeleri siler, değerleri başa döndürür ve canı doldurur (cheat paneli). Ekipman kalır.</summary>
        public void ClearAll()
        {
            owned.Clear();
            stats.ClearUpgrades();
            Push();
            health.Heal(health.Max);
            UpgradesCleared?.Invoke();
        }

        /// <summary>Geçici değer grubu (ör. Karşı Saldırı'nın öldürme sonrası hızı); null/boş kaldırır.</summary>
        public void SetTemporaryModifiers(string key, IEnumerable<StatModifier> modifiers)
        {
            stats.SetGroup("temp:" + key, modifiers);
            Push();
        }

        /// <summary>Kalıcı gelişimlerin (Kamp) değer grubu: run başında bir kez ayarlanır, cheat temizliğinde silinmez.</summary>
        public const string MetaGroup = "meta";

        /// <summary>Kalıcı gelişimlerin değer etkisini ayarlar (öncekini değiştirir).</summary>
        public void SetMetaModifiers(IEnumerable<StatModifier> modifiers)
        {
            stats.SetGroup(MetaGroup, modifiers);
            Push();
        }

        /// <summary>Takılı ekipmanın (silah/kalkan) değer etkisini ayarlar; aynı yuvadaki eski etki kalkar.</summary>
        public void SetEquipmentModifiers(string slot, IEnumerable<StatModifier> modifiers)
        {
            stats.SetGroup("equipment:" + slot, modifiers);
            Push();
        }

        /// <summary>Yapıya çarpma, kanama ve kombo atılması: biri açıksa FighterEffects eklenir ve ayarlanır.</summary>
        private void ApplyFighterEffects()
        {
            var wallSlam = stats.Get(PlayerStat.WallSlamDamage);
            var bleed = stats.Get(PlayerStat.BleedSeconds);
            var dash = stats.Get(PlayerStat.ComboDash);
            var effects = GetComponent<FighterEffects>();
            if (effects == null)
            {
                if (wallSlam <= 0f && bleed <= 0f && dash <= 0f)
                    return;
                effects = gameObject.AddComponent<FighterEffects>();
            }
            effects.Configure(wallSlam, bleed, Mathf.RoundToInt(stats.Get(PlayerStat.BleedMaxStacks)),
                stats.Get(PlayerStat.BleedLifesteal), dash, Mathf.RoundToInt(stats.Get(PlayerStat.BleedDamage)));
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
                case UpgradeEffect.BattleRhythm:
                    if (GetComponent<BattleRhythm>() == null)
                        gameObject.AddComponent<BattleRhythm>();
                    break;
                case UpgradeEffect.PerfectBlock:
                    if (GetComponent<PerfectBlock>() == null)
                        gameObject.AddComponent<PerfectBlock>();
                    break;
                case UpgradeEffect.Whirlwind:
                    if (GetComponent<Whirlwind>() == null)
                        gameObject.AddComponent<Whirlwind>();
                    break;
                case UpgradeEffect.ReflectShield:
                    if (GetComponent<ReflectShield>() == null)
                        gameObject.AddComponent<ReflectShield>();
                    Push();
                    break;
                case UpgradeEffect.ShieldThrow:
                    if (GetComponent<ShieldThrow>() == null)
                        gameObject.AddComponent<ShieldThrow>();
                    break;
                case UpgradeEffect.SpiritSwords:
                    if (GetComponent<SpiritSwords>() == null)
                        gameObject.AddComponent<SpiritSwords>();
                    break;
                case UpgradeEffect.SporeBurst:
                    if (GetComponent<SporeBurst>() == null)
                        gameObject.AddComponent<SporeBurst>();
                    Push();
                    break;
                case UpgradeEffect.KillShield:
                    if (GetComponent<KillShield>() == null)
                        gameObject.AddComponent<KillShield>();
                    Push();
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
            stats.SetBase(PlayerStat.Knockback, combat.BaseKnockback);
            stats.SetBase(PlayerStat.AttackArc, combat.BaseAttackArc);
            stats.SetBase(PlayerStat.AttackRange, combat.BaseAttackRange);
            stats.SetBase(PlayerStat.BlockMoveMultiplier, combat.BaseBlockMoveMultiplier);
            stats.SetBase(PlayerStat.BlockArc, combat.BaseBlockArc);
            stats.SetBase(PlayerStat.CleaveFalloff, combat.BaseCleaveFalloff);
            stats.SetBase(PlayerStat.AutoBlockChance, Core.MobileTuning.AutoBlockBaseChance);
            dodge = GetComponent<PlayerDodge>();
            if (dodge != null)
                stats.SetBase(PlayerStat.DodgeCooldown, dodge.CooldownSeconds);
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
            combat.ApplyReach(
                stats.Get(PlayerStat.Knockback),
                stats.Get(PlayerStat.AttackArc),
                stats.Get(PlayerStat.AttackRange),
                stats.Get(PlayerStat.BlockMoveMultiplier));
            combat.ApplyBlockEffects(
                stats.Get(PlayerStat.BlockArc),
                stats.Get(PlayerStat.BlockStunSeconds),
                stats.Get(PlayerStat.BlockReflectDamage) + stats.Get(PlayerStat.BlockReflectMaxHealth) * health.Max);
            combat.CleaveFalloff = stats.Get(PlayerStat.CleaveFalloff);
            combat.AutoBlockChance = stats.Get(PlayerStat.AutoBlockChance);
            // Telefonda Nöbetçi kartları otomatik kalkanı besler (PC'de blok elle, bunlar kullanılmaz).
            combat.AutoPerfectChance = Mathf.Clamp01(TouchCombatAssist.PerfectChance + stats.Get(PlayerStat.PerfectBlockChance));
            combat.AutoGuardArcBonus = Mathf.Max(0f, (stats.Get(PlayerStat.BlockArc) - combat.BaseBlockArc) / 2f);
            combat.AutoBlockProjectiles = GetComponent<ReflectShield>() != null;
            if (dodge != null)
                dodge.CooldownSeconds = stats.Get(PlayerStat.DodgeCooldown);
            if (TryGetComponent(out PlayerGrit grit))
            {
                grit.CapBonus = stats.Get(PlayerStat.GritCapBonus);
                grit.GainBonus = stats.Get(PlayerStat.GritGainBonus);
            }
            ApplyFighterEffects();
            if (TryGetComponent(out SporeBurst sporeBurst))
                sporeBurst.Configure(stats.Get(PlayerStat.SporeBurstChance), stats.Get(PlayerStat.SporeBurstDamage),
                    stats.Get(PlayerStat.SporeBurstRadius), stats.Get(PlayerStat.AttackDamage));
            if (TryGetComponent(out KillShield shield))
                shield.Configure(stats.Get(PlayerStat.KillShieldSeconds), stats.Get(PlayerStat.KillShieldReduction));
            ApplyResistances();
        }

        /// <summary>Zırh puanının fiziksel hasardan azalttığı oran: 20 zırh %17, 50 zırh %33, 100 zırh %50.</summary>
        public const float ArmorScale = 100f;

        public static float ArmorFraction(float armor) => armor <= 0f ? 0f : armor / (armor + ArmorScale);

        /// <summary>Fiziksel direnç: zırh ve Fiziksel Direnç (tablet ödülü) çarpılarak birleşir.</summary>
        public static float PhysicalFraction(float armor, float physicalResistance) =>
            1f - (1f - ArmorFraction(armor)) * (1f - Mathf.Clamp(physicalResistance, 0f, 0.9f));

        /// <summary>Hasar tipinin direnç değeri (fiziksel hariç: o zırhtan).</summary>
        public static PlayerStat ResistanceStat(DamageType type) => type switch
        {
            DamageType.Fire => PlayerStat.FireResistance,
            DamageType.Water => PlayerStat.WaterResistance,
            DamageType.Lightning => PlayerStat.LightningResistance,
            DamageType.Sound => PlayerStat.SoundResistance,
            DamageType.Rot => PlayerStat.RotResistance,
            DamageType.Poison => PlayerStat.PoisonResistance,
            DamageType.Blood => PlayerStat.BloodResistance,
            DamageType.Earth => PlayerStat.EarthResistance,
            _ => PlayerStat.PhysicalResistance,
        };

        /// <summary>Zırh ve tip dirençlerini oyuncunun DamageResistances'ına yazar.</summary>
        private void ApplyResistances()
        {
            var resistances = DamageResistances.On(gameObject);
            resistances.Set(DamageType.Physical,
                PhysicalFraction(stats.Get(PlayerStat.Armor), stats.Get(PlayerStat.PhysicalResistance)));
            for (var i = 1; i < DamageTypes.Count; i++)
            {
                var type = (DamageType)i;
                resistances.Set(type, stats.Get(ResistanceStat(type)));
            }
        }
    }
}
