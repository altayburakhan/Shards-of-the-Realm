using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ShardsOfTheRealm.Tests
{
    public class ScrollCombineScreenTests
    {
        private const float Transition = 0.2f;

        private TestWorld world;
        private DungeonLevel level;
        private DungeonRun run;
        private GameObject player;
        private ScrollCombineScreen screen;
        private ScrollDefinition treasure, war;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            level = world.CreateLevel(out player, out _);

            treasure = world.Track(ScrollDefinition.Create("treasure", "Hazine",
                GenerationModifier.Multiply(GenerationParameter.ChestChance, 2f)));
            war = world.Track(ScrollDefinition.Create("war", "Savaş",
                GenerationModifier.Multiply(GenerationParameter.EnemyDensity, 2f)));

            run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, 4, Transition, false);
            run.StartOnPlay = false;
            run.SetStartingScrolls(new[] { treasure, treasure, war });

            var canvas = world.Track(new GameObject("Canvas", typeof(Canvas)));
            var screenGo = new GameObject("Screen", typeof(RectTransform));
            screenGo.transform.SetParent(canvas.transform, false);
            screen = screenGo.AddComponent<ScrollCombineScreen>();
            screen.Bind(run);

            run.StartRun(500UL);
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private IEnumerator ReachExit() => TestWorld.WalkIntoExit(level, player);

        [Test]
        public void Layout_FitsReferenceScreen()
        {
            // Sığmazsa Unity satırları sıkıştırır ve yazılar görünmez olur (5.4'te yaşandı).
            Assert.LessOrEqual(screen.PreferredContentHeight, ScrollCombineScreen.ReferenceHeight);
        }

        [Test]
        public void HiddenAtStart()
        {
            Assert.IsFalse(screen.IsShown);
        }

        [UnityTest]
        public IEnumerator OpensAtExitWithOneButtonPerScrollType()
        {
            yield return ReachExit();

            Assert.IsTrue(screen.IsShown);
            Assert.AreEqual(2, screen.InventoryButtonCount, "Hazine ve Savaş");
            Assert.AreEqual(ScrollCombineScreen.HintNoSelection, screen.PreviewText);
            Assert.IsFalse(screen.CanCombine);
        }

        [UnityTest]
        public IEnumerator SelectingScrolls_UpdatesPreviewAndCombineButton()
        {
            yield return ReachExit();

            Assert.IsTrue(screen.ClickInventory("treasure"));
            Assert.IsFalse(screen.CanCombine, "Tek parşömenle birleştirilemez");
            StringAssert.Contains(ScrollCombineScreen.HintOneMore, screen.PreviewText);

            Assert.IsTrue(screen.ClickInventory("treasure"));
            Assert.IsTrue(screen.CanCombine);
            StringAssert.StartsWith("Sandık:", screen.PreviewText);
        }

        [UnityTest]
        public IEnumerator CannotPickMoreThanOwned()
        {
            yield return ReachExit();

            Assert.IsTrue(screen.ClickInventory("war"));
            Assert.IsFalse(screen.ClickInventory("war"), "Envanterde tek Savaş var");
        }

        [UnityTest]
        public IEnumerator ClickingSlot_RemovesScroll()
        {
            yield return ReachExit();
            screen.ClickInventory("treasure");
            screen.ClickInventory("war");

            Assert.IsTrue(screen.ClickSlot(0));
            Assert.AreEqual(1, screen.Selection.Count);
            Assert.AreEqual("war", screen.Selection.Items[0].id);
        }

        [UnityTest]
        public IEnumerator Combine_BuildsNextRoomAndCloses()
        {
            yield return ReachExit();
            screen.ClickInventory("treasure");
            screen.ClickInventory("war");

            Assert.IsTrue(screen.ClickCombine());
            Assert.IsFalse(screen.IsShown);
            yield return TestWorld.WaitPhysics(Transition + 0.1f);

            Assert.AreEqual(1, run.Progress.RoomIndex);
            Assert.AreEqual(MapGenerator.ComputeMapSeed(500UL, 1, ScrollCombiner.RecipeId(new[] { treasure, war })), level.Seed);
            Assert.AreEqual(1, run.Inventory.Count);
        }

        [UnityTest]
        public IEnumerator Skip_BuildsPlainRoomAndCloses()
        {
            yield return ReachExit();

            Assert.IsTrue(screen.ClickSkip());
            Assert.IsFalse(screen.IsShown);
            yield return TestWorld.WaitPhysics(Transition + 0.1f);

            Assert.AreEqual(MapGenerator.ComputeMapSeed(500UL, 1, 0UL), level.Seed);
            Assert.AreEqual(3, run.Inventory.Count);
        }

        [UnityTest]
        public IEnumerator Buttons_AreWiredToActions()
        {
            yield return ReachExit();

            // Gerçek UI butonlarına basılmış gibi: onClick olaylarını tetikle.
            FindButton("Scroll_treasure").onClick.Invoke();
            FindButton("Scroll_treasure").onClick.Invoke();
            Assert.AreEqual(2, screen.Selection.Count);

            FindButton("Combine").onClick.Invoke();
            Assert.IsFalse(screen.IsShown);
        }

        [UnityTest]
        public IEnumerator SecondExit_ReopensWithRemainingScrolls()
        {
            yield return ReachExit();
            screen.ClickInventory("treasure");
            screen.ClickInventory("treasure");
            screen.ClickCombine();
            yield return TestWorld.WaitPhysics(Transition + 0.1f);

            // Envanterde tek Savaş kaldı: ikinci çıkışta ekran açılmamalı.
            yield return ReachExit();
            Assert.IsFalse(screen.IsShown);
        }

        private Button FindButton(string name)
        {
            foreach (var button in screen.GetComponentsInChildren<Button>(true))
            {
                if (button.name == name)
                    return button;
            }
            Assert.Fail($"{name} butonu bulunamadı");
            return null;
        }
    }
}
