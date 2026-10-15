using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class TrapTests
    {
        private TestWorld world;
        private Trap trap;
        private SpriteRenderer sprite;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            var go = world.Track(new GameObject("Trap"));
            go.transform.position = new Vector3(5f, 0f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.7f, 0.7f);
            sprite = go.AddComponent<SpriteRenderer>();
            trap = go.AddComponent<Trap>();
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private static IEnumerator StepOn(Health walker, Vector2 position)
        {
            walker.GetComponent<Rigidbody2D>().position = position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        [Test]
        public void Collider_IsTrigger()
        {
            Assert.IsTrue(trap.GetComponent<Collider2D>().isTrigger);
        }

        [UnityTest]
        public IEnumerator Player_TakesDamageAndTrapFlashes()
        {
            var player = world.CreateTarget(Vector2.zero, Faction.Player, maxHealth: 100);
            yield return StepOn(player, new Vector2(5f, 0f));

            Assert.AreEqual(100 - trap.Damage, player.Current);
            Assert.AreEqual(1, trap.TriggerCount);
            Assert.AreNotEqual(Color.white, sprite.color, "Tetiklenince kırmızı yanmalı");
        }

        [UnityTest]
        public IEnumerator Enemy_IsNotHurt()
        {
            var enemy = world.CreateTarget(Vector2.zero, Faction.Enemy, maxHealth: 100);
            yield return StepOn(enemy, new Vector2(5f, 0f));

            Assert.AreEqual(100, enemy.Current);
            Assert.AreEqual(0, trap.TriggerCount);
        }

        [UnityTest]
        public IEnumerator StandingOnTrap_HitsAgainOnlyAfterRearm()
        {
            var player = world.CreateTarget(Vector2.zero, Faction.Player, maxHealth: 100);
            yield return StepOn(player, new Vector2(5f, 0f));
            Assert.AreEqual(1, trap.TriggerCount);

            yield return TestWorld.WaitPhysics(trap.RearmSeconds * 0.5f);
            Assert.AreEqual(1, trap.TriggerCount, "Bekleme süresi dolmadan tekrar vurmamalı");

            yield return TestWorld.WaitPhysics(trap.RearmSeconds * 0.7f);
            Assert.AreEqual(2, trap.TriggerCount, "Üstünde durmaya devam edince yeniden vurmalı");
        }

        [UnityTest]
        public IEnumerator SleepingPlayer_StillGetsHit()
        {
            // Hareketsiz gövdeyi uyut: Unity uyuyan gövde için OnTriggerStay göndermez.
            var player = world.CreateTarget(Vector2.zero, Faction.Player, maxHealth: 100);
            yield return StepOn(player, new Vector2(5f, 0f));
            player.GetComponent<Rigidbody2D>().Sleep();

            yield return TestWorld.WaitPhysics(trap.RearmSeconds + 0.2f);
            Assert.AreEqual(2, trap.TriggerCount);
        }

        [UnityTest]
        public IEnumerator SteppingOff_StopsDamage()
        {
            var player = world.CreateTarget(Vector2.zero, Faction.Player, maxHealth: 100);
            yield return StepOn(player, new Vector2(5f, 0f));
            yield return StepOn(player, Vector2.zero);

            yield return TestWorld.WaitPhysics(trap.RearmSeconds + 0.2f);
            Assert.AreEqual(1, trap.TriggerCount);
        }

        [UnityTest]
        public IEnumerator DeadPlayer_IsIgnored()
        {
            var player = world.CreateTarget(Vector2.zero, Faction.Player, maxHealth: 10);
            player.TakeDamage(new DamageInfo(999, Vector2.right));
            yield return StepOn(player, new Vector2(5f, 0f));

            Assert.AreEqual(0, trap.TriggerCount);
        }

        [UnityTest]
        public IEnumerator Flash_FadesBack()
        {
            var player = world.CreateTarget(Vector2.zero, Faction.Player, maxHealth: 100);
            yield return StepOn(player, new Vector2(5f, 0f));
            yield return StepOn(player, Vector2.zero);

            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(Color.white, sprite.color);
        }
    }
}
