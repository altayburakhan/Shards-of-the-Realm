using System.Collections.Generic;
using System.Linq;
using ShardsOfTheRealm.Gameplay.Appearance;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Silah ve kalkan tanımlarını (Data/Equipment) oluşturur. Var olan tanımın görseli ve yeteneği güncellenir,
    /// değerlerine (Inspector'da yapılan dengelemeye) dokunulmaz.
    /// Görseller: Art/Characters/Weapons/{id}.png (yukarıyı gösteren kılıç),
    /// Art/Characters/Shields/{id}_{ön|ön çapraz|yan|arka çapraz|arka}.png.
    /// </summary>
    public static class EquipmentBuilder
    {
        public const string Folder = "Assets/_Project/Data/Equipment";
        public const string WeaponArtFolder = "Assets/_Project/Art/Characters/Weapons/";
        public const string ShieldArtFolder = "Assets/_Project/Art/Characters/Shields/";
        public static readonly string[] ShieldViewNames = { "south", "south-west", "west", "north-west", "north" };
        /// <summary>Zırh simgeleri: Art/Characters/Armor/{id}_icon.png.</summary>
        public const string ArmorArtFolder = "Assets/_Project/Art/Characters/Armor/";

        public const string StartingWeaponId = EquipmentDefinition.StarterWeaponId;
        public const string StartingShieldId = EquipmentDefinition.StarterShieldId;

        public static string AssetPath(string id) => $"{Folder}/{id}.asset";

        /// <summary>Tahta kılıç ve tahta kalkan: başlangıç ekipmanı, ek değer vermez.</summary>
        /// <remarks>Tahta parçalarda tier aurası yok.</remarks>
        public static (EquipmentDefinition weapon, EquipmentDefinition shield) StartingSet() =>
            (WithoutTierGlow(Weapon(StartingWeaponId, "Tahta Kılıç", new Vector2(4f, 25f))),
             WithoutTierGlow(Shield(StartingShieldId, "Tahta Kalkan")));

        /// <summary>Büyücünün Tahta Asası: başlangıç silahı, değer vermez (görsel: Weapons/wooden_staff.png).</summary>
        public static EquipmentDefinition StartingStaff()
        {
            var staff = WithoutTierGlow(Weapon(EquipmentDefinition.StarterStaffId, "Tahta Asa", new Vector2(3f, 27f)));
            staff.classId = Core.PlayerClasses.Mage;
            return Save(staff);
        }

        public static EquipmentDefinition WithoutTierGlow(EquipmentDefinition item)
        {
            item.tierGlow = false;
            return Save(item);
        }

        /// <summary>Altın Kılıç ve Altın Kalkan: sonraki bölümlerde sandık çıkma olasılığına ekleme.</summary>
        public const float GoldChestChanceBonus = 0.05f;

        /// <summary>
        /// Düşmanlardan düşebilecek takımlar (Silah_Bilgileri.txt; değerler Inspector'dan dengelenir):
        /// Demir Kılıç +3 hasar ve +0.1 menzil (1.2); Altın Kılıç sandık şansı +%5; Meteorit Kılıç tuzak kırar.
        /// Kalkanlar +%5 / +%10 / +%15 blok; Demir Kalkan kalkan vuruşu, Altın Kalkan sandık şansı +%5,
        /// Meteorit Kalkan R ile yere duvar olarak dikilir.
        /// </summary>
        public static EquipmentDefinition[] LootSets() => new[]
        {
            WithTiers(Weapon("iron_sword", "Demir Kılıç", new Vector2(5f, 26f), StatModifier.Add(PlayerStat.AttackDamage, 3f),
                StatModifier.Add(PlayerStat.AttackRange, 0.2f)), IronSwordTiers()),
            // Kalkan Darbesi artık her kalkanla (Gerilim); Demir Kalkan'ın yeteneği yerine her tier'da +10 azami can.
            WithTiers(Shield("iron_shield", "Demir Kalkan", StatModifier.Add(PlayerStat.BlockReduction, 0.05f)),
                IronShieldTiers(), white: Tier(Mods(MaxHealth(10f)))),
            WithTiers(WithChestBonus(Weapon("gold_sword", "Altın Kılıç", new Vector2(6f, 26f)), GoldChestChanceBonus),
                GoldTiers()),
            WithTiers(WithChestBonus(Shield("gold_shield", "Altın Kalkan", StatModifier.Add(PlayerStat.BlockReduction, 0.10f)),
                GoldChestChanceBonus), GoldTiers()),
            WithTiers(WithAbility(Weapon("meteorite_sword", "Meteorit Kılıç", new Vector2(7f, 25f)), EquipmentAbility.BreakTraps),
                MeteoriteSwordTiers()),
            WithTiers(WithAbility(Shield("meteorite_shield", "Meteorit Kalkan", StatModifier.Add(PlayerStat.BlockReduction, 0.15f)),
                EquipmentAbility.PlaceableWall), MeteoriteShieldTiers()),
            WithTiers(WithEffects(Weapon("frost_sword", "Buz Kılıcı", new Vector2(7f, 25f)),
                Effect(EquipmentEffect.HitSlow, 0.2f), Effect(EquipmentEffect.HitSlowSeconds, 2f)), FrostSwordTiers()),
            WithTiers(WithEffects(Shield("frost_shield", "Buz Kalkanı"),
                Effect(EquipmentEffect.BlockFrost, 1f), Effect(EquipmentEffect.FreezeSeconds, 1f)), FrostShieldTiers()),
            WithTiers(WithExtraModifiers(Weapon("vine_sword", "Sarmaşık Kılıcı", new Vector2(8f, 26.5f)), MaxHealth(15f)), VineSwordTiers()),
            WithTiers(WithExtraModifiers(Shield("vine_shield", "Sarmaşık Kalkanı"), ArmorPoints(8f)), VineShieldTiers()),
        }.Concat(CandidateSets().Select(Configure)).Select(WithDamageType).ToArray();

        /// <summary>Takımın kılıç vuruşlarının hasar tipi (listede olmayanlar fiziksel).</summary>
        public static DamageType WeaponTypeOf(string setKey) => setKey switch
        {
            "magma" or "ember" or "phoenix" or "ash" => DamageType.Fire,
            "sea" or "frost" => DamageType.Water,
            "storm" => DamageType.Lightning,
            "brass" => DamageType.Sound,
            "rusted" => DamageType.Rot,
            "swamp" => DamageType.Poison,
            "blood" or "thorn" or "cursed" => DamageType.Blood,
            _ => DamageType.Physical,
        };

        /// <summary>Takımın kalkanının temel direnci: tipli kalkan kendi tipine %20 (Kül ve Şimşek kalkanının zaten
        /// kendi direnç etkileri var), metal kalkanlar zırh puanı. Yoksa null.</summary>
        public static StatModifier? ShieldResistanceOf(string setKey) => setKey switch
        {
            "magma" or "ember" or "phoenix" => Resist(PlayerStat.FireResistance, 0.20f),
            "sea" or "frost" => Resist(PlayerStat.WaterResistance, 0.20f),
            "brass" => Resist(PlayerStat.SoundResistance, 0.20f),
            "rusted" or "holy" => Resist(PlayerStat.RotResistance, 0.20f),
            "swamp" or "thorn" => Resist(PlayerStat.PoisonResistance, 0.20f),
            "blood" => Resist(PlayerStat.BloodResistance, 0.20f),
            "iron" or "bronze" => ArmorPoints(5f),
            "knight" or "dwarven" => ArmorPoints(8f),
            _ => (StatModifier?)null,
        };

        /// <summary>Kılıca hasar tipini, kalkana tip direncini yazar (direnç değeri zaten varsa korunur).</summary>
        public static EquipmentDefinition WithDamageType(EquipmentDefinition item)
        {
            if (item.slot == EquipmentSlot.Weapon)
                item.damageType = WeaponTypeOf(item.SetKey);
            else if (item.slot == EquipmentSlot.Shield && ShieldResistanceOf(item.SetKey) is StatModifier resist &&
                     !item.modifiers.Exists(m => m.stat == resist.stat))
                item.modifiers.Add(resist);
            return Save(item);
        }

        /// <summary>Adaylardan listeye (Ekipman_Listesi.txt) geçmiş takımların temel değerleri ve tierleri.</summary>
        private static EquipmentDefinition Configure(EquipmentDefinition item)
        {
            switch (item.id)
            {
                case "shadow_sword":
                    return WithTiers(WithEffects(WithModifiers(item, StatModifier.Add(PlayerStat.CritChance, 0.05f)),
                        Effect(EquipmentEffect.CritDamageBonus, 0.5f)), ShadowSwordTiers());
                case "shadow_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.BlockCritChance, 0.05f)), ShadowShieldTiers());
                case "magma_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.HitBurnSeconds, 2f),
                        Effect(EquipmentEffect.HitBurnDamage, 4f)), MagmaSwordTiers());
                case "magma_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.BlockBurnSeconds, 2f),
                        Effect(EquipmentEffect.BlockBurnDamage, 3f)), MagmaShieldTiers());
                case "void_sword":
                    return WithTiers(WithExtraModifiers(item, StatModifier.Add(PlayerStat.AttackRange, 0.2f)), VoidSwordTiers());
                case "void_shield":
                    return WithTiers(WithExtraModifiers(item, MoveSpeed(0.03f)), VoidShieldTiers());
                case "bronze_sword":
                    return WithTiers(WithExtraModifiers(item, Damage(3f)), BronzeSwordTiers());
                case "bronze_shield":
                    return WithTiers(item, BronzeShieldTiers());
                case "elven_sword":
                    return WithTiers(WithModifiers(item, StatModifier.Multiply(PlayerStat.AttackSpeed, 1.02f)), ElvenSwordTiers());
                case "elven_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.ExtraDodgeCharges, 1f)), ElvenShieldTiers());
                case "storm_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.ChainLightningChance, 0.10f),
                        Effect(EquipmentEffect.ChainLightningTargets, 5f)), StormSwordTiers());
                case "storm_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.LightningResistance, 0.5f)), StormShieldTiers());
                case "blood_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.Lifesteal, 0.05f),
                        Effect(EquipmentEffect.BloodDrain, 1f)), BloodSwordTiers());
                case "blood_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.BlockHealLowHealth, 0.05f)), BloodShieldTiers());
                case "bone_sword":
                    return WithTiers(WithExtraModifiers(item, AttackSpeed(0.05f)), BoneSwordTiers());
                case "bone_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.CorpseSkeletonChance, 0.1f)), BoneShieldTiers());
                case "rusted_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.RotSeconds, 2f), Effect(EquipmentEffect.RotDamage, 3f)),
                        RustedSwordTiers());
                case "rusted_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.RotDamageReduction, 0.05f)), RustedShieldTiers());
                case "star_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.StarBurstDamage, 10f),
                        Effect(EquipmentEffect.StarEnergyMax, 5f)), StarSwordTiers());
                case "star_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.KillShieldPoints, 1f),
                        Effect(EquipmentEffect.KillShieldSeconds, 5f), Effect(EquipmentEffect.ShieldPointCap, 5f)), StarShieldTiers());
                case "brass_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.EchoPercent, 0.05f)), BrassSwordTiers());
                case "brass_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.CounterSoundPercent, 0.05f)), BrassShieldTiers());
                case "holy_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.HolyBlade, 1f)), HolySwordTiers());
                case "holy_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.UndeadDamageReduction, 0.10f)), HolyShieldTiers());
                case "sea_sword":
                    return WithTiers(item, SeaSwordTiers());
                case "sea_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.BlockPushDistance, 1f)), SeaShieldTiers());
                case "ember_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.EmberBurstDamage, 10f)), EmberSwordTiers());
                case "ember_shield":
                    return WithTiers(WithExtraModifiers(item, MaxHealth(10f)), EmberShieldTiers());
                case "swamp_sword":
                    return WithTiers(item, SwampSwordTiers());
                case "swamp_shield":
                    return WithTiers(WithExtraModifiers(item, MaxHealth(10f)), SwampShieldTiers());
                case "arcane_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.ArcaneCircle, 1f),
                        Effect(EquipmentEffect.ArcaneSwingDamage, 0.80f)), ArcaneSwordTiers());
                case "arcane_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.ArcaneBlockAll, 1f),
                        Effect(EquipmentEffect.BlockEfficiency, 0.50f)), ArcaneShieldTiers());
                case "ash_sword":
                    return WithTiers(item, AshSwordTiers());
                case "ash_shield":
                    return WithTiers(WithExtraModifiers(item, MaxHealth(15f)), AshShieldTiers());
                case "amethyst_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.FlyingDamageBonus, 0.20f)), AmethystSwordTiers());
                case "amethyst_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.FlyingDamageReduction, 0.20f)), AmethystShieldTiers());
                case "phoenix_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.PhoenixFlameMax, 4f),
                        Effect(EquipmentEffect.PhoenixBlastDamage, 25f), Effect(EquipmentEffect.PhoenixRevive, 1f)),
                        PhoenixSwordTiers());
                case "phoenix_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.PhoenixDeathBlastDamage, 100f),
                        Effect(EquipmentEffect.PhoenixDeathBlastRadius, 3f), Effect(EquipmentEffect.PhoenixAshEnergy, 1f)),
                        PhoenixShieldTiers());
                case "cursed_sword":
                    if (item.hasTiers)
                    {
                        item.hasTiers = false;
                        Save(item);
                    }
                    return WithEffects(item, Effect(EquipmentEffect.CursedSoulSteal, 1f));
                case "knight_sword":
                    return WithTiers(WithModifiers(item, MaxHealth(10f)), KnightSwordTiers());
                case "knight_shield":
                    return WithTiers(WithModifiers(item, Damage(2f)), KnightShieldTiers());
                case "dwarven_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.DwarvenStunEvery, 3f)), DwarvenSwordTiers());
                case "dwarven_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.DwarvenBlockStunEvery, 3f)), DwarvenShieldTiers());
                case "thorn_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.ThornDamage, 3f)), ThornSwordTiers());
                case "thorn_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.ThornBleedSeconds, 1f),
                        Effect(EquipmentEffect.ThornBleedDamage, 2f)), ThornShieldTiers());
                case "cursed_shield":
                    return WithExtraModifiers(item, Damage(2f));
                case "ghost_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.GhostPassEnemies, 1f)), GhostSwordTiers());
                case "ghost_shield":
                    return WithTiers(WithExtraModifiers(item, MoveSpeed(0.04f)), GhostShieldTiers());
                case "crystal_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.IgnoreArmor, 1f)), CrystalSwordTiers());
                case "crystal_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.ArmorFraction, 0.10f)), CrystalShieldTiers());
                case "ancient_sword":
                    return WithTiers(WithExtraModifiers(item, Crit(0.05f)), AncientSwordTiers());
                case "ancient_shield":
                    return WithTiers(WithExtraModifiers(item, MaxHealth(15f)), AncientShieldTiers());
                case "silver_sword":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.FullHealthDamageBonus, 0.10f)), SilverSwordTiers());
                case "silver_shield":
                    return WithTiers(WithEffects(item, Effect(EquipmentEffect.FullHealthDamageReduction, 0.05f)),
                        SilverShieldTiers());
                default:
                    return item;
            }
        }

        public static TierValues[] VoidSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.RiftEveryHits, 5f), Effect(EquipmentEffect.RiftRadius, 1f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.RiftEveryHits, 5f), Effect(EquipmentEffect.RiftRadius, 2f),
                Effect(EquipmentEffect.VoidStepDistance, 5f), Effect(EquipmentEffect.SetShieldPerPull, 3f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.RiftEveryHits, 4f), Effect(EquipmentEffect.RiftRadius, 2f),
                Effect(EquipmentEffect.RiftCloseDamage, 25f), Effect(EquipmentEffect.VoidStepDistance, 5f),
                Effect(EquipmentEffect.SetShieldPerPull, 5f)),
        };

        public static TierValues[] BronzeSwordTiers() => new[]
        {
            Tier(Mods(Damage(8f))),
            Tier(Mods(Damage(12f)), Effect(EquipmentEffect.WarStackDamage, 1f), Effect(EquipmentEffect.WarStackMax, 5f),
                Effect(EquipmentEffect.WarStackSeconds, 2f)),
            Tier(Mods(Damage(19f)), Effect(EquipmentEffect.WarStackDamage, 2f), Effect(EquipmentEffect.WarStackMax, 5f),
                Effect(EquipmentEffect.WarStackSeconds, 2f), Effect(EquipmentEffect.SetDamageReductionPerStack, 1f)),
            Tier(Mods(Damage(25f)), Effect(EquipmentEffect.WarStackDamage, 3f), Effect(EquipmentEffect.WarStackMax, 7f),
                Effect(EquipmentEffect.WarStackSeconds, 3f), Effect(EquipmentEffect.SetDamageReductionPerStack, 2f)),
        };

        public static TierValues[] BronzeShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f))),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.HurtDamageReduction, 0.05f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.HurtDamageReduction, 0.15f),
                Effect(EquipmentEffect.SetDamageReductionPerStack, 1f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.HurtDamageReduction, 0.20f),
                Effect(EquipmentEffect.SetDamageReductionPerStack, 2f)),
        };

        private static StatModifier AttackSpeed(float fraction) => StatModifier.Multiply(PlayerStat.AttackSpeed, 1f + fraction);
        private static StatModifier MoveSpeed(float fraction) => StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + fraction);

        public static TierValues[] ElvenSwordTiers() => new[]
        {
            Tier(Mods(Damage(8f))),
            Tier(Mods(Damage(14f), AttackSpeed(0.08f))),
            Tier(Mods(Damage(21f), AttackSpeed(0.20f)), Effect(EquipmentEffect.ElfDashDistance, 3f),
                Effect(EquipmentEffect.ElfDashDamage, 20f), Effect(EquipmentEffect.SetDashSpeedBoost, 0.15f),
                Effect(EquipmentEffect.SetDashSpeedSeconds, 2f)),
            Tier(Mods(Damage(28f), AttackSpeed(0.30f)), Effect(EquipmentEffect.ElfDashDistance, 4.5f),
                Effect(EquipmentEffect.ElfDashDamage, 30f), Effect(EquipmentEffect.SetDashSpeedBoost, 0.25f),
                Effect(EquipmentEffect.SetDashSpeedSeconds, 3f)),
        };

        public static TierValues[] ElvenShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f), MoveSpeed(0.01f))),
            Tier(Mods(MaxHealth(40f), MoveSpeed(0.03f))),
            Tier(Mods(MaxHealth(60f), MoveSpeed(0.05f)), Effect(EquipmentEffect.SetDashSpeedBoost, 0.15f),
                Effect(EquipmentEffect.SetDashSpeedSeconds, 2f)),
            Tier(Mods(MaxHealth(80f), MoveSpeed(0.10f)), Effect(EquipmentEffect.SetDashSpeedBoost, 0.25f),
                Effect(EquipmentEffect.SetDashSpeedSeconds, 2f)),
        };

        // Şimşek: her tierde olasılıklar bir öncekinin üstüne %10 artar (temel zincir %10 -> %20 / %30 / %40).
        public static TierValues[] StormSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.ChainLightningChance, 0.10f),
                Effect(EquipmentEffect.LightningStrikeChance, 0.15f), Effect(EquipmentEffect.LightningStrikeDamage, 12f),
                Effect(EquipmentEffect.LightningStrikeJumps, 2f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.ChainLightningChance, 0.20f),
                Effect(EquipmentEffect.LightningStrikeChance, 0.25f), Effect(EquipmentEffect.LightningStrikeDamage, 15f),
                Effect(EquipmentEffect.LightningStrikeJumps, 3f), Effect(EquipmentEffect.StormSurgeBonus, 0.20f),
                Effect(EquipmentEffect.StormSurgeSeconds, 6f), Effect(EquipmentEffect.SetChainLinkSeconds, 3f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.ChainLightningChance, 0.30f),
                Effect(EquipmentEffect.LightningStrikeChance, 0.35f), Effect(EquipmentEffect.LightningStrikeDamage, 20f),
                Effect(EquipmentEffect.LightningStrikeJumps, 5f), Effect(EquipmentEffect.StormSurgeBonus, 0.30f),
                Effect(EquipmentEffect.StormSurgeSeconds, 10f), Effect(EquipmentEffect.SetChainLinkSeconds, 5f)),
        };

        public static TierValues[] StormShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.BlockLightningBonus, 0.02f),
                Effect(EquipmentEffect.BlockLightningSeconds, 2f), Effect(EquipmentEffect.BlockLightningStacks, 3f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.BlockLightningBonus, 0.04f),
                Effect(EquipmentEffect.BlockLightningSeconds, 3f), Effect(EquipmentEffect.BlockLightningStacks, 3f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.BlockLightningBonus, 0.05f),
                Effect(EquipmentEffect.BlockLightningSeconds, 4f), Effect(EquipmentEffect.BlockLightningStacks, 5f),
                Effect(EquipmentEffect.SetChainLinkSeconds, 3f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.BlockLightningBonus, 0.05f),
                Effect(EquipmentEffect.BlockLightningSeconds, 5f), Effect(EquipmentEffect.BlockLightningStacks, 6f),
                Effect(EquipmentEffect.SetChainLinkSeconds, 5f)),
        };

        // Kan: can çalma temel %5'in üstüne +%3 / +%7 / +%10.
        public static TierValues[] BloodSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.Lifesteal, 0.03f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.Lifesteal, 0.07f), Effect(EquipmentEffect.BloodWaveDamage, 30f),
                Effect(EquipmentEffect.BloodWaveHeal, 0.10f), Effect(EquipmentEffect.SetLowHealthThreshold, 0.3f),
                Effect(EquipmentEffect.SetLowHealthReduction, 0.10f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.Lifesteal, 0.10f), Effect(EquipmentEffect.BloodWaveDamage, 45f),
                Effect(EquipmentEffect.BloodWaveHeal, 0.15f), Effect(EquipmentEffect.SetLowHealthThreshold, 0.5f),
                Effect(EquipmentEffect.SetLowHealthReduction, 0.20f)),
        };

        // Kan Kalkanı: listede yeşil ve mavide %50 üstünde blok cezası var; mor ve turuncuda yok.
        public static TierValues[] BloodShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.LowHealthBlockBonus, 0.05f),
                Effect(EquipmentEffect.HighHealthBlockPenalty, 0.10f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.LowHealthBlockBonus, 0.10f),
                Effect(EquipmentEffect.HighHealthBlockPenalty, 0.20f), Effect(EquipmentEffect.LowHealthDamageReduction, 0.05f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.LowHealthBlockBonus, 0.15f),
                Effect(EquipmentEffect.LowHealthDamageReduction, 0.10f), Effect(EquipmentEffect.SetLowHealthThreshold, 0.3f),
                Effect(EquipmentEffect.SetLowHealthReduction, 0.10f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.LowHealthBlockBonus, 0.20f),
                Effect(EquipmentEffect.LowHealthDamageReduction, 0.15f), Effect(EquipmentEffect.SetLowHealthThreshold, 0.5f),
                Effect(EquipmentEffect.SetLowHealthReduction, 0.20f)),
        };

        // Kemik: takım bonusu yeşilden itibaren (yoldaşların saldırı hızı toplamda; turuncuda canı da).
        public static TierValues[] BoneSwordTiers() => new[]
        {
            Tier(Mods(), Effect(EquipmentEffect.SummonSkeleton, 1f), Effect(EquipmentEffect.SetCompanionAttackSpeed, 0.30f)),
            Tier(Mods(), Effect(EquipmentEffect.SummonArcher, 1f), Effect(EquipmentEffect.SetCompanionAttackSpeed, 0.40f)),
            Tier(Mods(), Effect(EquipmentEffect.SummonSkeleton, 1f), Effect(EquipmentEffect.SummonArcher, 1f),
                Effect(EquipmentEffect.SetCompanionAttackSpeed, 0.60f)),
            Tier(Mods(), Effect(EquipmentEffect.SummonSkeleton, 1f), Effect(EquipmentEffect.SummonArcher, 1f),
                Effect(EquipmentEffect.SummonGiant, 1f), Effect(EquipmentEffect.SetCompanionAttackSpeed, 1f),
                Effect(EquipmentEffect.SetCompanionHealth, 1f)),
        };

        public static TierValues[] BoneShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.CorpseSkeletonChance, 0.02f), Effect(EquipmentEffect.CompanionAttackSpeed, 0.15f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.CorpseSkeletonChance, 0.05f), Effect(EquipmentEffect.CompanionAttackSpeed, 0.25f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.CorpseSkeletonChance, 0.08f), Effect(EquipmentEffect.CompanionAttackSpeed, 0.40f),
                Effect(EquipmentEffect.SetCompanionAttackSpeed, 0.60f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.CorpseSkeletonChance, 0.12f), Effect(EquipmentEffect.CompanionAttackSpeed, 0.50f),
                Effect(EquipmentEffect.SetCompanionAttackSpeed, 1f), Effect(EquipmentEffect.SetCompanionHealth, 1f)),
        };

        // Paslı: çürüme temel 2 sn, saniyede 3; tier değerleri temelin üstüne (listede toplam).
        public static TierValues[] RustedSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f)), Effect(EquipmentEffect.RotDamage, 1f), Effect(EquipmentEffect.RotSeconds, 1f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.RotSeconds, 2f), Effect(EquipmentEffect.RotDamage, 2f),
                Effect(EquipmentEffect.RotSpreadTargets, 1f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.RotSeconds, 3f), Effect(EquipmentEffect.RotDamage, 4f),
                Effect(EquipmentEffect.RotSpreadTargets, 1f), Effect(EquipmentEffect.SetRotDamageReduction, 0.10f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.RotSeconds, 4f), Effect(EquipmentEffect.RotDamage, 6f),
                Effect(EquipmentEffect.RotSpreadTargets, 99f), Effect(EquipmentEffect.SetRotDamageReduction, 0.20f)),
        };

        public static TierValues[] RustedShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.RotDamageReduction, 0.03f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.RotDamageReduction, 0.05f),
                Effect(EquipmentEffect.RotKillReduction, 0.05f), Effect(EquipmentEffect.RotKillReductionSeconds, 3f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.RotDamageReduction, 0.10f),
                Effect(EquipmentEffect.RotKillReduction, 0.10f), Effect(EquipmentEffect.RotKillReductionSeconds, 3f),
                Effect(EquipmentEffect.SetRotDamageReduction, 0.10f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.RotDamageReduction, 0.15f),
                Effect(EquipmentEffect.RotKillReduction, 0.15f), Effect(EquipmentEffect.RotKillReductionSeconds, 4f),
                Effect(EquipmentEffect.SetRotDamageReduction, 0.20f)),
        };

        // Yıldız: patlama temel 5 (8/10/20/30), enerji temel 5 saldırı (mor 4, turuncu 3).
        public static TierValues[] StarSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f)), Effect(EquipmentEffect.StarBurstDamage, 3f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.StarBurstDamage, 6f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.StarBurstDamage, 12f), Effect(EquipmentEffect.StarEnergyMax, -1f),
                Effect(EquipmentEffect.StarFallDamage, 25f), Effect(EquipmentEffect.SetShieldPerStarBurst, 1f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.StarBurstDamage, 22f), Effect(EquipmentEffect.StarEnergyMax, -2f),
                Effect(EquipmentEffect.StarFallDamage, 40f), Effect(EquipmentEffect.SetShieldPerStarBurst, 3f),
                Effect(EquipmentEffect.SetShieldPointCap, 20f)),
        };

        // Yıldız Kalkanı: öldürme başına puan temel 1 (2/2/3/3), süre 5 sn (7/10/10), en fazla 5 (10/20).
        public static TierValues[] StarShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.KillShieldPoints, 1f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.KillShieldPoints, 1f), Effect(EquipmentEffect.KillShieldSeconds, 2f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.KillShieldPoints, 2f), Effect(EquipmentEffect.KillShieldSeconds, 5f),
                Effect(EquipmentEffect.ShieldPointCap, 5f), Effect(EquipmentEffect.SetShieldPerStarBurst, 1f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.KillShieldPoints, 2f), Effect(EquipmentEffect.KillShieldSeconds, 5f),
                Effect(EquipmentEffect.ShieldPointCap, 15f), Effect(EquipmentEffect.SetShieldPerStarBurst, 3f),
                Effect(EquipmentEffect.SetShieldPointCap, 20f)),
        };

        // Pirinç: yankı temel %5 (mavi %8, mor %10, turuncu %15); kalkanın ses hasarı temel %5 (8/10/15/20).
        public static TierValues[] BrassSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.EchoPercent, 0.03f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.EchoPercent, 0.05f), Effect(EquipmentEffect.SoundWaveDamage, 25f),
                Effect(EquipmentEffect.SoundWaveStun, 0.5f), Effect(EquipmentEffect.SetEchoDisarmSeconds, 3f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.EchoPercent, 0.10f), Effect(EquipmentEffect.EchoNearbyDamage, 15f),
                Effect(EquipmentEffect.SoundWaveDamage, 40f), Effect(EquipmentEffect.SoundWaveStun, 1f),
                Effect(EquipmentEffect.SetEchoDisarmSeconds, 6f)),
        };

        public static TierValues[] BrassShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.CounterSoundPercent, 0.03f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.CounterSoundPercent, 0.05f), Effect(EquipmentEffect.CounterSoundSplash, 1f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.CounterSoundPercent, 0.10f), Effect(EquipmentEffect.CounterSoundSplash, 1f),
                Effect(EquipmentEffect.CounterSoundSpread, 1f), Effect(EquipmentEffect.SetEchoDisarmSeconds, 3f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.CounterSoundPercent, 0.15f), Effect(EquipmentEffect.CounterSoundSplash, 1f),
                Effect(EquipmentEffect.CounterSoundSpread, 1f), Effect(EquipmentEffect.SetEchoDisarmSeconds, 6f)),
        };

        // Kutsal: önceki tierin etkileri sonrakilerde de sürer (iyileşme engeli, öldürme patlaması).
        public static TierValues[] HolySwordTiers() => new[]
        {
            Tier(Mods(Damage(6f)), Effect(EquipmentEffect.UndeadHealBlockRadius, 8f)),
            Tier(Mods(Damage(10f)), Effect(EquipmentEffect.UndeadHealBlockRadius, 8f), Effect(EquipmentEffect.UndeadKillBlast, 15f),
                Effect(EquipmentEffect.UndeadKillHeal, 3f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.UndeadHealBlockRadius, 8f), Effect(EquipmentEffect.UndeadKillBlast, 20f),
                Effect(EquipmentEffect.UndeadKillHeal, 5f), Effect(EquipmentEffect.UndeadFearRadius, 6f),
                Effect(EquipmentEffect.SetUndeadDamageReduction, 0.5f)),
            Tier(Mods(Damage(20f)), Effect(EquipmentEffect.UndeadHealBlockRadius, 8f), Effect(EquipmentEffect.UndeadKillBlast, 25f),
                Effect(EquipmentEffect.UndeadKillHeal, 10f), Effect(EquipmentEffect.UndeadFearRadius, 8f),
                Effect(EquipmentEffect.SetUndeadDamageReduction, 1f)),
        };

        // Kutsal Kalkan: ölümsüz hasarı temel %10'un üstüne (15/20/30; turuncuda listede yazmıyor, mordaki kalır).
        public static TierValues[] HolyShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.UndeadDamageReduction, 0.05f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.UndeadDamageReduction, 0.10f), Effect(EquipmentEffect.UndeadHitSpeed, 0.05f),
                Effect(EquipmentEffect.UndeadHitSpeedSeconds, 2f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.UndeadDamageReduction, 0.20f), Effect(EquipmentEffect.UndeadHitSpeed, 0.10f),
                Effect(EquipmentEffect.UndeadHitSpeedSeconds, 2f), Effect(EquipmentEffect.SetUndeadDamageReduction, 0.5f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.UndeadDamageReduction, 0.20f), Effect(EquipmentEffect.UndeadHitSpeed, 0.15f),
                Effect(EquipmentEffect.UndeadHitSpeedSeconds, 3f), Effect(EquipmentEffect.UndeadBlockHeal, 1f),
                Effect(EquipmentEffect.SetUndeadDamageReduction, 1f)),
        };

        // Deniz: Su Yükü yeşilde 8, mavide 6, morda ve turuncuda 5.
        public static TierValues[] SeaSwordTiers() => new[]
        {
            Tier(Mods(Damage(8f)), Effect(EquipmentEffect.WaterStackMax, 8f), Effect(EquipmentEffect.WaterRegenPerSecond, 1f),
                Effect(EquipmentEffect.WaterRegenSeconds, 3f)),
            Tier(Mods(Damage(12f)), Effect(EquipmentEffect.WaterStackMax, 6f), Effect(EquipmentEffect.WaterBurstDamage, 15f),
                Effect(EquipmentEffect.WaterRegenPerSecond, 1f), Effect(EquipmentEffect.WaterRegenSeconds, 5f)),
            Tier(Mods(Damage(19f)), Effect(EquipmentEffect.WaterStackMax, 5f), Effect(EquipmentEffect.WaterBurstDamage, 22f),
                Effect(EquipmentEffect.WaterRegenPerSecond, 2f), Effect(EquipmentEffect.WaterRegenSeconds, 5f),
                Effect(EquipmentEffect.WaterJetDamage, 25f), Effect(EquipmentEffect.SetWaterRegenSeconds, 2f)),
            Tier(Mods(Damage(25f)), Effect(EquipmentEffect.WaterStackMax, 5f), Effect(EquipmentEffect.WaterBurstDamage, 35f),
                Effect(EquipmentEffect.WaterRegenPerSecond, 4f), Effect(EquipmentEffect.WaterRegenSeconds, 6f),
                Effect(EquipmentEffect.WaterJetDamage, 40f), Effect(EquipmentEffect.SetWaterRegenSeconds, 3f)),
        };

        public static TierValues[] SeaShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.BlockPushDistance, 1f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.BlockPushDistance, 2f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.BlockPushDistance, 3f), Effect(EquipmentEffect.SetWaterRegenSeconds, 2f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.BlockPushDistance, 4f), Effect(EquipmentEffect.SetWaterRegenSeconds, 3f)),
        };

        // Kor: köz patlaması temel 6 (10/15/22/30).
        public static TierValues[] EmberSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f)), Effect(EquipmentEffect.EmberBurstDamage, 3f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.EmberBurstDamage, 7f), Effect(EquipmentEffect.EmberAllTargets, 1f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.EmberBurstDamage, 14f), Effect(EquipmentEffect.EmberAllTargets, 1f),
                Effect(EquipmentEffect.SetEmberBoost, 0.10f), Effect(EquipmentEffect.SetEmberBoostSeconds, 3f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.EmberBurstDamage, 22f), Effect(EquipmentEffect.EmberBurstMaxHealth, 0.02f),
                Effect(EquipmentEffect.EmberAllTargets, 1f), Effect(EquipmentEffect.SetEmberBoost, 0.20f),
                Effect(EquipmentEffect.SetEmberBoostSeconds, 4f)),
        };

        public static TierValues[] EmberShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f))),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.EmberRetaliateMax, 4f), Effect(EquipmentEffect.EmberFireVulnerability, 0.05f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.EmberRetaliateMax, 4f), Effect(EquipmentEffect.EmberFireVulnerability, 0.10f),
                Effect(EquipmentEffect.SetEmberBoost, 0.10f), Effect(EquipmentEffect.SetEmberBoostSeconds, 3f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.EmberRetaliateMax, 5f), Effect(EquipmentEffect.EmberFireVulnerability, 0.20f),
                Effect(EquipmentEffect.SetEmberBoost, 0.20f), Effect(EquipmentEffect.SetEmberBoostSeconds, 4f)),
        };

        public static TierValues[] SwampSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f)), Effect(EquipmentEffect.DiseaseSeconds, 3f), Effect(EquipmentEffect.DiseaseDamage, 4f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.DiseaseSeconds, 4f), Effect(EquipmentEffect.DiseaseDamage, 5f),
                Effect(EquipmentEffect.DiseaseSpreadTargets, 1f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.DiseaseSeconds, 5f), Effect(EquipmentEffect.DiseaseDamage, 7f),
                Effect(EquipmentEffect.DiseaseSpreadTargets, 99f), Effect(EquipmentEffect.DiseaseSpreadRadius, 3f),
                Effect(EquipmentEffect.SetDiseasedDamageBonus, 0.15f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.DiseaseSeconds, 6f), Effect(EquipmentEffect.DiseaseDamage, 9f),
                Effect(EquipmentEffect.DiseaseSpreadTargets, 99f), Effect(EquipmentEffect.DiseaseSpreadRadius, 5f),
                Effect(EquipmentEffect.SetDiseasedDamageBonus, 0.25f)),
        };

        // Bataklık Kalkanı: mor ve turuncuda azami can listede yazmıyor; diğer kalkanlar gibi +30 / +80.
        public static TierValues[] SwampShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.BlockDiseaseSeconds, 2f), Effect(EquipmentEffect.DiseaseSlow, 0.40f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.BlockDiseaseSeconds, 4f), Effect(EquipmentEffect.DiseaseSlow, 0.50f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.BlockDiseaseSeconds, 5f), Effect(EquipmentEffect.DiseaseSlow, 0.60f),
                Effect(EquipmentEffect.SetDiseasedDamageBonus, 0.15f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.BlockDiseaseSeconds, 6f), Effect(EquipmentEffect.DiseaseSlow, 0.80f),
                Effect(EquipmentEffect.SetDiseasedDamageBonus, 0.25f)),
        };

        // Büyü: savurma hasarı tabanı %80 (mavi %90, mor %100, turuncu %120); blok verimi tabanı %50 (listede beyaz ve yeşil
        // için yazmıyor; mavi %70, mor %100, turuncu %120).
        public static TierValues[] ArcaneSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.ArcaneSwingDamage, 0.10f), Effect(EquipmentEffect.ArcaneWaveDamage, 20f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.ArcaneSwingDamage, 0.20f), Effect(EquipmentEffect.ArcaneWaveDamage, 40f),
                Effect(EquipmentEffect.ArcaneWaveSlow, 1f), Effect(EquipmentEffect.SetArcaneShieldChance, 0.10f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.ArcaneSwingDamage, 0.40f), Effect(EquipmentEffect.ArcaneWaveDamage, 55f),
                Effect(EquipmentEffect.ArcaneWaveSlow, 1f), Effect(EquipmentEffect.ArcaneEchoDamage, 25f),
                Effect(EquipmentEffect.SetArcaneShieldChance, 0.40f)),
        };

        public static TierValues[] ArcaneShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f))),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.BlockEfficiency, 0.20f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.BlockEfficiency, 0.50f), Effect(EquipmentEffect.SetArcaneShieldChance, 0.10f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.BlockEfficiency, 0.70f), Effect(EquipmentEffect.BlockSensitize, 0.20f),
                Effect(EquipmentEffect.SetArcaneShieldChance, 0.40f)),
        };

        // Kül: kılıç ateş direnci, kalkan yanmaya karşı; takımda ateş hasarı iyileştirir.
        public static TierValues[] AshSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f)), Effect(EquipmentEffect.FireResistance, 0.50f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.FireResistance, 0.80f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.FireResistance, 0.80f), Effect(EquipmentEffect.SetFireHeal, 5f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.FireResistance, 1f), Effect(EquipmentEffect.SetFireHeal, 10f)),
        };

        public static TierValues[] AshShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.BurnDamageReduction, 0.50f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.BurnImmunity, 1f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.BurnHeals, 1f), Effect(EquipmentEffect.SetFireHeal, 5f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.BurnHeals, 1f), Effect(EquipmentEffect.SetFireHeal, 10f)),
        };

        // Ametist: tier değerleri tabana eklenir (morda uçanlara %20 + %20); yavaşlık morda ve turuncuda mavideki gibi.
        public static TierValues[] AmethystSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f)), Effect(EquipmentEffect.FlyingSlow, 0.25f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.FlyingSlow, 0.35f), Effect(EquipmentEffect.FlyingExtraGold, 2f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.FlyingSlow, 0.35f), Effect(EquipmentEffect.FlyingExtraGold, 4f),
                Effect(EquipmentEffect.FlyingDamageBonus, 0.20f), Effect(EquipmentEffect.SetFlyingDamageReduction, 0.50f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.FlyingSlow, 0.35f), Effect(EquipmentEffect.FlyingExtraGold, 6f),
                Effect(EquipmentEffect.FlyingDamageBonus, 0.30f), Effect(EquipmentEffect.SetFlyingDamageReduction, 0.60f)),
        };

        public static TierValues[] AmethystShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.FlyingFlatReduction, 2f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.FlyingFlatReduction, 4f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.FlyingFlatReduction, 8f), Effect(EquipmentEffect.PowerOrbChance, 0.20f),
                Effect(EquipmentEffect.SetFlyingDamageReduction, 0.50f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.FlyingFlatReduction, 10f), Effect(EquipmentEffect.PowerOrbChance, 0.50f),
                Effect(EquipmentEffect.SetFlyingDamageReduction, 0.60f)),
        };

        // Anka (efsane): tier değerleri tabana eklenir; patlama hasarı toplamda 25 / 35 / 45 / 60 / 85 (SHA-211; önce
        // 15..50). Alev sınırı 4, maviden itibaren 3 (önce 6 / 4). Anka (Z) 90 / 130. Takım bonusu yok.
        public static TierValues[] PhoenixSwordTiers() => new[]
        {
            Tier(Mods(Damage(12f)), Effect(EquipmentEffect.PhoenixBlastDamage, 10f), Effect(EquipmentEffect.PhoenixFlameOnKill, 1f),
                Effect(EquipmentEffect.PhoenixIgnoreResist, 1f)),
            Tier(Mods(Damage(20f)), Effect(EquipmentEffect.PhoenixBlastDamage, 20f), Effect(EquipmentEffect.PhoenixFlameOnKill, 1f),
                Effect(EquipmentEffect.PhoenixIgnoreResist, 1f), Effect(EquipmentEffect.PhoenixFlameMax, -1f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.PhoenixBlastDamage, 35f), Effect(EquipmentEffect.PhoenixFlameOnKill, 1f),
                Effect(EquipmentEffect.PhoenixIgnoreResist, 1f), Effect(EquipmentEffect.PhoenixFlameMax, -1f),
                Effect(EquipmentEffect.PhoenixBoltDamage, 90f), Effect(EquipmentEffect.PhoenixBoltBurn, 15f)),
            Tier(Mods(Damage(40f)), Effect(EquipmentEffect.PhoenixBlastDamage, 60f), Effect(EquipmentEffect.PhoenixFlameOnKill, 1f),
                Effect(EquipmentEffect.PhoenixIgnoreResist, 1f), Effect(EquipmentEffect.PhoenixFlameMax, -1f),
                Effect(EquipmentEffect.PhoenixKillBoost, 0.15f), Effect(EquipmentEffect.PhoenixBoltDamage, 130f),
                Effect(EquipmentEffect.PhoenixBoltBurn, 25f), Effect(EquipmentEffect.PhoenixBoltTriggers, 1f)),
        };

        // Ölüm patlaması 200/300/500/1000 (tabanı 100), turuncuda menzil 5 (tabanı 3).
        public static TierValues[] PhoenixShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.PhoenixDeathBlastDamage, 100f),
                Effect(EquipmentEffect.AshReflectSeconds, 1f), Effect(EquipmentEffect.AshReflectPerEnergy, 1f),
                Effect(EquipmentEffect.AshReflectFraction, 0.50f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.PhoenixDeathBlastDamage, 200f),
                Effect(EquipmentEffect.AshReflectSeconds, 4f), Effect(EquipmentEffect.AshReflectPerEnergy, 1f),
                Effect(EquipmentEffect.AshReflectFraction, 0.60f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.PhoenixDeathBlastDamage, 400f),
                Effect(EquipmentEffect.AshReflectSeconds, 5f), Effect(EquipmentEffect.AshReflectPerEnergy, 2f),
                Effect(EquipmentEffect.AshReflectFraction, 0.80f), Effect(EquipmentEffect.AshReflectEnergyBonus, 0.05f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.PhoenixDeathBlastDamage, 900f),
                Effect(EquipmentEffect.PhoenixDeathBlastRadius, 2f), Effect(EquipmentEffect.AshReflectSeconds, 5f),
                Effect(EquipmentEffect.AshReflectPerEnergy, 2f), Effect(EquipmentEffect.AshReflectFraction, 1.00f),
                Effect(EquipmentEffect.AshReflectEnergyBonus, 0.10f)),
        };

        // Şövalye: takımın Z hücumu iki parçada da mordan itibaren.
        public static TierValues[] KnightSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f), MaxHealth(60f))),
            Tier(Mods(Damage(15f), MaxHealth(100f))),
            Tier(Mods(Damage(22f), MaxHealth(150f)), Effect(EquipmentEffect.SetKnightChargeDamage, 20f),
                Effect(EquipmentEffect.SetKnightChargeStun, 4f)),
            Tier(Mods(Damage(30f), MaxHealth(200f)), Effect(EquipmentEffect.SetKnightChargeDamage, 40f),
                Effect(EquipmentEffect.SetKnightChargeStun, 6f), Effect(EquipmentEffect.SetKnightChargeInvulnerable, 1f)),
        };

        public static TierValues[] KnightShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f), Damage(6f))),
            Tier(Mods(MaxHealth(40f), Damage(10f))),
            Tier(Mods(MaxHealth(60f), Damage(15f)), Effect(EquipmentEffect.SetKnightChargeDamage, 20f),
                Effect(EquipmentEffect.SetKnightChargeStun, 4f)),
            Tier(Mods(MaxHealth(80f), Damage(20f)), Effect(EquipmentEffect.SetKnightChargeDamage, 40f),
                Effect(EquipmentEffect.SetKnightChargeStun, 6f), Effect(EquipmentEffect.SetKnightChargeInvulnerable, 1f)),
        };

        // Cüce: "her 2." mavide tabana -1 eklenerek; mor ve turuncuda da 2 kalır.
        public static TierValues[] DwarvenSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.DwarvenStunEvery, -1f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.DwarvenStunEvery, -1f), Effect(EquipmentEffect.DwarfSlamDamage, 30f),
                Effect(EquipmentEffect.DwarfSlamStun, 1f), Effect(EquipmentEffect.SetStunnedDamageBonus, 0.15f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.DwarvenStunEvery, -1f), Effect(EquipmentEffect.DwarfSlamDamage, 45f),
                Effect(EquipmentEffect.DwarfSlamStun, 1.5f), Effect(EquipmentEffect.SetStunnedDamageBonus, 0.25f)),
        };

        public static TierValues[] DwarvenShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f))),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.DwarvenBlockStunEvery, -1f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.DwarvenBlockStunEvery, -1f), Effect(EquipmentEffect.ShieldSlamStun, 3f),
                Effect(EquipmentEffect.SetStunnedDamageBonus, 0.15f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.DwarvenBlockStunEvery, -1f), Effect(EquipmentEffect.ShieldSlamStun, 5f),
                Effect(EquipmentEffect.SetStunnedDamageBonus, 0.25f)),
        };

        // Diken: tier değerleri tabana eklenir (kalkan kanaması taban 1 sn, saniyede 1).
        public static TierValues[] ThornSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f)), Effect(EquipmentEffect.ThornDamage, 1f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.ThornDamage, 2f), Effect(EquipmentEffect.ThornSlow, 0.15f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.ThornDamage, 3f), Effect(EquipmentEffect.ThornSlow, 0.50f), Effect(EquipmentEffect.ThornAttackerDamage, 8f),
                Effect(EquipmentEffect.SetThornSpikeDamage, 10f), Effect(EquipmentEffect.SetThornPoisonSeconds, 2f),
                Effect(EquipmentEffect.SetThornPoisonDamage, 2f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.ThornDamage, 5f), Effect(EquipmentEffect.ThornSlow, 0.80f), Effect(EquipmentEffect.ThornAttackerDamage, 12f),
                Effect(EquipmentEffect.SetThornSpikeDamage, 20f), Effect(EquipmentEffect.SetThornPoisonSeconds, 4f),
                Effect(EquipmentEffect.SetThornPoisonDamage, 6f)),
        };

        public static TierValues[] ThornShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.ThornBleedDamage, 1f), Effect(EquipmentEffect.ThornBleedSeconds, 1f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.ThornBleedDamage, 1f), Effect(EquipmentEffect.ThornBleedSeconds, 1f), Effect(EquipmentEffect.ThornBleedAttackSlow, 0.50f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.ThornBleedSeconds, 2f), Effect(EquipmentEffect.ThornBleedDamage, 2f),
                Effect(EquipmentEffect.ThornBleedAttackSlow, 0.60f), Effect(EquipmentEffect.SetThornSpikeDamage, 10f),
                Effect(EquipmentEffect.SetThornPoisonSeconds, 2f), Effect(EquipmentEffect.SetThornPoisonDamage, 2f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.ThornBleedSeconds, 4f), Effect(EquipmentEffect.ThornBleedDamage, 4f),
                Effect(EquipmentEffect.ThornBleedAttackSlow, 0.80f), Effect(EquipmentEffect.SetThornSpikeDamage, 20f),
                Effect(EquipmentEffect.SetThornPoisonSeconds, 4f), Effect(EquipmentEffect.SetThornPoisonDamage, 6f)),
        };

        // Hayalet: Z (mordan itibaren) duvar geçişi; takımda Z süresince hız (iki parçada da yazılı).
        public static TierValues[] GhostSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f), MoveSpeed(0.05f))),
            Tier(Mods(Damage(22f), MoveSpeed(0.05f)), Effect(EquipmentEffect.GhostPhaseSeconds, 4f),
                Effect(EquipmentEffect.SetGhostPhaseSpeed, 0.20f)),
            Tier(Mods(Damage(30f), MoveSpeed(0.05f)), Effect(EquipmentEffect.GhostPhaseSeconds, 4f),
                Effect(EquipmentEffect.GhostPhaseDamage, 20f), Effect(EquipmentEffect.SetGhostPhaseSpeed, 0.30f)),
        };

        public static TierValues[] GhostShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.GhostDashDistance, 2f), Effect(EquipmentEffect.GhostReturnSeconds, 4f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.GhostDashDistance, 3f), Effect(EquipmentEffect.GhostReturnSeconds, 5f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.GhostDashDistance, 3f), Effect(EquipmentEffect.GhostReturnSeconds, 5f),
                Effect(EquipmentEffect.GhostRecall, 1f), Effect(EquipmentEffect.SetGhostPhaseSpeed, 0.20f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.GhostDashDistance, 4f), Effect(EquipmentEffect.GhostReturnSeconds, 6f),
                Effect(EquipmentEffect.GhostRecall, 1f), Effect(EquipmentEffect.SetGhostPhaseSpeed, 0.30f)),
        };

        public static TierValues[] CrystalSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f))),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.SetBossDamageBonus, 0.15f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.SetBossDamageBonus, 0.25f)),
        };

        public static TierValues[] CrystalShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f))),
            Tier(Mods(MaxHealth(40f))),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.SetBossDamageBonus, 0.15f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.SetBossDamageBonus, 0.25f)),
        };

        // Kadim: turuncu kılıçta hız listede yazmıyor, mordaki sürer.
        public static TierValues[] AncientSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f)), Effect(EquipmentEffect.AncientSwordSeconds, 5f), Effect(EquipmentEffect.AncientBonusDamage, 10f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.AncientSwordSeconds, 4f), Effect(EquipmentEffect.AncientBonusDamage, 18f),
                Effect(EquipmentEffect.AncientSwordSpeed, 0.15f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.AncientSwordSeconds, 3f), Effect(EquipmentEffect.AncientBonusDamage, 28f),
                Effect(EquipmentEffect.AncientSwordSpeed, 0.25f), Effect(EquipmentEffect.SetAncientHazardImmunity, 3f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.AncientSwordSeconds, 2f), Effect(EquipmentEffect.AncientBonusDamage, 40f),
                Effect(EquipmentEffect.AncientSwordSpeed, 0.25f), Effect(EquipmentEffect.AncientSplashDamage, 20f),
                Effect(EquipmentEffect.SetAncientHazardImmunity, 5f)),
        };

        public static TierValues[] AncientShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.AncientShieldSeconds, 5f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.AncientShieldSeconds, 4f), Effect(EquipmentEffect.AncientShieldSpeed, 0.15f),
                Effect(EquipmentEffect.AncientShieldSpeedSeconds, 2f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.AncientShieldSeconds, 3f), Effect(EquipmentEffect.AncientShieldHeal, 5f),
                Effect(EquipmentEffect.AncientShieldSpeed, 0.25f), Effect(EquipmentEffect.AncientShieldSpeedSeconds, 3f),
                Effect(EquipmentEffect.SetAncientHazardImmunity, 3f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.AncientShieldSeconds, 3f), Effect(EquipmentEffect.AncientShieldHeal, 10f),
                Effect(EquipmentEffect.AncientShieldSpeed, 0.40f), Effect(EquipmentEffect.AncientShieldSpeedSeconds, 4f),
                Effect(EquipmentEffect.SetAncientHazardImmunity, 3f)),
        };

        // Gümüş: tierdeki oranlar temelin üstüne (listede toplam: kılıç %15/%20/%50, kalkan %10/%15/%20/%25).
        public static TierValues[] SilverSwordTiers() => new[]
        {
            Tier(Mods(Damage(12f))),
            Tier(Mods(Damage(20f)), Effect(EquipmentEffect.FullHealthDamageBonus, 0.05f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.FullHealthDamageBonus, 0.10f),
                Effect(EquipmentEffect.SetFullHealthKillInvulnerable, 1f)),
            Tier(Mods(Damage(40f)), Effect(EquipmentEffect.FullHealthDamageBonus, 0.40f),
                Effect(EquipmentEffect.SetFullHealthKillInvulnerable, 2f)),
        };

        public static TierValues[] SilverShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.FullHealthDamageReduction, 0.05f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.FullHealthDamageReduction, 0.10f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.FullHealthDamageReduction, 0.15f),
                Effect(EquipmentEffect.SetFullHealthKillInvulnerable, 1f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.FullHealthDamageReduction, 0.20f),
                Effect(EquipmentEffect.SetFullHealthKillInvulnerable, 2f)),
        };

        public static TierValues[] VoidShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.BlockPullEvery, 3f), Effect(EquipmentEffect.BlockPullRadius, 2f),
                Effect(EquipmentEffect.BlockPullSeconds, 2f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.BlockPullEvery, 3f), Effect(EquipmentEffect.BlockPullRadius, 3f),
                Effect(EquipmentEffect.BlockPullSeconds, 3f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.BlockPullEvery, 3f), Effect(EquipmentEffect.BlockPullRadius, 3f),
                Effect(EquipmentEffect.BlockPullSeconds, 4f), Effect(EquipmentEffect.SetShieldPerPull, 3f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.BlockPullEvery, 2f), Effect(EquipmentEffect.BlockPullRadius, 3f),
                Effect(EquipmentEffect.BlockPullSeconds, 4f), Effect(EquipmentEffect.SetShieldPerPull, 5f)),
        };

        public static TierValues[] ShadowSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f), Crit(0.05f))),
            Tier(Mods(Damage(22f), Crit(0.10f)), Effect(EquipmentEffect.SetHealPerCrit, 1f)),
            // Turuncu: kritik ×2 (temelin ×1.5'i) -> genel ×2'nin üstüne temel +0.5 ve tier +0.5.
            Tier(Mods(Damage(30f), Crit(0.15f)), Effect(EquipmentEffect.CritDamageBonus, 0.5f),
                Effect(EquipmentEffect.SetHealPerCrit, 2f)),
        };

        // Magma: yanma süresi temel 2 sn; maviden itibaren +1 (3 sn).
        public static TierValues[] MagmaSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f)), Effect(EquipmentEffect.HitBurnDamage, 1f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.HitBurnDamage, 2f), Effect(EquipmentEffect.HitBurnSeconds, 1f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.HitBurnDamage, 4f), Effect(EquipmentEffect.HitBurnSeconds, 1f), Effect(EquipmentEffect.MagmaSprayDamage, 25f),
                Effect(EquipmentEffect.SetBurnMaxHealthDamage, 0.02f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.HitBurnDamage, 6f), Effect(EquipmentEffect.HitBurnSeconds, 1f), Effect(EquipmentEffect.MagmaSprayDamage, 35f),
                Effect(EquipmentEffect.MagmaSprayExtends, 1f), Effect(EquipmentEffect.SetBurnMaxHealthDamage, 0.03f)),
        };

        public static TierValues[] MagmaShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.BlockBurnDamage, 1f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.BlockBurnDamage, 2f), Effect(EquipmentEffect.BlockBurnSeconds, 1f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.BlockBurnDamage, 3f), Effect(EquipmentEffect.BlockBurnSeconds, 1f), Effect(EquipmentEffect.FireAura, 1f),
                Effect(EquipmentEffect.SetBurnMaxHealthDamage, 0.02f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.BlockBurnDamage, 5f), Effect(EquipmentEffect.BlockBurnSeconds, 1f), Effect(EquipmentEffect.FireAura, 1f),
                Effect(EquipmentEffect.SetBurnMaxHealthDamage, 0.03f)),
        };

        public static TierValues[] ShadowShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f))),
            // Bloktan sonraki kritik ihtimali temel %5'e eklenir: %10 / %20 / %40.
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.BlockCritChance, 0.05f), Effect(EquipmentEffect.CritDamageBonus, 0.05f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.BlockCritChance, 0.15f), Effect(EquipmentEffect.CritDamageBonus, 0.15f),
                Effect(EquipmentEffect.SetHealPerCrit, 1f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.BlockCritChance, 0.35f), Effect(EquipmentEffect.CritDamageBonus, 0.25f),
                Effect(EquipmentEffect.SetHealPerCrit, 2f)),
        };

        /// <summary>Bir tierin eklemeleri (yeşil, mavi, mor, turuncu sırasıyla verilir; beyaz boş).</summary>
        public readonly struct TierValues
        {
            public readonly StatModifier[] Modifiers;
            public readonly EquipmentEffectValue[] Effects;

            public TierValues(StatModifier[] modifiers, params EquipmentEffectValue[] effects)
            {
                Modifiers = modifiers ?? new StatModifier[0];
                Effects = effects ?? new EquipmentEffectValue[0];
            }
        }

        private static StatModifier Damage(float value) => StatModifier.Add(PlayerStat.AttackDamage, value);
        private static StatModifier MaxHealth(float value) => StatModifier.Add(PlayerStat.MaxHealth, value);
        /// <summary>Zırh puanı: fiziksel hasara direnç (zırh parçaları).</summary>
        private static StatModifier ArmorPoints(float value) => StatModifier.Add(PlayerStat.Armor, value);
        /// <summary>Hasar tipine direnç (0.2 = %20).</summary>
        private static StatModifier Resist(PlayerStat stat, float value) => StatModifier.Add(stat, value);
        private static StatModifier Crit(float value) => StatModifier.Add(PlayerStat.CritChance, value);
        private static EquipmentEffectValue Effect(EquipmentEffect effect, float value) => new EquipmentEffectValue(effect, value);
        private static TierValues Tier(StatModifier[] modifiers, params EquipmentEffectValue[] effects) =>
            new TierValues(modifiers, effects);
        private static StatModifier[] Mods(params StatModifier[] modifiers) => modifiers;

        // Ekipman_Listesi.txt: tierlerin değerleri temel değerlere eklenir; takım bonusu iki parçada aynıdır.
        public static TierValues[] IronSwordTiers() => new[]
        {
            Tier(Mods(Damage(12f))),
            Tier(Mods(Damage(20f))),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.SetFlatDamageReduction, 6f)),
            Tier(Mods(Damage(40f)), Effect(EquipmentEffect.SetFlatDamageReduction, 10f)),
        };

        public static TierValues[] IronShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(35f))),
            Tier(Mods(MaxHealth(55f))),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.SetFlatDamageReduction, 6f)),
            Tier(Mods(MaxHealth(110f)), Effect(EquipmentEffect.SetFlatDamageReduction, 10f)),
        };

        /// <summary>Altın Kılıç ve Altın Kalkan (ikisi aynı): sandık şansı, bölüm sonu altını, takımda parşömen.</summary>
        public static TierValues[] GoldTiers() => new[]
        {
            Tier(Mods(), Effect(EquipmentEffect.ChestChance, 0.02f)),
            Tier(Mods(), Effect(EquipmentEffect.ChestChance, 0.03f), Effect(EquipmentEffect.RoomGold, 2f)),
            Tier(Mods(), Effect(EquipmentEffect.ChestChance, 0.05f), Effect(EquipmentEffect.RoomGold, 3f),
                Effect(EquipmentEffect.SetScrollsPerRoom, 1f)),
            Tier(Mods(), Effect(EquipmentEffect.ChestChance, 0.10f), Effect(EquipmentEffect.RoomGold, 5f),
                Effect(EquipmentEffect.SetScrollsPerRoom, 2f)),
        };

        /// <summary>
        /// Meteorit Kılıç: kırdığı tuzak maviden itibaren patlar (mavi 2 birim 2 hasar, mor 5 birim 10 hasar, turuncu 20
        /// hasar ve zincirleme); takımda tuzak kırınca 3 sn %20 / %30 fazla hasar.
        /// </summary>
        public static TierValues[] MeteoriteSwordTiers() => new[]
        {
            Tier(Mods(Damage(6f))),
            Tier(Mods(Damage(10f)), Effect(EquipmentEffect.TrapBlastRadius, 2f), Effect(EquipmentEffect.TrapBlastDamage, 15f)),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.TrapBlastRadius, 5f), Effect(EquipmentEffect.TrapBlastDamage, 25f),
                Effect(EquipmentEffect.SetTrapBreakDamageBoost, 0.2f)),
            Tier(Mods(Damage(20f)), Effect(EquipmentEffect.TrapBlastRadius, 5f), Effect(EquipmentEffect.TrapBlastDamage, 40f),
                Effect(EquipmentEffect.TrapBlastChain, 1f), Effect(EquipmentEffect.SetTrapBreakDamageBoost, 0.3f)),
        };

        /// <summary>
        /// Meteorit Kalkan: azami can; maviden itibaren duvarın 1 birim çevresi %40 / %50 / %60 yavaşlar, morda 2, turuncuda 4
        /// birimlik set, turuncuda kılıcın patlamasıyla patlar; takımda duvar dikince 3 sn %20 fazla hasar.
        /// </summary>
        public static TierValues[] MeteoriteShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f))),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.WallSlow, 0.4f), Effect(EquipmentEffect.WallSlowRadius, 1f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.WallSlow, 0.5f), Effect(EquipmentEffect.WallSlowRadius, 1f),
                Effect(EquipmentEffect.WallWidth, 2f), Effect(EquipmentEffect.SetWallDamageBoost, 0.2f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.WallSlow, 0.6f), Effect(EquipmentEffect.WallSlowRadius, 1f),
                Effect(EquipmentEffect.WallWidth, 4f), Effect(EquipmentEffect.WallExplodes, 1f),
                Effect(EquipmentEffect.SetWallDamageBoost, 0.2f)),
        };

        /// <summary>
        /// Buz Kılıcı: vurduğunu 2 sn %20 (maviden itibaren %35) yavaşlatır; mordan itibaren Z buz dalgası (mor 1 sn,
        /// turuncu 3 sn ve yavaş olanları dondurur); takımda yavaşlamış düşmanlardan alınan hasar %5 / %10 azalır.
        /// </summary>
        public static TierValues[] FrostSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.HitSlow, 0.15f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.HitSlow, 0.15f), Effect(EquipmentEffect.IceWaveSeconds, 1f),
                Effect(EquipmentEffect.SetSlowedDamageReduction, 0.05f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.HitSlow, 0.15f), Effect(EquipmentEffect.IceWaveSeconds, 3f),
                Effect(EquipmentEffect.IceWaveFreezes, 1f), Effect(EquipmentEffect.SetSlowedDamageReduction, 0.10f)),
        };

        /// <summary>
        /// Buz Kalkanı: blok buzlanma işler, 3 yük dondurur (1 sn; mavi 2, mor 4, turuncu 8 sn); mor ve turuncuda çözülürken
        /// 50 / 80 hasar; takım bonusu kılıçla aynı.
        /// </summary>
        public static TierValues[] FrostShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f))),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.FreezeSeconds, 1f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.FreezeSeconds, 3f), Effect(EquipmentEffect.ThawDamage, 50f),
                Effect(EquipmentEffect.SetSlowedDamageReduction, 0.05f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.FreezeSeconds, 7f), Effect(EquipmentEffect.ThawDamage, 80f),
                Effect(EquipmentEffect.SetSlowedDamageReduction, 0.10f)),
        };

        public static TierValues[] VineSwordTiers() => new[]
        {
            Tier(Mods(Damage(9f))),
            Tier(Mods(Damage(15f)), Effect(EquipmentEffect.HitRootChance, 0.15f), Effect(EquipmentEffect.HitRootSeconds, 0.4f)),
            Tier(Mods(Damage(22f)), Effect(EquipmentEffect.HitRootChance, 0.20f), Effect(EquipmentEffect.HitRootSeconds, 0.5f),
                Effect(EquipmentEffect.VineLashSeconds, 1f), Effect(EquipmentEffect.SetHealPerRoot, 1f)),
            Tier(Mods(Damage(30f)), Effect(EquipmentEffect.HitRootChance, 0.40f), Effect(EquipmentEffect.HitRootSeconds, 0.8f),
                Effect(EquipmentEffect.VineLashSeconds, 2f), Effect(EquipmentEffect.SetHealPerRoot, 2f)),
        };

        public static TierValues[] VineShieldTiers() => new[]
        {
            Tier(Mods(MaxHealth(25f)), Effect(EquipmentEffect.BlockRootChance, 0.25f), Effect(EquipmentEffect.BlockRootSeconds, 0.5f)),
            Tier(Mods(MaxHealth(40f)), Effect(EquipmentEffect.BlockRootChance, 0.50f), Effect(EquipmentEffect.BlockRootSeconds, 1f)),
            Tier(Mods(MaxHealth(60f)), Effect(EquipmentEffect.BlockRootChance, 0.75f), Effect(EquipmentEffect.BlockRootSeconds, 2f),
                Effect(EquipmentEffect.SetHealPerRoot, 1f)),
            Tier(Mods(MaxHealth(80f)), Effect(EquipmentEffect.BlockRootChance, 0.90f), Effect(EquipmentEffect.BlockRootSeconds, 3f),
                Effect(EquipmentEffect.SetHealPerRoot, 3f)),
        };

        /// <summary>Temel değer eklemelerini yazar; zaten varsa dokunmaz (Inspector'daki dengeleme korunur).</summary>
        public static EquipmentDefinition WithModifiers(EquipmentDefinition item, params StatModifier[] modifiers)
        {
            if (item.modifiers != null && item.modifiers.Count > 0)
                return item;
            item.modifiers = new List<StatModifier>(modifiers);
            return Save(item);
        }

        /// <summary>
        /// Beyazda özelliği olmayan eşyalara temel değer (SHA-248): eşyada o değer yoksa ekler, varsa dokunmaz (Inspector'daki
        /// dengeleme korunur).
        /// </summary>
        public static EquipmentDefinition WithExtraModifiers(EquipmentDefinition item, params StatModifier[] modifiers)
        {
            item.modifiers ??= new List<StatModifier>();
            var changed = false;
            foreach (var modifier in modifiers)
            {
                if (item.modifiers.Exists(m => m.stat == modifier.stat))
                    continue;
                item.modifiers.Add(modifier);
                changed = true;
            }
            return changed ? Save(item) : item;
        }

        /// <summary>Temel etkileri yazar; zaten varsa dokunmaz (Inspector'daki dengeleme korunur).</summary>
        public static EquipmentDefinition WithEffects(EquipmentDefinition item, params EquipmentEffectValue[] effects)
        {
            if (item.effects != null && item.effects.Count > 0)
                return item;
            item.effects = new List<EquipmentEffectValue>(effects);
            return Save(item);
        }

        /// <summary>
        /// Tierlerin eklemelerini yazar (yeşilden turuncuya). Tierleri zaten doluysa dokunmaz (Inspector'daki dengeleme
        /// korunur); force ile üzerine yazar.
        /// </summary>
        /// <param name="white">Beyaz tier'ın değerleri (verilmezse beyaz boş).</param>
        public static EquipmentDefinition WithTiers(EquipmentDefinition item, TierValues[] values, bool force = false,
            TierValues? white = null)
        {
            if (item.tiers == null || item.tiers.Length != EquipmentTiers.Count)
                item.tiers = EquipmentDefinition.NewTiers();
            if (!force && HasTierValues(item))
                return item;
            for (var i = 0; i < item.tiers.Length; i++)
            {
                var tier = item.tiers[i] ??= new EquipmentTierData();
                var source = i == 0 ? white ?? new TierValues(null) : i - 1 >= values.Length ? new TierValues(null) : values[i - 1];
                tier.modifiers = new List<StatModifier>(source.Modifiers);
                tier.effects = new List<EquipmentEffectValue>(source.Effects);
            }
            return Save(item);
        }

        private static bool HasTierValues(EquipmentDefinition item) =>
            item.tiers.Any(t => t != null && ((t.modifiers != null && t.modifiers.Count > 0) || (t.effects != null && t.effects.Count > 0)));

        /// <summary>
        /// Ekipman adaylarından (PixelLab Onizleme/ekipman_adaylari, f_6 ve f_12-f_63; çift kılıç, tek kalkan) eklenen
        /// takımlar: anahtar (id öneki), kılıcın ve kalkanın adı (görünüşüne göre geçici), kılıcın tutma pikseli.
        /// Değerleri, yetenekleri ve tierleri sonra belirlenecek.
        /// </summary>
        public static readonly (string key, string sword, string shield, Vector2 grip)[] Candidates =
        {
            ("shadow", "Gölge Kılıcı", "Gölge Kalkanı", new Vector2(6.0f, 26.0f)), // f_6, f_7
            ("magma", "Magma Kılıcı", "Magma Kalkanı", new Vector2(7.5f, 25.0f)), // f_12, f_13
            ("void", "Hiçlik Kılıcı", "Hiçlik Kalkanı", new Vector2(7.0f, 26.5f)), // f_14, f_15
            ("silver", "Gümüş Kılıç", "Gümüş Kalkan", new Vector2(8.0f, 26.5f)), // f_16, f_17
            ("bronze", "Bronz Kılıç", "Bronz Kalkan", new Vector2(5.0f, 26.5f)), // f_18, f_19
            ("elven", "Elf Kılıcı", "Elf Kalkanı", new Vector2(7.0f, 26.5f)), // f_20, f_21
            ("bone", "Kemik Kılıç", "Kemik Kalkan", new Vector2(6.5f, 26.5f)), // f_22, f_23
            ("storm", "Şimşek Kılıcı", "Şimşek Kalkanı", new Vector2(7.0f, 26.5f)), // f_24, f_25
            ("blood", "Kan Kılıcı", "Kan Kalkanı", new Vector2(9.0f, 27.0f)), // f_26, f_27
            ("rusted", "Paslı Kılıç", "Paslı Kalkan", new Vector2(6.0f, 26.0f)), // f_28, f_29
            ("star", "Yıldız Kılıcı", "Yıldız Kalkanı", new Vector2(5.0f, 26.0f)), // f_30, f_31
            ("brass", "Pirinç Kılıç", "Pirinç Kalkan", new Vector2(5.0f, 26.5f)), // f_32, f_33
            ("holy", "Kutsal Kılıç", "Kutsal Kalkan", new Vector2(9.0f, 26.5f)), // f_34, f_35
            ("sea", "Deniz Kılıcı", "Deniz Kalkanı", new Vector2(7.0f, 27.5f)), // f_36, f_37
            ("ember", "Kor Kılıcı", "Kor Kalkanı", new Vector2(7.0f, 26.5f)), // f_38, f_39
            ("swamp", "Bataklık Kılıcı", "Bataklık Kalkanı", new Vector2(8.0f, 27.0f)), // f_40, f_41
            ("ancient", "Kadim Kılıç", "Kadim Kalkan", new Vector2(7.0f, 26.5f)), // f_42, f_43
            ("crystal", "Kristal Kılıç", "Kristal Kalkan", new Vector2(6.0f, 27.0f)), // f_44, f_45
            ("ghost", "Hayalet Kılıcı", "Hayalet Kalkanı", new Vector2(8.0f, 27.0f)), // f_46, f_47
            ("thorn", "Diken Kılıcı", "Diken Kalkanı", new Vector2(6.5f, 26.5f)), // f_48, f_49
            ("phoenix", "Anka Kılıcı", "Anka Kalkanı", new Vector2(7.0f, 27.0f)), // f_50, f_51
            ("dwarven", "Cüce Kılıcı", "Cüce Kalkanı", new Vector2(8.0f, 27.0f)), // f_52, f_53
            ("cursed", "Lanetli Kılıç", "Lanetli Kalkan", new Vector2(7.0f, 27.0f)), // f_54, f_55
            ("knight", "Şövalye Kılıcı", "Şövalye Kalkanı", new Vector2(6.5f, 27.0f)), // f_56, f_57
            ("amethyst", "Ametist Kılıç", "Ametist Kalkan", new Vector2(8.0f, 26.5f)), // f_58, f_59
            ("ash", "Kül Kılıcı", "Kül Kalkanı", new Vector2(7.0f, 26.5f)), // f_60, f_61
            ("arcane", "Büyü Kılıcı", "Büyü Kalkanı", new Vector2(6.0f, 27.0f)), // f_62, f_63
        };

        private static IEnumerable<EquipmentDefinition> CandidateSets()
        {
            foreach (var (key, sword, shield, grip) in Candidates)
            {
                yield return Weapon(key + "_sword", sword, grip);
                yield return Shield(key + "_shield", shield);
            }
        }

        public static EquipmentDefinition Weapon(string id, string displayName, Vector2 gripPixel, params StatModifier[] defaults)
        {
            var item = GetOrCreate(id, displayName, EquipmentSlot.Weapon, defaults);
            item.weaponSprite = SandboxSceneBuilder.LoadSprite($"{WeaponArtFolder}{id}.png");
            item.gripPixel = gripPixel;
            return Save(item);
        }

        public static EquipmentDefinition Shield(string id, string displayName, params StatModifier[] defaults)
        {
            var item = GetOrCreate(id, displayName, EquipmentSlot.Shield, defaults);
            item.shieldViews = new Sprite[ShieldViewNames.Length];
            for (var i = 0; i < ShieldViewNames.Length; i++)
                item.shieldViews[i] = SandboxSceneBuilder.LoadSprite($"{ShieldArtFolder}{id}_{ShieldViewNames[i]}.png");
            return Save(item);
        }

        /// <summary>
        /// Zırhlar: karakterde görünmezler (WarriorArmor), kılıç ve kalkan gibi düşerler. Değerler yer tutucu; giysi
        /// güncellemesinde belirlenecek.
        /// </summary>
        public static EquipmentDefinition[] Armors() => new[]
        {
            Armor("gambeson", "Gambeson", ArmorPoints(10f)),
            Armor("leather_cuirass", "Deri Zırh", ArmorPoints(20f)),
            Armor("chainmail", "Zincir Zırh", ArmorPoints(30f)),
            Armor("studded_leather", "Çivili Deri Zırh", ArmorPoints(25f)),
            Armor("ring_mail", "Halkalı Zırh", ArmorPoints(30f)),
            Armor("scale_mail", "Pul Zırh", ArmorPoints(35f)),
            Armor("brigandine", "Brigandin", ArmorPoints(40f)),
            Armor("breastplate", "Göğüslük", ArmorPoints(45f)),
            Armor("plate_armor", "Levha Zırh", ArmorPoints(50f)),
            Armor("knight_armor", "Şövalye Zırhı", ArmorPoints(55f)),
            Armor("shadow_armor", "Gölge Zırhı", ArmorPoints(55f)),
            Armor("dragonscale_armor", "Ejder Pulu Zırh", ArmorPoints(60f)),
            Armor("crystal_armor", "Kristal Zırh", ArmorPoints(60f)),
        };

        public static EquipmentDefinition Armor(string id, string displayName, params StatModifier[] defaults)
        {
            var item = GetOrCreate(id, displayName, EquipmentSlot.Armor, defaults);
            item.armorIcon = SandboxSceneBuilder.LoadSprite($"{ArmorArtFolder}{id}_icon.png");
            return WithTiers(WithModifiers(Save(item), defaults), ArmorTiers());
        }

        /// <summary>
        /// Savaşçının sabit zırhı (Tools/character_pipeline/armor_frames.py ile PixelLab transfer_outfit çıktısından):
        /// Resources/WarriorArmor, CharacterLook yükler.
        /// </summary>
        public static ClassArmor WarriorArmor() => BuildClassArmor(ClassArmor.WarriorResource, WarriorArmorFolder);

        /// <summary>Büyücünün cübbesi (Tools/character_pipeline/mage_robe.py): Resources/MageRobe.</summary>
        public static ClassArmor MageRobe() => BuildClassArmor(ClassArmor.MageResource, MageRobeFolder);

        public const string MageRobeFolder = "Assets/_Project/Art/Characters/MageRobe";

        private static ClassArmor BuildClassArmor(string resource, string folder)
        {
            var path = "Assets/_Project/Resources/" + resource + ".asset";
            var armor = AssetDatabase.LoadAssetAtPath<ClassArmor>(path);
            if (armor == null)
            {
                armor = ScriptableObject.CreateInstance<ClassArmor>();
                AssetDatabase.CreateAsset(armor, path);
            }
            // Katman oyunda gövde karesine yapıştırılır: doku okunabilir olmalı.
            HairAnchorsBuilder.EnsureReadable(folder + "/");
            armor.layers = AssetDatabase.FindAssets("t:Sprite", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .Where(s => s != null)
                .ToArray();
            EditorUtility.SetDirty(armor);
            AssetDatabase.SaveAssetIfDirty(armor);
            return armor;
        }

        /// <summary>Ayakkabı ve eldivenlerin resimleri: Art/UI/Inventory/Wear/{id}.png.</summary>
        public const string WarriorArmorFolder = "Assets/_Project/Art/Characters/WarriorArmor";
        public const string WearArtFolder = "Assets/_Project/Art/UI/Inventory/Wear/";

        /// <summary>
        /// Ayakkabı (hareket hızı) ve eldivenler (saldırı hızı): karakterde görünmezler, kılıç ve kalkan gibi düşerler.
        /// Değerler yer tutucu; giysi güncellemesinde belirlenecek.
        /// </summary>
        public static EquipmentDefinition[] Wears() => new[]
        {
            Wear("linen_shoes", "Keten Ayakkabı", EquipmentSlot.Boots, MoveSpeed(0.03f)),
            Wear("leather_boots", "Deri Çizme", EquipmentSlot.Boots, MoveSpeed(0.05f)),
            Wear("chain_boots", "Zincir Çizme", EquipmentSlot.Boots, MoveSpeed(0.06f)),
            Wear("linen_gloves", "Keten Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.03f)),
            Wear("leather_gloves", "Deri Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.05f)),
            Wear("chain_gloves", "Zincir Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.06f)),
            // Zırhlarla aynı sayıda: 10 yeni ayakkabı ve eldiven (PixelLab simgeleri; değerler yer tutucu).
            Wear("studded_boots", "Çivili Çizme", EquipmentSlot.Boots, MoveSpeed(0.06f)),
            Wear("ring_mail_boots", "Halkalı Çizme", EquipmentSlot.Boots, MoveSpeed(0.07f)),
            Wear("scale_boots", "Pul Çizme", EquipmentSlot.Boots, MoveSpeed(0.08f)),
            Wear("brigandine_boots", "Brigandin Çizme", EquipmentSlot.Boots, MoveSpeed(0.09f)),
            Wear("iron_boots", "Demir Çizme", EquipmentSlot.Boots, MoveSpeed(0.10f)),
            Wear("plate_boots", "Levha Çizme", EquipmentSlot.Boots, MoveSpeed(0.11f)),
            Wear("knight_boots", "Şövalye Çizmesi", EquipmentSlot.Boots, MoveSpeed(0.12f)),
            Wear("shadow_boots", "Gölge Çizmesi", EquipmentSlot.Boots, MoveSpeed(0.12f)),
            Wear("dragonscale_boots", "Ejder Pulu Çizme", EquipmentSlot.Boots, MoveSpeed(0.13f)),
            Wear("crystal_boots", "Kristal Çizme", EquipmentSlot.Boots, MoveSpeed(0.13f)),
            Wear("studded_gloves", "Çivili Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.06f)),
            Wear("ring_mail_gloves", "Halkalı Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.07f)),
            Wear("scale_gauntlets", "Pul Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.08f)),
            Wear("brigandine_gloves", "Brigandin Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.09f)),
            Wear("iron_gauntlets", "Demir Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.10f)),
            Wear("plate_gauntlets", "Levha Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.11f)),
            Wear("knight_gauntlets", "Şövalye Eldiveni", EquipmentSlot.Gloves, AttackSpeed(0.12f)),
            Wear("shadow_gloves", "Gölge Eldiveni", EquipmentSlot.Gloves, AttackSpeed(0.12f)),
            Wear("dragonscale_gauntlets", "Ejder Pulu Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.13f)),
            Wear("crystal_gauntlets", "Kristal Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.13f)),
        };

        private static EquipmentDefinition Wear(string id, string displayName, EquipmentSlot slot, params StatModifier[] defaults)
        {
            var item = GetOrCreate(id, displayName, slot, defaults);
            item.armorIcon = SandboxSceneBuilder.LoadSprite($"{WearArtFolder}{id}.png");
            return WithTiers(Save(item), slot == EquipmentSlot.Boots ? BootsTiers() : GlovesTiers());
        }

        /// <summary>Düşmanlardan düşen bütün parçalar: kılıç ve kalkan takımları, zırhlar, ayakkabı ve eldivenler.</summary>
        public static EquipmentDefinition[] Drops() => LootSets().Concat(Armors()).Concat(Wears()).Select(WithWearDesign)
            .Concat(MageGear()).ToArray();

        // ---- Büyücü: Asa ve Odak (SHA-38) ----

        public const string FocusArtFolder = "Assets/_Project/Art/Characters/Foci/";

        /// <summary>Büyücünün başlangıç odağı (kalkan yuvası): değer vermez, düşmez, atılamaz.</summary>
        public static EquipmentDefinition StartingFocus() => WithoutTierGlow(Focus(EquipmentDefinition.StarterFocusId, "Çırak Odağı"));

        /// <summary>
        /// Asalar ve odaklar: dört temel element için birer takım (Magma, Deniz, Fırtına, Kristal). Asa elementini %20
        /// güçlendirir ve her atıştan sonra çubuğa bedava koyar; tierler gücü (%25/%30/%35/%45) ve büyü hasarını büyütür.
        /// Odaklar kendi etkisini ve azami canı büyütür. Aynı takımdan asa + odak: her 4. atış takımın türetilmiş elementi.
        /// Değerler ilk kurulumda yazılır; sonra Unity'deki ayarlar korunur.
        /// </summary>
        public static EquipmentDefinition[] MageGear() => new[]
        {
            Staff("magma_staff", "Magma Asa", new Vector2(5.5f, 34f), EquipmentEffect.StaffFire),
            Staff("sea_staff", "Deniz Asa", new Vector2(6f, 32f), EquipmentEffect.StaffWater),
            Staff("storm_staff", "Fırtına Asa", new Vector2(3.5f, 33f), EquipmentEffect.StaffLightning),
            Staff("crystal_staff", "Kristal Asa", new Vector2(5.5f, 33f), EquipmentEffect.StaffEarth),
            MageFocus("magma_focus", "Magma Kitabı", EquipmentEffect.FocusBurnDuration, 0.5f, 0.1f, 0.2f, 0.3f, 0.5f),
            MageFocus("sea_focus", "Deniz Küresi", EquipmentEffect.FocusRecipeHaste, 1f, 0f, 0f, 0f, 0f),
            MageFocus("storm_focus", "Fırtına Tılsımı", EquipmentEffect.FocusChainJumps, 1f, 0f, 0f, 0f, 1f),
            MageFocus("crystal_focus", "Kristal Odak", EquipmentEffect.FocusHeavyPierce, 2f, 0f, 0f, 1f, 2f),
        }.Concat(NewMageSets()).Concat(MageWears()).ToArray();

        // ---- Yeni asa ve odak takımları (SHA-113): kendine özgü mekanikler (MageCasting.Staffs). ----

        /// <summary>
        /// Buz, Kan, Kemik, Hiçlik ve Kadim: asa hasar tierleriyle (1/2/4/6), odak can tierleriyle (5/10/20/30) güçlenir;
        /// takım bonusu iki parçada aynı, mordan itibaren büyür. Tier tasarımı her kurulumda yazılır.
        /// </summary>
        public static EquipmentDefinition[] NewMageSets() => new[]
        {
            DesignedStaff("frost_staff", "Buz Asası", new Vector2(7f, 34f), EquipmentEffect.StaffFrostFreeze, 1f,
                new[] { 0.25f, 0.5f, 0.75f, 1f }, EquipmentEffect.SetFrozenWard, 4f, 2f, 4f),
            DesignedFocus("frost_focus", "Buz Kalbi", EquipmentEffect.FocusThawDamage, 8f,
                new[] { 4f, 8f, 14f, 22f }, EquipmentEffect.SetFrozenWard, 4f, 2f, 4f),
            DesignedStaff("blood_staff", "Kan Asası", new Vector2(6.5f, 34f), EquipmentEffect.StaffLifesteal, 0.03f,
                new[] { 0.01f, 0.02f, 0.03f, 0.05f }, EquipmentEffect.SetKillHeal, 2f, 1f, 2f),
            DesignedFocus("blood_focus", "Kan Kadehi", EquipmentEffect.FocusLowHealthPower, 0.15f,
                new[] { 0.05f, 0.1f, 0.15f, 0.25f }, EquipmentEffect.SetKillHeal, 2f, 1f, 2f),
            DesignedStaff("bone_staff", "Kemik Asa", new Vector2(12f, 34f), EquipmentEffect.StaffSoulChance, 0.25f,
                new[] { 0.05f, 0.1f, 0.15f, 0.25f }, EquipmentEffect.SetSoulHeal, 2f, 1f, 2f),
            DesignedFocus("bone_focus", "Kafatası", EquipmentEffect.FocusSoulDamage, 4f,
                new[] { 2f, 4f, 6f, 10f }, EquipmentEffect.SetSoulHeal, 2f, 1f, 2f),
            DesignedStaff("void_staff", "Hiçlik Asası", new Vector2(9f, 32f), EquipmentEffect.StaffVortexEvery, 5f,
                new[] { 0f, -1f, -1f, -2f }, EquipmentEffect.SetVortexBurst, 10f, 5f, 10f),
            DesignedFocus("void_focus", "Hiçlik Küresi", EquipmentEffect.FocusVortexDamage, 3f,
                new[] { 2f, 4f, 6f, 9f }, EquipmentEffect.SetVortexBurst, 10f, 5f, 10f),
            DesignedStaff("ancient_staff", "Kadim Asa", new Vector2(7f, 34f), EquipmentEffect.StaffFullBarDamage, 0.10f,
                new[] { 0.05f, 0.1f, 0.15f, 0.2f }, EquipmentEffect.SetFullBarHaste, 0.25f, 0.05f, 0.15f,
                Effect(EquipmentEffect.StaffBarSlots, 1f)),
            DesignedFocus("ancient_focus", "Kadim Tomar", EquipmentEffect.FocusTripleDamage, 0.10f,
                new[] { 0.05f, 0.1f, 0.15f, 0.25f }, EquipmentEffect.SetFullBarHaste, 0.25f, 0.05f, 0.15f,
                Effect(EquipmentEffect.FocusTripleDerive, 1f)),
        };

        /// <summary>
        /// Tasarımlı asa: temel etki (+ ekstra temel etkiler) ve takım bonusu; tierler hasar, etki eklemesi ve mordan takım
        /// bonusu eklemesi (purpleSet, orangeSet).
        /// </summary>
        private static EquipmentDefinition DesignedStaff(string id, string displayName, Vector2 grip, EquipmentEffect effect,
            float baseValue, float[] tierAdds, EquipmentEffect set, float setValue, float purpleSet, float orangeSet,
            params EquipmentEffectValue[] extras)
        {
            var item = Weapon(id, displayName, grip);
            item.classId = Core.PlayerClasses.Mage;
            item.damageType = Gameplay.Combat.DamageType.Physical;
            item.effects = new List<EquipmentEffectValue> { Effect(effect, baseValue), Effect(set, setValue) };
            item.effects.AddRange(extras);
            var damage = new[] { 1f, 2f, 4f, 6f };
            var tiers = new TierValues[4];
            for (var i = 0; i < 4; i++)
                tiers[i] = DesignedTier(Mods(Damage(damage[i])), effect, tierAdds[i], set, i, purpleSet, orangeSet,
                    id == "ancient_staff" && i == 3 ? Effect(EquipmentEffect.StaffBarSlots, 1f) : (EquipmentEffectValue?)null);
            return Save(WithTiers(item, tiers, force: true));
        }

        private static EquipmentDefinition DesignedFocus(string id, string displayName, EquipmentEffect effect, float baseValue,
            float[] tierAdds, EquipmentEffect set, float setValue, float purpleSet, float orangeSet,
            params EquipmentEffectValue[] extras)
        {
            var item = Focus(id, displayName);
            item.effects = new List<EquipmentEffectValue> { Effect(effect, baseValue), Effect(set, setValue) };
            item.effects.AddRange(extras);
            var health = new[] { 5f, 10f, 20f, 30f };
            var tiers = new TierValues[4];
            for (var i = 0; i < 4; i++)
                tiers[i] = DesignedTier(Mods(MaxHealth(health[i])), effect, tierAdds[i], set, i, purpleSet, orangeSet, null);
            return Save(WithTiers(item, tiers, force: true));
        }

        private static TierValues DesignedTier(StatModifier[] mods, EquipmentEffect effect, float add, EquipmentEffect set,
            int index, float purpleSet, float orangeSet, EquipmentEffectValue? extra)
        {
            var effects = new List<EquipmentEffectValue>();
            if (!Mathf.Approximately(add, 0f))
                effects.Add(Effect(effect, add));
            var setAdd = index == 2 ? purpleSet : index == 3 ? orangeSet : 0f;
            if (setAdd > 0f)
                effects.Add(Effect(set, setAdd));
            if (extra.HasValue)
                effects.Add(extra.Value);
            return Tier(mods, effects.ToArray());
        }

        // ---- Büyücü giysileri (SHA-112): cübbe (zırh yuvası), ayakkabı, eldiven; yalnız büyücüye düşer. ----

        /// <summary>
        /// Dört takım, zindanda ilerledikçe güçlenen temel değerlerle: Çırak, Ay Dokuma, Yıldız Dokuma, Hiçlik İpeği.
        /// Resimleri Art/UI/Inventory/Wear/{id}.png. Tier tasarımı (MageWearDesign) her kurulumda yazılır.
        /// </summary>
        public static EquipmentDefinition[] MageWears() => new[]
        {
            MageWear("novice_robe", "Çırak Cübbesi", EquipmentSlot.Armor, ArmorPoints(10f)),
            MageWear("novice_sandals", "Çırak Çarığı", EquipmentSlot.Boots, MoveSpeed(0.03f)),
            MageWear("novice_gloves", "Çırak Eldiveni", EquipmentSlot.Gloves, AttackSpeed(0.03f)),
            MageWear("moonweave_robe", "Ay Dokuma Cübbe", EquipmentSlot.Armor, ArmorPoints(18f)),
            MageWear("moonweave_slippers", "Ay Dokuma Pabuç", EquipmentSlot.Boots, MoveSpeed(0.05f)),
            MageWear("moonweave_gloves", "Ay Dokuma Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.05f)),
            MageWear("starweave_robe", "Yıldız Dokuma Cübbe", EquipmentSlot.Armor, ArmorPoints(25f)),
            MageWear("starweave_boots", "Yıldız Dokuma Çizme", EquipmentSlot.Boots, MoveSpeed(0.07f)),
            MageWear("starweave_gloves", "Yıldız Dokuma Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.07f)),
            MageWear("voidsilk_robe", "Hiçlik İpeği Cübbe", EquipmentSlot.Armor, ArmorPoints(32f)),
            MageWear("voidsilk_boots", "Hiçlik İpeği Çizme", EquipmentSlot.Boots, MoveSpeed(0.09f)),
            MageWear("voidsilk_gloves", "Hiçlik İpeği Eldiven", EquipmentSlot.Gloves, AttackSpeed(0.09f)),
        };

        private static EquipmentDefinition MageWear(string id, string displayName, EquipmentSlot slot, params StatModifier[] defaults)
        {
            var item = GetOrCreate(id, displayName, slot, defaults);
            item.armorIcon = SandboxSceneBuilder.LoadSprite($"{WearArtFolder}{id}.png");
            item.classId = Core.PlayerClasses.Mage;
            return Save(WithTiers(item, MageWearDesign(id), force: true));
        }

        /// <summary>Büyücü giysilerinin tierleri (yeşil, mavi, mor, turuncu; Ekipman_Listesi.txt "BÜYÜCÜ GİYSİLERİ").</summary>
        public static TierValues[] MageWearDesign(string id)
        {
            switch (id)
            {
                // Çırak: Sakin Zihin, Işık Adımı, Akış.
                case "novice_robe": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.MindSeconds, 5f), E(EquipmentEffect.MindDamage, 0.15f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.MindSeconds, 4f), E(EquipmentEffect.MindDamage, 0.20f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.MindSeconds, 4f), E(EquipmentEffect.MindDamage, 0.25f),
                        E(EquipmentEffect.MindWard, 5f), E(EquipmentEffect.WearSetMindBlink, 1f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.MindSeconds, 3f), E(EquipmentEffect.MindDamage, 0.35f),
                        E(EquipmentEffect.MindWard, 10f), E(EquipmentEffect.WearSetMindBlink, 1f),
                        E(EquipmentEffect.WearSetMindCastSpeed, 0.10f)),
                };
                case "novice_sandals": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f), DodgeCooldown(0.05f))),
                    Tier(Mods(MoveSpeed(0.02f), DodgeCooldown(0.08f)), E(EquipmentEffect.BlinkSpeedBoost, 0.10f)),
                    Tier(Mods(MoveSpeed(0.03f), DodgeCooldown(0.10f)), E(EquipmentEffect.BlinkSpeedBoost, 0.15f),
                        E(EquipmentEffect.WearSetBlinkFlow, 1f)),
                    Tier(Mods(MoveSpeed(0.04f), DodgeCooldown(0.15f)), E(EquipmentEffect.BlinkSpeedBoost, 0.20f),
                        E(EquipmentEffect.WearSetBlinkFlow, 2f)),
                };
                case "novice_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.FlowCastSpeed, 0.02f), E(EquipmentEffect.FlowMax, 3f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.FlowCastSpeed, 0.02f), E(EquipmentEffect.FlowMax, 4f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.FlowCastSpeed, 0.03f), E(EquipmentEffect.FlowMax, 4f),
                        E(EquipmentEffect.FlowFullDamage, 0.10f), E(EquipmentEffect.WearSetFlowMindEarly, 1f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.FlowCastSpeed, 0.03f), E(EquipmentEffect.FlowMax, 5f),
                        E(EquipmentEffect.FlowFullDamage, 0.15f), E(EquipmentEffect.WearSetFlowMindEarly, 2f)),
                };
                // Ay Dokuma: Ay Kalkanı, Gelgit Adımı, Ay Işığı.
                case "moonweave_robe": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.WardPerCast, 2f), E(EquipmentEffect.WardMax, 8f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.WardPerCast, 3f), E(EquipmentEffect.WardMax, 12f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.WardPerCast, 3f), E(EquipmentEffect.WardMax, 16f),
                        E(EquipmentEffect.WardSteady, 1f), E(EquipmentEffect.WearSetWardDerive, 2f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.WardPerCast, 4f), E(EquipmentEffect.WardMax, 20f),
                        E(EquipmentEffect.WardSteady, 1f), E(EquipmentEffect.WearSetWardDerive, 3f)),
                };
                case "moonweave_slippers": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.BlinkWard, 3f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.BlinkWard, 5f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.BlinkWard, 6f), E(EquipmentEffect.BlinkPush, 1.5f),
                        E(EquipmentEffect.WearSetWardBlinkCooldown, 0.15f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.BlinkWard, 8f), E(EquipmentEffect.BlinkPush, 2f),
                        E(EquipmentEffect.WearSetWardBlinkCooldown, 0.25f)),
                };
                case "moonweave_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.WardDamage, 0.08f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.WardDamage, 0.12f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.WardDamage, 0.15f), E(EquipmentEffect.WearSetWardDuration, 3f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.WardDamage, 0.20f), E(EquipmentEffect.WardCritChance, 0.05f),
                        E(EquipmentEffect.WearSetWardDuration, 4f)),
                };
                // Yıldız Dokuma: Yıldız Yükü, Kayan Yıldız, Takımyıldız.
                case "starweave_robe": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.StarChargeDamage, 0.03f), E(EquipmentEffect.StarChargeMax, 3f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.StarChargeDamage, 0.04f), E(EquipmentEffect.StarChargeMax, 4f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.StarChargeDamage, 0.05f), E(EquipmentEffect.StarChargeMax, 5f),
                        E(EquipmentEffect.WearSetStarBlinkReset, 1f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.StarChargeDamage, 0.06f), E(EquipmentEffect.StarChargeMax, 6f),
                        E(EquipmentEffect.WearSetStarBlinkReset, 1f)),
                };
                case "starweave_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.StarfallDamage, 6f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.StarfallDamage, 10f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.StarfallDamage, 14f), E(EquipmentEffect.StarfallPerCharge, 3f),
                        E(EquipmentEffect.WearSetStarfallCharge, 1f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.StarfallDamage, 20f), E(EquipmentEffect.StarfallPerCharge, 5f),
                        E(EquipmentEffect.WearSetStarfallCharge, 1f)),
                };
                case "starweave_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.StarChargeCrit, 0.01f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.StarChargeCrit, 0.02f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.StarChargeCrit, 0.02f), E(EquipmentEffect.WearSetCritStar, 1f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.StarChargeCrit, 0.03f), E(EquipmentEffect.StarFullCrit, 1f),
                        E(EquipmentEffect.WearSetCritStar, 1f)),
                };
                // Hiçlik İpeği: Faz Kayması, Hiçlik Adımı, Pusu.
                case "voidsilk_robe": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.PhaseSeconds, 1.5f), E(EquipmentEffect.PhaseReduction, 0.20f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.PhaseSeconds, 2f), E(EquipmentEffect.PhaseReduction, 0.25f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.PhaseSeconds, 2f), E(EquipmentEffect.PhaseReduction, 0.30f),
                        E(EquipmentEffect.WearSetPhaseSpeed, 0.15f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.PhaseSeconds, 2.5f), E(EquipmentEffect.PhaseReduction, 0.40f),
                        E(EquipmentEffect.WearSetPhaseSpeed, 0.20f)),
                };
                case "voidsilk_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.KillBlinkRefund, 0.3f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.KillBlinkRefund, 0.5f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.KillBlinkRefund, 0.7f), E(EquipmentEffect.WearSetKillPhase, 1f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.KillBlinkRefund, 1f), E(EquipmentEffect.WearSetKillPhase, 1.5f)),
                };
                case "voidsilk_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.BlinkAmbushDamage, 0.20f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.BlinkAmbushDamage, 0.30f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.BlinkAmbushDamage, 0.40f), E(EquipmentEffect.WearSetAmbushCrit, 1f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.BlinkAmbushDamage, 0.60f), E(EquipmentEffect.WearSetAmbushCrit, 1f)),
                };
                default: return new TierValues[0];
            }
        }

        /// <summary>Asa ve odak takım bonusu: her bu kadarıncı atış.</summary>
        public const float StaffSetEvery = 4f;

        private static EquipmentDefinition Staff(string id, string displayName, Vector2 grip, EquipmentEffect effect)
        {
            var item = Weapon(id, displayName, grip);
            item.classId = Core.PlayerClasses.Mage;
            item.damageType = Gameplay.Combat.DamageType.Physical;
            WithEffects(item, Effect(effect, 0.2f), Effect(EquipmentEffect.SetStaffDerivedEvery, StaffSetEvery));
            return WithTiers(item, new[]
            {
                Tier(Mods(Damage(1f)), Effect(effect, 0.05f)),
                Tier(Mods(Damage(2f)), Effect(effect, 0.1f)),
                Tier(Mods(Damage(4f)), Effect(effect, 0.15f)),
                Tier(Mods(Damage(6f)), Effect(effect, 0.25f)),
            });
        }

        private static EquipmentDefinition MageFocus(string id, string displayName, EquipmentEffect effect, float baseValue,
            float green, float blue, float purple, float orange)
        {
            var item = Focus(id, displayName);
            item.classId = Core.PlayerClasses.Mage;
            WithEffects(item, Effect(effect, baseValue), Effect(EquipmentEffect.SetStaffDerivedEvery, StaffSetEvery));
            TierValues T(float health, float extra) => extra > 0f ? Tier(Mods(MaxHealth(health)), Effect(effect, extra)) : Tier(Mods(MaxHealth(health)));
            return WithTiers(item, new[] { T(5f, green), T(10f, blue), T(20f, purple), T(30f, orange) });
        }

        /// <summary>Odak: kalkan yuvasında; karakterde görünmez, beş görünüşü de aynı resim (yerde ve menüde).</summary>
        public static EquipmentDefinition Focus(string id, string displayName, params StatModifier[] defaults)
        {
            var item = GetOrCreate(id, displayName, EquipmentSlot.Shield, defaults);
            var sprite = SandboxSceneBuilder.LoadSprite($"{FocusArtFolder}{id}.png");
            item.shieldViews = new Sprite[EquipmentDefinition.ShieldViewCount];
            for (var i = 0; i < item.shieldViews.Length; i++)
                item.shieldViews[i] = sprite;
            item.classId = Core.PlayerClasses.Mage;
            return Save(item);
        }

        private static StatModifier DodgeCooldown(float shorter) => StatModifier.Multiply(PlayerStat.DodgeCooldown, 1f - shorter);
        private static EquipmentEffectValue E(EquipmentEffect effect, float value) => Effect(effect, value);

        /// <summary>
        /// Giysilerin tasarlanmış tierleri (Ekipman_Listesi.txt; yeşil, mavi, mor, turuncu): temel değer eklemeleri ve
        /// özellikleri. Tasarımı yapılan giysiler burada; tasarım kaynağı bu olduğu için tierleri her kurulumda yazar.
        /// </summary>
        public static TierValues[] WearDesign(string id)
        {
            switch (id)
            {
                case "gambeson": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.PaddingSeconds, 6f), E(EquipmentEffect.PaddingBlock, 3f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.PaddingSeconds, 5f), E(EquipmentEffect.PaddingBlock, 5f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.PaddingSeconds, 4f), E(EquipmentEffect.PaddingBlock, 6f),
                        E(EquipmentEffect.PaddingSpeedBoost, 0.10f), E(EquipmentEffect.WearSetPaddingFullSpeed, 0.05f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.PaddingSeconds, 3f), E(EquipmentEffect.PaddingBlock, 8f),
                        E(EquipmentEffect.PaddingSpeedBoost, 0.15f), E(EquipmentEffect.PaddingDodgeRefund, 1f),
                        E(EquipmentEffect.WearSetPaddingPush, 2f)),
                };
                case "linen_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.StreakAttackSpeed, 0.02f), E(EquipmentEffect.StreakMax, 3f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.StreakAttackSpeed, 0.02f), E(EquipmentEffect.StreakMax, 4f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.StreakAttackSpeed, 0.02f), E(EquipmentEffect.StreakMax, 5f),
                        E(EquipmentEffect.StreakDodgeCooldown, 0.15f), E(EquipmentEffect.WearSetStreakPaddingEarly, 1f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.StreakAttackSpeed, 0.03f), E(EquipmentEffect.StreakMax, 5f),
                        E(EquipmentEffect.StreakDodgeCooldown, 0.15f), E(EquipmentEffect.StreakDoubleHit, 0.10f),
                        E(EquipmentEffect.WearSetStreakPaddingEarly, 99f)),
                };
                case "linen_shoes": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f), DodgeCooldown(0.05f))),
                    Tier(Mods(MoveSpeed(0.02f), DodgeCooldown(0.08f)), E(EquipmentEffect.DodgeSpeedBoost, 0.10f),
                        E(EquipmentEffect.DodgeSpeedSeconds, 1f)),
                    Tier(Mods(MoveSpeed(0.03f), DodgeCooldown(0.10f)), E(EquipmentEffect.DodgeSpeedBoost, 0.15f),
                        E(EquipmentEffect.DodgeSpeedSeconds, 1f), E(EquipmentEffect.WearSetEvadeFillsPadding, 1f)),
                    Tier(Mods(MoveSpeed(0.04f), DodgeCooldown(0.15f)), E(EquipmentEffect.DodgeSpeedBoost, 0.20f),
                        E(EquipmentEffect.DodgeSpeedSeconds, 1.5f), E(EquipmentEffect.DodgeDistance, 0.15f),
                        E(EquipmentEffect.WearSetEvadeFillsPadding, 1f), E(EquipmentEffect.WearSetEvadeAttackSpeed, 0.10f)),
                };
                case "leather_cuirass": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.HuntKillHeal, 1f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.HuntKillHeal, 2f), E(EquipmentEffect.HuntClearHeal, 5f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.HuntKillHeal, 2f), E(EquipmentEffect.HuntClearHeal, 5f),
                        E(EquipmentEffect.HuntAttackSpeed, 0.06f), E(EquipmentEffect.HuntMaxStacks, 3f), E(EquipmentEffect.HuntSeconds, 3f),
                        E(EquipmentEffect.WearSetHuntMoveSpeed, 0.03f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.HuntKillHeal, 3f), E(EquipmentEffect.HuntClearHeal, 5f),
                        E(EquipmentEffect.HuntAttackSpeed, 0.08f), E(EquipmentEffect.HuntMaxStacks, 3f), E(EquipmentEffect.HuntSeconds, 3f),
                        E(EquipmentEffect.HuntEmpowered, 1.5f), E(EquipmentEffect.WearSetHuntClearHeal, 10f)),
                };
                case "leather_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f), Crit(0.02f))),
                    Tier(Mods(AttackSpeed(0.02f), Crit(0.03f)), E(EquipmentEffect.CritStun, 0.3f)),
                    Tier(Mods(AttackSpeed(0.03f), Crit(0.04f)), E(EquipmentEffect.CritStun, 0.3f),
                        E(EquipmentEffect.CritKillGoldChance, 0.25f), E(EquipmentEffect.CritKillGold, 1f),
                        E(EquipmentEffect.WearSetHuntCritChance, 0.02f)),
                    Tier(Mods(AttackSpeed(0.04f), Crit(0.05f)), E(EquipmentEffect.CritStun, 0.5f),
                        E(EquipmentEffect.CritKillGoldChance, 0.40f), E(EquipmentEffect.CritKillGold, 2f),
                        E(EquipmentEffect.WearSetHuntCritChance, 0.03f)),
                };
                case "leather_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.KillSpeedBoost, 0.08f), E(EquipmentEffect.KillSpeedSeconds, 2f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.KillSpeedBoost, 0.10f), E(EquipmentEffect.KillSpeedSeconds, 2f),
                        E(EquipmentEffect.TrapDamageReduction, 0.20f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.KillSpeedBoost, 0.12f), E(EquipmentEffect.KillSpeedSeconds, 3f),
                        E(EquipmentEffect.TrapDamageReduction, 0.25f), E(EquipmentEffect.WearSetHuntSeconds, 1f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.KillSpeedBoost, 0.15f), E(EquipmentEffect.KillSpeedSeconds, 3f),
                        E(EquipmentEffect.TrapDamageReduction, 0.30f), E(EquipmentEffect.ClearSpeedBoost, 0.30f),
                        E(EquipmentEffect.WearSetHuntSeconds, 2f)),
                };
                case "chainmail": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.ChainBlockGrit, 1f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.ChainBlockGrit, 2f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.ChainBlockGrit, 2f), E(EquipmentEffect.ChainPerfectStun, 0.5f),
                        E(EquipmentEffect.WearSetGritGuard, 0.05f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.ChainBlockGrit, 3f), E(EquipmentEffect.ChainPerfectStun, 1f),
                        E(EquipmentEffect.ChainPerfectReflect, 10f), E(EquipmentEffect.WearSetGritGuard, 0.10f)),
                };
                case "chain_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.CounterDamage, 0.10f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.CounterDamage, 0.15f), E(EquipmentEffect.CounterPerfectDamage, 0.30f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.CounterDamage, 0.15f), E(EquipmentEffect.CounterPerfectDamage, 0.35f),
                        E(EquipmentEffect.CounterGrit, 3f), E(EquipmentEffect.WearSetCounterStun, 0.3f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.CounterDamage, 0.20f), E(EquipmentEffect.CounterPerfectDamage, 0.50f),
                        E(EquipmentEffect.CounterGrit, 3f), E(EquipmentEffect.CounterBashCooldown, 1f),
                        E(EquipmentEffect.WearSetCounterStun, 0.5f), E(EquipmentEffect.WearSetCounterGrit, 5f)),
                };
                case "chain_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.BlockSlowReduction, 0.15f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.BlockSlowReduction, 0.25f), E(EquipmentEffect.BlockKnockbackReduction, 0.25f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.BlockSlowReduction, 0.35f), E(EquipmentEffect.BlockKnockbackReduction, 0.40f),
                        E(EquipmentEffect.WearSetChainBlockGrit, 1f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.BlockSlowReduction, 0.50f), E(EquipmentEffect.BlockKnockbackReduction, 1f),
                        E(EquipmentEffect.WearSetChainBlockGrit, 2f)),
                };
                case "studded_leather": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.RivetThorns, 5f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.RivetThorns, 7f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.RivetThorns, 9f), E(EquipmentEffect.RivetBlockFraction, 0.5f),
                        E(EquipmentEffect.WearSetRivetBleedSeconds, 2f), E(EquipmentEffect.WearSetRivetBleedDamage, 3f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.RivetThorns, 12f), E(EquipmentEffect.RivetBlockFraction, 1f),
                        E(EquipmentEffect.RivetArmorPierce, 0.15f),
                        E(EquipmentEffect.WearSetRivetBleedSeconds, 3f), E(EquipmentEffect.WearSetRivetBleedDamage, 4f)),
                };
                case "studded_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.HolePierce, 0.03f), E(EquipmentEffect.HoleMax, 3f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.HolePierce, 0.04f), E(EquipmentEffect.HoleMax, 3f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.HolePierce, 0.05f), E(EquipmentEffect.HoleMax, 3f),
                        E(EquipmentEffect.HoleBleedSeconds, 2f), E(EquipmentEffect.HoleBleedDamage, 3f), E(EquipmentEffect.WearSetHoleThorns, 2f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.HolePierce, 0.06f), E(EquipmentEffect.HoleMax, 4f),
                        E(EquipmentEffect.HoleBleedSeconds, 3f), E(EquipmentEffect.HoleBleedDamage, 4f), E(EquipmentEffect.WearSetHoleThorns, 3f)),
                };
                case "studded_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.SpikeStepDamage, 6f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.SpikeStepDamage, 8f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.SpikeStepDamage, 10f), E(EquipmentEffect.WearSetSpikeThornsMultiplier, 2f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.SpikeStepDamage, 12f), E(EquipmentEffect.SpikeStepBleedSeconds, 2f),
                        E(EquipmentEffect.SpikeStepBleedDamage, 3f), E(EquipmentEffect.WearSetSpikeThornsMultiplier, 2f),
                        E(EquipmentEffect.WearSetSpikeHoles, 1f)),
                };
                case "ring_mail": return new[]
                {
                    Tier(Mods(ArmorPoints(5f), Resist(PlayerStat.LightningResistance, 0.10f)),
                        E(EquipmentEffect.SparkEveryHits, 5f), E(EquipmentEffect.SparkDamage, 8f)),
                    Tier(Mods(ArmorPoints(10f), Resist(PlayerStat.LightningResistance, 0.15f)),
                        E(EquipmentEffect.SparkEveryHits, 4f), E(EquipmentEffect.SparkDamage, 10f)),
                    Tier(Mods(ArmorPoints(15f), Resist(PlayerStat.LightningResistance, 0.20f)),
                        E(EquipmentEffect.SparkEveryHits, 4f), E(EquipmentEffect.SparkDamage, 12f), E(EquipmentEffect.SparkJumps, 1f),
                        E(EquipmentEffect.WearSetSparkBlocks, 1f)),
                    Tier(Mods(ArmorPoints(20f), Resist(PlayerStat.LightningResistance, 0.30f)),
                        E(EquipmentEffect.SparkEveryHits, 3f), E(EquipmentEffect.SparkDamage, 15f), E(EquipmentEffect.SparkJumps, 2f),
                        E(EquipmentEffect.SparkOnLightningHurt, 1f), E(EquipmentEffect.WearSetSparkBlocks, 1f),
                        E(EquipmentEffect.WearSetSparkFullSpeed, 0.10f)),
                };
                case "ring_mail_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.ArcEveryHits, 6f), E(EquipmentEffect.ArcDamage, 8f), E(EquipmentEffect.ArcTargets, 1f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.ArcEveryHits, 5f), E(EquipmentEffect.ArcDamage, 10f), E(EquipmentEffect.ArcTargets, 1f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.ArcEveryHits, 5f), E(EquipmentEffect.ArcDamage, 12f), E(EquipmentEffect.ArcTargets, 2f),
                        E(EquipmentEffect.WearSetArcSparkHits, 1f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.ArcEveryHits, 4f), E(EquipmentEffect.ArcDamage, 15f), E(EquipmentEffect.ArcTargets, 2f),
                        E(EquipmentEffect.ArcStunWeak, 0.3f), E(EquipmentEffect.WearSetArcSparks, 1f)),
                };
                case "ring_mail_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.StaticEveryUnits, 8f), E(EquipmentEffect.StaticDamage, 8f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.StaticEveryUnits, 6f), E(EquipmentEffect.StaticDamage, 10f)),
                    Tier(Mods(MoveSpeed(0.03f), Resist(PlayerStat.LightningResistance, 0.05f)), E(EquipmentEffect.StaticEveryUnits, 6f),
                        E(EquipmentEffect.StaticDamage, 12f), E(EquipmentEffect.WearSetStaticSparks, 1f)),
                    Tier(Mods(MoveSpeed(0.04f), Resist(PlayerStat.LightningResistance, 0.10f)), E(EquipmentEffect.StaticEveryUnits, 5f),
                        E(EquipmentEffect.StaticDamage, 15f), E(EquipmentEffect.StaticJumps, 1f), E(EquipmentEffect.WearSetStaticSparks, 1f),
                        E(EquipmentEffect.WearSetStaticSpeed, 0.10f)),
                };
                case "scale_mail": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.AdaptResist, 0.10f), E(EquipmentEffect.AdaptSeconds, 4f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.AdaptResist, 0.15f), E(EquipmentEffect.AdaptSeconds, 5f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.AdaptResist, 0.20f), E(EquipmentEffect.AdaptSeconds, 5f),
                        E(EquipmentEffect.OverTimeShorten, 0.20f), E(EquipmentEffect.WearSetAdaptDamage, 0.10f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.AdaptResist, 0.30f), E(EquipmentEffect.AdaptSeconds, 6f),
                        E(EquipmentEffect.AdaptSlots, 2f), E(EquipmentEffect.OverTimeShorten, 0.30f), E(EquipmentEffect.WearSetAdaptDamage, 0.15f)),
                };
                case "scale_gauntlets": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.KeenWeakBonus, 0.05f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.KeenWeakBonus, 0.08f), E(EquipmentEffect.KeenResistPierce, 0.10f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.KeenWeakBonus, 0.10f), E(EquipmentEffect.KeenResistPierce, 0.15f),
                        E(EquipmentEffect.WearSetAdaptSeconds, 1f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.KeenWeakBonus, 0.15f), E(EquipmentEffect.KeenResistPierce, 0.25f),
                        E(EquipmentEffect.WearSetAdaptSeconds, 2f), E(EquipmentEffect.WearSetKeenAdapted, 1f)),
                };
                case "scale_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.SlowShorten, 0.15f)),
                    Tier(Mods(MoveSpeed(0.02f), Resist(PlayerStat.WaterResistance, 0.10f)), E(EquipmentEffect.SlowShorten, 0.25f)),
                    Tier(Mods(MoveSpeed(0.03f), Resist(PlayerStat.WaterResistance, 0.10f)), E(EquipmentEffect.SlowShorten, 0.35f),
                        E(EquipmentEffect.WearSetAdaptSpeed, 0.10f)),
                    Tier(Mods(MoveSpeed(0.04f), Resist(PlayerStat.WaterResistance, 0.15f)), E(EquipmentEffect.SlowShorten, 0.50f),
                        E(EquipmentEffect.RootShorten, 0.50f), E(EquipmentEffect.WearSetAdaptSpeed, 0.15f)),
                };
                case "brigandine": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.WoundThreshold, 0.4f), E(EquipmentEffect.WoundDamage, 0.08f)),
                    Tier(Mods(ArmorPoints(10f), Resist(PlayerStat.BloodResistance, 0.10f)), E(EquipmentEffect.WoundThreshold, 0.4f),
                        E(EquipmentEffect.WoundDamage, 0.12f)),
                    Tier(Mods(ArmorPoints(15f), Resist(PlayerStat.BloodResistance, 0.15f)), E(EquipmentEffect.WoundThreshold, 0.5f),
                        E(EquipmentEffect.WoundDamage, 0.15f), E(EquipmentEffect.WoundKillHeal, 3f),
                        E(EquipmentEffect.WearSetWoundInvulnerable, 2f)),
                    Tier(Mods(ArmorPoints(20f), Resist(PlayerStat.BloodResistance, 0.20f)), E(EquipmentEffect.WoundThreshold, 0.5f),
                        E(EquipmentEffect.WoundDamage, 0.20f), E(EquipmentEffect.WoundKillHeal, 4f), E(EquipmentEffect.WoundAttackSpeed, 0.10f),
                        E(EquipmentEffect.WearSetWoundInvulnerable, 3f), E(EquipmentEffect.WearSetWoundPush, 2f)),
                };
                case "brigandine_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.FuryDamage, 0.03f), E(EquipmentEffect.FuryMax, 3f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.FuryDamage, 0.03f), E(EquipmentEffect.FuryMax, 4f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.FuryDamage, 0.03f), E(EquipmentEffect.FuryMax, 5f),
                        E(EquipmentEffect.FuryLifesteal, 0.05f), E(EquipmentEffect.WearSetFuryDouble, 1f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.FuryDamage, 0.04f), E(EquipmentEffect.FuryMax, 5f),
                        E(EquipmentEffect.FuryLifesteal, 0.08f), E(EquipmentEffect.WearSetFuryDouble, 1f), E(EquipmentEffect.WearSetFuryHold, 1f)),
                };
                case "brigandine_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.LastRunThreshold, 0.4f), E(EquipmentEffect.LastRunSpeed, 0.10f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.LastRunThreshold, 0.4f), E(EquipmentEffect.LastRunSpeed, 0.12f),
                        E(EquipmentEffect.LastRunDodgeCooldown, 0.10f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.LastRunThreshold, 0.5f), E(EquipmentEffect.LastRunSpeed, 0.15f),
                        E(EquipmentEffect.LastRunDodgeCooldown, 0.15f), E(EquipmentEffect.WearSetLastRunKillHeal, 2f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.LastRunThreshold, 0.5f), E(EquipmentEffect.LastRunSpeed, 0.20f),
                        E(EquipmentEffect.LastRunDodgeCooldown, 0.20f), E(EquipmentEffect.LastRunRestoreDodge, 1f),
                        E(EquipmentEffect.WearSetLastRunKillHeal, 3f)),
                };
                case "breastplate": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.FrontPlate, 0.08f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.FrontPlate, 0.12f), E(EquipmentEffect.ArrowDeflect, 0.10f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.FrontPlate, 0.15f), E(EquipmentEffect.ArrowDeflect, 0.20f),
                        E(EquipmentEffect.ArrowReturn, 1f), E(EquipmentEffect.WearSetBackPlate, 0.08f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.FrontPlate, 0.20f), E(EquipmentEffect.ArrowDeflect, 0.30f),
                        E(EquipmentEffect.ArrowReturn, 1f), E(EquipmentEffect.FrontBlockGrit, 0.20f), E(EquipmentEffect.WearSetBackPlate, 0.12f)),
                };
                case "iron_gauntlets": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.IronBashDamage, 8f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.IronBashDamage, 11f), E(EquipmentEffect.IronBashStun, 0.2f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.IronBashDamage, 14f), E(EquipmentEffect.IronBashStun, 0.3f),
                        E(EquipmentEffect.WearSetDeflectGrit, 3f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.IronBashDamage, 18f), E(EquipmentEffect.IronBashStun, 0.5f),
                        E(EquipmentEffect.IronBashHeal, 2f), E(EquipmentEffect.WearSetDeflectGrit, 3f), E(EquipmentEffect.WearSetDeflectChance, 0.10f)),
                };
                case "iron_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.BashLunge, 0.5f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.BashLunge, 1f), E(EquipmentEffect.KnockbackReduction, 0.20f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.BashLunge, 1.5f), E(EquipmentEffect.KnockbackReduction, 0.20f),
                        E(EquipmentEffect.BashLungePush, 1f), E(EquipmentEffect.WearSetBashGuardBack, 1f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.BashLunge, 2f), E(EquipmentEffect.KnockbackReduction, 0.20f),
                        E(EquipmentEffect.BashLungePush, 1f), E(EquipmentEffect.BashLungeInvulnerable, 1f), E(EquipmentEffect.WearSetBashGuardBack, 2f)),
                };
                case "plate_armor": return new[]
                {
                    Tier(Mods(ArmorPoints(5f), Resist(PlayerStat.LightningResistance, -0.10f)),
                        E(EquipmentEffect.KnockbackReduction, 0.30f)),
                    Tier(Mods(ArmorPoints(10f), Resist(PlayerStat.LightningResistance, -0.10f)),
                        E(EquipmentEffect.KnockbackReduction, 0.50f), E(EquipmentEffect.BigHitReduction, 3f)),
                    Tier(Mods(ArmorPoints(15f), Resist(PlayerStat.LightningResistance, -0.10f)),
                        E(EquipmentEffect.KnockbackReduction, 1f), E(EquipmentEffect.BigHitReduction, 5f), E(EquipmentEffect.StunShorten, 0.30f),
                        E(EquipmentEffect.WearSetPlateLightning, 0.10f)),
                    Tier(Mods(ArmorPoints(20f), Resist(PlayerStat.LightningResistance, -0.10f)),
                        E(EquipmentEffect.KnockbackReduction, 1f), E(EquipmentEffect.BigHitReduction, 8f), E(EquipmentEffect.StunShorten, 0.50f),
                        E(EquipmentEffect.BulwarkPerSecond, 3f), E(EquipmentEffect.BulwarkMax, 15f),
                        E(EquipmentEffect.WearSetPlateLightning, 0.10f), E(EquipmentEffect.WearSetBulwarkMax, 10f)),
                };
                case "plate_gauntlets": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.HeavyEvery, 4f), E(EquipmentEffect.HeavyDamage, 0.20f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.HeavyEvery, 4f), E(EquipmentEffect.HeavyDamage, 0.25f),
                        E(EquipmentEffect.HeavyStun, 0.2f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.HeavyEvery, 3f), E(EquipmentEffect.HeavyDamage, 0.30f),
                        E(EquipmentEffect.HeavyStun, 0.3f), E(EquipmentEffect.WearSetBulwarkHeavy, 1f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.HeavyEvery, 3f), E(EquipmentEffect.HeavyDamage, 0.40f),
                        E(EquipmentEffect.HeavyStun, 0.4f), E(EquipmentEffect.HeavyWallDamage, 10f), E(EquipmentEffect.WearSetStillHeavyDamage, 0.20f)),
                };
                case "plate_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.QuakeDamage, 8f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.QuakeDamage, 11f), E(EquipmentEffect.QuakeSlow, 0.20f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.QuakeDamage, 14f), E(EquipmentEffect.QuakeSlow, 0.20f),
                        E(EquipmentEffect.WearSetBulwarkKeep, 0.5f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.QuakeDamage, 18f), E(EquipmentEffect.QuakeStun, 0.3f),
                        E(EquipmentEffect.WearSetBulwarkKeep, 1f)),
                };
                case "knight_armor": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.DuelDamage, 0.08f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.DuelDamage, 0.10f), E(EquipmentEffect.DuelGuard, 0.10f)),
                    Tier(Mods(ArmorPoints(15f)), E(EquipmentEffect.DuelDamage, 0.12f), E(EquipmentEffect.DuelGuard, 0.12f),
                        E(EquipmentEffect.DuelKillHeal, 5f), E(EquipmentEffect.WearSetDuelGrit, 10f)),
                    Tier(Mods(ArmorPoints(20f)), E(EquipmentEffect.DuelDamage, 0.15f), E(EquipmentEffect.DuelGuard, 0.15f),
                        E(EquipmentEffect.DuelKillHeal, 8f), E(EquipmentEffect.DuelFreeBash, 1f),
                        E(EquipmentEffect.WearSetDuelGrit, 15f), E(EquipmentEffect.WearSetDuelSpeed, 0.15f)),
                };
                case "knight_gauntlets": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.HonorDamage, 0.03f), E(EquipmentEffect.HonorMax, 3f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.HonorDamage, 0.03f), E(EquipmentEffect.HonorMax, 4f),
                        E(EquipmentEffect.HonorKeepHalf, 1f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.HonorDamage, 0.03f), E(EquipmentEffect.HonorMax, 5f),
                        E(EquipmentEffect.HonorKeepHalf, 1f), E(EquipmentEffect.HonorKillHeal, 5f), E(EquipmentEffect.WearSetHonorRival, 2f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.HonorDamage, 0.04f), E(EquipmentEffect.HonorMax, 5f),
                        E(EquipmentEffect.HonorKeepHalf, 1f), E(EquipmentEffect.HonorKillHeal, 5f), E(EquipmentEffect.OathStrike, 1.5f),
                        E(EquipmentEffect.OathStun, 0.5f), E(EquipmentEffect.WearSetHonorRival, 2f), E(EquipmentEffect.WearSetOathRival, 2f)),
                };
                case "knight_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.ChargeDamage, 0.15f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.ChargeDamage, 0.20f), E(EquipmentEffect.ChargePush, 0.50f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.ChargeDamage, 0.25f), E(EquipmentEffect.ChargePush, 0.50f),
                        E(EquipmentEffect.ChargeStun, 0.3f), E(EquipmentEffect.WearSetChargeRivalGrit, 5f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.ChargeDamage, 0.35f), E(EquipmentEffect.ChargePush, 0.50f),
                        E(EquipmentEffect.ChargeStun, 0.5f), E(EquipmentEffect.ChargeArrowGuard, 0.50f),
                        E(EquipmentEffect.WearSetChargeRivalGrit, 5f), E(EquipmentEffect.WearSetChargeRivalStun, 1f)),
                };
                case "shadow_armor": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.ShadowSeconds, 1.5f), E(EquipmentEffect.ShadowStrike, 0.20f)),
                    Tier(Mods(ArmorPoints(10f)), E(EquipmentEffect.ShadowSeconds, 2f), E(EquipmentEffect.ShadowStrike, 0.30f),
                        E(EquipmentEffect.ShadowHideRanged, 1f)),
                    Tier(Mods(ArmorPoints(15f), Resist(PlayerStat.RotResistance, 0.15f)), E(EquipmentEffect.ShadowSeconds, 2f),
                        E(EquipmentEffect.ShadowStrike, 0.30f), E(EquipmentEffect.ShadowHideRanged, 1f), E(EquipmentEffect.ShadowCrit, 1f),
                        E(EquipmentEffect.WearSetShadowKillDodge, 1f)),
                    Tier(Mods(ArmorPoints(20f), Resist(PlayerStat.RotResistance, 0.20f)), E(EquipmentEffect.ShadowSeconds, 2.5f),
                        E(EquipmentEffect.ShadowStrike, 0.50f), E(EquipmentEffect.ShadowHideRanged, 1f), E(EquipmentEffect.ShadowCrit, 1f),
                        E(EquipmentEffect.ShadowGuard, 0.20f), E(EquipmentEffect.WearSetShadowKillDodge, 1f),
                        E(EquipmentEffect.WearSetShadowKillShadow, 1f)),
                };
                case "shadow_gloves": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.BackstabDamage, 0.15f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.BackstabDamage, 0.20f), E(EquipmentEffect.BackstabCrit, 0.10f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.BackstabDamage, 0.25f), E(EquipmentEffect.BackstabCrit, 0.15f),
                        E(EquipmentEffect.BackstabKillSpeed, 0.20f), E(EquipmentEffect.WearSetShadowBackstab, 1f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.BackstabDamage, 0.35f), E(EquipmentEffect.BackstabCrit, 0.20f),
                        E(EquipmentEffect.BackstabKillSpeed, 0.20f), E(EquipmentEffect.BackstabKillDodge, 1f),
                        E(EquipmentEffect.WearSetShadowBackstab, 1f), E(EquipmentEffect.WearSetShadowSeconds, 0.5f)),
                };
                case "shadow_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.StealthAwareness, 0.15f)),
                    Tier(Mods(MoveSpeed(0.02f)), E(EquipmentEffect.StealthAwareness, 0.20f), E(EquipmentEffect.AmbushDamage, 0.25f)),
                    Tier(Mods(MoveSpeed(0.03f)), E(EquipmentEffect.StealthAwareness, 0.25f), E(EquipmentEffect.AmbushDamage, 0.40f),
                        E(EquipmentEffect.WearSetShadowSeconds, 0.5f)),
                    Tier(Mods(MoveSpeed(0.04f)), E(EquipmentEffect.StealthAwareness, 0.35f), E(EquipmentEffect.AmbushDamage, 0.40f),
                        E(EquipmentEffect.AmbushCrit, 1f), E(EquipmentEffect.ShadowSpeed, 0.15f),
                        E(EquipmentEffect.WearSetShadowSeconds, 0.5f), E(EquipmentEffect.WearSetShadowKillSpeed, 0.10f)),
                };
                case "dragonscale_armor": return new[]
                {
                    Tier(Mods(ArmorPoints(5f), Resist(PlayerStat.FireResistance, 0.20f))),
                    Tier(Mods(ArmorPoints(10f), Resist(PlayerStat.FireResistance, 0.30f)), E(EquipmentEffect.DragonIgnite, 0.10f),
                        E(EquipmentEffect.DragonBurnSeconds, 2f), E(EquipmentEffect.DragonBurnDamage, 4f)),
                    Tier(Mods(ArmorPoints(15f), Resist(PlayerStat.FireResistance, 0.40f)), E(EquipmentEffect.DragonIgnite, 0.15f),
                        E(EquipmentEffect.DragonBurnSeconds, 2f), E(EquipmentEffect.DragonBurnDamage, 5f), E(EquipmentEffect.BurningGuard, 0.10f),
                        E(EquipmentEffect.WearSetBurnSpread, 1f)),
                    Tier(Mods(ArmorPoints(20f), Resist(PlayerStat.FireResistance, 0.50f)), E(EquipmentEffect.DragonIgnite, 0.20f),
                        E(EquipmentEffect.DragonBurnSeconds, 3f), E(EquipmentEffect.DragonBurnDamage, 6f), E(EquipmentEffect.BurningGuard, 0.10f),
                        E(EquipmentEffect.DragonRoar, 25f), E(EquipmentEffect.WearSetBurnSpread, 2f)),
                };
                case "dragonscale_gauntlets": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.BurningDamage, 0.08f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.BurningDamage, 0.12f), E(EquipmentEffect.BurnExtend, 1f)),
                    Tier(Mods(AttackSpeed(0.03f)), E(EquipmentEffect.BurningDamage, 0.15f), E(EquipmentEffect.BurnExtend, 1f),
                        E(EquipmentEffect.BurnDeathBlast, 15f), E(EquipmentEffect.WearSetDragonIgnite, 0.05f)),
                    Tier(Mods(AttackSpeed(0.04f)), E(EquipmentEffect.BurningDamage, 0.20f), E(EquipmentEffect.BurnExtend, 1f),
                        E(EquipmentEffect.BurnDeathBlast, 22f), E(EquipmentEffect.BurnDeathIgnite, 1f),
                        E(EquipmentEffect.WearSetDragonIgnite, 0.10f), E(EquipmentEffect.WearSetRoarDamage, 10f)),
                };
                case "dragonscale_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.FireTrailSeconds, 2f), E(EquipmentEffect.FireTrailDamage, 4f)),
                    Tier(Mods(MoveSpeed(0.02f), Resist(PlayerStat.FireResistance, 0.10f)), E(EquipmentEffect.FireTrailSeconds, 2f),
                        E(EquipmentEffect.FireTrailDamage, 5f)),
                    Tier(Mods(MoveSpeed(0.03f), Resist(PlayerStat.FireResistance, 0.10f)), E(EquipmentEffect.FireTrailSeconds, 3f),
                        E(EquipmentEffect.FireTrailDamage, 6f), E(EquipmentEffect.FireTrailSpeed, 0.10f), E(EquipmentEffect.WearSetDragonBurnSeconds, 1f)),
                    Tier(Mods(MoveSpeed(0.04f), Resist(PlayerStat.FireResistance, 0.15f)), E(EquipmentEffect.FireTrailSeconds, 3f),
                        E(EquipmentEffect.FireTrailDamage, 8f), E(EquipmentEffect.FireTrailSpeed, 0.10f), E(EquipmentEffect.WearSetDragonBurnSeconds, 1f),
                        E(EquipmentEffect.WearSetRoarRadius, 1f)),
                };
                case "crystal_armor": return new[]
                {
                    Tier(Mods(ArmorPoints(5f)), E(EquipmentEffect.ShardCount, 1f), E(EquipmentEffect.ShardAbsorb, 0.5f),
                        E(EquipmentEffect.ShardRegrow, 20f)),
                    Tier(Mods(ArmorPoints(10f), Resist(PlayerStat.WaterResistance, 0.10f)), E(EquipmentEffect.ShardCount, 1f),
                        E(EquipmentEffect.ShardAbsorb, 0.5f), E(EquipmentEffect.ShardRegrow, 15f)),
                    Tier(Mods(ArmorPoints(15f), Resist(PlayerStat.WaterResistance, 0.15f)), E(EquipmentEffect.ShardCount, 2f),
                        E(EquipmentEffect.ShardAbsorb, 0.5f), E(EquipmentEffect.ShardRegrow, 15f), E(EquipmentEffect.ShardShatterDamage, 15f),
                        E(EquipmentEffect.WearSetShardInvulnerable, 1f)),
                    Tier(Mods(ArmorPoints(20f), Resist(PlayerStat.WaterResistance, 0.20f)), E(EquipmentEffect.ShardCount, 2f),
                        E(EquipmentEffect.ShardAbsorb, 1f), E(EquipmentEffect.ShardRegrow, 12f), E(EquipmentEffect.ShardShatterDamage, 22f),
                        E(EquipmentEffect.ShardShatterSlow, 0.30f), E(EquipmentEffect.WearSetShardInvulnerable, 1.5f)),
                };
                case "crystal_gauntlets": return new[]
                {
                    Tier(Mods(AttackSpeed(0.01f)), E(EquipmentEffect.CrystallizeHits, 6f), E(EquipmentEffect.CrystallizeDamage, 15f)),
                    Tier(Mods(AttackSpeed(0.02f)), E(EquipmentEffect.CrystallizeHits, 5f), E(EquipmentEffect.CrystallizeDamage, 20f)),
                    Tier(Mods(AttackSpeed(0.03f), Resist(PlayerStat.WaterResistance, 0.10f)), E(EquipmentEffect.CrystallizeHits, 5f),
                        E(EquipmentEffect.CrystallizeDamage, 20f), E(EquipmentEffect.CrystallizeSlow, 0.30f),
                        E(EquipmentEffect.WearSetCrystallizeRegrow, 3f)),
                    Tier(Mods(AttackSpeed(0.04f), Resist(PlayerStat.WaterResistance, 0.15f)), E(EquipmentEffect.CrystallizeHits, 4f),
                        E(EquipmentEffect.CrystallizeDamage, 30f), E(EquipmentEffect.CrystallizeMaxHealth, 0.03f),
                        E(EquipmentEffect.WearSetCrystallizeInstant, 20f)),
                };
                case "crystal_boots": return new[]
                {
                    Tier(Mods(MoveSpeed(0.01f)), E(EquipmentEffect.CrystalFieldSeconds, 1.5f), E(EquipmentEffect.CrystalFieldSlow, 0.20f)),
                    Tier(Mods(MoveSpeed(0.02f), Resist(PlayerStat.WaterResistance, 0.10f)), E(EquipmentEffect.CrystalFieldSeconds, 1.5f),
                        E(EquipmentEffect.CrystalFieldSlow, 0.30f)),
                    Tier(Mods(MoveSpeed(0.03f), Resist(PlayerStat.WaterResistance, 0.10f)), E(EquipmentEffect.CrystalFieldSeconds, 2f),
                        E(EquipmentEffect.CrystalFieldSlow, 0.30f), E(EquipmentEffect.WearSetFieldRegrow, 1.5f)),
                    Tier(Mods(MoveSpeed(0.04f), Resist(PlayerStat.WaterResistance, 0.15f)), E(EquipmentEffect.CrystalFieldSeconds, 2.5f),
                        E(EquipmentEffect.CrystalFieldSlow, 0.40f), E(EquipmentEffect.CrystalFieldFreeze, 0.5f), E(EquipmentEffect.WearSetFieldRegrow, 2f)),
                };
                default: return null;
            }
        }

        /// <summary>Tasarımı olan giysinin tierlerini yazar (öncekinin üstüne).</summary>
        public static EquipmentDefinition WithWearDesign(EquipmentDefinition item)
        {
            var design = item != null ? WearDesign(item.id) : null;
            return design != null ? Save(WithTiers(item, design, force: true)) : item;
        }

        // Giysilerin yer tutucu tier eklemeleri (yeşil, mavi, mor, turuncu).
        private static TierValues[] ArmorTiers() => new[]
        {
            Tier(Mods(ArmorPoints(5f))), Tier(Mods(ArmorPoints(10f))), Tier(Mods(ArmorPoints(15f))), Tier(Mods(ArmorPoints(20f))),
        };

        private static TierValues[] BootsTiers() => new[]
        {
            Tier(Mods(MoveSpeed(0.01f))), Tier(Mods(MoveSpeed(0.02f))), Tier(Mods(MoveSpeed(0.03f))), Tier(Mods(MoveSpeed(0.04f))),
        };

        private static TierValues[] GlovesTiers() => new[]
        {
            Tier(Mods(AttackSpeed(0.01f))), Tier(Mods(AttackSpeed(0.02f))), Tier(Mods(AttackSpeed(0.03f))), Tier(Mods(AttackSpeed(0.04f))),
        };

        /// <summary>Sandık olasılığı eklemesi (Altın parçalar).</summary>
        public static EquipmentDefinition WithChestBonus(EquipmentDefinition item, float bonus)
        {
            item.chestChanceBonus = bonus;
            return Save(item);
        }

        /// <summary>Parçanın yeteneği (Demir Kalkan: kalkan vuruşu, Meteorit Kılıç: tuzak kırma, Meteorit Kalkan: duvar).</summary>
        public static EquipmentDefinition WithAbility(EquipmentDefinition item, EquipmentAbility ability)
        {
            item.ability = ability;
            return Save(item);
        }

        private static EquipmentDefinition GetOrCreate(string id, string displayName, EquipmentSlot slot, StatModifier[] defaults)
        {
            SandboxSceneBuilder.EnsureFolder(Folder);
            var item = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(AssetPath(id));
            if (item != null)
                return item;
            item = ScriptableObject.CreateInstance<EquipmentDefinition>();
            item.id = id;
            item.displayName = displayName;
            item.slot = slot;
            item.modifiers = new List<StatModifier>(defaults);
            AssetDatabase.CreateAsset(item, AssetPath(id));
            return item;
        }

        private static EquipmentDefinition Save(EquipmentDefinition item)
        {
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssetIfDirty(item);
            return item;
        }
    }
}
