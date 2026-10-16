using NUnit.Framework;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;

namespace ShardsOfTheRealm.Tests
{
    public class KillTrackerTests
    {
        [Test]
        public void ClearedFiresOnceWhenLastEnemyDies()
        {
            var tracker = new KillTracker();
            var cleared = 0;
            tracker.Cleared += () => cleared++;

            tracker.Reset(2);
            tracker.Kill();
            Assert.AreEqual(1, tracker.Remaining);
            Assert.AreEqual(0, cleared);

            tracker.Kill();
            tracker.Kill();
            Assert.IsTrue(tracker.IsCleared);
            Assert.AreEqual(1, cleared, "Fazladan ölüm tekrar yaymamalı");
        }

        [Test]
        public void Hud_ShowsRemainingEnemiesOrExitOpen()
        {
            Assert.AreEqual("Bölüm 2/8 · Düşman: 5", RunHud.FormatRoom(1, 8, 5));
            Assert.AreEqual("Bölüm 2/8 · " + RunHud.ExitOpenText, RunHud.FormatRoom(1, 8, 0));
        }
    }
}
