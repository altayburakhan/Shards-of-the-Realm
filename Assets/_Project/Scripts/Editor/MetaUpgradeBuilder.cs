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
            /// <summary>Yazı anahtarı (meta.&lt;TextId&gt;.name); boşsa Id.</summary>
            public string TextId;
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
            new Spec { Id = LuckyEscape, Name = "Şanslı Kaçış", Description = "Düşman vuruşunu taklayla atlatınca {1} sn içindeki öldürmeler +{0} altın",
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
                Value = 40f, Costs = new[] { 150, 250, 375, 525, 700 }, Branch = 0, Tier = 3,
                Requires = LastBreath, RequiresLevel = 1, RequiresAlso = SecondWind, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_giant_heart.png" },
            new Spec { Id = StoneSkin, Name = "Taş Beden", Description = "%{0} az hasar al", Effect = MetaEffect.DamageReduction,
                Value = 0.03f, Costs = new[] { 150, 250, 375, 525, 700 }, Branch = 0, Tier = 3,
                Requires = SecondWind, RequiresLevel = 1, RequiresAlso = BloodLeech, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_stone_skin.png" },
            new Spec { Id = MasterBlade, Name = "Usta Kılıç", Description = "+{0} kılıç hasarı", Effect = MetaEffect.AttackDamage,
                Value = 3f, Costs = new[] { 175, 275, 400, 550, 725, 925 }, Branch = 1, Tier = 3,
                Requires = BloodLeech, RequiresLevel = 1, RequiresAlso = Shockwave, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_master_blade.png" },
            new Spec { Id = KeenEye, Name = "Keskin Göz", Description = "+%{0} kritik vuruş şansı", Effect = MetaEffect.CritChance,
                Value = 0.03f, Costs = new[] { 150, 250, 375, 525, 700 }, Branch = 1, Tier = 3,
                Requires = Shockwave, RequiresLevel = 1, RequiresAlso = SecretSense, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_keen_eye.png" },
            new Spec { Id = GoldScent, Name = "Altın Kokusu", Description = "+%{0} altın", Effect = MetaEffect.GoldBonus,
                Value = 0.15f, Costs = new[] { 150, 250, 375, 525, 700 }, Branch = 2, Tier = 3,
                Requires = SecretSense, RequiresLevel = 1, RequiresAlso = Oracle, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_gold_scent.png" },
            new Spec { Id = WindStride, Name = "Rüzgâr Adımı", Description = "+%{0} hareket hızı", Effect = MetaEffect.MoveSpeed,
                Value = 0.04f, Costs = new[] { 150, 250, 375, 525, 700 }, Branch = 2, Tier = 3,
                Requires = Oracle, RequiresLevel = 1, RequiresAlso = LuckyEscape, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_wind_stride.png" },
            new Spec { Id = SwiftHand, Name = "Seri El", Description = "+%{0} saldırı hızı", Effect = MetaEffect.AttackSpeed,
                Value = 0.05f, Costs = new[] { 150, 250, 375, 525, 700 }, Branch = 3, Tier = 3,
                Requires = LuckyEscape, RequiresLevel = 1, RequiresAlso = ShadowStep, RequiresAlsoLevel = 1,
                Icon = IconFolder + "meta_swift_hand.png" },
            new Spec { Id = NimbleBody, Name = "Çevik Beden", Description = "Yuvarlanma bekleme -{0} sn", Effect = MetaEffect.DodgeCooldown,
                Value = -0.1f, Costs = new[] { 150, 275, 425, 600 }, Branch = 3, Tier = 3,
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

        // ---- Büyücü ağacı (SHA-39) ----

        public static string MageFolder(string root) => Folder(root) + "/Mage";
        public static string MageCatalogPath(string root) => MageFolder(root) + "/MetaUpgradeCatalog_Mage.asset";

        /// <summary>
        /// Savaşçıya özel düğümlerin büyücü karşılıkları (savaşçı kimliği → büyücü düğümü). Diğer düğümler aynı kimlikle
        /// kopyalanır: ilerleme kimliğe göre kaydedildiği için ortak düğümler iki sınıfta paylaşılır.
        /// </summary>
        private static readonly Dictionary<string, Spec> MageSwaps = new Dictionary<string, Spec>
        {
            [Attack] = new Spec { Id = "spell_power", Name = "Büyü Gücü", Description = "+{0} büyü hasarı", Effect = MetaEffect.AttackDamage, Value = 0.4f },
            [ThirdHit] = new Spec { Id = "triple_array", Name = "Üçlü Dizilim", Description = "3 ya da daha çok elementli atış %{0} güçlü", Effect = MetaEffect.TripleCastDamage, Value = 0.1f },
            [WallStrike] = new Spec { Id = "wall_spell", Name = "Duvardan Geçen Büyü", Description = "Püskürtme, ışın ve halka duvarın arkasındakilere de vurur", Effect = MetaEffect.AttackThroughWalls, Value = 1f },
            [BloodLeech] = new Spec { Id = "soul_leech", Name = "Ruh Emici", Description = "Tepkime hasarının %{0} kadarı can yenilersin", Effect = MetaEffect.ReactionLifesteal, Value = 0.1f },
            [Shockwave] = new Spec { Id = "reaction_wave", Name = "Tepkime Dalgası", Description = "Tepkime çevresine hasarının %{0} kadarıyla dalga yollar", Effect = MetaEffect.ReactionWave, Value = 0.5f },
            [MasterBlade] = new Spec { Id = "master_staff", Name = "Usta Asa", Description = "+{0} büyü hasarı", Effect = MetaEffect.AttackDamage, Value = 1.2f },
            [Roll] = new Spec { Id = "blink_master", Name = "Işınlanma Ustası", Description = "Işınlanma bekleme -{0} sn", Effect = MetaEffect.DodgeCooldown, Value = -0.2f },
            [RollGuard] = new Spec { Id = "echo_time", Name = "Uzun Yankı", Description = "Yankı hayaleti +{0} sn kalır", Effect = MetaEffect.EchoDuration, Value = 0.5f },
            [RollTackle] = new Spec { Id = "blink_strike", Name = "Işınlanma Darbesi", Description = "Işınlandığın yoldaki düşmanlara {0} hasar", Effect = MetaEffect.BlinkPathDamage, Value = 5f },
            [BlastRoll] = new Spec { Id = "blink_blast", Name = "Patlayan Varış", Description = "Işınlanınca vardığın yerde {0} hasarlık patlama", Effect = MetaEffect.DodgeBlast, Value = 10f },
            [ShadowStep] = new Spec { Id = "shadow_blink", Name = "Gölge Geçiş", Description = "Işınlandıktan sonra {0} sn içindeki ilk büyü kesin kritik", Effect = MetaEffect.DodgeCrit, Value = 1f },
            [NimbleBody] = new Spec { Id = "swift_blink", Name = "Çevik Ruh", Description = "Işınlanma bekleme -{0} sn", Effect = MetaEffect.DodgeCooldown, Value = -0.1f },
            // SHA-90: savaşçının can, zırh ve takla düğümlerinin büyücü mekanikleri.
            [Health] = new Spec { Id = "mana_ward", Name = "Mana Kalkanı", Description = "{1} sn hasar almazsan {0} puanlık kalkan dolar", Effect = MetaEffect.ManaWard, Value = 4f },
            [DamageReduction] = new Spec { Id = "earth_armor", Name = "Toprak Zırhı", Description = "Toprak elementli atıştan sonra {1} sn %{0} az hasar al", Effect = MetaEffect.EarthArmor, Value = 0.07f },
            [Recovery] = new Spec { Id = "water_mend", Name = "Su Şifası", Description = "Su elementli her atış {0} can yeniler", Effect = MetaEffect.WaterMend, Value = 1f },
            [LastBreath] = new Spec { Id = "echo_escape", Name = "Yankı Kaçışı", Description = "Bölüm başına bir ölümcül vuruşu savuşturur; yerinde Yankı hayaleti kalır", Effect = MetaEffect.EchoEscape, Value = 1f },
            [SecondWind] = new Spec { Id = "crystal_cocoon", Name = "Kristal Koza", Description = "Can %{1} altına inince Mana Kalkanı dolar ve {2} sn içinde %{0} iyileşirsin", Effect = MetaEffect.SecondWind, Value = 0.15f },
            [StoneSkin] = new Spec { Id = "crystal_ward", Name = "Kristal Kalkan", Description = "Mana Kalkanı +{0} puan", Effect = MetaEffect.ManaWard, Value = 2f },
            [LuckyEscape] = new Spec { Id = "lucky_blink", Name = "Şanslı Işınlanma", Description = "Düşman vuruşunu ışınlanarak atlatınca {1} sn içindeki öldürmeler +{0} altın", Effect = MetaEffect.DodgeGold, Value = 1f },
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
            [SwiftHand] = new Spec { TextId = "quick_word", Name = "Hızlı Söz", Description = "+%{0} atış hızı" },
            [GiantHeart] = new Spec { TextId = "star_heart", Name = "Yıldız Yürek", Description = "+{0} azami can" },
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
                    spec.Name = swap.Name;
                    spec.Description = swap.Description;
                    spec.Effect = swap.Effect;
                    spec.Value = swap.Value;
                    spec.Icon = IconFolder + "meta_" + swap.Id + ".png";
                }
                else
                {
                    if (MageRenames.TryGetValue(warrior.Id, out var rename))
                    {
                        spec.TextId = rename.TextId;
                        spec.Name = rename.Name;
                        spec.Description = rename.Description;
                        spec.Icon = IconFolder + "meta_" + rename.TextId + ".png";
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
                // Ön koşul eksikse ya da büyücüye özel karşılığı gelen eski düğümü gösteriyorsa düzeltilir (seviye korunur).
                if (!string.IsNullOrEmpty(spec.Requires) && upgrade.requires != byId[idOf[spec.Requires]])
                {
                    if (upgrade.requires == null)
                        upgrade.requiresLevel = spec.RequiresLevel;
                    upgrade.requires = byId[idOf[spec.Requires]];
                    EditorUtility.SetDirty(upgrade);
                }
                if (!string.IsNullOrEmpty(spec.RequiresAlso) && upgrade.requiresAlso != byId[idOf[spec.RequiresAlso]])
                {
                    if (upgrade.requiresAlso == null)
                        upgrade.requiresAlsoLevel = spec.RequiresAlsoLevel;
                    upgrade.requiresAlso = byId[idOf[spec.RequiresAlso]];
                    EditorUtility.SetDirty(upgrade);
                }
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
