using NUnit.Framework;
using ShardsOfTheRealm.UI;

namespace ShardsOfTheRealm.Tests
{
    public class RunSummaryTests
    {
        [Test]
        public void FormatUpgrades_MergesRepeatsInOrder()
        {
            Assert.AreEqual("yok", RunSummary.FormatUpgrades(new string[0]));
            Assert.AreEqual("Güç ×2, Çeviklik", RunSummary.FormatUpgrades(new[] { "Güç", "Çeviklik", "Güç" }));
        }

        [Test]
        public void Body_ShowsProgressKillsAndSeed()
        {
            var summary = new RunSummary { Victory = false, RoomNumber = 3, TotalRooms = 8, Kills = 12, Seed = 987654321UL };
            summary.Upgrades.Add("Güç");

            Assert.AreEqual(RunSummary.DefeatTitle, summary.Title);
            StringAssert.Contains("Bölüm 3", summary.Body());
            StringAssert.DoesNotContain("/8", summary.Body(), "Toplam bölüm sayısı yazılmaz");
            StringAssert.Contains("12 düşman", summary.Body());
            StringAssert.Contains("Yükseltmeler: Güç", summary.Body());
            StringAssert.Contains("Seed: 987654321", summary.Body());

            summary.BossReached = true;
            StringAssert.Contains("Boss odası", summary.Body());
        }
    }
}
