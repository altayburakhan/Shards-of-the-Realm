using System.IO;
using NUnit.Framework;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class RunGoldTests
    {
        private string path;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), $"shards_progress_test_{System.Guid.NewGuid():N}.json");
            ProgressStore.PathOverride = path;
        }

        [TearDown]
        public void TearDown()
        {
            ProgressStore.Reset();
            ProgressStore.PathOverride = null;
        }

        [Test]
        public void Gold_StartsAtRisk_SecureMovesIt_DeathKeepsSecuredAndHalfOfRisk()
        {
            var gold = new RunGold();
            gold.Add(30);
            Assert.AreEqual(30, gold.AtRisk);
            Assert.AreEqual(30, gold.SecureAll());
            gold.Add(11);
            Assert.AreEqual(30, gold.Secured);
            Assert.AreEqual(11, gold.AtRisk);
            Assert.AreEqual(41, gold.Total);
            Assert.AreEqual(35, gold.KeptOnDeath(), "30 + 11/2 (aşağı)");
        }

        [Test]
        public void Store_SavesAndLoads_ResetClears()
        {
            var data = new ProgressData { bank = 120 };
            data.SetLevel("health", 2);
            ProgressStore.Save(data);

            var loaded = ProgressStore.Load();
            Assert.AreEqual(120, loaded.bank);
            Assert.AreEqual(2, loaded.LevelOf("health"));
            Assert.AreEqual(0, loaded.LevelOf("attack"));

            ProgressStore.Reset();
            Assert.AreEqual(0, ProgressStore.Load().bank);
        }

        [Test]
        public void PendingRun_CountsAsDeath_OnNextLoad()
        {
            var data = new ProgressData { bank = 100 };
            data.SetPendingRun(20, 9);
            ProgressStore.Save(data);

            var settled = ProgressStore.LoadSettled();
            Assert.AreEqual(124, settled.bank, "100 + 20 + 9/2");
            Assert.IsFalse(settled.runPending);
            Assert.AreEqual(124, ProgressStore.Load().bank, "Kasaya geçen kaydedilir, iki kez sayılmaz");
        }

        [Test]
        public void CorruptFile_GivesEmptyProgress()
        {
            File.WriteAllText(path, "{ bozuk");
            Assert.AreEqual(0, ProgressStore.Load().bank);
        }

        [Test]
        public void Counter_ShowsAtRiskInOrange()
        {
            Assert.AreEqual("34", GoldCounter.Format(34, 0));
            Assert.AreEqual($"34 <color={GoldCounter.AtRiskColor}>+12</color>", GoldCounter.Format(34, 12));
        }
    }
}
