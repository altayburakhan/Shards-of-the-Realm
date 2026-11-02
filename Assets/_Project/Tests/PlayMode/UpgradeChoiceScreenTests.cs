using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class UpgradeChoiceScreenTests
    {
        private TestWorld world;
        private DungeonRun run;
        private UpgradeChoiceScreen screen;
        private PlayerUpgrades upgrades;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            var level = world.CreateLevel(out var player, out _);
            upgrades = player.AddComponent<PlayerUpgrades>();
            run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, 3, 0f, false);
            run.StartOnPlay = false;
            run.PlayerUpgrades = upgrades;

            var canvas = world.Track(new GameObject("Canvas", typeof(Canvas)));
            var go = new GameObject("Screen", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            screen = go.AddComponent<UpgradeChoiceScreen>();
            screen.Bind(run);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            world.Cleanup();
        }

        private UpgradeDefinition Make(string id) =>
            world.Track(UpgradeDefinition.Create(id, id, StatModifier.Add(PlayerStat.MaxHealth, 1f)));

        [Test]
        public void HiddenAtStart_AndFitsScreen()
        {
            Assert.IsFalse(screen.IsShown);
            Assert.LessOrEqual(screen.PreferredContentHeight, UpgradeChoiceScreen.ReferenceHeight);
        }

        [Test]
        public void Show_DisplaysOneCardPerOption()
        {
            screen.Show(new[] { Make("a"), Make("b") });

            Assert.IsTrue(screen.IsShown);
            Assert.AreEqual(2, screen.VisibleCardCount);
            StringAssert.StartsWith("a", screen.CardLabel(0));
        }

        [Test]
        public void ClickCard_AppliesUpgradeThroughRunAndCloses()
        {
            run.SetUpgradePool(new[] { Make("a"), Make("b"), Make("c") });
            run.StartRun(1UL);
            // Sandık açmadan, run'ın sandıkta yaptığı teklifi doğrudan tetikle.
            var offerUpgrades = typeof(DungeonRun).GetMethod("OfferUpgrades",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            offerUpgrades.Invoke(run, null);

            Assert.IsTrue(screen.IsShown, "Run teklif edince ekran açılmalı");
            Assert.IsFalse(screen.ClickCard(1), "açılır açılmaz tıklama yok sayılır");
            screen.InputGuardSeconds = 0f;
            Assert.IsTrue(screen.ClickCard(1));
            Assert.IsFalse(screen.IsShown);
            Assert.AreEqual(1, upgrades.Owned.Count);
            Assert.AreEqual(1f, Time.timeScale, "Seçimden sonra oyun devam etmeli");
        }
    }
}
