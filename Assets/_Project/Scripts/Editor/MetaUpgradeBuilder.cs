using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Kalıcı gelişimlerin (Kamp yetenek ağacı) varlıkları: Data/MetaUpgrades altında. Değerler Altin_ve_Kalici_Gelisim.txt'den;
    /// varlık zaten varsa dokunulmaz (Inspector'daki ayar korunur), yalnızca eksikler oluşturulur ve kataloğa eklenir.
    /// </summary>
    public static class MetaUpgradeBuilder
    {
        public static string Folder(string root) => root + "/Data/MetaUpgrades";
        public static string CatalogPath(string root) => Folder(root) + "/MetaUpgradeCatalog.asset";

        public const string Health = "health";
        public const string Attack = "attack";
        public const string Treasure = "treasure";
        public const string Roll = "roll";
        public const string DamageReduction = "damage_reduction";
        public const string Recovery = "recovery";
        public const string Prepared = "prepared";
        public const string LuckyChest = "lucky_chest";
        public const string ThirdHit = "third_hit";
        public const string WallStrike = "wall_strike";
        public const string RollGuard = "roll_guard";
        public const string RollTackle = "roll_tackle";
        // Kesişimler (üçüncü sıra), soldan sağa.
        public const string LastBreath = "last_breath";
        public const string SecondWind = "second_wind";
        public const string BloodLeech = "blood_leech";
        public const string Shockwave = "shockwave";
        public const string SecretSense = "secret_sense";
        public const string Oracle = "oracle";
        public const string LuckyEscape = "lucky_escape";
        public const string ShadowStep = "shadow_step";
        public const string BlastRoll = "blast_roll";
        // Dördüncü sıra: iki komşu kesişimin ortası, temel değerlerin güçlü hâlleri; soldan sağa.
        public const string GiantHeart = "giant_heart";
        public const string StoneSkin = "stone_skin";
        public const string MasterBlade = "master_blade";
        public const string KeenEye = "keen_eye";
        public const string GoldScent = "gold_scent";
        public const string WindStride = "wind_stride";
        public const string SwiftHand = "swift_hand";
        public const string NimbleBody = "nimble_body";

        private struct Spec
        {
            public string Id;
            public string Name;
            public string Description;
            public MetaEffect Effect;
            public float Value;
            public int[] Costs;
            public int Branch;
            public int Tier;
            public string Requires;
            public int RequiresLevel;
            public string RequiresAlso;
            public int RequiresAlsoLevel;
            public string Icon;
        }

        public const string IconFolder = "Assets/_Project/Art/UI/MetaUpgrades/";
        public const string UpgradeIconFolder = "Assets/_Project/Art/UI/Upgrades/";

        private static readonly Spec[] Specs =
        {
            new Spec { Id = Health, Name = "Dayanıklılık", Description = "+{0} azami can", Effect = MetaEffect.MaxHealth,
                Value = 10f, Costs = new[] { 30, 85, 155, 240, 335 }, Branch = 0, Icon = UpgradeIconFolder + "upgrade_vitality.png" },
            new Spec { Id = Attack, Name = "Saldırı", Description = "+{0} kılıç hasarı", Effect = MetaEffect.AttackDamage,
                Value = 1f, Costs = new[] { 40, 115, 210, 320, 450 }, Branch = 1, Icon = UpgradeIconFolder + "upgrade_strength.png" },
            new Spec { Id = Treasure, Name = "Hazine Avcısı", Description = "+%{0} altın", Effect = MetaEffect.GoldBonus,
                Value = 0.1f, Costs = new[] { 50, 125, 315 }, Branch = 2, Icon = IconFolder + "meta_treasure.png" },
            new Spec { Id = Roll, Name = "Takla Ustası", Description = "Yuvarlanma bekleme -{0} sn", Effect = MetaEffect.DodgeCooldown,
                Value = -0.2f, Costs = new[] { 45, 125, 235 }, Branch = 3, Icon = UpgradeIconFolder + "upgrade_agility.png" },

            // Dayanıklılık dalı (Dayanıklılık sv.3).
            new Spec { Id = DamageReduction, Name = "Hasar Azaltma", Description = "%{0} az hasar al", Effect = MetaEffect.DamageReduction,
                Value = 0.05f, Costs = new[] { 130, 250, 350 }, Branch = 0, Tier = 1, Requires = Health, RequiresLevel = 3,
                Icon = IconFolder + "meta_damage_reduction.png" },
            new Spec { Id = Recovery, Name = "Toparlanma", Description = "Boss sonrası +%{0} iyileşme", Effect = MetaEffect.BossHeal,
                Value = 0.1f, Costs = new[] { 60, 170, 310 }, Branch = 0, Tier = 1, Requires = Health, RequiresLevel = 3,
                Icon = IconFolder + "meta_recovery.png" },

            // Hazine dalı (Hazine Avcısı sv.3).
            new Spec { Id = Prepared, Name = "Hazırlıklı", Description = "Run'a +{0} rastgele parşömenle başla", Effect = MetaEffect.StartingScroll,
                Value = 1f, Costs = new[] { 120, 340 }, Branch = 2, Tier = 1, Requires = Treasure, RequiresLevel = 3,
                Icon = IconFolder + "meta_prepared.png" },
            new Spec { Id = LuckyChest, Name = "Şanslı Sandık", Description = "Sandıkta %{0} şansla fazladan bir seçenek", Effect = MetaEffect.ExtraChestOption,
                Value = 0.25f, Costs = new[] { 150, 425 }, Branch = 2, Tier = 1, Requires = Treasure, RequiresLevel = 3,
                Icon = IconFolder + "meta_lucky_chest.png" },

            // Saldırı dalı (Saldırı sv.3).
            new Spec { Id = ThirdHit, Name = "3. Darbe", Description = "Kombo vuruşu +{0} hasar", Effect = MetaEffect.ThirdHitDamage,
                Value = 2f, Costs = new[] { 150, 300, 500 }, Branch = 1, Tier = 1, Requires = Attack, RequiresLevel = 3,
                Icon = IconFolder + "meta_third_hit.png" },
            new Spec { Id = WallStrike, Name = "Duvar Arkası", Description = "Kılıç duvarların arkasına ulaşır", Effect = MetaEffect.AttackThroughWalls,
                Value = 1f, Costs = new[] { 450 }, Branch = 1, Tier = 1, Requires = Attack, RequiresLevel = 3,
                Icon = IconFolder + "meta_wall_strike.png" },

            // Takla dalı (Takla Ustası sv.3).
            new Spec { Id = RollGuard, Name = "Hasar Görmeme", Description = "Taklada +{0} sn dokunulmazlık", Effect = MetaEffect.DodgeInvulnerability,
                Value = 0.1f, Costs = new[] { 120, 200, 250 }, Branch = 3, Tier = 1, Requires = Roll, RequiresLevel = 3,
                Icon = IconFolder + "meta_roll_guard.png" },
            new Spec { Id = RollTackle, Name = "Takla Hasarı", Description = "Taklada çarptığın düşmana {0} hasar", Effect = MetaEffect.DodgeDamage,
                Value = 5f, Costs = new[] { 150, 250, 350 }, Branch = 3, Tier = 1, Requires = Roll, RequiresLevel = 3,
                Icon = IconFolder + "meta_roll_tackle.png" },

            // Kesişimler: iki komşu gelişimin ikisi de en az 1. seviyede; uçlardaki ikisi tek komşuya bağlı.
            new Spec { Id = LastBreath, Name = "Son Nefes", Description = "Bölüm başına bir ölümcül vuruşu savuşturur",
                Effect = MetaEffect.LastBreath, Value = 1f, Costs = new[] { 500 }, Branch = 0, Tier = 2,
                Requires = DamageReduction, RequiresLevel = 1, Icon = IconFolder + "meta_last_breath.png" },
            new Spec { Id = SecondWind, Name = "İkinci Rüzgâr", Description = "Can %{1} altına inince {2} sn içinde %{0} iyileş",
                Effect = MetaEffect.SecondWind, Value = 0.15f, Costs = new[] { 300, 550 }, Branch = 0, Tier = 2,
                Requires = DamageReduction, RequiresLevel = 1, RequiresAlso = Recovery, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_second_wind.png" },
            new Spec { Id = BloodLeech, Name = "Kan Emici", Description = "Kombo: verdiğin hasarın %{0} kadarı can olur",
                Effect = MetaEffect.ComboLifesteal, Value = 0.1f, Costs = new[] { 350, 600 }, Branch = 1, Tier = 2,
                Requires = Recovery, RequiresLevel = 1, RequiresAlso = ThirdHit, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_blood_leech.png" },
            new Spec { Id = Shockwave, Name = "Şok Dalgası", Description = "Kombo, duvardan geçen bir dalga yollar (%{0} hasar)",
                Effect = MetaEffect.ComboShockwave, Value = 0.25f, Costs = new[] { 400, 700 }, Branch = 1, Tier = 2,
                Requires = ThirdHit, RequiresLevel = 1, RequiresAlso = WallStrike, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_shockwave.png" },
            new Spec { Id = SecretSense, Name = "Gizli Bilgi", Description = "Gizli duvarlar haritada görünür",
                Effect = MetaEffect.SecretSense, Value = 1f, Costs = new[] { 350 }, Branch = 2, Tier = 2,
                Requires = WallStrike, RequiresLevel = 1, RequiresAlso = Prepared, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_secret_sense.png" },
            new Spec { Id = Oracle, Name = "Kâhin", Description = "Sandık seçimini bölümde {0} kez yeniden at",
                Effect = MetaEffect.OfferReroll, Value = 1f, Costs = new[] { 500 }, Branch = 2, Tier = 2,
                Requires = Prepared, RequiresLevel = 1, RequiresAlso = LuckyChest, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_oracle.png" },
            new Spec { Id = LuckyEscape, Name = "Şanslı Kaçış", Description = "Taklayla atlattığın vuruş {0} altın düşürür",
                Effect = MetaEffect.DodgeGold, Value = 1f, Costs = new[] { 250, 450 }, Branch = 3, Tier = 2,
                Requires = LuckyChest, RequiresLevel = 1, RequiresAlso = RollGuard, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_lucky_escape.png" },
            new Spec { Id = ShadowStep, Name = "Gölge Adım", Description = "Takladan sonra {0} sn içindeki ilk vuruş kritik",
                Effect = MetaEffect.DodgeCrit, Value = 1f, Costs = new[] { 450 }, Branch = 3, Tier = 2,
                Requires = RollGuard, RequiresLevel = 1, RequiresAlso = RollTackle, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_shadow_step.png" },
            new Spec { Id = BlastRoll, Name = "Patlayan Takla", Description = "Takla bitince çevreye {0} hasar",
                Effect = MetaEffect.DodgeBlast, Value = 10f, Costs = new[] { 300, 550 }, Branch = 3, Tier = 2,
                Requires = RollTackle, RequiresLevel = 1, Icon = IconFolder + "meta_blast_roll.png" },

            // Dördüncü sıra: iki komşu kesişimin ikisi de en az 1. seviyede; çok seviyeli, temel değerlerin güçlü hâlleri.
            new Spec { Id = GiantHeart, Name = "Dev Yürek", Description = "+{0} azami can", Effect = MetaEffect.MaxHealth,
                Value = 40f, Costs = new[] { 300, 500, 750, 1050, 1400 }, Branch = 0, Tier = 3,
                Requires = LastBreath, RequiresLevel = 1, RequiresAlso = SecondWind, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_giant_heart.png" },
            new Spec { Id = StoneSkin, Name = "Taş Beden", Description = "%{0} az hasar al", Effect = MetaEffect.DamageReduction,
                Value = 0.03f, Costs = new[] { 300, 500, 750, 1050, 1400 }, Branch = 0, Tier = 3,
                Requires = SecondWind, RequiresLevel = 1, RequiresAlso = BloodLeech, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_stone_skin.png" },
            new Spec { Id = MasterBlade, Name = "Usta Kılıç", Description = "+{0} kılıç hasarı", Effect = MetaEffect.AttackDamage,
                Value = 3f, Costs = new[] { 350, 550, 800, 1100, 1450, 1850 }, Branch = 1, Tier = 3,
                Requires = BloodLeech, RequiresLevel = 1, RequiresAlso = Shockwave, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_master_blade.png" },
            new Spec { Id = KeenEye, Name = "Keskin Göz", Description = "+%{0} kritik vuruş şansı", Effect = MetaEffect.CritChance,
                Value = 0.03f, Costs = new[] { 300, 500, 750, 1050, 1400 }, Branch = 1, Tier = 3,
                Requires = Shockwave, RequiresLevel = 1, RequiresAlso = SecretSense, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_keen_eye.png" },
            new Spec { Id = GoldScent, Name = "Altın Kokusu", Description = "+%{0} altın", Effect = MetaEffect.GoldBonus,
                Value = 0.15f, Costs = new[] { 300, 500, 750, 1050, 1400 }, Branch = 2, Tier = 3,
                Requires = SecretSense, RequiresLevel = 1, RequiresAlso = Oracle, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_gold_scent.png" },
            new Spec { Id = WindStride, Name = "Rüzgâr Adımı", Description = "+%{0} hareket hızı", Effect = MetaEffect.MoveSpeed,
                Value = 0.04f, Costs = new[] { 300, 500, 750, 1050, 1400 }, Branch = 2, Tier = 3,
                Requires = Oracle, RequiresLevel = 1, RequiresAlso = LuckyEscape, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_wind_stride.png" },
            new Spec { Id = SwiftHand, Name = "Seri El", Description = "+%{0} saldırı hızı", Effect = MetaEffect.AttackSpeed,
                Value = 0.05f, Costs = new[] { 300, 500, 750, 1050, 1400 }, Branch = 3, Tier = 3,
                Requires = LuckyEscape, RequiresLevel = 1, RequiresAlso = ShadowStep, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_swift_hand.png" },
            new Spec { Id = NimbleBody, Name = "Çevik Beden", Description = "Yuvarlanma bekleme -{0} sn", Effect = MetaEffect.DodgeCooldown,
                Value = -0.1f, Costs = new[] { 300, 550, 850, 1200 }, Branch = 3, Tier = 3,
                Requires = ShadowStep, RequiresLevel = 1, RequiresAlso = BlastRoll, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_nimble_body.png" },
        };

        public static MetaUpgradeCatalog GetOrCreateCatalog(string root)
        {
            SandboxSceneBuilder.EnsureFolder(Folder(root));
            var catalog = AssetDatabase.LoadAssetAtPath<MetaUpgradeCatalog>(CatalogPath(root));
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<MetaUpgradeCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath(root));
            }
            // Bu ağaç Savaşçı'nın (diğer sınıflar kendi kataloglarını alacak).
            catalog.classId = PlayerUpgrades.WarriorClassId;

            var byId = new Dictionary<string, MetaUpgradeDefinition>();
            foreach (var spec in Specs)
                byId[spec.Id] = GetOrCreate(root, spec);
            foreach (var spec in Specs)
            {
                var upgrade = byId[spec.Id];
                if (!string.IsNullOrEmpty(spec.Requires) && upgrade.requires == null)
                {
                    upgrade.requires = byId[spec.Requires];
                    upgrade.requiresLevel = spec.RequiresLevel;
                    EditorUtility.SetDirty(upgrade);
                }
                if (!string.IsNullOrEmpty(spec.RequiresAlso) && upgrade.requiresAlso == null)
                {
                    upgrade.requiresAlso = byId[spec.RequiresAlso];
                    upgrade.requiresAlsoLevel = spec.RequiresAlsoLevel;
                    EditorUtility.SetDirty(upgrade);
                }
                // Simge sonradan gelebilir (PixelLab): eksikse her kurulumda yeniden denenir.
                if (upgrade.icon == null && !string.IsNullOrEmpty(spec.Icon))
                {
                    upgrade.icon = AssetDatabase.LoadAssetAtPath<Sprite>(spec.Icon);
                    EditorUtility.SetDirty(upgrade);
                }
                if (!catalog.upgrades.Contains(upgrade))
                    catalog.upgrades.Add(upgrade);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static MetaUpgradeDefinition GetOrCreate(string root, Spec spec)
        {
            var path = $"{Folder(root)}/Meta_{spec.Id}.asset";
            var upgrade = AssetDatabase.LoadAssetAtPath<MetaUpgradeDefinition>(path);
            if (upgrade != null)
                return upgrade;

            upgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            upgrade.id = spec.Id;
            upgrade.displayName = spec.Name;
            upgrade.description = spec.Description;
            upgrade.effect = spec.Effect;
            upgrade.valuePerLevel = spec.Value;
            upgrade.costs = new List<int>(spec.Costs);
            upgrade.branch = spec.Branch;
            upgrade.tier = spec.Tier;
            AssetDatabase.CreateAsset(upgrade, path);
            return upgrade;
        }
    }
}
