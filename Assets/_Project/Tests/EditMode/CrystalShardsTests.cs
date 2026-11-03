using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kristal Parçaları: kalıcı kayıt, boss sıraları, tablet ödülü (Fiziksel Direnç) ve kilidi, pencere.</summary>
    public class CrystalShardsTests
    {
        private string savePath;

        [SetUp]
        public void SetUp()
        {
            savePath = Path.Combine(Path.GetTempPath(), "shards_progress_test.json");
            if (File.Exists(savePath))
                File.Delete(savePath);
            ProgressStore.PathOverride = savePath;
        }

        [TearDown]
        public void TearDown()
        {
            ProgressStore.PathOverride = null;
            if (File.Exists(savePath))
                File.Delete(savePath);
            Time.timeScale = 1f;
        }

        [Test]
        public void Collect_SavesEachShardOnce_TabletCompletesWithTheThird()
        {
            var first = CrystalShards.Collect(CrystalShards.DungeonTablet, 0);
            Assert.IsTrue(first.IsNew);
            Assert.AreEqual(1, first.Count);
            Assert.IsFalse(CrystalShards.Collect(CrystalShards.DungeonTablet, 0).IsNew, "Aynı parça bir daha sayılmaz");
            Assert.IsFalse(CrystalShards.Collect(CrystalShards.DungeonTablet, 1).CompletedNow);
            Assert.IsFalse(CrystalShards.IsTabletComplete(CrystalShards.DungeonTablet));
            var last = CrystalShards.Collect(CrystalShards.DungeonTablet, 2);
            Assert.IsTrue(last.CompletedNow);
            Assert.AreEqual(3, last.Count);
            Assert.IsTrue(ProgressStore.Load().IsTabletComplete(CrystalShards.DungeonTablet), "Kalıcı kaydedildi");
        }

        [Test]
        public void Bosses_GiveDungeonShards_MadSoldierFirst_MinotaurSecond()
        {
            CrystalShardsBuilder.Apply();
            var madSoldier = AssetDatabase.LoadAssetAtPath<BossDefinition>("Assets/_Project/Data/Bosses/MadSoldier.asset");
            var minotaur = AssetDatabase.LoadAssetAtPath<BossDefinition>("Assets/_Project/Data/Bosses/Minotaur.asset");
            Assert.AreEqual(CrystalShards.DungeonTablet, madSoldier.shardTablet);
            Assert.AreEqual(0, madSoldier.shardIndex);
            Assert.AreEqual(1, minotaur.shardIndex);
            Assert.IsTrue(CrystalShards.HasShard(minotaur));
        }

        [Test]
        public void RewardUpgrade_IsLockedUntilTheTabletIsComplete()
        {
            var upgrade = CrystalShardsBuilder.EnsureRewardUpgrade();
            Assert.AreEqual(CrystalShardsBuilder.ResistanceStacks, upgrade.MaxLevel, "Genel özellikler gibi 5 kez alınır");
            Assert.AreEqual(5, CrystalShardsBuilder.ResistanceStacks);
            Assert.AreEqual(CrystalShards.DungeonTablet, upgrade.requiredTablet);
            Assert.IsNotNull(upgrade.icon);
            Assert.IsFalse(DungeonRun.TabletAllows(upgrade, new HashSet<string>()), "Tablet tamamlanmadan sandıkta çıkmaz");
            Assert.IsTrue(DungeonRun.TabletAllows(upgrade, new HashSet<string> { CrystalShards.DungeonTablet }));
            var strength = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"{DungeonSceneBuilder.UpgradeFolder}/strength.asset");
            Assert.IsTrue(DungeonRun.TabletAllows(strength, new HashSet<string>()), "Diğer özellikler etkilenmez");
        }

        [Test]
        public void PhysicalResistance_ReducesHitsByThreePercentPerStack_NotDamageOverTime()
        {
            var go = new GameObject("Player");
            try
            {
                var health = go.AddComponent<Health>();
                health.Configure(1000, Faction.Player, 0f);
                var stats = new PlayerStats();
                var upgrade = CrystalShardsBuilder.EnsureRewardUpgrade();
                for (var i = 0; i < 10; i++)
                    stats.AddModifiers(upgrade.modifiers);
                var resistance = go.AddComponent<PhysicalResistance>();
                resistance.Fraction = stats.Get(PlayerStat.PhysicalResistance);
                Assert.AreEqual(0.3f, resistance.Fraction, 0.001f, "10 kez: %30");
                Assert.AreEqual(70, health.TakeDamage(new DamageInfo(100, Vector2.right)), "Vuruş %30 az");
                Assert.AreEqual(10, health.TakeDamageOverTime(10, null, DamageKind.Poison), "Zehir azalmaz");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Window_OpensPaused_ShowsProgress_ClosesAndResumes()
        {
            CrystalShards.Collect(CrystalShards.DungeonTablet, 0);
            var go = new GameObject("ShardTablet", typeof(RectTransform));
            try
            {
                var (empty, pieces, full) = CrystalShardsBuilder.LoadTablet(CrystalShards.DungeonTablet);
                var screen = go.AddComponent<ShardTabletScreen>();
                screen.Configure(null, empty, pieces, full);
                screen.Show(1, 2, false);
                Assert.IsTrue(screen.IsShown);
                Assert.AreEqual(0f, Time.timeScale, "Oyun durur");
                StringAssert.Contains("2/3", SubtitleOf(go), "Tablette 2/3");
                screen.Close();
                Assert.IsFalse(screen.IsShown);
                Assert.AreEqual(1f, Time.timeScale, "Kapanınca sürer");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static string SubtitleOf(GameObject go)
        {
            foreach (var text in go.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                if (text.name == "Subtitle")
                    return text.text;
            }
            return string.Empty;
        }
    }
}
