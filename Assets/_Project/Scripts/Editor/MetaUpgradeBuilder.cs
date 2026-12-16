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
        /// <summary>Takla dalı SHA-178'de kalktı (ağaç SHA-185'ten beri tek gövde); kimlikler eski kayıtların iadesi ve testler için.</summary>
        public const string Roll = "roll";
        public const string DamageReduction = "damage_reduction";
        public const string Recovery = "recovery";
        public const string Prepared = "prepared";
        public const string LuckyChest = "lucky_chest";
        public const string ThirdHit = "third_hit";
        public const string WallStrike = "wall_strike";
        public const string RollGuard = "roll_guard";
        public const string RollTackle = "roll_tackle";
        // Gövdenin orta kısmı.
        public const string LastBreath = "last_breath";
        public const string SecondWind = "second_wind";
        public const string BloodLeech = "blood_leech";
        public const string Shockwave = "shockwave";
        public const string SecretSense = "secret_sense";
        public const string Oracle = "oracle";
        public const string LuckyEscape = "lucky_escape";
        public const string ShadowStep = "shadow_step";
        public const string BlastRoll = "blast_roll";
        // Gövdenin üst kısmı: temel değerlerin güçlü hâlleri.
        public const string GiantHeart = "giant_heart";
        public const string StoneSkin = "stone_skin";
        public const string MasterBlade = "master_blade";
        public const string KeenEye = "keen_eye";
        public const string GoldScent = "gold_scent";
        public const string WindStride = "wind_stride";
        public const string SwiftHand = "swift_hand";
        public const string NimbleBody = "nimble_body";
        // SHA-256: gövdenin uzantısı (sıra 13-22), hasar ve savunma.
        public const string SwiftWrist = "swift_wrist";
        public const string ThickHide = "thick_hide";
        public const string CruelEdge = "cruel_edge";
        public const string IronHeart = "iron_heart";
        public const string WarCry = "war_cry";
        public const string HunterEye = "hunter_eye";
        public const string SteelSkin = "steel_skin";
        public const string BladeDance = "blade_dance";
        public const string DragonScale = "dragon_scale";
        public const string Executioner = "executioner";
        public const string TitanBlood = "titan_blood";
        public const string Heroism = "heroism";
        public const string DeadlyRhythm = "deadly_rhythm";
        public const string GraniteBody = "granite_body";
        public const string StormArm = "storm_arm";
        public const string AncientArmor = "ancient_armor";
        public const string Legend = "legend";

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
            /// <summary>Yazı anahtarı (meta.&lt;TextId&gt;.name); boşsa Id.</summary>
            public string TextId;
        }

        public const string IconFolder = "Assets/_Project/Art/UI/MetaUpgrades/";
        public const string UpgradeIconFolder = "Assets/_Project/Art/UI/Upgrades/";

        private static readonly Spec[] Specs =
        {
            // Gövde (SHA-185): tek kök, bir sırada en çok iki düğüm (Branch 0 sol, 1 sağ). Üç kez ikiye ayrılır,
            // aralardaki tek düğümde (Toparlanma, Kâhin) iki kol birleşir; en üstte Usta Kılıç. Ön koşul hep alttaki düğüm.
            new Spec { Id = Health, Name = "Dayanıklılık", Description = "+%{0} azami can", Effect = MetaEffect.MaxHealthPercent,
                Value = 0.06f, Costs = new[] { 30, 85, 155, 240, 335 },
                Tier = 0, Branch = 0,
                Icon = UpgradeIconFolder + "upgrade_vitality.png" },
            new Spec { Id = Attack, Name = "Saldırı", Description = "+%{0} kılıç hasarı", Effect = MetaEffect.AttackDamagePercent,
                Value = 0.06f, Costs = new[] { 40, 115, 210, 320, 450 },
                Tier = 1, Branch = 0, Requires = Health, RequiresLevel = 1,
                Icon = UpgradeIconFolder + "upgrade_strength.png" },
            new Spec { Id = Treasure, Name = "Hazine Avcısı", Description = "+%{0} altın", Effect = MetaEffect.GoldBonus,
                Value = 0.1f, Costs = new[] { 50, 125, 315 },
                Tier = 1, Branch = 1, Requires = Health, RequiresLevel = 1,
                Icon = IconFolder + "meta_treasure.png" },
            new Spec { Id = ThirdHit, TextId = "ember_mark", Name = "Yanık İz", Description = "Kombo vuruşu {1} sn boyunca saniyede kılıç hasarının %{0} kadar yakar",
                Effect = MetaEffect.ComboBurn, Value = 0.06f, Costs = new[] { 150, 300, 500 },
                Tier = 2, Branch = 0, Requires = Attack, RequiresLevel = 3,
                Icon = IconFolder + "meta_ember_mark.png" },
            new Spec { Id = LuckyChest, Name = "Şanslı Sandık", Description = "Sandıkta %{0} şansla fazladan bir seçenek", Effect = MetaEffect.ExtraChestOption,
                Value = 0.25f, Costs = new[] { 150, 425 },
                Tier = 2, Branch = 1, Requires = Treasure, RequiresLevel = 3,
                Icon = IconFolder + "meta_lucky_chest.png" },
            new Spec { Id = DamageReduction, TextId = "thorn_armor", Name = "Dikenli Zırh", Description = "Sana yakından vuran düşman kılıç hasarının %{0} kadarını yer",
                Effect = MetaEffect.Thorns, Value = 0.35f, Costs = new[] { 130, 250, 350 },
                Tier = 3, Branch = 0, Requires = ThirdHit, RequiresLevel = 1,
                Icon = IconFolder + "meta_thorn_armor.png" },
            new Spec { Id = Prepared, Name = "Hazırlıklı", Description = "Run'a +{0} rastgele parşömenle başla", Effect = MetaEffect.StartingScroll,
                Value = 1f, Costs = new[] { 120, 340 },
                Tier = 3, Branch = 1, Requires = LuckyChest, RequiresLevel = 1,
                Icon = IconFolder + "meta_prepared.png" },
            // Birinci birleşim.
            new Spec { Id = Recovery, Name = "Toparlanma", Description = "Boss sonrası +%{0} iyileşme", Effect = MetaEffect.BossHeal,
                Value = 0.1f, Costs = new[] { 60, 170, 310 },
                Tier = 4, Branch = 0, Requires = DamageReduction, RequiresLevel = 1, RequiresAlso = Prepared, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_recovery.png" },
            new Spec { Id = BloodLeech, Name = "Kan Emici", Description = "Kombo: verdiğin hasarın %{0} kadarı can olur",
                Effect = MetaEffect.ComboLifesteal, Value = 0.1f, Costs = new[] { 350, 600 },
                Tier = 5, Branch = 0, Requires = Recovery, RequiresLevel = 1,
                Icon = IconFolder + "meta_blood_leech.png" },
            new Spec { Id = SecondWind, Name = "İkinci Rüzgâr", Description = "Can %{1} altına inince {2} sn içinde %{0} iyileş",
                Effect = MetaEffect.SecondWind, Value = 0.15f, Costs = new[] { 300, 550 },
                Tier = 5, Branch = 1, Requires = Recovery, RequiresLevel = 1,
                Icon = IconFolder + "meta_second_wind.png" },
            new Spec { Id = Shockwave, Name = "Şok Dalgası", Description = "Kombo, duvardan geçen bir dalga yollar (%{0} hasar)",
                Effect = MetaEffect.ComboShockwave, Value = 0.25f, Costs = new[] { 400, 700 },
                Tier = 6, Branch = 0, Requires = BloodLeech, RequiresLevel = 1,
                Icon = IconFolder + "meta_shockwave.png" },
            new Spec { Id = LastBreath, Name = "Son Nefes", Description = "Bölüm başına bir ölümcül vuruşu savuşturur",
                Effect = MetaEffect.LastBreath, Value = 1f, Costs = new[] { 500 },
                Tier = 6, Branch = 1, Requires = SecondWind, RequiresLevel = 1,
                Icon = IconFolder + "meta_last_breath.png" },
            new Spec { Id = WallStrike, Name = "Duvar Arkası", Description = "Kılıç duvarların arkasına ulaşır", Effect = MetaEffect.AttackThroughWalls,
                Value = 1f, Costs = new[] { 450 },
                Tier = 7, Branch = 0, Requires = Shockwave, RequiresLevel = 1,
                Icon = IconFolder + "meta_wall_strike.png" },
            new Spec { Id = LuckyEscape, TextId = "gold_magnet", Name = "Altın Mıknatısı", Description = "Paralar +{0} birim uzaktan sana uçar, her para {1} can yeniler",
                Effect = MetaEffect.GoldMagnet, Value = 2f, Costs = new[] { 250, 450 },
                Tier = 7, Branch = 1, Requires = LastBreath, RequiresLevel = 1,
                Icon = IconFolder + "meta_gold_magnet.png" },
            // İkinci birleşim.
            new Spec { Id = Oracle, Name = "Kâhin", Description = "Sandık seçimini bölümde {0} kez yeniden at",
                Effect = MetaEffect.OfferReroll, Value = 1f, Costs = new[] { 500 },
                Tier = 8, Branch = 0, Requires = WallStrike, RequiresLevel = 1, RequiresAlso = LuckyEscape, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_oracle.png" },
            new Spec { Id = KeenEye, Name = "Keskin Göz", Description = "+%{0} kritik vuruş şansı", Effect = MetaEffect.CritChance,
                Value = 0.05f, Costs = new[] { 150, 250, 375, 525, 700 },
                Tier = 9, Branch = 0, Requires = Oracle, RequiresLevel = 1,
                Icon = IconFolder + "meta_keen_eye.png" },
            new Spec { Id = GiantHeart, Name = "Dev Yürek", Description = "+%{0} azami can", Effect = MetaEffect.MaxHealthPercent,
                Value = 0.06f, Costs = new[] { 150, 250, 375, 525, 700 },
                Tier = 9, Branch = 1, Requires = Oracle, RequiresLevel = 1,
                Icon = IconFolder + "meta_giant_heart.png" },
            new Spec { Id = GoldScent, Name = "Altın Kokusu", Description = "+%{0} altın", Effect = MetaEffect.GoldBonus,
                Value = 0.15f, Costs = new[] { 150, 250, 375, 525, 700 },
                Tier = 10, Branch = 0, Requires = KeenEye, RequiresLevel = 1,
                Icon = IconFolder + "meta_gold_scent.png" },
            new Spec { Id = StoneSkin, Name = "Taş Beden", Description = "%{0} az hasar al", Effect = MetaEffect.DamageReduction,
                Value = 0.04f, Costs = new[] { 150, 250, 375, 525, 700 },
                Tier = 10, Branch = 1, Requires = GiantHeart, RequiresLevel = 1,
                Icon = IconFolder + "meta_stone_skin.png" },
            new Spec { Id = SecretSense, Name = "Gizli Bilgi", Description = "Gizli duvarlar haritada görünür",
                Effect = MetaEffect.SecretSense, Value = 1f, Costs = new[] { 350 },
                Tier = 11, Branch = 0, Requires = GoldScent, RequiresLevel = 1,
                Icon = IconFolder + "meta_secret_sense.png" },
            new Spec { Id = WindStride, Name = "Rüzgâr Adımı", Description = "+%{0} hareket hızı", Effect = MetaEffect.MoveSpeed,
                Value = 0.04f, Costs = new[] { 150, 250, 375, 525, 700 },
                Tier = 11, Branch = 1, Requires = StoneSkin, RequiresLevel = 1,
                Icon = IconFolder + "meta_wind_stride.png" },
            // Tepe.
            new Spec { Id = MasterBlade, Name = "Usta Kılıç", Description = "+%{0} kılıç hasarı", Effect = MetaEffect.AttackDamagePercent,
                Value = 0.07f, Costs = new[] { 175, 275, 400, 550, 725, 925 },
                Tier = 12, Branch = 0, Requires = SecretSense, RequiresLevel = 1, RequiresAlso = WindStride, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_master_blade.png" },
            // SHA-256: tepeden sonra 10 sıra daha. Solda hasar (saldırı hızı, kritik), sağda savunma (zırh, can); tek düğümlü
            // sıralar iki kolu birleştirir ve kılıç hasarı verir. Değerler küçük, fiyatlar yukarı çıktıkça artar.
            new Spec { Id = SwiftWrist, Name = "Çevik Bilek", Description = "+%{0} saldırı hızı", Effect = MetaEffect.AttackSpeed,
                Value = 0.03f, Costs = new[] { 200, 325, 475, 650, 850 },
                Tier = 13, Branch = 0, Requires = MasterBlade, RequiresLevel = 1,
                Icon = IconFolder + "meta_swift_hand.png" },
            new Spec { Id = ThickHide, Name = "Kalın Deri", Description = "+{0} zırh", Effect = MetaEffect.Armor,
                Value = 4f, Costs = new[] { 200, 325, 475, 650, 850 },
                Tier = 13, Branch = 1, Requires = MasterBlade, RequiresLevel = 1,
                Icon = IconFolder + "meta_roll_guard.png" },
            new Spec { Id = CruelEdge, Name = "Zalim Ağız", Description = "+%{0} kritik hasarı", Effect = MetaEffect.CritDamage,
                Value = 0.1f, Costs = new[] { 225, 350, 500, 700, 925 },
                Tier = 14, Branch = 0, Requires = SwiftWrist, RequiresLevel = 1,
                Icon = IconFolder + "meta_third_hit.png" },
            new Spec { Id = IronHeart, Name = "Demir Yürek", Description = "+%{0} azami can", Effect = MetaEffect.MaxHealthPercent,
                Value = 0.04f, Costs = new[] { 225, 350, 500, 700, 925 },
                Tier = 14, Branch = 1, Requires = ThickHide, RequiresLevel = 1,
                Icon = IconFolder + "meta_giant_heart.png" },
            new Spec { Id = WarCry, Name = "Savaş Narası", Description = "+%{0} kılıç hasarı", Effect = MetaEffect.AttackDamagePercent,
                Value = 0.04f, Costs = new[] { 250, 400, 575, 775, 1000 },
                Tier = 15, Branch = 0, Requires = CruelEdge, RequiresLevel = 1, RequiresAlso = IronHeart, RequiresAlsoLevel = 1,
                Icon = UpgradeIconFolder + "upgrade_strength.png" },
            new Spec { Id = HunterEye, Name = "Avcı Gözü", Description = "+%{0} kritik vuruş şansı", Effect = MetaEffect.CritChance,
                Value = 0.02f, Costs = new[] { 275, 425, 600, 800, 1050 },
                Tier = 16, Branch = 0, Requires = WarCry, RequiresLevel = 1,
                Icon = IconFolder + "meta_keen_eye.png" },
            new Spec { Id = SteelSkin, Name = "Çelik Deri", Description = "+{0} zırh", Effect = MetaEffect.Armor,
                Value = 5f, Costs = new[] { 275, 425, 600, 800, 1050 },
                Tier = 16, Branch = 1, Requires = WarCry, RequiresLevel = 1,
                Icon = IconFolder + "meta_stone_skin.png" },
            new Spec { Id = BladeDance, Name = "Kılıç Dansı", Description = "+%{0} saldırı hızı", Effect = MetaEffect.AttackSpeed,
                Value = 0.03f, Costs = new[] { 300, 450, 650, 875, 1125 },
                Tier = 17, Branch = 0, Requires = HunterEye, RequiresLevel = 1,
                Icon = IconFolder + "meta_nimble_body.png" },
            new Spec { Id = DragonScale, Name = "Ejder Pulu", Description = "+{0} zırh", Effect = MetaEffect.Armor,
                Value = 6f, Costs = new[] { 300, 450, 650, 875, 1125 },
                Tier = 17, Branch = 1, Requires = SteelSkin, RequiresLevel = 1,
                Icon = IconFolder + "meta_damage_reduction.png" },
            new Spec { Id = Executioner, Name = "Cellat", Description = "+%{0} kritik hasarı", Effect = MetaEffect.CritDamage,
                Value = 0.12f, Costs = new[] { 325, 500, 700, 950, 1225 },
                Tier = 18, Branch = 0, Requires = BladeDance, RequiresLevel = 1,
                Icon = IconFolder + "meta_shadow_step.png" },
            new Spec { Id = TitanBlood, Name = "Titan Kanı", Description = "+%{0} azami can", Effect = MetaEffect.MaxHealthPercent,
                Value = 0.05f, Costs = new[] { 325, 500, 700, 950, 1225 },
                Tier = 18, Branch = 1, Requires = DragonScale, RequiresLevel = 1,
                Icon = IconFolder + "meta_recovery.png" },
            new Spec { Id = Heroism, Name = "Kahramanlık", Description = "+%{0} kılıç hasarı", Effect = MetaEffect.AttackDamagePercent,
                Value = 0.05f, Costs = new[] { 350, 550, 775, 1025, 1325 },
                Tier = 19, Branch = 0, Requires = Executioner, RequiresLevel = 1, RequiresAlso = TitanBlood, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_master_blade.png" },
            new Spec { Id = DeadlyRhythm, Name = "Ölümcül Ritim", Description = "+%{0} kritik vuruş şansı", Effect = MetaEffect.CritChance,
                Value = 0.03f, Costs = new[] { 375, 575, 800, 1075, 1375 },
                Tier = 20, Branch = 0, Requires = Heroism, RequiresLevel = 1,
                Icon = IconFolder + "meta_roll_tackle.png" },
            new Spec { Id = GraniteBody, Name = "Granit Beden", Description = "%{0} az hasar al", Effect = MetaEffect.DamageReduction,
                Value = 0.02f, Costs = new[] { 375, 575, 800, 1075, 1375 },
                Tier = 20, Branch = 1, Requires = Heroism, RequiresLevel = 1,
                Icon = IconFolder + "meta_thorn_armor.png" },
            new Spec { Id = StormArm, Name = "Fırtına Kolu", Description = "+%{0} saldırı hızı", Effect = MetaEffect.AttackSpeed,
                Value = 0.04f, Costs = new[] { 400, 625, 875, 1150, 1475 },
                Tier = 21, Branch = 0, Requires = DeadlyRhythm, RequiresLevel = 1,
                Icon = IconFolder + "meta_shockwave.png" },
            new Spec { Id = AncientArmor, Name = "Kadim Zırh", Description = "+{0} zırh", Effect = MetaEffect.Armor,
                Value = 8f, Costs = new[] { 400, 625, 875, 1150, 1475 },
                Tier = 21, Branch = 1, Requires = GraniteBody, RequiresLevel = 1,
                Icon = IconFolder + "meta_last_breath.png" },
            new Spec { Id = Legend, Name = "Efsane", Description = "+%{0} kılıç hasarı", Effect = MetaEffect.AttackDamagePercent,
                Value = 0.06f, Costs = new[] { 450, 700, 975, 1300, 1675, 2100 },
                Tier = 22, Branch = 0, Requires = StormArm, RequiresLevel = 1, RequiresAlso = AncientArmor, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_master_blade.png" },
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
                SyncLayout(upgrade, spec, string.IsNullOrEmpty(spec.Requires) ? null : byId[spec.Requires],
                    string.IsNullOrEmpty(spec.RequiresAlso) ? null : byId[spec.RequiresAlso]);
                // Simge sonradan gelebilir (PixelLab): eksikse her kurulumda yeniden denenir.
                if (upgrade.icon == null && !string.IsNullOrEmpty(spec.Icon))
                {
                    upgrade.icon = AssetDatabase.LoadAssetAtPath<Sprite>(spec.Icon);
                    EditorUtility.SetDirty(upgrade);
                }
                if (!catalog.upgrades.Contains(upgrade))
                    catalog.upgrades.Add(upgrade);
            }
            // Ağaçtan kalkan düğümler (SHA-178: Takla dalı) katalogdan çıkar.
            catalog.upgrades.RemoveAll(u => u == null || !byId.ContainsKey(u.id) || byId[u.id] != u);

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        // ---- Büyücü ağacı (SHA-39) ----

        public static string MageFolder(string root) => Folder(root) + "/Mage";
        public static string MageCatalogPath(string root) => MageFolder(root) + "/MetaUpgradeCatalog_Mage.asset";

        /// <summary>
        /// Savaşçıya özel düğümlerin büyücü karşılıkları (savaşçı kimliği → büyücü düğümü). Diğer düğümler aynı kimlikle
        /// kopyalanır: ilerleme kimliğe göre kaydedildiği için ortak düğümler iki sınıfta paylaşılır.
        /// </summary>
        private static readonly Dictionary<string, Spec> MageSwaps = new Dictionary<string, Spec>
        {
            [Attack] = new Spec { Id = "spell_power", Name = "Büyü Gücü", Description = "+%{0} büyü hasarı", Effect = MetaEffect.AttackDamagePercent, Value = 0.06f },
            [ThirdHit] = new Spec { Id = "triple_array", Name = "Üçlü Dizilim", Description = "3 ya da daha çok elementli atış %{0} güçlü", Effect = MetaEffect.TripleCastDamage, Value = 0.1f },
            [WallStrike] = new Spec { Id = "wall_spell", Name = "Duvardan Geçen Büyü", Description = "Püskürtme, ışın ve halka duvarın arkasındakilere de vurur", Effect = MetaEffect.AttackThroughWalls, Value = 1f },
            [BloodLeech] = new Spec { Id = "soul_leech", Name = "Ruh Emici", Description = "Tepkime hasarının %{0} kadarı can yenilersin", Effect = MetaEffect.ReactionLifesteal, Value = 0.1f },
            [Shockwave] = new Spec { Id = "reaction_wave", Name = "Tepkime Dalgası", Description = "Tepkime çevresine hasarının %{0} kadarıyla dalga yollar", Effect = MetaEffect.ReactionWave, Value = 0.5f },
            [MasterBlade] = new Spec { Id = "master_staff", Name = "Usta Asa", Description = "+%{0} büyü hasarı", Effect = MetaEffect.AttackDamagePercent, Value = 0.07f },
            // SHA-90: savaşçının can, zırh ve takla düğümlerinin büyücü mekanikleri.
            [Health] = new Spec { Id = "mana_ward", Name = "Mana Kalkanı", Description = "{1} sn hasar almazsan {0} puanlık kalkan dolar", Effect = MetaEffect.ManaWard, Value = 4f },
            [DamageReduction] = new Spec { Id = "earth_armor", Name = "Toprak Zırhı", Description = "Toprak elementli atıştan sonra {1} sn %{0} az hasar al", Effect = MetaEffect.EarthArmor, Value = 0.07f },
            [Recovery] = new Spec { Id = "water_mend", Name = "Su Şifası", Description = "Su elementli her atış {0} can yeniler", Effect = MetaEffect.WaterMend, Value = 1f },
            [LastBreath] = new Spec { Id = "echo_escape", Name = "Yankı Kaçışı", Description = "Bölüm başına bir ölümcül vuruşu savuşturur; yerinde Yankı hayaleti kalır", Effect = MetaEffect.EchoEscape, Value = 1f },
            [SecondWind] = new Spec { Id = "crystal_cocoon", Name = "Kristal Koza", Description = "Can %{1} altına inince Mana Kalkanı dolar ve {2} sn içinde %{0} iyileşirsin", Effect = MetaEffect.SecondWind, Value = 0.15f },
            [StoneSkin] = new Spec { Id = "crystal_ward", Name = "Kristal Kalkan", Description = "Mana Kalkanı +{0} puan", Effect = MetaEffect.ManaWard, Value = 4f },
            [LuckyEscape] = new Spec { Id = "lucky_blink", TextId = "gold_magnet", Name = "Altın Mıknatısı", Description = "Paralar +{0} birim uzaktan sana uçar, her para {1} can yeniler", Effect = MetaEffect.GoldMagnet, Value = 2f },
        };

        /// <summary>
        /// Sınıftan bağımsız düğümlerin büyücüdeki adı (SHA-90): etki ve kimlik aynı kalır (ilerleme savaşçıyla ortak), yalnızca
        /// yazılar (meta.&lt;TextId&gt;) ve simge (meta_&lt;TextId&gt;.png) büyücüye özel.
        /// </summary>
        private static readonly Dictionary<string, Spec> MageRenames = new Dictionary<string, Spec>
        {
            [Treasure] = new Spec { TextId = "alchemist", Name = "Simyacı", Description = "+%{0} altın" },
            [Prepared] = new Spec { TextId = "prepared_apprentice", Name = "Hazırlıklı Çırak", Description = "Run'a +{0} rastgele parşömenle başla" },
            [LuckyChest] = new Spec { TextId = "star_fortune", Name = "Yıldız Falı", Description = "Sandıkta %{0} şansla fazladan bir seçenek" },
            [SecretSense] = new Spec { TextId = "secret_rune", Name = "Gizli Rün", Description = "Gizli duvarlar haritada görünür" },
            [Oracle] = new Spec { TextId = "oracle_crystal", Name = "Kâhin Kristali", Description = "Sandık seçimini bölümde {0} kez yeniden at" },
            [GoldScent] = new Spec { TextId = "gold_alchemy", Name = "Altın Simya", Description = "+%{0} altın" },
            [WindStride] = new Spec { TextId = "breeze", Name = "Esinti", Description = "+%{0} hareket hızı" },
            [KeenEye] = new Spec { TextId = "star_eye", Name = "Yıldız Gözü", Description = "+%{0} kritik vuruş şansı" },
            [GiantHeart] = new Spec { TextId = "star_heart", Name = "Yıldız Yürek", Description = "+%{0} azami can" },
            // SHA-256: hasar düğümleri büyücüde büyü hasarı der (etki aynı: saldırı / büyü hasarı çarpanı).
            [WarCry] = new Spec { TextId = "arcane_surge", Name = "Büyü Seli", Description = "+%{0} büyü hasarı", Icon = IconFolder + "meta_spell_power.png" },
            [Heroism] = new Spec { TextId = "archmage", Name = "Başbüyücü", Description = "+%{0} büyü hasarı", Icon = IconFolder + "meta_master_staff.png" },
            [Legend] = new Spec { TextId = "legend_mage", Name = "Efsanevi Büyücü", Description = "+%{0} büyü hasarı", Icon = IconFolder + "meta_master_staff.png" },
        };

        /// <summary>
        /// Büyücünün temel canı savaşçınınkinden az (75/100): ortak can düğümleri büyücü ağacında bu oranda verir ki Kamp
        /// canı büyücüyü oransal olarak fazla büyütmesin (SHA-44 denge analizi). Hasar düğümleri de temel hasara göre
        /// (4/10): Büyü Gücü 0,4, Usta Asa 1,2.
        /// </summary>
        public const float MageHealthScale = 0.75f;

        /// <summary>Büyücünün ağacı: savaşçınınkiyle aynı yapı; 12 düğüm büyücüye özel, kalanlar aynı kimlikle (ortak).</summary>
        public static MetaUpgradeCatalog GetOrCreateMageCatalog(string root)
        {
            SandboxSceneBuilder.EnsureFolder(MageFolder(root));
            var catalog = AssetDatabase.LoadAssetAtPath<MetaUpgradeCatalog>(MageCatalogPath(root));
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<MetaUpgradeCatalog>();
                AssetDatabase.CreateAsset(catalog, MageCatalogPath(root));
            }
            catalog.classId = PlayerUpgrades.MageClassId;

            var specs = new List<Spec>();
            var idOf = new Dictionary<string, string>();
            foreach (var warrior in Specs)
            {
                var spec = warrior;
                if (MageSwaps.TryGetValue(warrior.Id, out var swap))
                {
                    spec.Id = swap.Id;
                    spec.TextId = swap.TextId;
                    spec.Name = swap.Name;
                    spec.Description = swap.Description;
                    spec.Effect = swap.Effect;
                    spec.Value = swap.Value;
                    spec.Icon = IconFolder + "meta_" + (string.IsNullOrEmpty(swap.TextId) ? swap.Id : swap.TextId) + ".png";
                }
                else
                {
                    if (MageRenames.TryGetValue(warrior.Id, out var rename))
                    {
                        spec.TextId = rename.TextId;
                        spec.Name = rename.Name;
                        spec.Description = rename.Description;
                        // Büyücü simgesi yoksa (SHA-256 düğümleri) savaşçınınki kalır.
                        var mageIcon = IconFolder + "meta_" + rename.TextId + ".png";
                        if (System.IO.File.Exists(mageIcon))
                            spec.Icon = mageIcon;
                        else if (!string.IsNullOrEmpty(rename.Icon))
                            spec.Icon = rename.Icon;
                    }
                    if (spec.Effect == MetaEffect.MaxHealth)
                        spec.Value *= MageHealthScale;
                }
                idOf[warrior.Id] = spec.Id;
                specs.Add(spec);
            }
            var byId = new Dictionary<string, MetaUpgradeDefinition>();
            foreach (var spec in specs)
                byId[spec.Id] = GetOrCreate(root, spec, MageFolder(root));
            foreach (var spec in specs)
            {
                var upgrade = byId[spec.Id];
                SyncLayout(upgrade, spec, string.IsNullOrEmpty(spec.Requires) ? null : byId[idOf[spec.Requires]],
                    string.IsNullOrEmpty(spec.RequiresAlso) ? null : byId[idOf[spec.RequiresAlso]]);
                if (!string.IsNullOrEmpty(spec.TextId) && upgrade.textId != spec.TextId)
                {
                    upgrade.textId = spec.TextId;
                    EditorUtility.SetDirty(upgrade);
                }
                // Büyücü simgesi gelince (PixelLab) savaşçınınkinin yerini alır.
                var icon = string.IsNullOrEmpty(spec.Icon) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(spec.Icon);
                if (icon != null && upgrade.icon != icon)
                {
                    upgrade.icon = icon;
                    EditorUtility.SetDirty(upgrade);
                }
                if (!catalog.upgrades.Contains(upgrade))
                    catalog.upgrades.Add(upgrade);
            }
            // Büyücüye özel karşılığı gelen eski ortak düğümler ağaçtan çıkar.
            catalog.upgrades.RemoveAll(u => u == null || !byId.ContainsKey(u.id) || byId[u.id] != u);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        /// <summary>
        /// Ağaç yapısı (sıra, kol, ön koşullar ve seviyeleri) her kurulumda tanıma eşitlenir (SHA-185: ağaç tek gövdeye
        /// geçti). Fiyat ve değer gibi ayarlara dokunulmaz.
        /// </summary>
        private static void SyncLayout(MetaUpgradeDefinition upgrade, Spec spec, MetaUpgradeDefinition requires,
            MetaUpgradeDefinition requiresAlso)
        {
            var level = requires != null ? spec.RequiresLevel : upgrade.requiresLevel;
            var alsoLevel = requiresAlso != null ? spec.RequiresAlsoLevel : 0;
            if (upgrade.tier == spec.Tier && upgrade.branch == spec.Branch && upgrade.requires == requires &&
                upgrade.requiresAlso == requiresAlso && upgrade.requiresLevel == level && upgrade.requiresAlsoLevel == alsoLevel)
                return;
            upgrade.tier = spec.Tier;
            upgrade.branch = spec.Branch;
            upgrade.requires = requires;
            upgrade.requiresLevel = level;
            upgrade.requiresAlso = requiresAlso;
            upgrade.requiresAlsoLevel = alsoLevel;
            EditorUtility.SetDirty(upgrade);
        }

        private static MetaUpgradeDefinition GetOrCreate(string root, Spec spec, string folder = null)
        {
            var path = $"{folder ?? Folder(root)}/Meta_{spec.Id}.asset";
            var upgrade = AssetDatabase.LoadAssetAtPath<MetaUpgradeDefinition>(path);
            if (upgrade != null)
                return upgrade;

            upgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            upgrade.id = spec.Id;
            upgrade.textId = spec.TextId ?? string.Empty;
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
