using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>PlayerHud, GameOverScreen, RunHud ve ScreenFader testleri.</summary>
    public class UiTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        [Test]
        public void Hud_ShowsAndUpdatesHealth()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Player);
            var label = world.Track(new GameObject("Label")).AddComponent<Text>();
            var hud = world.Track(new GameObject("Hud")).AddComponent<PlayerHud>();

            hud.Bind(health, label);
            Assert.AreEqual("HP 50/50", label.text);

            health.TakeDamage(new DamageInfo(10, Vector2.right));
            Assert.AreEqual("HP 40/50", label.text);
        }

        [Test]
        public void GameOver_HiddenUntilPlayerDies()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Player);
            var panel = world.Track(new GameObject("Panel"));
            var screen = world.Track(new GameObject("GameOver")).AddComponent<GameOverScreen>();

            screen.Bind(health, panel);
            Assert.IsFalse(screen.IsShown);

            health.TakeDamage(new DamageInfo(10, Vector2.right));
            Assert.IsFalse(screen.IsShown);

            health.TakeDamage(new DamageInfo(999, Vector2.right));
            Assert.IsTrue(screen.IsShown);
        }
            private DungeonRun CreateRun(int rooms)
        {
            var level = world.CreateLevel(out _, out _);
            var run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, rooms, 0f, false);
            run.StartOnPlay = false;
            return run;
        }

        [Test]
        public void RunHud_ShowsCurrentRoom()
        {
            var run = CreateRun(8);
            var label = world.Track(new GameObject("Label")).AddComponent<Text>();
            var hud = world.Track(new GameObject("RunHud")).AddComponent<RunHud>();
            hud.Bind(run, label);

            run.StartRun(1UL);
            Assert.AreEqual("Bölüm 1/8", hud.Text);
        }

        [Test]
        public void RunHud_PicksUpRunStartedBeforeBinding()
        {
            var run = CreateRun(5);
            run.StartRun(1UL);

            var label = world.Track(new GameObject("Label")).AddComponent<Text>();
            var hud = world.Track(new GameObject("RunHud")).AddComponent<RunHud>();
            hud.Bind(run, label);

            Assert.AreEqual("Bölüm 1/5", hud.Text);
        }

        [UnityTest]
        public IEnumerator RunHud_ShowsCompletion()
        {
            var run = CreateRun(1);
            var label = world.Track(new GameObject("Label")).AddComponent<Text>();
            var hud = world.Track(new GameObject("RunHud")).AddComponent<RunHud>();
            hud.Bind(run, label);
            run.StartRun(1UL);

            var player = GameObject.FindWithTag("Player");
            yield return TestWorld.WalkIntoExit(run.Level, player);
            yield return null;

            Assert.AreEqual(RunHud.CompletedText, hud.Text);
        }

        [UnityTest]
        public IEnumerator LootToast_ShowsThenHides()
        {
            var run = CreateRun(3);
            var label = world.Track(new GameObject("Label")).AddComponent<Text>();
            var toast = world.Track(new GameObject("Toast")).AddComponent<LootToast>();
            toast.Bind(run, label);
            Assert.IsFalse(toast.IsShowing);

            var scroll = world.Track(ShardsOfTheRealm.Generation.ScrollDefinition.Create("treasure", "Hazine Parşömeni"));
            toast.Show(scroll);
            Assert.IsTrue(toast.IsShowing);
            Assert.AreEqual("+ Hazine Parşömeni", toast.Text);

            yield return new WaitForSeconds(toast.VisibleSeconds + 0.1f);
            Assert.IsFalse(toast.IsShowing);
        }

        [UnityTest]
        public IEnumerator Fader_GoesDarkThenClears()
        {
            var fader = world.Track(new GameObject("Fade", typeof(CanvasGroup))).AddComponent<ScreenFader>();
            fader.Bind(null);
            Assert.AreEqual(0f, fader.Alpha);

            fader.Play(0.2f);
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(fader.Alpha, 0.8f, "Yarı yolda ekran kararmış olmalı");

            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, fader.Alpha);
        }

        [UnityTest]
        public IEnumerator Fader_ReactsToRunTransition()
        {
            var level = world.CreateLevel(out var player, out _);
            var run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, 3, 0.4f, false);
            run.StartOnPlay = false;
            var fader = world.Track(new GameObject("Fade", typeof(CanvasGroup))).AddComponent<ScreenFader>();
            fader.Bind(run);
            run.StartRun(1UL);

            yield return TestWorld.WalkIntoExit(level, player);
            yield return new WaitForSeconds(0.15f);

            Assert.Greater(fader.Alpha, 0f);
        }
    }
}
