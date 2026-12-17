using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Kristal Parçaları: boss'lara tablet ve parça sıralarını yazar (zindan: Deli Asker 0, Dev Minotor 1, Lanetli Şövalye
    /// 2; tapınak: Taş Bekçi 0, Yılan Ana 1, Kök Kral 2), tabletlerin açtığı yetenekleri (Fiziksel Direnç, Spor Patlaması)
    /// kurar ve tablet çizimlerini yükler. Sahne kurucuları çağırır.
    /// Çizimler: Tools/ui_art/shard_tablet.py (PixelLab tabletini üç parçaya böler), temple_tablet.py (zindan tabletinden
    /// yosunlu yeşim tablet) -> Art/UI/Shards.
    /// </summary>
    public static class CrystalShardsBuilder
    {
        public const string Folder = "Assets/_Project/Art/UI/Shards";
        public const string RewardUpgradeId = "physical_resistance";
        /// <summary>Fiziksel Direnç: her alış vuruş hasarını %4 azaltır, en fazla 5 kez.</summary>
        public const float ResistancePerStack = 0.04f;
        public const int ResistanceStacks = 5;

        public static string TabletPath(string tablet, string part) => $"{Folder}/tablet_{tablet}_{part}.png";

        public static void Apply()
        {
            SetBossShard("Assets/_Project/Data/Bosses/MadSoldier.asset", CrystalShards.DungeonTablet, 0);
            SetBossShard("Assets/_Project/Data/Bosses/Minotaur.asset", CrystalShards.DungeonTablet, 1);
            SetBossShard("Assets/_Project/Data/Bosses/CursedKnight.asset", CrystalShards.DungeonTablet, 2);
            SetBossShard("Assets/_Project/Data/Bosses/StoneWarden.asset", CrystalShards.TempleTablet, 0);
            SetBossShard("Assets/_Project/Data/Bosses/SerpentMother.asset", CrystalShards.TempleTablet, 1);
            SetBossShard("Assets/_Project/Data/Bosses/RootKing.asset", CrystalShards.TempleTablet, 2);
            EnsureRewardUpgrade();
            SporeBurstBuilder.EnsureUpgrade();
        }

        /// <summary>Zindan dışındaki tabletlerin çizimleri (Kamp ve Kristal Parçası penceresi için).</summary>
        public static UI.ShardTabletScreen.TabletArt[] OtherTablets()
        {
            var list = new System.Collections.Generic.List<UI.ShardTabletScreen.TabletArt>();
            foreach (var tablet in CrystalShards.Tablets)
            {
                if (tablet == CrystalShards.DungeonTablet)
                    continue;
                var (empty, pieces, full) = LoadTablet(tablet);
                if (empty != null)
                    list.Add(new UI.ShardTabletScreen.TabletArt { id = tablet, empty = empty, pieces = pieces, full = full });
            }
            return list.ToArray();
        }

        private static void SetBossShard(string path, string tablet, int index)
        {
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(path);
            if (boss == null || (boss.shardTablet == tablet && boss.shardIndex == index))
                return;
            boss.shardTablet = tablet;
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
