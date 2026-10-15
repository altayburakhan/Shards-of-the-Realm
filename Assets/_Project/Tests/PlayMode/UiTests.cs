using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>PlayerHud ve GameOverScreen'in oyuncu canına bağlanma testleri.</summary>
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
    }
}
