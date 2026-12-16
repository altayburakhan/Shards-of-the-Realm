using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Genel yükseltmelerin büyücü karşılıkları (SHA-35): kılıca bağlı genel yükseltmeler (Güç, Seri Kılıç) yalnızca
    /// savaşçıya çıkar; büyücüye aynı değerlerle Büyü Gücü (büyü hasarı) ve Hızlı Söz (atış hızı) çıkar. Diğer genel
    /// yükseltmeler (Çeviklik, Dayanıklılık, Keskin Göz, İyileşme, Fiziksel Direnç) iki sınıfta da aynıdır.
    /// Büyücü karşılığı ilk kurulurken savaşçınınkinin o anki değerleri kopyalanır; sonra Unity'deki ayarlar korunur.
    /// Büyücünün alt dalları: Rünbilimci (SHA-36: büyünün biçimi), Elementçi (SHA-37: türetme ve tepkimeler). Kademe değerleri yalnızca asset ilk kurulurken (ya da
    /// resetValues ile) yazılır; açıklamalar tr.txt'den ({0}, {1}... kademenin değerleri, yazıldıkları sırayla).
    /// </summary>
    public static class MageUpgradesBuilder
    {
        /// <summary>(savaşçı yükseltmesi, büyücü karşılığı, yedek ad ve açıklama; oyunda tr.txt'deki kullanılır).</summary>
        public static readonly (string warrior, string mage, string name, string description)[] Counterparts =
        {
            ("strength", "spell_power", "Büyü Gücü", "Element büyüsü, tepkime, yanık ve zehir hasarı +%{0}"),
            ("quick_blade", "quick_word", "Hızlı Söz", "Atış hızı +%{0}"),
        };

        public const string Runesmith = "Runesmith";

        /// <summary>
        /// Büyücünün her sandık kartı iki alt sınıftan birine ait (SHA-216): Büyü Gücü Elementçi'nin, Hızlı Söz
        /// Rünbilimci'nin; kartın köşesinde o alt sınıfın arması görünür.
        /// </summary>
        public static string SubclassOfCounterpart(string mageId) => mageId == "quick_word" ? Runesmith : Elementalist;
        public const string Elementalist = "Elementalist";

        /// <summary>3. seviye görselleri (SHA-260).</summary>
        private static readonly Dictionary<string, MasteryVisual> MasteryOf = new Dictionary<string, MasteryVisual>
        {
            { "crimson_ember", MasteryVisual.EmberRise },
            { "swamp_spirit", MasteryVisual.SwampPool },
            { "storm_heart", MasteryVisual.StormCrackle },
            { "delay_rune", MasteryVisual.DelayRune },
            { "alchemy", MasteryVisual.AlchemySigil },
            { "orbit", MasteryVisual.OrbitMotes },
            { "mirror_rune", MasteryVisual.MirrorEcho },
            { "ricochet", MasteryVisual.RicochetSpark },
            { "fork", MasteryVisual.StaffFork },
            { "wide_bar", MasteryVisual.ElementPips },
        };

        private static string PathOf(string id) => $"{DungeonSceneBuilder.UpgradeFolder}/{id}.asset";

        private static Dictionary<string, string> turkish;
        private static bool overwrite;

        private static string T(string key)
        {
            if (turkish == null)
            {
                var path = Core.Localization.Loc.FilePath(Core.Localization.Loc.DefaultLanguage);
                turkish = System.IO.File.Exists(path)
                    ? Core.Localization.Loc.Parse(System.IO.File.ReadAllText(path))
                    : new Dictionary<string, string>();
            }
            return turkish.TryGetValue("upgrade." + key, out var text) ? text : key;
        }

        private static UpgradeTier Tier(string description, params StatModifier[] modifiers) =>
            new UpgradeTier { description = description, modifiers = new List<StatModifier>(modifiers) };

        private static StatModifier Add(PlayerStat stat, float value) => StatModifier.Add(stat, value);

        /// <summary>Rünbilimci'nin tier'lı yükseltmeleri (Gelisim_Listesi.txt).</summary>
        private static void ApplyRunesmith()
        {
            Tiered("fork", "Çatallanma", Runesmith,
                Tier(T("fork.tier1"), Add(PlayerStat.ForkCount, 1f)),
                Tier(T("fork.tier2"), Add(PlayerStat.ForkCount, 2f)),
                Tier(T("fork.tier3"), Add(PlayerStat.ForkCount, 2f), Add(PlayerStat.ForkSplit, 2f)));
            Tiered("ricochet", "Sekme", Runesmith,
                Tier(T("ricochet.tier1"), Add(PlayerStat.BounceCount, 1f)),
                Tier(T("ricochet.tier2"), Add(PlayerStat.BounceCount, 2f), Add(PlayerStat.BounceDamage, 0.15f)),
                Tier(T("ricochet.tier3"), Add(PlayerStat.BounceCount, 3f), Add(PlayerStat.BounceDamage, 0.15f),
                    Add(PlayerStat.BounceEnemies, 1f)));
            Tiered("orbit", "Yörünge", Runesmith,
                Tier(T("orbit.tier1"), Add(PlayerStat.OrbitOrbs, 1f), Add(PlayerStat.OrbitSeconds, 3f)),
                Tier(T("orbit.tier2"), Add(PlayerStat.OrbitOrbs, 2f), Add(PlayerStat.OrbitSeconds, 3f)),
                Tier(T("orbit.tier3"), Add(PlayerStat.OrbitOrbs, 3f), Add(PlayerStat.OrbitSeconds, 3f),
                    Add(PlayerStat.OrbitLaunch, 1f)));
            Tiered("delay_rune", "Gecikme", Runesmith,
                Tier(T("delay_rune.tier1"), Add(PlayerStat.DelaySeconds, 1f), Add(PlayerStat.DelayDamage, 0.4f)),
                Tier(T("delay_rune.tier2"), Add(PlayerStat.DelayDamage, 0.4f), Add(PlayerStat.DelayMines, 1f)),
                Tier(T("delay_rune.tier3"), Add(PlayerStat.DelayDamage, 0.4f), Add(PlayerStat.DelayMines, 3f),
                    Add(PlayerStat.DelayLinkDamage, 0.3f)));
            Tiered("mirror_rune", "Ayna Rünü", Runesmith,
                Tier(T("mirror_rune.tier1"), Add(PlayerStat.MirrorSeconds, 1f)),
                Tier(T("mirror_rune.tier2"), Add(PlayerStat.MirrorSeconds, 1f), Add(PlayerStat.MirrorGhosts, 2f)),
                Tier(T("mirror_rune.tier3"), Add(PlayerStat.MirrorSeconds, 1f), Add(PlayerStat.MirrorGhosts, 2f),
                    Add(PlayerStat.MirrorFinale, 3f)));
        }

        /// <summary>Elementçi'nin tier'lı yükseltmeleri (SHA-37).</summary>
        private static void ApplyElementalist()
        {
            Tiered("wide_bar", "Geniş Çubuk", Elementalist,
                Tier(T("wide_bar.tier1"), Add(PlayerStat.BarCapacity, 1f)),
                Tier(T("wide_bar.tier2"), Add(PlayerStat.BarCapacity, 2f)),
                Tier(T("wide_bar.tier3"), Add(PlayerStat.BarCapacity, 2f), Add(PlayerStat.FullBarDamage, 0.25f)));
            Tiered("alchemy", "Simya", Elementalist,
                Tier(T("alchemy.tier1"), Add(PlayerStat.TripleDerive, 1f)),
                Tier(T("alchemy.tier2"), Add(PlayerStat.TripleDerive, 1f), Add(PlayerStat.DerivedDamageBonus, 0.2f)),
                Tier(T("alchemy.tier3"), Add(PlayerStat.TripleDerive, 1f), Add(PlayerStat.DerivedDamageBonus, 0.2f),
                    Add(PlayerStat.TripleDamageBonus, 0.4f), Add(PlayerStat.TripleEcho, 1f)));
            Tiered("crimson_ember", "Kızıl Kor", Elementalist,
                Tier(T("crimson_ember.tier1"), Add(PlayerStat.BurnStacks, 2f)),
                Tier(T("crimson_ember.tier2"), Add(PlayerStat.BurnStacks, 3f), Add(PlayerStat.BurnSpread, 1f)),
                Tier(T("crimson_ember.tier3"), Add(PlayerStat.BurnStacks, 3f), Add(PlayerStat.BurnSpread, 1f),
                    Add(PlayerStat.BurnBlast, 1f)));
            Tiered("swamp_spirit", "Bataklık Ruhu", Elementalist,
                Tier(T("swamp_spirit.tier1"), Add(PlayerStat.PoisonMarkSeconds, 8f)),
                Tier(T("swamp_spirit.tier2"), Add(PlayerStat.PoisonMarkSeconds, 8f), Add(PlayerStat.PoisonVulnerability, 0.15f)),
                Tier(T("swamp_spirit.tier3"), Add(PlayerStat.PoisonMarkSeconds, 8f), Add(PlayerStat.PoisonVulnerability, 0.15f),
                    Add(PlayerStat.PoisonPuddle, 1f)));
            Tiered("storm_heart", "Fırtına Kalbi", Elementalist,
                Tier(T("storm_heart.tier1"), Add(PlayerStat.ChainBonusJumps, 1f)),
                Tier(T("storm_heart.tier2"), Add(PlayerStat.ChainBonusJumps, 2f), Add(PlayerStat.ChainCharge, 1f)),
                Tier(T("storm_heart.tier3"), Add(PlayerStat.ChainBonusJumps, 2f), Add(PlayerStat.ChainCharge, 1f),
                    Add(PlayerStat.ChainGrowth, 0.1f)));
        }

        private static void Tiered(string id, string displayName, string subclass, params UpgradeTier[] tiers)
        {
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf(id));
            var isNew = upgrade == null;
            if (isNew)
            {
                upgrade = UpgradeDefinition.Create(id, displayName);
                AssetDatabase.CreateAsset(upgrade, PathOf(id));
            }
            upgrade.displayName = displayName;
            upgrade.category = UpgradeCategory.Class;
            upgrade.classId = PlayerUpgrades.MageClassId;
            upgrade.subclass = subclass;
            if (MasteryOf.TryGetValue(id, out var mastery))
                upgrade.masteryVisual = mastery;
            if (isNew || overwrite)
            {
                upgrade.modifiers.Clear();
                upgrade.tiers = new List<UpgradeTier>(tiers);
                upgrade.description = tiers[0].description;
            }
            if (upgrade.icon == null)
                upgrade.icon = AssetDatabase.LoadAssetAtPath<Sprite>(DungeonSceneBuilder.UpgradeIconPath(id));
            upgrade.Validate();
            EditorUtility.SetDirty(upgrade);
        }

        public static void Apply(bool resetValues = false)
        {
            overwrite = resetValues;
            turkish = null;
            ApplyRunesmith();
            ApplyElementalist();
            foreach (var (warriorId, mageId, name, description) in Counterparts)
            {
                var warrior = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf(warriorId));
                if (warrior == null)
                    continue;
                if (warrior.classId != PlayerUpgrades.WarriorClassId)
                {
                    warrior.classId = PlayerUpgrades.WarriorClassId;
                    EditorUtility.SetDirty(warrior);
                }

                var mage = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf(mageId));
                if (mage == null)
                {
                    mage = UpgradeDefinition.Create(mageId, name);
                    mage.modifiers = new List<StatModifier>(warrior.modifiers);
                    mage.maxStacks = warrior.maxStacks;
                    mage.description = description;
                    AssetDatabase.CreateAsset(mage, PathOf(mageId));
                }
                mage.category = UpgradeCategory.General;
                mage.classId = PlayerUpgrades.MageClassId;
                mage.subclass = SubclassOfCounterpart(mageId);
                if (mage.icon == null)
                    mage.icon = AssetDatabase.LoadAssetAtPath<Sprite>(DungeonSceneBuilder.UpgradeIconPath(mageId));
                mage.Validate();
                EditorUtility.SetDirty(mage);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
