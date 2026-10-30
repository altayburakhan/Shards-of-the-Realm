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
    
        [Test]
        public void RunEnd_FormatsTime_AndNamesTheKiller()
        {
            Assert.AreEqual("00:07", RunEndScreen.FormatTime(7.9f));
            Assert.AreEqual("12:05", RunEndScreen.FormatTime(725f));
            Assert.AreEqual("1:02:03", RunEndScreen.FormatTime(3723f));

            var definition = UnityEngine.ScriptableObject.CreateInstance<Gameplay.Enemies.EnemyDefinition>();
            definition.displayName = "Goblin Yağmacı";
            var goblin = new UnityEngine.GameObject("Goblin", typeof(UnityEngine.Rigidbody2D));
            goblin.AddComponent<Gameplay.Combat.Health>();
            goblin.AddComponent<Gameplay.Enemies.EnemyController>().SetDefinition(definition);
            try
            {
                var hit = new Gameplay.Combat.DamageInfo(5, UnityEngine.Vector2.right, 0f, goblin);
                Assert.AreEqual("Goblin Yağmacı", RunEndScreen.CauseOf(hit));
                goblin.AddComponent<Gameplay.Enemies.EnemyElite>().Configure(Core.EliteElement.Fire, null);
                Assert.AreEqual("Goblin Yağmacı (Elit Ateş)", RunEndScreen.CauseOf(hit));
                Assert.AreEqual("Zehir", RunEndScreen.CauseOf(new Gameplay.Combat.DamageInfo(2, UnityEngine.Vector2.zero, 0f, null,
                    kind: Gameplay.Combat.DamageKind.Poison)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(goblin);
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }
    }
}
