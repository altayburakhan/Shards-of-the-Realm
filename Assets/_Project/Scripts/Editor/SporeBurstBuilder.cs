using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Spor Patlaması (SHA-286): Tapınak Kristali tamamlanınca sandıklarda çıkan genel yetenek. Üç kademe; ölen düşmanın
    /// bulut bırakma şansı ve zehir artar, son kademede bulut büyür. Puf kareleri hayalet pufundan Resources'a kopyalanır
    /// (yetenek oyuncuya çalışırken eklenir, sahnede bağlanacak yeri yok). Simge: Tools/ui_art/spore_burst_icon.py.
    /// CrystalShardsBuilder.Apply çağırır.
    /// </summary>
    public static class SporeBurstBuilder
    {
        public const string UpgradeId = "spore_burst";
        public const string PuffSource = "Assets/_Project/Art/Characters/Effects/GhostPuff";
        public const string PuffTarget = "Assets/_Project/Resources/" + SporeBurst.PuffFramesPath;

        private static UpgradeTier Tier(string key, params StatModifier[] modifiers) =>
            new UpgradeTier { description = Loc("upgrade." + UpgradeId + "." + key), modifiers = new List<StatModifier>(modifiers) };

        private static StatModifier Add(PlayerStat stat, float value) => StatModifier.Add(stat, value);

        /// <summary>Asset'teki yedek açıklama: tr.txt'deki metin (oyunda dil dosyası kullanılır).</summary>
        private static string Loc(string key)
        {
            var path = Core.Localization.Loc.FilePath(Core.Localization.Loc.DefaultLanguage);
            var table = System.IO.File.Exists(path)
                ? Core.Localization.Loc.Parse(System.IO.File.ReadAllText(path))
                : new Dictionary<string, string>();
            return table.TryGetValue(key, out var text) ? text : key;
        }

        public static UpgradeDefinition EnsureUpgrade()
        {
            CopyPuffFrames();
            var path = $"{DungeonSceneBuilder.UpgradeFolder}/{UpgradeId}.asset";
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
            var isNew = upgrade == null;
            if (isNew)
            {
                upgrade = UpgradeDefinition.Create(UpgradeId, "Spor Patlaması");
                AssetDatabase.CreateAsset(upgrade, path);
            }
            upgrade.displayName = "Spor Patlaması";
            upgrade.category = UpgradeCategory.General;
            upgrade.classId = string.Empty;
            upgrade.subclass = string.Empty;
            upgrade.effect = UpgradeEffect.SporeBurst;
            upgrade.requiredTablet = CrystalShards.TempleTablet;
            // Değerler yalnızca ilk kurulumda: sonra Inspector'dan yapılan ayar korunur.
            if (isNew)
            {
                upgrade.modifiers.Clear();
                upgrade.tiers = new List<UpgradeTier>
                {
                    Tier("tier1", Add(PlayerStat.SporeBurstChance, 0.25f), Add(PlayerStat.SporeBurstDamage, 0.2f)),
                    Tier("tier2", Add(PlayerStat.SporeBurstChance, 0.4f), Add(PlayerStat.SporeBurstDamage, 0.25f)),
                    Tier("tier3", Add(PlayerStat.SporeBurstChance, 0.6f), Add(PlayerStat.SporeBurstDamage, 0.3f),
                        Add(PlayerStat.SporeBurstRadius, 0.6f)),
                };
                upgrade.description = upgrade.tiers[0].description;
            }
            if (upgrade.icon == null)
            {
                AssetDatabase.ImportAsset(DungeonSceneBuilder.UpgradeIconPath(UpgradeId));
                upgrade.icon = SandboxSceneBuilder.LoadSprite(DungeonSceneBuilder.UpgradeIconPath(UpgradeId));
            }
            upgrade.Validate();
            EditorUtility.SetDirty(upgrade);
            AssetDatabase.SaveAssetIfDirty(upgrade);
            return upgrade;
        }

        /// <summary>Hayalet pufu karelerini Resources'a kopyalar (yoksa; içe aktarma ayarları kopyayla gelir).</summary>
        private static void CopyPuffFrames()
        {
            if (!AssetDatabase.IsValidFolder(PuffTarget))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources/Effects"))
                    AssetDatabase.CreateFolder("Assets/_Project/Resources", "Effects");
                AssetDatabase.CreateFolder("Assets/_Project/Resources/Effects", "SporeBurst");
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PuffSource }))
            {
                var source = AssetDatabase.GUIDToAssetPath(guid);
                var target = PuffTarget + "/" + System.IO.Path.GetFileName(source);
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(target) == null)
                    AssetDatabase.CopyAsset(source, target);
            }
        }
    }
}
