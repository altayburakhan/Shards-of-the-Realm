using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class DungeonRunTests
    {
        private const float Transition = 0.3f;

        private TestWorld world;
        private DungeonLevel level;
        private DungeonRun run;
        private GameObject player;
        private Behaviour pausedBehaviour;
        private readonly List<int> startedRooms = new List<int>();

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            level = world.CreateLevel(out player, out _);

            // Geçişte kapanması gereken herhangi bir bileşen (oyunda oyuncu girişi).
            pausedBehaviour = player.AddComponent<HitFlash>();

            run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, 3, Transition, false, pausedBehaviour);
            // Unity, [UnityTest] gövdesinden önce bir kare ilerletir; run'ı testler kendisi başlatsın.
            run.StartOnPlay = false;
            startedRooms.Clear();
            run.RoomStarted += (index, total) => startedRooms.Add(index);
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private IEnumerator ReachExitAndWait()
        {
            yield return TestWorld.WalkIntoExit(level, player);
            yield return new WaitForSeconds(Transition + 0.1f);
        }

        [Test]
        public void StartRun_BuildsFirstRoomFromRunSeed()
        {
            run.StartRun(500UL);

            Assert.AreEqual(0, run.Progress.RoomIndex);
            Assert.AreEqual(new RunProgress(500UL, 3).CurrentMapSeed, level.Seed);
            CollectionAssert.AreEqual(new[] { 0 }, startedRooms);
        }

        [UnityTest]
        public IEnumerator BossRoom_FollowsFinalRoom_AndItsExitCompletesRun()
        {
            run.HasBossRoom = true;
            var completed = 0;
            var bossStarted = 0;
            run.RunCompleted += () => completed++;
            run.BossRoomStarted += () => bossStarted++;
            run.StartRun(500UL);

            for (var i = 0; i < 3; i++)
                yield return ReachExitAndWait();

            Assert.IsTrue(run.IsInBossRoom);
            Assert.AreEqual(1, bossStarted);
            Assert.AreEqual(0, completed, "Boss odasına girince run bitmemeli");
            Assert.AreEqual(BossArenaBuilder.Build(BossArenaBuilder.ArenaSeed(500UL)).ComputeHash(), level.CurrentMap.ComputeHash());

            yield return ReachExitAndWait();
            Assert.AreEqual(1, completed);
            Assert.IsTrue(run.IsRunOver);
        }

        [UnityTest]
        public IEnumerator BossRoom_ExitLockedUntilBossDies()
        {
            // Boss şablonu: sahnede kapalı durur, run kopyasını doğurur.
            var template = world.Track(new GameObject("BossTemplate"));
            template.SetActive(false);
            template.AddComponent<Rigidbody2D>();
            template.AddComponent<CircleCollider2D>();
            template.AddComponent<Health>();
            template.AddComponent<ShardsOfTheRealm.Gameplay.Enemies.BossController>();

            run.HasBossRoom = true;
            run.BossPrefab = template;
            var defeated = 0;
            run.BossDefeated += () => defeated++;
            run.StartRun(500UL);

            Assert.IsTrue(run.SkipToBossRoom());
            yield return new WaitForSeconds(Transition + 0.1f);
            Assert.IsTrue(run.IsInBossRoom);
            Assert.IsNotNull(run.Boss);
            run.Boss.gameObject.SetActive(true);
            world.Track(run.Boss.gameObject);
            Assert.IsTrue(level.Exit.IsLocked);

            run.Boss.Health.TakeDamage(new DamageInfo(run.Boss.Health.Max, Vector2.up));
            Assert.AreEqual(1, defeated);
            Assert.IsFalse(level.Exit.IsLocked);
        }

        [UnityTest]
        public IEnumerator ReachingExit_BuildsNextRoom()
        {
            run.StartRun(500UL);
            var firstMap = level.CurrentMap.ComputeHash();

            yield return ReachExitAndWait();

            Assert.AreEqual(1, run.Progress.RoomIndex);
            Assert.AreEqual(MapGenerator.ComputeMapSeed(500UL, 1, 0UL), level.Seed);
            Assert.AreNotEqual(firstMap, level.CurrentMap.ComputeHash());
            CollectionAssert.AreEqual(new[] { 0, 1 }, startedRooms);
        }

        [UnityTest]
        public IEnumerator Transition_PausesThenResumesBehaviours()
        {
            run.StartRun(500UL);
            var finished = false;
            run.TransitionFinished += () => finished = true;

            yield return TestWorld.WalkIntoExit(level, player);
            Assert.IsTrue(run.IsTransitioning);
            Assert.IsFalse(pausedBehaviour.enabled, "Geçiş sırasında kontroller kilitli olmalı");

            yield return new WaitForSeconds(Transition + 0.1f);
            Assert.IsTrue(finished);
            Assert.IsFalse(run.IsTransitioning);
            Assert.IsTrue(pausedBehaviour.enabled);
        }

        [UnityTest]
        public IEnumerator ExitDuringTransition_DoesNotSkipRooms()
        {
            run.StartRun(500UL);

            yield return TestWorld.WalkIntoExit(level, player);
            // Geçiş bitmeden yeni haritanın çıkışına da girmeye çalış.
            yield return TestWorld.WalkIntoExit(level, player);
            yield return new WaitForSeconds(Transition + 0.1f);

            Assert.AreEqual(1, run.Progress.RoomIndex);
        }

        [UnityTest]
        public IEnumerator FinalRoomExit_CompletesRun()
        {
            var completed = 0;
            run.RunCompleted += () => completed++;
            run.StartRun(500UL);

            for (var i = 0; i < 3; i++)
                yield return ReachExitAndWait();

            Assert.IsTrue(run.Progress.IsComplete);
            Assert.AreEqual(1, completed);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, startedRooms, "3 bölümlük run'da 4. bölüm kurulmamalı");
        }

        [UnityTest]
        public IEnumerator UnityStart_DoesNotRestartAnAlreadyStartedRun()
        {
            // Bu kare içinde eklenen bileşenin Start'ı bir sonraki karede çağrılır.
            var fresh = world.Track(new GameObject("FreshRun")).AddComponent<DungeonRun>();
            fresh.Configure(level, 3, Transition, false);
            var started = 0;
            fresh.RoomStarted += (index, total) => started++;

            fresh.StartRun(500UL);
            yield return null;

            Assert.AreEqual(500UL, fresh.RunSeed);
            Assert.AreEqual(1, started, "Start, önceden başlatılmış run'ı yeniden başlatmamalı");
        }

        [UnityTest]
        public IEnumerator StartOnPlay_StartsRunAutomatically()
        {
            var fresh = world.Track(new GameObject("AutoRun")).AddComponent<DungeonRun>();
            fresh.Configure(level, 3, Transition, false);
            yield return null;

            Assert.IsNotNull(fresh.Progress);
            Assert.AreEqual(0, fresh.Progress.RoomIndex);
        }

        [UnityTest]
        public IEnumerator PlaytestRequest_FirstRoomUsesRequestedMapAndSettings()
        {
            var request = world.Track(ScriptableObject.CreateInstance<PlaytestRequest>());
            request.Request(4242UL, new GenerationSettings { width = 30, height = 20 });

            var fresh = world.Track(new GameObject("PlaytestRun")).AddComponent<DungeonRun>();
            fresh.Configure(level, 3, Transition, true);
            fresh.PlaytestRequest = request;
            yield return null; // Start

            var expected = MapGenerator.Generate(4242UL, new GenerationSettings { width = 30, height = 20 });
            Assert.AreEqual(4242UL, level.Seed);
            Assert.AreEqual(expected.ComputeHash(), level.CurrentMap.ComputeHash());
            Assert.AreEqual(30, level.Settings.width, "Sonraki bölümler de aynı ayarları kullanmalı");
            Assert.IsFalse(request.IsPending, "İstek bir kez kullanılmalı");
        }

        [UnityTest]
        public IEnumerator EmptyPlaytestRequest_StartsNormalRun()
        {
            var request = world.Track(ScriptableObject.CreateInstance<PlaytestRequest>());

            var fresh = world.Track(new GameObject("NormalRun")).AddComponent<DungeonRun>();
            fresh.Configure(level, 3, Transition, false);
            fresh.PlaytestRequest = request;
            yield return null;

            Assert.AreEqual(new RunProgress(fresh.RunSeed, 3).CurrentMapSeed, level.Seed);
        }

        [Test]
        public void StartRun_AgainResetsProgress()
        {
            run.StartRun(1UL);
            run.Progress.Advance();
            run.StartRun(2UL);

            Assert.AreEqual(0, run.Progress.RoomIndex);
            Assert.AreEqual(2UL, run.RunSeed);
        }
    }
}
