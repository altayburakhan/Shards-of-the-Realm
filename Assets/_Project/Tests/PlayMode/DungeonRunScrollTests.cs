using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Çıkışta parşömen seçimi ve seçilen tarifle sonraki bölümün kurulması.</summary>
    public class DungeonRunScrollTests
    {
        private const float Transition = 0.3f;
        private const ulong RunSeed = 500UL;

        private TestWorld world;
        private DungeonLevel level;
        private DungeonRun run;
        private GameObject player;
        private Behaviour pausedBehaviour;
        private ScrollDefinition treasure, war;
        private int choiceRequests;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            level = world.CreateLevel(out player, out _);
            pausedBehaviour = player.AddComponent<HitFlash>();

            treasure = world.Track(ScrollDefinition.Create("treasure", "Hazine",
                GenerationModifier.Multiply(GenerationParameter.ChestChance, 2f)));
            war = world.Track(ScrollDefinition.Create("war", "Savaş",
                GenerationModifier.Multiply(GenerationParameter.EnemyDensity, 2f)));

            run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, 4, Transition, false, pausedBehaviour);
            run.StartOnPlay = false;
            run.SetStartingScrolls(new[] { treasure, treasure, war });
            choiceRequests = 0;
            run.ScrollChoiceRequested += () => choiceRequests++;
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private IEnumerator WaitTransition() => TestWorld.WaitPhysics(Transition + 0.1f);

        [Test]
        public void StartRun_FillsInventoryWithStartingScrolls()
        {
            run.StartRun(RunSeed);
            run.StartRun(RunSeed);

            Assert.AreEqual(3, run.Inventory.Count, "Yeniden başlatınca parşömenler ikiye katlanmamalı");
            Assert.AreEqual(2, run.Inventory.CountOf(treasure));
            CollectionAssert.IsEmpty(run.CurrentScrolls);
        }

        [UnityTest]
        public IEnumerator Exit_WithTwoOrMoreScrolls_WaitsForChoice()
        {
            run.StartRun(RunSeed);
            yield return TestWorld.WalkIntoExit(level, player);
            yield return WaitTransition();

            Assert.AreEqual(1, choiceRequests);
            Assert.IsTrue(run.IsAwaitingScrollChoice);
            Assert.AreEqual(0, run.Progress.RoomIndex, "Seçim yapılmadan sonraki bölüme geçilmemeli");
            Assert.IsFalse(pausedBehaviour.enabled, "Seçim sırasında kontroller kilitli");
        }

        [UnityTest]
        public IEnumerator SubmittingScrolls_BuildsNextRoomFromRecipe()
        {
            run.StartRun(RunSeed);
            var baseChest = run.BaseSettings.chestChance;
            yield return TestWorld.WalkIntoExit(level, player);

            var selection = new[] { treasure, treasure };
            Assert.IsTrue(run.SubmitScrolls(selection));
            yield return WaitTransition();

            Assert.AreEqual(1, run.Progress.RoomIndex);
            Assert.AreEqual(MapGenerator.ComputeMapSeed(RunSeed, 1, ScrollCombiner.RecipeId(selection)), level.Seed);
            Assert.AreEqual(Mathf.Min(1f, baseChest * 4f), level.Settings.chestChance, 0.0001f);
            Assert.AreEqual(1, run.Inventory.Count, "İki Hazine harcanmalı, Savaş kalmalı");
            CollectionAssert.AreEqual(selection, run.CurrentScrolls);
            Assert.IsTrue(pausedBehaviour.enabled);
        }

        [UnityTest]
        public IEnumerator DifferentChoices_GiveDifferentNextRooms()
        {
            run.StartRun(RunSeed);
            yield return TestWorld.WalkIntoExit(level, player);
            run.SubmitScrolls(new[] { treasure, war });
            yield return WaitTransition();
            var withTreasureWar = level.Seed;

            run.StartRun(RunSeed);
            yield return TestWorld.WalkIntoExit(level, player);
            run.SubmitScrolls(new[] { treasure, treasure });
            yield return WaitTransition();

            Assert.AreNotEqual(withTreasureWar, level.Seed);
        }

        [UnityTest]
        public IEnumerator Synergy_IsActiveInNextRoomAndAffectsSettings()
        {
            var guarded = world.Track(ScrollSynergy.Create("guarded", "Korunan Hazine", new[] { "treasure", "war" },
                SynergyFeature.GuardedChests, GenerationModifier.Add(GenerationParameter.RoomCount, 2f)));
            run.SetSynergies(new[] { guarded });
            run.StartRun(RunSeed);
            var baseRooms = run.BaseSettings.roomCount;

            yield return TestWorld.WalkIntoExit(level, player);
            run.SubmitScrolls(new[] { treasure, war });
            yield return WaitTransition();

            CollectionAssert.AreEqual(new[] { guarded }, run.CurrentSynergies);
            Assert.AreEqual(baseRooms + 2, level.Settings.roomCount);

            // Sonraki sade bölümde sinerji kalmamalı.
            yield return TestWorld.WalkIntoExit(level, player);
            yield return WaitTransition();
            CollectionAssert.IsEmpty(run.CurrentSynergies);
        }

        [UnityTest]
        public IEnumerator InvalidSelection_IsRejectedAndStillWaiting()
        {
            run.StartRun(RunSeed);
            yield return TestWorld.WalkIntoExit(level, player);

            Assert.IsFalse(run.SubmitScrolls(new[] { treasure }), "Tek parşömen birleştirilemez");
            Assert.IsFalse(run.SubmitScrolls(new[] { war, war }), "Envanterde tek Savaş var");

            Assert.IsTrue(run.IsAwaitingScrollChoice);
            Assert.AreEqual(3, run.Inventory.Count);
        }

        [Test]
        public void Submit_WhenNotAsked_IsRejected()
        {
            run.StartRun(RunSeed);
            Assert.IsFalse(run.SubmitScrolls(new[] { treasure, treasure }));
            Assert.IsFalse(run.SkipScrolls());
            Assert.AreEqual(3, run.Inventory.Count);
        }

        [UnityTest]
        public IEnumerator Skip_BuildsPlainRoomAndKeepsScrolls()
        {
            run.StartRun(RunSeed);
            yield return TestWorld.WalkIntoExit(level, player);

            Assert.IsTrue(run.SkipScrolls());
            yield return WaitTransition();

            Assert.AreEqual(MapGenerator.ComputeMapSeed(RunSeed, 1, 0UL), level.Seed);
            Assert.AreEqual(3, run.Inventory.Count);
        }

        [UnityTest]
        public IEnumerator FewerThanTwoScrolls_SkipsChoiceAndResetsToBaseSettings()
        {
            run.StartRun(RunSeed);
            var baseSettings = run.BaseSettings.Clone();

            // 1. çıkış: iki Hazine kullan → envanterde tek Savaş kalır
            yield return TestWorld.WalkIntoExit(level, player);
            run.SubmitScrolls(new[] { treasure, treasure });
            yield return WaitTransition();

            // 2. çıkış: tek parşömen var, ekran açılmamalı
            yield return TestWorld.WalkIntoExit(level, player);
            yield return WaitTransition();

            Assert.AreEqual(1, choiceRequests);
            Assert.AreEqual(2, run.Progress.RoomIndex);
            Assert.AreEqual(MapGenerator.ComputeMapSeed(RunSeed, 2, 0UL), level.Seed);
            Assert.AreEqual(baseSettings.chestChance, level.Settings.chestChance, 0.0001f, "Sade bölüm temel ayarlara dönmeli");
            CollectionAssert.IsEmpty(run.CurrentScrolls);
        }

        [UnityTest]
        public IEnumerator NoChoiceScreen_DoesNotSoftLock()
        {
            // Seçim ekranı olmayan bir sahne: dinleyici yok.
            var lonely = world.Track(new GameObject("LonelyRun")).AddComponent<DungeonRun>();
            lonely.Configure(level, 4, Transition, false);
            lonely.StartOnPlay = false;
            lonely.SetStartingScrolls(new[] { treasure, treasure, war });
            run.enabled = false; // ana run çıkışa tepki vermesin
            lonely.StartRun(RunSeed);

            yield return TestWorld.WalkIntoExit(level, player);
            yield return WaitTransition();

            Assert.IsFalse(lonely.IsAwaitingScrollChoice);
            Assert.AreEqual(1, lonely.Progress.RoomIndex, "Ekran yoksa sade bölüme geçilmeli");
        }

        [UnityTest]
        public IEnumerator FinalRoomExit_CompletesWithoutAskingForScrolls()
        {
            run.Configure(level, 1, Transition, false, pausedBehaviour);
            var completed = false;
            run.RunCompleted += () => completed = true;
            run.StartRun(RunSeed);

            yield return TestWorld.WalkIntoExit(level, player);
            yield return WaitTransition();

            Assert.IsTrue(completed);
            Assert.AreEqual(0, choiceRequests);
        }
    }
}
