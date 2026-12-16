using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ekipman kutuları (HUD panelinin sağında): takılı kılıç ve kalkanın ikonu. Fare bir kutunun üstüne gelince
    /// üstünde parçanın adı ve özellikleri (değerler, yetenek, sandık bonusu) yazar. Parça değişince güncellenir;
    /// kalkan duvar olarak dikiliyse kalkan kutusu boş görünür.
    /// </summary>
    public class EquipmentPanel : MonoBehaviour
    {
        [SerializeField] private PlayerEquipment equipment;
        [SerializeField] private Image weaponIcon;
        [SerializeField] private Image shieldIcon;
        [SerializeField] private HudTooltip tooltip;

        public Sprite WeaponIcon => weaponIcon != null ? weaponIcon.sprite : null;
        public Sprite ShieldIcon => shieldIcon != null ? shieldIcon.sprite : null;
        public bool IsTooltipShown => tooltip != null && tooltip.IsShown;
        public string TooltipText => tooltip != null ? tooltip.Text : string.Empty;

        public void Configure(Image weapon, Image shield, HudTooltip hudTooltip)
        {
            weaponIcon = weapon;
            shieldIcon = shield;
            tooltip = hudTooltip;
        }

        public void Bind(PlayerEquipment playerEquipment)
        {
            if (isActiveAndEnabled)
                Unsubscribe();
            equipment = playerEquipment;
            if (isActiveAndEnabled)
                Subscribe();
            Refresh();
        }

        /// <summary>Yuvaları takılı parçalara göre çizer (parça değişince; testlerde elle).</summary>
        public void Refresh()
        {
            Show(weaponIcon, equipment != null ? equipment.Weapon : null);
            Show(shieldIcon, equipment != null ? equipment.Shield : null);
        }

        public void ShowTooltip(EquipmentSlot slot)
        {
            var item = Item(slot);
            var icon = slot == EquipmentSlot.Weapon ? weaponIcon : shieldIcon;
            if (tooltip == null || item == null || icon == null)
                return;
            // Kutunun (ikonun ebeveyni) hizasında.
            tooltip.Show(Describe(item, equipment.TierOf(slot), equipment.LevelOf(slot)), (RectTransform)icon.transform.parent);
        }

        public void HideTooltip()
        {
            if (tooltip != null)
                tooltip.Hide();
        }

        public EquipmentDefinition Item(EquipmentSlot slot) =>
            equipment == null ? null : equipment.ItemIn(slot);

        /// <summary>
        /// Parçanın açıklaması: adı (tier renginde), efsanedeyse "Efsane" satırı, değer eklemeleri (tierinkiler dahil), yeteneği ve
        /// sandık bonusu; yoksa "Ek özelliği yok".
        /// </summary>
        public static string Describe(EquipmentDefinition item, EquipmentTier tier = EquipmentTier.White,
            int level = ItemLevel.Max)
        {
            if (item == null)
                return string.Empty;
            tier = item.TierFor(tier);
            var sections = Sections(item, tier, level);
            var lines = new List<string>();
            var label = TierLabel(item);
            if (!string.IsNullOrEmpty(label))
                lines.Add(label);
            var header = lines.Count;
            if (sections.Type.HasValue)
                lines.Add(Loc.Format("equipment.damage_type", Loc.Get(DamageTypes.Key(sections.Type.Value))));
            if (!string.IsNullOrEmpty(sections.TypeTrait))
                lines.Add(sections.TypeTrait);
            lines.AddRange(sections.Stats);
            lines.AddRange(sections.Effects);
            lines.AddRange(sections.Abilities);
            // Takım bonusları en sonda.
            var partners = WearPartners(item);
            foreach (var line in sections.SetBonus)
                lines.Add(partners != null ? Loc.Format("equipment.wear_set_line", partners, line) : Loc.Format("equipment.set_bonus_line", line));
            if (lines.Count == header)
                lines.Add(Loc.Get("gamemenu.no_extras"));
            if (item.IsStarter)
                lines.Add(Loc.Get("equipment.starter_locked"));
            return HudTooltip.Format(item.Name, string.Join("\n", lines), EquipmentTiers.ColorOf(item, tier));
        }

        /// <summary>Giysinin takım ortakları ("Keten Ayakkabı + Keten Eldiven" ya da "Gambeson"); giysi değilse null.</summary>
        public static string WearPartners(EquipmentDefinition item)
        {
            if (item == null || item.slot == EquipmentSlot.Weapon || item.slot == EquipmentSlot.Shield ||
                !WearSets.TryFind(item.id, out var set))
                return null;
            string NameOf(string id) => Loc.GetOr($"equipment.{id}.name", id);
            return item.id == set.Armor ? NameOf(set.Boots) + " + " + NameOf(set.Gloves) : NameOf(set.Armor);
        }

        /// <summary>Parçanın özellikleri bölüm bölüm: değerler, tuşlu/özel yetenekler (Z:, R:, kalkan vuruşu...) ve takım bonusu.</summary>
        public class ItemSections
        {
            /// <summary>Kılıcın fiziksel olmayan hasar tipi (yoksa null) ve tipin vuruş etkisi (SHA-254: ayrı satır, simgeyle).</summary>
            public DamageType? Type;
            public string TypeTrait;
            /// <summary>Kısa değerler ("Zırh +66"): aynı değerin eklemeleri birleştirilmiş.</summary>
            public readonly List<string> Stats = new List<string>();
            /// <summary>Uzun etki cümleleri (tuşsuz).</summary>
            public readonly List<string> Effects = new List<string>();
            public readonly List<string> Abilities = new List<string>();
            public readonly List<string> SetBonus = new List<string>();
        }

        /// <summary>
        /// Tiersiz parçada "Efsane (tieri yok)" (kendi renginde); tierli parçada boş: tier yazılmaz, adın ve kutunun
        /// renginden anlaşılır (SHA-82). Eşya seviyesi (ItemLevel) de yazılmaz: "Seviye n" tier gibi okunuyordu.
        /// </summary>
        public static string TierLabel(EquipmentDefinition item) =>
            item.hasTiers
                ? string.Empty
                : $"<color=#{ColorUtility.ToHtmlStringRGB(EquipmentTiers.LegendaryColor)}>{Loc.Get("equipment.legendary")}</color>";

        public static ItemSections Sections(EquipmentDefinition item, EquipmentTier tier, int level = ItemLevel.Max)
        {
            var sections = new ItemSections();
            if (item == null)
                return sections;
            tier = item.TierFor(tier);
            if (item.slot == EquipmentSlot.Weapon && item.damageType != DamageType.Physical)
            {
                sections.Type = item.damageType;
                sections.TypeTrait = DescribeTypeTrait(item.damageType);
            }
            foreach (var modifier in Merge(item.ModifiersFor(tier, level)))
            {
                var line = DescribeModifier(modifier);
                if (!string.IsNullOrEmpty(line))
                    sections.Stats.Add(line);
            }
            var ability = DescribeAbility(item.ability);
            if (!string.IsNullOrEmpty(ability))
                sections.Abilities.Add(ability);
            var chest = item.chestChanceBonus + item.EffectValue(EquipmentEffect.ChestChance, tier);
            if (chest > 0f)
                sections.Effects.Add(Loc.Format("equipment.second_chest", Percent(chest)));
            foreach (EquipmentEffect effect in System.Enum.GetValues(typeof(EquipmentEffect)))
            {
                var line = DescribeEffect(effect, item.EffectValue(effect, tier));
                if (string.IsNullOrEmpty(line))
                    continue;
                if (EquipmentEffectValue.IsSetBonus(effect))
                    sections.SetBonus.Add(line);
                else
                    (IsKeyLine(line) ? sections.Abilities : sections.Effects).Add(line);
            }
            return sections;
        }

        /// <summary>
        /// Aynı değerin eklemelerini birleştirir (temel + tier zırhı "Zırh +55", "Zırh +11" yerine "Zırh +66"): toplamalar
        /// toplanır, çarpanlar çarpılır. Sıra ilk görülene göre.
        /// </summary>
        public static List<StatModifier> Merge(IEnumerable<StatModifier> modifiers)
        {
            var result = new List<StatModifier>();
            foreach (var modifier in modifiers)
            {
                var index = result.FindIndex(m => m.stat == modifier.stat && m.operation == modifier.operation);
                if (index < 0)
                {
                    result.Add(modifier);
                    continue;
                }
                var merged = result[index];
                merged.value = modifier.operation == StatOperation.Add ? merged.value + modifier.value : merged.value * modifier.value;
                result[index] = merged;
            }
            return result;
        }

        /// <summary>Kısa değer satırını ada ve değere böler ("Zırh +66" → "Zırh", "+66"); bölünemezse false.</summary>
        public static bool SplitStat(string line, out string name, out string value)
        {
            name = value = null;
            if (string.IsNullOrEmpty(line))
                return false;
            var at = line.IndexOf(" +", System.StringComparison.Ordinal);
            if (at < 0)
                at = line.IndexOf(" -", System.StringComparison.Ordinal);
            if (at <= 0)
                return false;
            name = line.Substring(0, at);
            value = line.Substring(at + 1);
            return true;
        }

        /// <summary>Tip etkisinin baştaki "Ateş: " kısmı olmadan (tip adı zaten yanında yazar).</summary>
        public static string TraitBody(string trait)
        {
            if (string.IsNullOrEmpty(trait))
                return trait;
            var at = trait.IndexOf(": ", System.StringComparison.Ordinal);
            return at > 0 && at < 16 ? Loc.Capitalize(trait.Substring(at + 2)) : trait;
        }

        /// <summary>Hasar tipinin kılıç vuruşundaki kendi etkisi (SHA-247, WeaponTypeTraits); fizikselde boş.</summary>
        public static string DescribeTypeTrait(DamageType type)
        {
            switch (type)
            {
                case DamageType.Fire:
                    return Loc.Format("type_trait.fire", Number(WeaponTypeTraits.FireSeconds), Percent(WeaponTypeTraits.FireFraction));
                case DamageType.Water:
                    return Loc.Format("type_trait.water", Percent(WeaponTypeTraits.WaterSlow), Number(WeaponTypeTraits.WaterSeconds));
                case DamageType.Lightning:
                    return Loc.Format("type_trait.lightning", Percent(WeaponTypeTraits.LightningChance), Percent(WeaponTypeTraits.LightningFraction));
                case DamageType.Sound:
                    return Loc.Format("type_trait.sound", Percent(WeaponTypeTraits.SoundChance), Number(WeaponTypeTraits.SoundStunSeconds));
                case DamageType.Rot:
                    return Loc.Format("type_trait.rot", Number(WeaponTypeTraits.RotSeconds), Percent(WeaponTypeTraits.RotFraction));
                case DamageType.Poison:
                    return Loc.Format("type_trait.poison", Number(WeaponTypeTraits.PoisonSeconds), Percent(WeaponTypeTraits.PoisonFraction));
                case DamageType.Blood:
                    return Loc.Format("type_trait.blood", Percent(WeaponTypeTraits.BloodLifesteal));
                default:
                    return null;
            }
        }

        /// <summary>Tuşa bağlı yetenek satırı mı ("Z: ...", "R: ...")?</summary>
        public static bool IsKeyLine(string line) =>
            line != null && line.Length > 2 && line[1] == ':' && char.IsUpper(line[0]);

        public static string DescribeModifier(StatModifier modifier)
        {
            var add = modifier.operation == StatOperation.Add;
            switch (modifier.stat)
            {
                case PlayerStat.AttackDamage:
                    return add ? Loc.Format("stat.damage", Number(modifier.value)) : Loc.Format("stat.damage_percent", Percent(modifier.value - 1f));
                case PlayerStat.AttackRange:
                    return add ? Loc.Format("stat.range", Number(modifier.value)) : Loc.Format("stat.range_percent", Percent(modifier.value - 1f));
                case PlayerStat.BlockReduction:
                    return add ? Loc.Format("stat.block", Percent(modifier.value)) : null;
                case PlayerStat.AttackSpeed:
                    return add ? null : Loc.Format("stat.attack_speed_percent", Percent(modifier.value - 1f));
                case PlayerStat.MaxHealth:
                    return add ? Loc.Format("stat.max_health", Number(modifier.value)) : Loc.Format("stat.max_health_percent", Percent(modifier.value - 1f));
                case PlayerStat.MoveSpeed:
                    return add ? null : Loc.Format("stat.move_speed_percent", Percent(modifier.value - 1f));
                case PlayerStat.CritChance:
                    return add ? Loc.Format("stat.crit_chance", Percent(modifier.value)) : null;
                case PlayerStat.AutoBlockChance:
                    // Yalnız telefonda anlamlı (otomatik blok, SHA-200); PC'de blok elle, satır gösterilmez.
                    return add && Core.MobileTuning.Active ? Loc.Format("stat.auto_block_chance", Percent(modifier.value)) : null;
                case PlayerStat.Armor:
                    return add ? Loc.Format("stat.armor", Number(modifier.value)) : null;
                case PlayerStat.DodgeCooldown:
                    return !add && modifier.value < 1f ? Loc.Format("stat.dodge_cooldown_percent", Percent(1f - modifier.value)) : null;
                case PlayerStat.FireResistance:
                case PlayerStat.WaterResistance:
                case PlayerStat.LightningResistance:
                case PlayerStat.SoundResistance:
                case PlayerStat.RotResistance:
                case PlayerStat.PoisonResistance:
                case PlayerStat.BloodResistance:
                case PlayerStat.EarthResistance:
                    return add ? ResistanceText(modifier.stat, modifier.value) : null;
                default:
                    return null;
            }
        }

        /// <summary>"Ateş direnci +%20" / "Ateş zayıflığı +%20".</summary>
        public static string ResistanceText(PlayerStat stat, float value)
        {
            var type = DamageType.Physical;
            for (var i = 1; i < DamageTypes.Count; i++)
            {
                if (PlayerUpgrades.ResistanceStat((DamageType)i) == stat)
                    type = (DamageType)i;
            }
            var name = Loc.Get(DamageTypes.Key(type));
            return value >= 0f ? Loc.Format("stat.resistance", name, Percent(value))
                : Loc.Format("stat.weakness", name, Percent(-value));
        }

        /// <summary>Etkinin açıklaması (değer 0 ise ya da sandık şansıysa null: sandık şansı ayrı satırda).</summary>
        public static string DescribeEffect(EquipmentEffect effect, float value)
        {
            if (value <= 0f)
                return null;
            switch (effect)
            {
                case EquipmentEffect.RoomGold: return Loc.Format("effect.room_gold", Number(value));
                case EquipmentEffect.SetScrollsPerRoom: return Loc.Format("effect.set_scrolls_per_room", Number(value));
                case EquipmentEffect.SetFlatDamageReduction: return Loc.Format("effect.set_flat_damage_reduction", Number(value));
                case EquipmentEffect.BashDamage: return Loc.Format("effect.bash_damage", Number(value));
                case EquipmentEffect.BashStunSeconds: return Loc.Format("effect.bash_stun_seconds", Number(value));
                case EquipmentEffect.TrapBlastDamage: return Loc.Format("effect.trap_blast_damage", Number(value));
                case EquipmentEffect.TrapBlastRadius: return Loc.Format("effect.trap_blast_radius", Number(value));
                case EquipmentEffect.TrapBlastChain: return Loc.Get("effect.trap_blast_chain");
                case EquipmentEffect.SetTrapBreakDamageBoost: return Loc.Format("effect.set_trap_break_damage_boost", Number(EquipmentEffects.BoostSeconds), Percent(value));
                case EquipmentEffect.WallSlow: return Loc.Format("effect.wall_slow", Percent(value));
                case EquipmentEffect.WallSlowRadius: return Loc.Format("effect.wall_slow_radius", Number(value));
                case EquipmentEffect.WallWidth: return Loc.Format("effect.wall_width", Number(value));
                case EquipmentEffect.WallExplodes: return Loc.Get("effect.wall_explodes");
                case EquipmentEffect.SetWallDamageBoost: return Loc.Format("effect.set_wall_damage_boost", Number(EquipmentEffects.BoostSeconds), Percent(value));
                case EquipmentEffect.HitSlow: return Loc.Format("effect.hit_slow", Percent(value));
                case EquipmentEffect.HitSlowSeconds: return Loc.Format("effect.hit_slow_seconds", Number(value));
                case EquipmentEffect.IceWaveSeconds: return Loc.Format("effect.ice_wave_seconds", Number(value), Percent(EquipmentEffects.IceWaveSlow));
                case EquipmentEffect.IceWaveFreezes: return Loc.Get("effect.ice_wave_freezes");
                case EquipmentEffect.SetSlowedDamageReduction: return Loc.Format("effect.set_slowed_damage_reduction", Percent(value));
                case EquipmentEffect.BlockFrost: return Loc.Format("effect.block_frost", Percent(Gameplay.Combat.Chill.FrostSlowPerStack), Gameplay.Combat.Chill.FrostStacksToFreeze,
                    Percent(Gameplay.Combat.Chill.ResistSlowBonus), Number(Gameplay.Combat.Chill.ResistSlowSeconds));
                case EquipmentEffect.FreezeSeconds: return Loc.Format("effect.freeze_seconds", Number(value));
                case EquipmentEffect.ThawDamage: return Loc.Format("effect.thaw_damage", Number(value));
                case EquipmentEffect.HitRootChance: return Loc.Format("effect.hit_root_chance", Percent(value));
                case EquipmentEffect.HitRootSeconds: return Loc.Format("effect.hit_root_seconds", Number(value));
                case EquipmentEffect.VineLashSeconds: return Loc.Format("effect.vine_lash_seconds", Number(value));
                case EquipmentEffect.SetHealPerRoot: return Loc.Format("effect.set_heal_per_root", Number(value));
                case EquipmentEffect.BlockRootChance: return Loc.Format("effect.block_root_chance", Percent(value));
                case EquipmentEffect.BlockRootSeconds: return Loc.Format("effect.block_root_seconds", Number(value));
                case EquipmentEffect.CritDamageBonus: return Loc.Format("effect.crit_damage_bonus", Number(value));
                case EquipmentEffect.BlockCritChance: return Loc.Format("effect.block_crit_chance", Number(EquipmentEffects.BlockCritSeconds), Percent(value));
                case EquipmentEffect.SetHealPerCrit: return Loc.Format("effect.set_heal_per_crit", Number(value));
                case EquipmentEffect.HitBurnSeconds: return Loc.Format("effect.hit_burn_seconds", Number(value));
                case EquipmentEffect.HitBurnDamage: return Loc.Format("effect.hit_burn_damage", Number(value));
                case EquipmentEffect.MagmaSprayDamage: return Loc.Format("effect.magma_spray_damage", Number(value), Number(EquipmentEffects.MagmaSprayBurnSeconds));
                case EquipmentEffect.MagmaSprayExtends: return Loc.Get("effect.magma_spray_extends");
                case EquipmentEffect.BlockBurnSeconds: return Loc.Format("effect.block_burn_seconds", Number(value));
                case EquipmentEffect.BlockBurnDamage: return Loc.Format("effect.block_burn_damage", Number(value));
                case EquipmentEffect.FireAura: return Loc.Format("effect.fire_aura", Number(EquipmentEffects.FireAuraSeconds));
                case EquipmentEffect.RiftEveryHits: return Loc.Format("effect.rift_every_hits", Number(value));
                case EquipmentEffect.RiftRadius: return Loc.Format("effect.rift_radius", Number(value));
                case EquipmentEffect.RiftCloseDamage: return Loc.Format("effect.rift_close_damage", Number(value));
                case EquipmentEffect.VoidStepDistance: return Loc.Format("effect.void_step_distance", Number(value));
                case EquipmentEffect.SetShieldPerPull: return Loc.Format("effect.set_shield_per_pull", Number(EquipmentEffects.ShieldPointSeconds), Number(value));
                case EquipmentEffect.BlockPullEvery: return Loc.Format("effect.block_pull_every", Number(value));
                case EquipmentEffect.BlockPullRadius: return Loc.Format("effect.block_pull_radius", Number(value));
                case EquipmentEffect.BlockPullSeconds: return Loc.Format("effect.block_pull_seconds", Number(value));
                case EquipmentEffect.FullHealthDamageBonus: return Loc.Format("effect.full_health_damage_bonus", Percent(value));
                case EquipmentEffect.FullHealthDamageReduction: return Loc.Format("effect.full_health_damage_reduction", Percent(value));
                case EquipmentEffect.SetFullHealthKillInvulnerable: return Loc.Format("effect.set_full_health_kill_invulnerable", Number(value));
                case EquipmentEffect.WarStackDamage: return Loc.Format("effect.war_stack_damage", Number(value));
                case EquipmentEffect.WarStackMax: return Loc.Format("effect.war_stack_max", Number(value));
                case EquipmentEffect.WarStackSeconds: return Loc.Format("effect.war_stack_seconds", Number(value));
                case EquipmentEffect.SetDamageReductionPerStack: return Loc.Format("effect.set_damage_reduction_per_stack", Number(value));
                case EquipmentEffect.HurtDamageReduction: return Loc.Format("effect.hurt_damage_reduction", Number(EquipmentEffects.HurtReductionSeconds), Percent(value));
                case EquipmentEffect.ElfDashDistance: return Loc.Format("effect.elf_dash_distance", Number(value));
                case EquipmentEffect.ElfDashDamage: return Loc.Format("effect.elf_dash_damage", Number(value));
                case EquipmentEffect.SetDashSpeedBoost: return Loc.Format("effect.set_dash_speed_boost", Percent(value));
                case EquipmentEffect.SetDashSpeedSeconds: return Loc.Format("effect.set_dash_speed_seconds", Number(value));
                case EquipmentEffect.ExtraDodgeCharges: return Loc.Format("effect.extra_dodge_charges", Number(value));
                case EquipmentEffect.ChainLightningChance: return Loc.Format("effect.chain_lightning_chance", Percent(value));
                case EquipmentEffect.ChainLightningTargets: return Loc.Format("effect.chain_lightning_targets", Number(value));
                case EquipmentEffect.LightningStrikeChance: return Loc.Format("effect.lightning_strike_chance", Percent(value));
                case EquipmentEffect.LightningStrikeDamage: return Loc.Format("effect.lightning_strike_damage", Number(value));
                case EquipmentEffect.LightningStrikeJumps: return Loc.Format("effect.lightning_strike_jumps", Number(value));
                case EquipmentEffect.StormSurgeBonus: return Loc.Format("effect.storm_surge_bonus", Percent(value));
                case EquipmentEffect.StormSurgeSeconds: return Loc.Format("effect.storm_surge_seconds", Number(value));
                case EquipmentEffect.SetChainLinkSeconds: return Loc.Format("effect.set_chain_link_seconds", Number(value));
                case EquipmentEffect.LightningResistance: return Loc.Format("effect.lightning_resistance", Percent(value));
                case EquipmentEffect.BlockLightningBonus: return Loc.Format("effect.block_lightning_bonus", Percent(value));
                case EquipmentEffect.BlockLightningSeconds: return Loc.Format("effect.block_lightning_seconds", Number(value));
                case EquipmentEffect.BlockLightningStacks: return Loc.Format("effect.block_lightning_stacks", Number(value));
                case EquipmentEffect.Lifesteal: return Loc.Format("effect.lifesteal", Percent(value), Percent(EquipmentEffects.LifestealRampStep), Percent(EquipmentEffects.LifestealRampBonus));
                case EquipmentEffect.BloodDrain: return Loc.Format("effect.blood_drain", Number(EquipmentEffects.BloodDrainDelay), Percent(EquipmentEffects.BloodDrainFraction));
                case EquipmentEffect.BloodWaveDamage: return Loc.Format("effect.blood_wave_damage", Number(value));
                case EquipmentEffect.BloodWaveHeal: return Loc.Format("effect.blood_wave_heal", Percent(value));
                case EquipmentEffect.SetLowHealthThreshold: return Loc.Format("effect.set_low_health_threshold", Percent(value));
                case EquipmentEffect.SetLowHealthReduction: return Loc.Format("effect.set_low_health_reduction", Percent(value));
                case EquipmentEffect.BlockHealLowHealth: return Loc.Format("effect.block_heal_low_health", Percent(value), Percent(EquipmentEffects.BloodBlockThreshold));
                case EquipmentEffect.LowHealthBlockBonus: return Loc.Format("effect.low_health_block_bonus", Percent(value), Percent(EquipmentEffects.BloodBlockThreshold));
                case EquipmentEffect.HighHealthBlockPenalty: return Loc.Format("effect.high_health_block_penalty", Percent(value), Percent(EquipmentEffects.BloodBlockThreshold));
                case EquipmentEffect.LowHealthDamageReduction: return Loc.Format("effect.low_health_damage_reduction", Percent(value), Percent(EquipmentEffects.BloodLowThreshold));
                case EquipmentEffect.SummonSkeleton: return Loc.Format("effect.summon_skeleton", Number(EquipmentEffects.SkeletonHealth), Number(EquipmentEffects.SkeletonDamage));
                case EquipmentEffect.SummonArcher: return Loc.Format("effect.summon_archer", Number(EquipmentEffects.ArcherHealth), Number(EquipmentEffects.ArcherDamage));
                case EquipmentEffect.SummonGiant: return Loc.Format("effect.summon_giant", Number(EquipmentEffects.GiantHealth), Number(EquipmentEffects.GiantDamage));
                case EquipmentEffect.CompanionAttackSpeed: return Loc.Format("effect.companion_attack_speed", Percent(value));
                case EquipmentEffect.SetCompanionAttackSpeed: return Loc.Format("effect.set_companion_attack_speed", Percent(value));
                case EquipmentEffect.SetCompanionHealth: return Loc.Format("effect.set_companion_health", Percent(value));
                case EquipmentEffect.CorpseSkeletonChance: return Loc.Format("effect.corpse_skeleton_chance", Percent(value), Number(EquipmentEffects.SmallHealthPerRoom),
                    Number(EquipmentEffects.SmallDamagePerRoom));
                case EquipmentEffect.RotSeconds: return Loc.Format("effect.rot_seconds", Number(value));
                case EquipmentEffect.RotDamage: return Loc.Format("effect.rot_damage", Number(value));
                case EquipmentEffect.RotSpreadTargets: return value >= 99f ? Loc.Get("effect.rot_spread_targets_max") : Loc.Format("effect.rot_spread_targets", Number(value));
                case EquipmentEffect.RotDamageReduction: return Loc.Format("effect.rot_damage_reduction", Percent(value));
                case EquipmentEffect.SetRotDamageReduction: return Loc.Format("effect.set_rot_damage_reduction", Percent(value));
                case EquipmentEffect.RotKillReduction: return Loc.Format("effect.rot_kill_reduction", Percent(value));
                case EquipmentEffect.RotKillReductionSeconds: return Loc.Format("effect.rot_kill_reduction_seconds", Number(value));
                case EquipmentEffect.StarBurstDamage: return Loc.Format("effect.star_burst_damage", Number(value));
                case EquipmentEffect.StarEnergyMax: return Loc.Format("effect.star_energy_max", Number(value));
                case EquipmentEffect.StarFallDamage: return Loc.Format("effect.star_fall_damage", Number(value));
                case EquipmentEffect.SetShieldPerStarBurst: return Loc.Format("effect.set_shield_per_star_burst", Number(EquipmentEffects.ShieldPointSeconds), Number(value));
                case EquipmentEffect.SetShieldPointCap: return Loc.Format("effect.set_shield_point_cap", Number(value));
                case EquipmentEffect.KillShieldPoints: return Loc.Format("effect.kill_shield_points", Number(value));
                case EquipmentEffect.KillShieldSeconds: return Loc.Format("effect.kill_shield_seconds", Number(value));
                case EquipmentEffect.ShieldPointCap: return Loc.Format("effect.shield_point_cap", Number(value));
                case EquipmentEffect.EchoPercent: return Loc.Format("effect.echo_percent", Number(EquipmentEffects.EchoSeconds), Percent(value));
                case EquipmentEffect.EchoNearbyDamage: return Loc.Format("effect.echo_nearby_damage", Number(value));
                case EquipmentEffect.SoundWaveDamage: return Loc.Format("effect.sound_wave_damage", Number(value));
                case EquipmentEffect.SoundWaveStun: return Loc.Format("effect.sound_wave_stun", Number(value));
                case EquipmentEffect.SetEchoDisarmSeconds: return Loc.Format("effect.set_echo_disarm_seconds", Number(value));
                case EquipmentEffect.CounterSoundPercent: return Loc.Format("effect.counter_sound_percent", Number(EquipmentEffects.CounterSeconds), Percent(value));
                case EquipmentEffect.CounterSoundSplash: return Loc.Get("effect.counter_sound_splash");
                case EquipmentEffect.CounterSoundSpread: return Loc.Get("effect.counter_sound_spread");
                case EquipmentEffect.HolyBlade: return Loc.Format("effect.holy_blade", Percent(EquipmentEffects.HolyUndeadMultiplier - 1f), Percent(1f - EquipmentEffects.HolyLivingMultiplier));
                case EquipmentEffect.UndeadHealBlockRadius: return Loc.Format("effect.undead_heal_block_radius", Number(value));
                case EquipmentEffect.UndeadKillBlast: return Loc.Format("effect.undead_kill_blast", Number(EquipmentEffects.UndeadKillBlastRadius), Number(value));
                case EquipmentEffect.UndeadKillHeal: return Loc.Format("effect.undead_kill_heal", Number(value));
                case EquipmentEffect.UndeadFearRadius: return Loc.Format("effect.undead_fear_radius", Number(value));
                case EquipmentEffect.SetUndeadDamageReduction: return value >= 1f ? Loc.Get("effect.set_undead_damage_reduction_max") : Loc.Format("effect.set_undead_damage_reduction", Percent(value));
                case EquipmentEffect.UndeadDamageReduction: return Loc.Format("effect.undead_damage_reduction", Percent(value));
                case EquipmentEffect.UndeadHitSpeed: return Loc.Format("effect.undead_hit_speed", Percent(value));
                case EquipmentEffect.UndeadHitSpeedSeconds: return Loc.Format("effect.undead_hit_speed_seconds", Number(value));
                case EquipmentEffect.UndeadBlockHeal: return Loc.Get("effect.undead_block_heal");
                case EquipmentEffect.WaterStackMax: return Loc.Format("effect.water_stack_max", Number(value));
                case EquipmentEffect.WaterBurstDamage: return Loc.Format("effect.water_burst_damage", Number(value));
                case EquipmentEffect.WaterRegenPerSecond: return Loc.Format("effect.water_regen_per_second", Number(value));
                case EquipmentEffect.WaterRegenSeconds: return Loc.Format("effect.water_regen_seconds", Number(value));
                case EquipmentEffect.WaterJetDamage: return Loc.Format("effect.water_jet_damage", Number(value));
                case EquipmentEffect.SetWaterRegenSeconds: return Loc.Format("effect.set_water_regen_seconds", Number(value));
                case EquipmentEffect.BlockPushDistance: return Loc.Format("effect.block_push_distance", Number(value));
                case EquipmentEffect.EmberBurstDamage: return Loc.Format("effect.ember_burst_damage", EquipmentEffects.EmberStacksToBurst, Number(value));
                case EquipmentEffect.EmberBurstMaxHealth: return Loc.Format("effect.ember_burst_max_health", Percent(value));
                case EquipmentEffect.EmberAllTargets: return Loc.Get("effect.ember_all_targets");
                case EquipmentEffect.SetEmberBoost: return Loc.Format("effect.set_ember_boost", Percent(value));
                case EquipmentEffect.SetEmberBoostSeconds: return Loc.Format("effect.set_ember_boost_seconds", Number(value));
                case EquipmentEffect.EmberRetaliateMax: return Loc.Format("effect.ember_retaliate_max", Number(value));
                case EquipmentEffect.EmberFireVulnerability: return Loc.Format("effect.ember_fire_vulnerability", Percent(value));
                case EquipmentEffect.DiseaseSeconds: return Loc.Format("effect.disease_seconds", Number(value));
                case EquipmentEffect.DiseaseDamage: return Loc.Format("effect.disease_damage", Number(value));
                case EquipmentEffect.DiseaseSpreadTargets: return value >= 99f ? Loc.Get("effect.disease_spread_targets_max") : Loc.Format("effect.disease_spread_targets", Number(value));
                case EquipmentEffect.DiseaseSpreadRadius: return Loc.Format("effect.disease_spread_radius", Number(value));
                case EquipmentEffect.SetDiseasedDamageBonus: return Loc.Format("effect.set_diseased_damage_bonus", Percent(value));
                case EquipmentEffect.BlockDiseaseSeconds: return Loc.Format("effect.block_disease_seconds", Number(value));
                case EquipmentEffect.DiseaseSlow: return Loc.Format("effect.disease_slow", EquipmentEffects.DiseaseStacksToSlow, Percent(value));
                case EquipmentEffect.SetKnightChargeDamage: return Loc.Format("effect.set_knight_charge_damage", Number(value));
                case EquipmentEffect.SetKnightChargeStun: return Loc.Format("effect.set_knight_charge_stun", Number(value));
                case EquipmentEffect.SetKnightChargeInvulnerable: return Loc.Get("effect.set_knight_charge_invulnerable");
                case EquipmentEffect.DwarvenStunEvery: return Loc.Format("effect.dwarven_stun_every", Number(value), Number(EquipmentEffects.DwarvenStunSeconds));
                case EquipmentEffect.DwarvenBlockStunEvery: return Loc.Format("effect.dwarven_block_stun_every", Number(value), Number(EquipmentEffects.DwarvenStunSeconds));
                case EquipmentEffect.DwarfSlamDamage: return Loc.Format("effect.dwarf_slam_damage", Number(value));
                case EquipmentEffect.DwarfSlamStun: return Loc.Format("effect.dwarf_slam_stun", Number(value));
                case EquipmentEffect.ShieldSlamStun: return Loc.Format("effect.shield_slam_stun", Number(value));
                case EquipmentEffect.SetStunnedDamageBonus: return Loc.Format("effect.set_stunned_damage_bonus", Percent(value));
                case EquipmentEffect.ArcaneCircle: return Loc.Get("effect.arcane_circle");
                case EquipmentEffect.ArcaneSwingDamage: return Loc.Format("effect.arcane_swing_damage", Percent(value));
                case EquipmentEffect.ArcaneWaveDamage: return Loc.Format("effect.arcane_wave_damage", Number(value));
                case EquipmentEffect.ArcaneWaveSlow: return Loc.Format("effect.arcane_wave_slow", Number(value));
                case EquipmentEffect.ArcaneEchoDamage: return Loc.Format("effect.arcane_echo_damage", Number(value));
                case EquipmentEffect.SetArcaneShieldChance: return Loc.Format("effect.set_arcane_shield_chance", Percent(value), EquipmentEffects.ArcaneShieldPoints);
                case EquipmentEffect.ArcaneBlockAll: return Loc.Get("effect.arcane_block_all");
                case EquipmentEffect.BlockEfficiency: return Loc.Format("effect.block_efficiency", Percent(value));
                case EquipmentEffect.BlockSensitize: return Loc.Format("effect.block_sensitize", Number(EquipmentEffects.SensitizeSeconds), Percent(value));
                case EquipmentEffect.PaddingSeconds: return Loc.Format("effect.padding_seconds", Number(value));
                case EquipmentEffect.PaddingBlock: return Loc.Format("effect.padding_block", Number(value));
                case EquipmentEffect.PaddingSpeedBoost: return Loc.Format("effect.padding_speed_boost", Number(WearEffects.PaddingSpeedSeconds), Percent(value));
                case EquipmentEffect.PaddingDodgeRefund: return Loc.Get("effect.padding_dodge_refund");
                case EquipmentEffect.WearSetPaddingFullSpeed: return Loc.Format("effect.wear_set_padding_full_speed", Percent(value));
                case EquipmentEffect.WearSetPaddingPush: return Loc.Format("effect.wear_set_padding_push", Number(value));
                case EquipmentEffect.StreakAttackSpeed: return Loc.Format("effect.streak_attack_speed", Percent(value));
                case EquipmentEffect.StreakMax: return Loc.Format("effect.streak_max", Number(value));
                case EquipmentEffect.StreakDodgeCooldown: return Loc.Format("effect.streak_dodge_cooldown", Percent(value));
                case EquipmentEffect.StreakDoubleHit: return Loc.Format("effect.streak_double_hit", Percent(value));
                case EquipmentEffect.WearSetStreakPaddingEarly: return value >= WearEffects.InstantFill
                    ? Loc.Get("effect.wear_set_streak_padding_instant") : Loc.Format("effect.wear_set_streak_padding_early", Number(value));
                case EquipmentEffect.DodgeSpeedBoost: return Loc.Format("effect.dodge_speed_boost", Percent(value));
                case EquipmentEffect.DodgeSpeedSeconds: return Loc.Format("effect.dodge_speed_seconds", Number(value));
                case EquipmentEffect.DodgeDistance: return Loc.Format("effect.dodge_distance", Percent(value));
                case EquipmentEffect.WearSetEvadeFillsPadding: return Loc.Get("effect.wear_set_evade_fills_padding");
                case EquipmentEffect.HuntKillHeal: return Loc.Format("effect.hunt_kill_heal", Number(value));
                case EquipmentEffect.HuntClearHeal: return Loc.Format("effect.hunt_clear_heal", Number(value));
                case EquipmentEffect.HuntAttackSpeed: return Loc.Format("effect.hunt_attack_speed", Percent(value));
                case EquipmentEffect.HuntMaxStacks: return Loc.Format("effect.hunt_max_stacks", Number(value));
                case EquipmentEffect.HuntSeconds: return Loc.Format("effect.hunt_seconds", Number(value));
                case EquipmentEffect.HuntEmpowered: return Loc.Format("effect.hunt_empowered", Number(value));
                case EquipmentEffect.WearSetHuntMoveSpeed: return Loc.Format("effect.wear_set_hunt_move_speed", Percent(value));
                case EquipmentEffect.WearSetHuntClearHeal: return Loc.Format("effect.wear_set_hunt_clear_heal", Number(value));
                case EquipmentEffect.CritStun: return Loc.Format("effect.crit_stun", Number(value));
                case EquipmentEffect.CritKillGoldChance: return Loc.Format("effect.crit_kill_gold_chance", Percent(value));
                case EquipmentEffect.CritKillGold: return Loc.Format("effect.crit_kill_gold", Number(value));
                case EquipmentEffect.WearSetHuntCritChance: return Loc.Format("effect.wear_set_hunt_crit_chance", Percent(value));
                case EquipmentEffect.KillSpeedBoost: return Loc.Format("effect.kill_speed_boost", Percent(value));
                case EquipmentEffect.KillSpeedSeconds: return Loc.Format("effect.kill_speed_seconds", Number(value));
                case EquipmentEffect.TrapDamageReduction: return Loc.Format("effect.trap_damage_reduction", Percent(value));
                case EquipmentEffect.ClearSpeedBoost: return Loc.Format("effect.clear_speed_boost", Percent(value));
                case EquipmentEffect.WearSetHuntSeconds: return Loc.Format("effect.wear_set_hunt_seconds", Number(value));
                case EquipmentEffect.ChainBlockGrit: return Loc.Format("effect.chain_block_grit", Number(value));
                case EquipmentEffect.ChainPerfectStun: return Loc.Format("effect.chain_perfect_stun", Number(value));
                case EquipmentEffect.ChainPerfectReflect: return Loc.Format("effect.chain_perfect_reflect", Number(value));
                case EquipmentEffect.WearSetGritGuard: return Loc.Format("effect.wear_set_grit_guard", Percent(value));
                case EquipmentEffect.CounterDamage: return Loc.Format("effect.counter_damage", Percent(value));
                case EquipmentEffect.CounterPerfectDamage: return Loc.Format("effect.counter_perfect_damage", Percent(value));
                case EquipmentEffect.CounterGrit: return Loc.Format("effect.counter_grit", Number(value));
                case EquipmentEffect.CounterBashCooldown: return Loc.Format("effect.counter_bash_cooldown", Number(value));
                case EquipmentEffect.WearSetCounterStun: return Loc.Format("effect.wear_set_counter_stun", Number(value));
                case EquipmentEffect.WearSetCounterGrit: return Loc.Format("effect.wear_set_counter_grit", Number(value));
                case EquipmentEffect.BlockSlowReduction: return Loc.Format("effect.block_slow_reduction", Percent(value));
                case EquipmentEffect.BlockKnockbackReduction: return value >= 1f ? Loc.Get("effect.block_knockback_immune")
                    : Loc.Format("effect.block_knockback_reduction", Percent(value));
                case EquipmentEffect.WearSetChainBlockGrit: return Loc.Format("effect.wear_set_chain_block_grit", Number(value));
                case EquipmentEffect.RivetThorns: return Loc.Format("effect.rivet_thorns", Number(value));
                case EquipmentEffect.RivetBlockFraction: return value >= 1f ? Loc.Get("effect.rivet_block_full") : Loc.Format("effect.rivet_block_fraction", Percent(value));
                case EquipmentEffect.RivetArmorPierce: return Loc.Format("effect.rivet_armor_pierce", Number(WearEffects.ArmorPierceSeconds), Percent(value));
                case EquipmentEffect.WearSetRivetBleedSeconds: return Loc.Format("effect.wear_set_rivet_bleed_seconds", Number(value));
                case EquipmentEffect.WearSetRivetBleedDamage: return Loc.Format("effect.bleed_damage", Number(value));
                case EquipmentEffect.HolePierce: return Loc.Format("effect.hole_pierce", Number(WearEffects.HoleSeconds), Percent(value));
                case EquipmentEffect.HoleMax: return Loc.Format("effect.hole_max", Number(value));
                case EquipmentEffect.HoleBleedSeconds: return Loc.Format("effect.hole_bleed_seconds", Number(value));
                case EquipmentEffect.HoleBleedDamage: return Loc.Format("effect.bleed_damage", Number(value));
                case EquipmentEffect.WearSetHoleThorns: return Loc.Format("effect.wear_set_hole_thorns", Number(value));
                case EquipmentEffect.SpikeStepDamage: return Loc.Format("effect.spike_step_damage", Number(value));
                case EquipmentEffect.SpikeStepBleedSeconds: return Loc.Format("effect.spike_step_bleed_seconds", Number(value));
                case EquipmentEffect.SpikeStepBleedDamage: return Loc.Format("effect.bleed_damage", Number(value));
                case EquipmentEffect.WearSetSpikeThornsMultiplier: return Loc.Format("effect.wear_set_spike_thorns", Number(WearEffects.AfterDodgeThornSeconds), Number(value));
                case EquipmentEffect.WearSetSpikeHoles: return Loc.Get("effect.wear_set_spike_holes");
                case EquipmentEffect.SparkEveryHits: return Loc.Format("effect.spark_every_hits", Number(value), Number(WearEffects.SparkMax));
                case EquipmentEffect.SparkDamage: return Loc.Format("effect.spark_damage", Number(value));
                case EquipmentEffect.SparkJumps: return Loc.Format("effect.spark_jumps", Number(value));
                case EquipmentEffect.SparkOnLightningHurt: return Loc.Get("effect.spark_on_lightning_hurt");
                case EquipmentEffect.WearSetSparkBlocks: return Loc.Get("effect.wear_set_spark_blocks");
                case EquipmentEffect.WearSetSparkFullSpeed: return Loc.Format("effect.wear_set_spark_full_speed", Number(WearEffects.SparkSpeedSeconds), Percent(value));
                case EquipmentEffect.ArcEveryHits: return Loc.Format("effect.arc_every_hits", Number(value));
                case EquipmentEffect.ArcDamage: return Loc.Format("effect.arc_damage", Number(value));
                case EquipmentEffect.ArcTargets: return Loc.Format("effect.arc_targets", Number(value));
                case EquipmentEffect.ArcStunWeak: return Loc.Format("effect.arc_stun_weak", Number(value));
                case EquipmentEffect.WearSetArcSparkHits: return Loc.Get("effect.wear_set_arc_spark_hits");
                case EquipmentEffect.WearSetArcSparks: return Loc.Get("effect.wear_set_arc_sparks");
                case EquipmentEffect.StaticEveryUnits: return Loc.Format("effect.static_every_units", Number(value));
                case EquipmentEffect.StaticDamage: return Loc.Format("effect.static_damage", Number(value));
                case EquipmentEffect.StaticJumps: return Loc.Format("effect.static_jumps", Number(value));
                case EquipmentEffect.WearSetStaticSparks: return Loc.Get("effect.wear_set_static_sparks");
                case EquipmentEffect.WearSetStaticSpeed: return Loc.Format("effect.wear_set_static_speed", Number(WearEffects.StaticSpeedSeconds), Percent(value));
                case EquipmentEffect.AdaptResist: return Loc.Format("effect.adapt_resist", Percent(value));
                case EquipmentEffect.AdaptSeconds: return Loc.Format("effect.adapt_seconds", Number(value));
                case EquipmentEffect.AdaptSlots: return Loc.Format("effect.adapt_slots", Number(value));
                case EquipmentEffect.OverTimeShorten: return Loc.Format("effect.over_time_shorten", Percent(value));
                case EquipmentEffect.WearSetAdaptDamage: return Loc.Format("effect.wear_set_adapt_damage", Percent(value));
                case EquipmentEffect.KeenWeakBonus: return Loc.Format("effect.keen_weak_bonus", Percent(value));
                case EquipmentEffect.KeenResistPierce: return Loc.Format("effect.keen_resist_pierce", Percent(value));
                case EquipmentEffect.WearSetAdaptSeconds: return Loc.Format("effect.wear_set_adapt_seconds", Number(value));
                case EquipmentEffect.WearSetKeenAdapted: return Loc.Get("effect.wear_set_keen_adapted");
                case EquipmentEffect.SlowShorten: return Loc.Format("effect.slow_shorten", Percent(value));
                case EquipmentEffect.RootShorten: return Loc.Format("effect.root_shorten", Percent(value));
                case EquipmentEffect.WearSetAdaptSpeed: return Loc.Format("effect.wear_set_adapt_speed", Percent(value));
                case EquipmentEffect.WoundThreshold: return Loc.Format("effect.wound_threshold", Percent(value));
                case EquipmentEffect.WoundDamage: return Loc.Format("effect.wound_damage", Percent(value));
                case EquipmentEffect.WoundKillHeal: return Loc.Format("effect.wound_kill_heal", Number(value));
                case EquipmentEffect.WoundAttackSpeed: return Loc.Format("effect.wound_attack_speed", Percent(value));
                case EquipmentEffect.WearSetWoundInvulnerable: return Loc.Format("effect.wear_set_wound_invulnerable", Number(value));
                case EquipmentEffect.WearSetWoundPush: return Loc.Get("effect.wear_set_wound_push");
                case EquipmentEffect.FuryDamage: return Loc.Format("effect.fury_damage", Number(WearEffects.FurySeconds), Percent(value));
                case EquipmentEffect.FuryMax: return Loc.Format("effect.fury_max", Number(value));
                case EquipmentEffect.FuryLifesteal: return Loc.Format("effect.fury_lifesteal", Percent(value));
                case EquipmentEffect.WearSetFuryDouble: return Loc.Get("effect.wear_set_fury_double");
                case EquipmentEffect.WearSetFuryHold: return Loc.Get("effect.wear_set_fury_hold");
                case EquipmentEffect.LastRunThreshold: return Loc.Format("effect.last_run_threshold", Percent(value));
                case EquipmentEffect.LastRunSpeed: return Loc.Format("effect.last_run_speed", Percent(value));
                case EquipmentEffect.LastRunDodgeCooldown: return Loc.Format("effect.last_run_dodge_cooldown", Percent(value));
                case EquipmentEffect.LastRunRestoreDodge: return Loc.Format("effect.last_run_restore_dodge", Percent(WearEffects.MobileLastRunHeal));
                case EquipmentEffect.WearSetLastRunKillHeal: return Loc.Format("effect.wear_set_last_run_kill_heal", Number(value));
                case EquipmentEffect.FrontPlate: return Loc.Format("effect.front_plate", Percent(value));
                case EquipmentEffect.ArrowDeflect: return Loc.Format("effect.arrow_deflect", Percent(value));
                case EquipmentEffect.ArrowReturn: return Loc.Get("effect.arrow_return");
                case EquipmentEffect.FrontBlockGrit: return Loc.Format("effect.front_block_grit", Percent(value));
                case EquipmentEffect.WearSetBackPlate: return Loc.Format("effect.wear_set_back_plate", Percent(value));
                case EquipmentEffect.IronBashDamage: return Loc.Format("effect.iron_bash_damage", Number(value));
                case EquipmentEffect.IronBashStun: return Loc.Format("effect.iron_bash_stun", Number(value));
                case EquipmentEffect.IronBashHeal: return Loc.Format("effect.iron_bash_heal", Number(value));
                case EquipmentEffect.WearSetDeflectGrit: return Loc.Format("effect.wear_set_deflect_grit", Number(value));
                case EquipmentEffect.WearSetDeflectChance: return Loc.Format("effect.wear_set_deflect_chance", Percent(value));
                case EquipmentEffect.BashLunge: return Loc.Format("effect.bash_lunge", Number(value));
                case EquipmentEffect.KnockbackReduction: return Loc.Format("effect.knockback_reduction", Percent(value));
                case EquipmentEffect.BashLungePush: return Loc.Get("effect.bash_lunge_push");
                case EquipmentEffect.BashLungeInvulnerable: return Loc.Get("effect.bash_lunge_invulnerable");
                case EquipmentEffect.WearSetBashGuardBack: return Loc.Format("effect.wear_set_bash_guard_back", Number(value));
                case EquipmentEffect.BigHitReduction: return Loc.Format("effect.big_hit_reduction", Number(WearEffects.BigHitThreshold), Number(value));
                case EquipmentEffect.StunShorten: return Loc.Format("effect.stun_shorten", Percent(value));
                case EquipmentEffect.BulwarkPerSecond: return Loc.Format("effect.bulwark_per_second", Number(value), Number(WearEffects.BulwarkFadeSeconds));
                case EquipmentEffect.BulwarkMax: return Loc.Format("effect.bulwark_max", Number(value));
                case EquipmentEffect.WearSetPlateLightning: return Loc.Get("effect.wear_set_plate_lightning");
                case EquipmentEffect.WearSetBulwarkMax: return Loc.Format("effect.wear_set_bulwark_max", Number(value));
                case EquipmentEffect.HeavyEvery: return Loc.Format("effect.heavy_every", Number(value));
                case EquipmentEffect.HeavyDamage: return Loc.Format("effect.heavy_damage", Percent(value));
                case EquipmentEffect.HeavyStun: return Loc.Format("effect.heavy_stun", Number(value));
                case EquipmentEffect.HeavyWallDamage: return Loc.Format("effect.heavy_wall_damage", Number(value));
                case EquipmentEffect.WearSetBulwarkHeavy: return Loc.Get("effect.wear_set_bulwark_heavy");
                case EquipmentEffect.WearSetStillHeavyDamage: return Loc.Format("effect.wear_set_still_heavy_damage", Percent(value));
                case EquipmentEffect.QuakeDamage: return Loc.Format("effect.quake_damage", Number(value));
                case EquipmentEffect.QuakeSlow: return Loc.Format("effect.quake_slow", Number(WearEffects.QuakeSlowSeconds), Percent(value));
                case EquipmentEffect.QuakeStun: return Loc.Format("effect.quake_stun", Number(value));
                case EquipmentEffect.WearSetBulwarkKeep: return value >= 1f ? Loc.Get("effect.wear_set_bulwark_keep_all") : Loc.Get("effect.wear_set_bulwark_keep_half");
                case EquipmentEffect.DuelDamage: return Loc.Format("effect.duel_damage", Percent(value));
                case EquipmentEffect.DuelGuard: return Loc.Format("effect.duel_guard", Percent(value));
                case EquipmentEffect.DuelKillHeal: return Loc.Format("effect.duel_kill_heal", Number(value));
                case EquipmentEffect.DuelFreeBash: return Loc.Get("effect.duel_free_bash");
                case EquipmentEffect.WearSetDuelGrit: return Loc.Format("effect.wear_set_duel_grit", Number(value));
                case EquipmentEffect.WearSetDuelSpeed: return Loc.Format("effect.wear_set_duel_speed", Number(WearEffects.DuelSpeedSeconds), Percent(value));
                case EquipmentEffect.HonorDamage: return Loc.Format("effect.honor_damage", Percent(value));
                case EquipmentEffect.HonorMax: return Loc.Format("effect.honor_max", Number(value));
                case EquipmentEffect.HonorKeepHalf: return Loc.Get("effect.honor_keep_half");
                case EquipmentEffect.HonorKillHeal: return Loc.Format("effect.honor_kill_heal", Number(value));
                case EquipmentEffect.OathStrike: return Loc.Format("effect.oath_strike", Number(value));
                case EquipmentEffect.OathStun: return Loc.Format("effect.oath_stun", Number(value));
                case EquipmentEffect.WearSetHonorRival: return Loc.Format("effect.wear_set_honor_rival", Number(value));
                case EquipmentEffect.WearSetOathRival: return Loc.Format("effect.wear_set_oath_rival", Number(value));
                case EquipmentEffect.ChargeDamage: return Loc.Format("effect.charge_damage", Number(WearEffects.ChargeSeconds), Percent(value));
                case EquipmentEffect.ChargePush: return Loc.Format("effect.charge_push", Percent(value));
                case EquipmentEffect.ChargeStun: return Loc.Format("effect.charge_stun", Number(value));
                case EquipmentEffect.ChargeArrowGuard: return Loc.Format("effect.charge_arrow_guard", Percent(value));
                case EquipmentEffect.WearSetChargeRivalGrit: return Loc.Format("effect.wear_set_charge_rival_grit", Number(value));
                case EquipmentEffect.WearSetChargeRivalStun: return Loc.Format("effect.wear_set_charge_rival_stun", Number(value));
                case EquipmentEffect.ShadowSeconds: return Loc.Format("effect.shadow_seconds", Number(value));
                case EquipmentEffect.ShadowStrike: return Loc.Format("effect.shadow_strike", Percent(value));
                case EquipmentEffect.ShadowHideRanged: return Loc.Get("effect.shadow_hide_ranged");
                case EquipmentEffect.ShadowCrit: return Loc.Get("effect.shadow_crit");
                case EquipmentEffect.ShadowGuard: return Loc.Format("effect.shadow_guard", Percent(value));
                case EquipmentEffect.WearSetShadowKillDodge: return Loc.Format("effect.wear_set_shadow_kill_dodge", Percent(WearEffects.MobileShadowKillHeal));
                case EquipmentEffect.WearSetShadowKillShadow: return Loc.Format("effect.wear_set_shadow_kill_shadow", Number(value));
                case EquipmentEffect.BackstabDamage: return Loc.Format("effect.backstab_damage", Percent(value));
                case EquipmentEffect.BackstabCrit: return Loc.Format("effect.backstab_crit", Percent(value));
                case EquipmentEffect.BackstabKillSpeed: return Loc.Format("effect.backstab_kill_speed", Number(WearEffects.BackstabKillSpeedSeconds), Percent(value));
                case EquipmentEffect.BackstabKillDodge: return Loc.Get("effect.backstab_kill_dodge");
                case EquipmentEffect.WearSetShadowBackstab: return Loc.Get("effect.wear_set_shadow_backstab");
                case EquipmentEffect.WearSetShadowSeconds: return Loc.Format("effect.wear_set_shadow_seconds", Number(value));
                case EquipmentEffect.StealthAwareness: return Loc.Format("effect.stealth_awareness", Percent(value));
                case EquipmentEffect.AmbushDamage: return Loc.Format("effect.ambush_damage", Percent(value));
                case EquipmentEffect.AmbushCrit: return Loc.Get("effect.ambush_crit");
                case EquipmentEffect.ShadowSpeed: return Loc.Format("effect.shadow_speed", Percent(value));
                case EquipmentEffect.WearSetShadowKillSpeed: return Loc.Format("effect.wear_set_shadow_kill_speed", Number(WearEffects.ShadowKillSpeedSeconds), Percent(value));
                case EquipmentEffect.DragonIgnite: return Loc.Format("effect.dragon_ignite", Percent(value));
                case EquipmentEffect.DragonBurnSeconds: return Loc.Format("effect.dragon_burn_seconds", Number(value));
                case EquipmentEffect.DragonBurnDamage: return Loc.Format("effect.burn_damage", Number(value));
                case EquipmentEffect.BurningGuard: return Loc.Format("effect.burning_guard", Percent(value));
                case EquipmentEffect.DragonRoar: return Loc.Format("effect.dragon_roar", Percent(WearEffects.RoarThreshold), Number(value));
                case EquipmentEffect.WearSetBurnSpread: return Loc.Format("effect.wear_set_burn_spread", Number(value));
                case EquipmentEffect.BurningDamage: return Loc.Format("effect.burning_damage", Percent(value));
                case EquipmentEffect.BurnExtend: return Loc.Format("effect.burn_extend", Number(value));
                case EquipmentEffect.BurnDeathBlast: return Loc.Format("effect.burn_death_blast", Number(value));
                case EquipmentEffect.BurnDeathIgnite: return Loc.Get("effect.burn_death_ignite");
                case EquipmentEffect.WearSetDragonIgnite: return Loc.Format("effect.wear_set_dragon_ignite", Percent(value));
                case EquipmentEffect.WearSetRoarDamage: return Loc.Format("effect.wear_set_roar_damage", Number(value));
                case EquipmentEffect.FireTrailSeconds: return Loc.Format("effect.fire_trail_seconds", Number(value));
                case EquipmentEffect.FireTrailDamage: return Loc.Format("effect.fire_trail_damage", Number(WearEffects.TrailBurnSeconds), Number(value));
                case EquipmentEffect.FireTrailSpeed: return Loc.Format("effect.fire_trail_speed", Percent(value));
                case EquipmentEffect.WearSetDragonBurnSeconds: return Loc.Format("effect.wear_set_dragon_burn_seconds", Number(value));
                case EquipmentEffect.WearSetRoarRadius: return Loc.Format("effect.wear_set_roar_radius", Number(value));
                case EquipmentEffect.ShardCount: return Loc.Format("effect.shard_count", Number(value));
                case EquipmentEffect.ShardAbsorb: return value >= 1f ? Loc.Get("effect.shard_absorb_all") : Loc.Format("effect.shard_absorb", Percent(value));
                case EquipmentEffect.ShardRegrow: return Loc.Format("effect.shard_regrow", Number(value));
                case EquipmentEffect.ShardShatterDamage: return Loc.Format("effect.shard_shatter_damage", Number(value));
                case EquipmentEffect.ShardShatterSlow: return Loc.Format("effect.shard_shatter_slow", Number(WearEffects.ShatterSlowSeconds), Percent(value));
                case EquipmentEffect.WearSetShardInvulnerable: return Loc.Format("effect.wear_set_shard_invulnerable", Number(value));
                case EquipmentEffect.CrystallizeHits: return Loc.Format("effect.crystallize_hits", Number(value));
                case EquipmentEffect.CrystallizeDamage: return Loc.Format("effect.crystallize_damage", Number(value));
                case EquipmentEffect.CrystallizeSlow: return Loc.Format("effect.crystallize_slow", Number(WearEffects.CrystallizeSlowSeconds), Percent(value));
                case EquipmentEffect.CrystallizeMaxHealth: return Loc.Format("effect.crystallize_max_health", Percent(value), Percent(value * WearEffects.BossMaxHealthScale));
                case EquipmentEffect.WearSetCrystallizeRegrow: return Loc.Format("effect.wear_set_crystallize_regrow", Number(value));
                case EquipmentEffect.WearSetCrystallizeInstant: return Loc.Format("effect.wear_set_crystallize_instant", Number(value));
                case EquipmentEffect.CrystalFieldSeconds: return Loc.Format("effect.crystal_field_seconds", Number(value));
                case EquipmentEffect.CrystalFieldSlow: return Loc.Format("effect.crystal_field_slow", Percent(value));
                case EquipmentEffect.CrystalFieldFreeze: return Loc.Format("effect.crystal_field_freeze", Number(value));
                case EquipmentEffect.WearSetFieldRegrow: return Loc.Format("effect.wear_set_field_regrow", Percent(value - 1f));
                case EquipmentEffect.WearSetEvadeAttackSpeed: return Loc.Format("effect.wear_set_evade_attack_speed", Number(WearEffects.EvadeAttackSpeedSeconds), Percent(value));
                case EquipmentEffect.FireResistance: return value >= 1f ? Loc.Get("effect.fire_resistance_max") : Loc.Format("effect.fire_resistance", Percent(value));
                case EquipmentEffect.BurnDamageReduction: return Loc.Format("effect.burn_damage_reduction", Percent(value));
                case EquipmentEffect.BurnImmunity: return Loc.Get("effect.burn_immunity");
                case EquipmentEffect.BurnHeals: return Loc.Get("effect.burn_heals");
                case EquipmentEffect.SetFireHeal: return Loc.Format("effect.set_fire_heal", Number(value));
                case EquipmentEffect.FlyingDamageBonus: return Loc.Format("effect.flying_damage_bonus", Percent(value));
                case EquipmentEffect.FlyingSlow: return Loc.Format("effect.flying_slow", Percent(value));
                case EquipmentEffect.FlyingExtraGold: return Loc.Format("effect.flying_extra_gold", Number(value));
                case EquipmentEffect.FlyingDamageReduction: return Loc.Format("effect.flying_damage_reduction", Percent(value));
                case EquipmentEffect.FlyingFlatReduction: return Loc.Format("effect.flying_flat_reduction", Number(value));
                case EquipmentEffect.PowerOrbChance: return Loc.Format("effect.power_orb_chance", Percent(value), Number(EquipmentEffects.PowerOrbSeconds));
                case EquipmentEffect.SetFlyingDamageReduction: return Loc.Format("effect.set_flying_damage_reduction", Percent(value));
                case EquipmentEffect.PhoenixFlameMax: return Loc.Format("effect.phoenix_flame_max", Number(value));
                case EquipmentEffect.PhoenixBlastDamage: return Loc.Format("effect.phoenix_blast_damage", Number(value));
                case EquipmentEffect.PhoenixFlameOnKill: return Loc.Format("effect.phoenix_flame_on_kill", Number(value));
                case EquipmentEffect.PhoenixIgnoreResist: return Loc.Get("effect.phoenix_ignore_resist");
                case EquipmentEffect.PhoenixKillBoost: return Loc.Format("effect.phoenix_kill_boost", Number(EquipmentEffects.PhoenixKillBoostSeconds), Percent(value), EquipmentEffects.PhoenixKillBoostMax);
                case EquipmentEffect.PhoenixBoltDamage: return Loc.Format("effect.phoenix_bolt_damage", Number(value));
                case EquipmentEffect.PhoenixBoltBurn: return Loc.Format("effect.phoenix_bolt_burn", Number(EquipmentEffects.PhoenixBoltBurnSeconds), Number(value));
                case EquipmentEffect.PhoenixBoltTriggers: return Loc.Get("effect.phoenix_bolt_triggers");
                case EquipmentEffect.PhoenixRevive: return Loc.Get("effect.phoenix_revive");
                case EquipmentEffect.PhoenixDeathBlastDamage: return Loc.Format("effect.phoenix_death_blast_damage", Number(value));
                case EquipmentEffect.PhoenixDeathBlastRadius: return Loc.Format("effect.phoenix_death_blast_radius", Number(value));
                case EquipmentEffect.PhoenixAshEnergy: return Loc.Format("effect.phoenix_ash_energy", EquipmentEffects.AshEnergyMax);
                case EquipmentEffect.AshReflectSeconds: return Loc.Format("effect.ash_reflect_seconds", Number(value));
                case EquipmentEffect.AshReflectPerEnergy: return Loc.Format("effect.ash_reflect_per_energy", Number(value));
                case EquipmentEffect.AshReflectFraction: return Loc.Format("effect.ash_reflect_fraction", Percent(value));
                case EquipmentEffect.AshReflectEnergyBonus: return Loc.Format("effect.ash_reflect_energy_bonus", Percent(value));
                case EquipmentEffect.CursedSoulSteal: return Loc.Format("effect.cursed_soul_steal", Number(EquipmentEffects.CurseDamagePerStack), Number(EquipmentEffects.CurseTakenPerStack));
                case EquipmentEffect.ThornDamage: return Loc.Format("effect.thorn_damage", Number(value));
                case EquipmentEffect.ThornSlow: return Loc.Format("effect.thorn_slow", Number(EquipmentEffects.ThornSlowSeconds), Percent(value));
                case EquipmentEffect.ThornAttackerDamage: return Loc.Format("effect.thorn_attacker_damage", Number(value));
                case EquipmentEffect.ThornBleedSeconds: return Loc.Format("effect.thorn_bleed_seconds", Number(value));
                case EquipmentEffect.ThornBleedDamage: return Loc.Format("effect.thorn_bleed_damage", Number(value));
                case EquipmentEffect.ThornBleedAttackSlow: return Loc.Format("effect.thorn_bleed_attack_slow", Percent(value));
                case EquipmentEffect.SetThornSpikeDamage: return Loc.Format("effect.set_thorn_spike_damage", Number(value));
                case EquipmentEffect.SetThornPoisonSeconds: return Loc.Format("effect.set_thorn_poison_seconds", Number(value));
                case EquipmentEffect.SetThornPoisonDamage: return Loc.Format("effect.set_thorn_poison_damage", Number(value));
                case EquipmentEffect.GhostPassEnemies: return Loc.Get("effect.ghost_pass_enemies");
                case EquipmentEffect.GhostPhaseSeconds: return Loc.Format("effect.ghost_phase_seconds", Number(value));
                case EquipmentEffect.GhostPhaseDamage: return Loc.Format("effect.ghost_phase_damage", Number(value));
                case EquipmentEffect.SetGhostPhaseSpeed: return Loc.Format("effect.set_ghost_phase_speed", Percent(value));
                case EquipmentEffect.GhostDashDistance: return Loc.Format("effect.ghost_dash_distance", Number(value));
                case EquipmentEffect.GhostReturnSeconds: return Loc.Format("effect.ghost_return_seconds", Number(value));
                case EquipmentEffect.GhostRecall: return Loc.Get("effect.ghost_recall");
                case EquipmentEffect.IgnoreArmor: return Loc.Get("effect.ignore_armor");
                case EquipmentEffect.ArmorFraction: return Loc.Format("effect.armor_fraction", Percent(value));
                case EquipmentEffect.SetBossDamageBonus: return Loc.Format("effect.set_boss_damage_bonus", Percent(value));
                case EquipmentEffect.AncientSwordSeconds: return Loc.Format("effect.ancient_sword_seconds", Number(value));
                case EquipmentEffect.AncientBonusDamage: return Loc.Format("effect.ancient_bonus_damage", Number(value));
                case EquipmentEffect.AncientSplashDamage: return Loc.Format("effect.ancient_splash_damage", Number(value));
                case EquipmentEffect.AncientSwordSpeed: return Loc.Format("effect.ancient_sword_speed", Number(EquipmentEffects.AncientSwordSpeedSeconds), Percent(value));
                case EquipmentEffect.SetAncientHazardImmunity: return Loc.Format("effect.set_ancient_hazard_immunity", Number(value));
                case EquipmentEffect.AncientShieldSeconds: return Loc.Format("effect.ancient_shield_seconds", Number(value));
                case EquipmentEffect.AncientShieldHeal: return Loc.Format("effect.ancient_shield_heal", Number(value));
                case EquipmentEffect.AncientShieldSpeed: return Loc.Format("effect.ancient_shield_speed", Percent(value));
                case EquipmentEffect.AncientShieldSpeedSeconds: return Loc.Format("effect.ancient_shield_speed_seconds", Number(value));
                case EquipmentEffect.SetBurnMaxHealthDamage: return Loc.Format("effect.set_burn_max_health_damage", Percent(value));
                case EquipmentEffect.StaffFire: return Loc.Format("effect.staff_fire", Percent(value));
                case EquipmentEffect.StaffWater: return Loc.Format("effect.staff_water", Percent(value));
                case EquipmentEffect.StaffLightning: return Loc.Format("effect.staff_lightning", Percent(value));
                case EquipmentEffect.StaffEarth: return Loc.Format("effect.staff_earth", Percent(value));
                case EquipmentEffect.FocusBurnDuration: return Loc.Format("effect.focus_burn_duration", Percent(value));
                case EquipmentEffect.FocusRecipeHaste: return Loc.Get("effect.focus_recipe_haste");
                case EquipmentEffect.FocusChainJumps: return Loc.Format("effect.focus_chain_jumps", Number(value));
                case EquipmentEffect.FocusHeavyPierce: return Loc.Format("effect.focus_heavy_pierce", Number(value));
                case EquipmentEffect.SetStaffDerivedEvery: return Loc.Format("effect.set_staff_derived_every", Number(value));
                // Büyücü giysileri (SHA-112).
                case EquipmentEffect.MindSeconds: return Loc.Format("effect.mage_mind_seconds", Number(value));
                case EquipmentEffect.MindDamage: return Loc.Format("effect.mage_mind_damage", Percent(value));
                case EquipmentEffect.MindWard: return Loc.Format("effect.mage_mind_ward", Number(value), Number(WearEffects.WardSeconds));
                case EquipmentEffect.WearSetMindBlink: return Loc.Get("effect.mage_set_mind_blink");
                case EquipmentEffect.WearSetMindCastSpeed: return Loc.Format("effect.mage_set_mind_cast_speed", Percent(value));
                case EquipmentEffect.BlinkSpeedBoost: return Loc.Format("effect.mage_blink_speed", Number(WearEffects.BlinkSpeedSeconds), Percent(value));
                case EquipmentEffect.WearSetBlinkFlow: return Loc.Format("effect.mage_set_blink_flow", Number(value));
                case EquipmentEffect.FlowCastSpeed: return Loc.Format("effect.mage_flow_cast_speed", Number(WearEffects.FlowSeconds), Percent(value));
                case EquipmentEffect.FlowMax: return Loc.Format("effect.mage_flow_max", Number(value));
                case EquipmentEffect.FlowFullDamage: return Loc.Format("effect.mage_flow_full_damage", Percent(value));
                case EquipmentEffect.WearSetFlowMindEarly: return Loc.Format("effect.mage_set_flow_mind_early", Number(value));
                case EquipmentEffect.WardPerCast: return Loc.Format("effect.mage_ward_per_cast", Number(value), Number(WearEffects.WardSeconds));
                case EquipmentEffect.WardMax: return Loc.Format("effect.mage_ward_max", Number(value));
                case EquipmentEffect.WardSteady: return Loc.Get("effect.mage_ward_steady");
                case EquipmentEffect.WearSetWardDerive: return Loc.Format("effect.mage_set_ward_derive", Number(value));
                case EquipmentEffect.BlinkWard: return Loc.Format("effect.mage_blink_ward", Number(value));
                case EquipmentEffect.BlinkPush: return Loc.Format("effect.mage_blink_push", Number(value));
                case EquipmentEffect.WearSetWardBlinkCooldown: return Loc.Format("effect.mage_set_ward_blink_cooldown", Percent(value));
                case EquipmentEffect.WardDamage: return Loc.Format("effect.mage_ward_damage", Percent(value));
                case EquipmentEffect.WardCritChance: return Loc.Format("effect.mage_ward_crit", Percent(value));
                case EquipmentEffect.WearSetWardDuration: return Loc.Format("effect.mage_set_ward_duration", Number(value));
                case EquipmentEffect.StarChargeDamage: return Loc.Format("effect.mage_star_charge_damage", Number(WearEffects.StarChargeSeconds), Percent(value));
                case EquipmentEffect.StarChargeMax: return Loc.Format("effect.mage_star_charge_max", Number(value));
                case EquipmentEffect.WearSetStarBlinkReset: return Loc.Get("effect.mage_set_star_blink_reset");
                case EquipmentEffect.StarfallDamage: return Loc.Format("effect.mage_starfall_damage", Number(value));
                case EquipmentEffect.StarfallPerCharge: return Loc.Format("effect.mage_starfall_per_charge", Number(value));
                case EquipmentEffect.WearSetStarfallCharge: return Loc.Format("effect.mage_set_starfall_charge", Number(value));
                case EquipmentEffect.StarChargeCrit: return Loc.Format("effect.mage_star_charge_crit", Percent(value));
                case EquipmentEffect.StarFullCrit: return Loc.Get("effect.mage_star_full_crit");
                case EquipmentEffect.WearSetCritStar: return Loc.Format("effect.mage_set_crit_star", Number(value));
                case EquipmentEffect.PhaseSeconds: return Loc.Format("effect.mage_phase_seconds", Number(value));
                case EquipmentEffect.PhaseReduction: return Loc.Format("effect.mage_phase_reduction", Percent(value));
                case EquipmentEffect.WearSetPhaseSpeed: return Loc.Format("effect.mage_set_phase_speed", Percent(value));
                case EquipmentEffect.KillBlinkRefund: return Loc.Format("effect.mage_kill_blink_refund", Number(value));
                case EquipmentEffect.WearSetKillPhase: return Loc.Format("effect.mage_set_kill_phase", Number(value));
                case EquipmentEffect.BlinkAmbushDamage: return Loc.Format("effect.mage_ambush_damage", Number(WearEffects.AmbushSeconds), Percent(value));
                case EquipmentEffect.WearSetAmbushCrit: return Loc.Get("effect.mage_set_ambush_crit");
                // Yeni asa ve odak takımları (SHA-113).
                case EquipmentEffect.StaffFrostFreeze: return Loc.Format("effect.staff_frost_freeze", Number(Chill.FrostStacksToFreeze), Number(value));
                case EquipmentEffect.FocusThawDamage: return Loc.Format("effect.focus_thaw_damage", Number(value));
                case EquipmentEffect.SetFrozenWard: return Loc.Format("effect.set_frozen_ward", Number(value));
                case EquipmentEffect.StaffLifesteal: return Loc.Format("effect.staff_lifesteal", Percent(value));
                case EquipmentEffect.FocusLowHealthPower: return Loc.Format("effect.focus_low_health_power", Percent(Gameplay.Player.MageCasting.LowHealthThreshold), Percent(value));
                case EquipmentEffect.SetKillHeal: return Loc.Format("effect.set_kill_heal", Number(value));
                case EquipmentEffect.StaffSoulChance: return Loc.Format("effect.staff_soul_chance", Percent(value), Number(Gameplay.Player.MageCasting.SoulBaseDamage));
                case EquipmentEffect.FocusSoulDamage: return Loc.Format("effect.focus_soul_damage", Number(value));
                case EquipmentEffect.SetSoulHeal: return Loc.Format("effect.set_soul_heal", Number(value));
                case EquipmentEffect.StaffVortexEvery: return Loc.Format("effect.staff_vortex_every", Number(value), Number(Gameplay.Player.MageCasting.VortexSeconds));
                case EquipmentEffect.FocusVortexDamage: return Loc.Format("effect.focus_vortex_damage", Number(value));
                case EquipmentEffect.SetVortexBurst: return Loc.Format("effect.set_vortex_burst", Number(value));
                case EquipmentEffect.StaffBarSlots: return Loc.Format("effect.staff_bar_slots", Number(value));
                case EquipmentEffect.StaffFullBarDamage: return Loc.Format("effect.staff_full_bar_damage", Percent(value));
                case EquipmentEffect.FocusTripleDerive: return Loc.Get("effect.focus_triple_derive");
                case EquipmentEffect.FocusTripleDamage: return Loc.Format("effect.focus_triple_damage", Percent(value));
                case EquipmentEffect.SetFullBarHaste: return Loc.Format("effect.set_full_bar_haste", Percent(value));
                default: return null;
            }
        }

        public static string DescribeAbility(EquipmentAbility ability)
        {
            switch (ability)
            {
                case EquipmentAbility.ShieldBash: return Loc.Get("ability.shield_bash");
                case EquipmentAbility.BreakTraps: return Loc.Get("ability.break_traps");
                case EquipmentAbility.PlaceableWall: return Loc.Get("ability.placeable_wall");
                default: return null;
            }
        }

        private static string Number(float value) => Loc.Number(value);

        private static string Percent(float fraction) => Loc.Percent(fraction);

        private static void Show(Image icon, EquipmentDefinition item)
        {
            if (icon == null)
                return;
            icon.sprite = EquipmentPickup.IconOf(item);
            icon.enabled = icon.sprite != null;
        }

        private void OnEquipped(EquipmentDefinition item) => Refresh();

        private void OnUnequipped(EquipmentSlot slot)
        {
            Refresh();
            HideTooltip();
        }

        private void Subscribe()
        {
            if (equipment == null)
                return;
            equipment.Equipped += OnEquipped;
            equipment.Unequipped += OnUnequipped;
        }

        private void Unsubscribe()
        {
            if (equipment == null)
                return;
            equipment.Equipped -= OnEquipped;
            equipment.Unequipped -= OnUnequipped;
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
            HideTooltip();
        }
    }
}
