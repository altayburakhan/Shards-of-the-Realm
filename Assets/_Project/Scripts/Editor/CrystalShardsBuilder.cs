using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Kristal Parçaları: boss'lara parça sıralarını yazar (Deli Asker 0, Dev Minotor 1; son boss 2 henüz yok), tabletin
    /// açtığı temel özelliği (Fiziksel Direnç) kurar ve tablet çizimlerini yükler. Sahne kurucuları çağırır.
    /// Çizimler: Tools/ui_art/shard_tablet.py (PixelLab tabletini üç parçaya böler) -> Art/UI/Shards.
    /// </summary>
    public static class CrystalShardsBuilder
    {
        public const string Folder = "Assets/_Project/Art/UI/Shards";
        public const string RewardUpgradeId = "physical_resistance";
        /// <summary>Fiziksel Direnç: her alış vuruş hasarını %3 azaltır, en fazla 10 kez.</summary>
        public const float ResistancePerStack = 0.03f;
        public const int ResistanceStacks = 10;

        public static string TabletPath(string tablet, string part) => $"{Folder}/tablet_{tablet}_{part}.png";

        public static void Apply()
        {
            SetBossShard("Assets/_Project/Data/Bosses/MadSoldier.asset", 0);
            SetBossShard("Assets/_Project/Data/Bosses/Minotaur.asset", 1);
            SetBossShard("Assets/_Project/Data/Bosses/CursedKnight.asset", 2);
            EnsureRewardUpgrade();
        }

        private static void SetBossShard(string path, int index)
        {
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(path);
            if (boss == null || (boss.shardTablet == CrystalShards.DungeonTablet && boss.shardIndex == index))
                return;
            boss.shardTablet = CrystalShards.DungeonTablet;
            boss.shardIndex = index;
            EditorUtility.SetDirty(boss);
            AssetDatabase.SaveAssetIfDirty(boss);
        }

        /// <summary>Fiziksel Direnç özelliği (genel, 10 kez, zindan tableti tamamlanınca sandıklarda çıkar).</summary>
        public static UpgradeDefinition EnsureRewardUpgrade()
        {
            var path = $"{DungeonSceneBuilder.UpgradeFolder}/{RewardUpgradeId}.asset";
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
            var isNew = upgrade == null;
            if (isNew)
            {
                upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
                AssetDatabase.CreateAsset(upgrade, path);
            }
            upgrade.id = RewardUpgradeId;
            upgrade.name = RewardUpgradeId;
            upgrade.displayName = "Fiziksel Direnç";
            upgrade.description = "Alınan vuruş hasarı -%{0}";
            upgrade.category = UpgradeCategory.General;
            upgrade.classId = string.Empty;
            upgrade.subclass = string.Empty;
            // Değerler yalnızca ilk kurulumda: sonra Gelişim Ayarları'ndan yapılan ayar korunur.
            if (isNew)
            {
                upgrade.tiers.Clear();
                upgrade.modifiers.Clear();
                upgrade.modifiers.Add(StatModifier.Add(PlayerStat.PhysicalResistance, ResistancePerStack));
                upgrade.maxStacks = ResistanceStacks;
            }
            upgrade.requiredTablet = CrystalShards.DungeonTablet;
            if (upgrade.icon == null)
                upgrade.icon = AssetDatabase.LoadAssetAtPath<Sprite>(DungeonSceneBuilder.UpgradeIconPath(RewardUpgradeId));
            EditorUtility.SetDirty(upgrade);
            AssetDatabase.SaveAssetIfDirty(upgrade);
            return upgrade;
        }

        /// <summary>Tablet çizimleri: oyuk (boş yuvalar), üç parça, tam hâl.</summary>
        public static (Sprite empty, Sprite[] pieces, Sprite full) LoadTablet(string tablet)
        {
            var pieces = new Sprite[CrystalShards.PiecesPerTablet];
            for (var i = 0; i < pieces.Length; i++)
                pieces[i] = SandboxSceneBuilder.LoadSprite(TabletPath(tablet, "piece_" + i));
            return (SandboxSceneBuilder.LoadSprite(TabletPath(tablet, "base")), pieces,
                SandboxSceneBuilder.LoadSprite(TabletPath(tablet, "full")));
        }
    }
}
