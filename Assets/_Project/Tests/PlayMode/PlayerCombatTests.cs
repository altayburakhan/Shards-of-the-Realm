using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class PlayerCombatTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        [UnityTest]
        public IEnumerator Attack_DamagesEnemyInFront()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var enemy = world.CreateTarget(new Vector2(0.8f, 0f), Faction.Enemy, kinematic: true);
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(player.TryAttack());
            yield return new WaitForSeconds(player.SwingVisualSeconds + 0.05f); // kılıç savrulurken vurur
            Assert.AreEqual(1, player.LastHitCount);
            Assert.AreEqual(40, enemy.Current);
        }

        [UnityTest]
        public IEnumerator Attack_MissesEnemyBehind()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var enemy = world.CreateTarget(new Vector2(-0.8f, 0f), Faction.Enemy, kinematic: true);
            yield return new WaitForFixedUpdate();

            player.TryAttack();
            yield return new WaitForSeconds(player.SwingVisualSeconds + 0.05f); // kılıç savrulurken vurur
            Assert.AreEqual(50, enemy.Current);
        }

        [UnityTest]
        public IEnumerator Attack_HasCooldown()
        {
            var player = world.CreatePlayer(Vector2.zero);
            yield return null;

            Assert.IsTrue(player.TryAttack());
            Assert.IsFalse(player.TryAttack(), "Bekleme süresi dolmadan ikinci saldırı olmamalı");

            yield return TestWorld.WaitPhysics(0.4f);
            Assert.IsTrue(player.TryAttack());
        }

        [Test]
        public void Blocking_ReducesDamageFromFrontOnly()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var health = player.GetComponent<Health>();
            player.SetBlocking(true);

            // Oyuncu sağa bakıyor; sağdaki düşmanın vuruşu sola doğru gelir.
            Assert.AreEqual(5, health.TakeDamage(new DamageInfo(20, Vector2.left)));
            Assert.AreEqual(20, health.TakeDamage(new DamageInfo(20, Vector2.right)), "Arkadan gelen vuruş bloklanmamalı");
        }

        [Test]
        public void Blocking_SlowsMovementAndPreventsAttacking()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var movement = player.GetComponent<PlayerMovement>();

            player.SetBlocking(true);
            Assert.Less(movement.SpeedMultiplier, 1f);
            Assert.IsFalse(player.TryAttack());

            player.SetBlocking(false);
            Assert.AreEqual(1f, movement.SpeedMultiplier);
        }

        [UnityTest]
        public IEnumerator Attack_GoesTowardAim_NotWalkingDirection()
        {
            var player = world.CreatePlayer(Vector2.zero); // sağa yürüdü
            var left = world.CreateTarget(new Vector2(-0.8f, 0f), Faction.Enemy, kinematic: true);
            var right = world.CreateTarget(new Vector2(0.8f, 0f), Faction.Enemy, kinematic: true);
            yield return new WaitForFixedUpdate();

            player.SetAim(Vector2.left); // fare solda
            player.TryAttack();
            yield return new WaitForSeconds(player.SwingVisualSeconds + 0.05f); // kılıç savrulurken vurur

            Assert.AreEqual(40, left.Current, "Nişan alınan taraf vurulmalı");
            Assert.AreEqual(50, right.Current, "Yürüme yönü artık önemli değil");
        }

        [Test]
        public void Aim_DefaultsToWalkingDirection_UntilSet()
        {
            var player = world.CreatePlayer(Vector2.zero);
            Assert.AreEqual(Vector2.right, player.Aim);

            player.SetAim(new Vector2(0f, 3f));
            Assert.AreEqual(Vector2.up, player.Aim);

            player.SetAim(Vector2.zero);
            Assert.AreEqual(Vector2.up, player.Aim, "Sıfır nişan yok sayılır");
        }

        [Test]
        public void Blocking_UsesAimDirection()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var health = player.GetComponent<Health>();
            player.SetAim(Vector2.up);
            player.SetBlocking(true);

            // Yukarıdan gelen vuruş (aşağı doğru) bloklanır; sağdan gelen artık arkadan sayılır.
            Assert.AreEqual(5, health.TakeDamage(new DamageInfo(20, Vector2.down)));
            Assert.AreEqual(20, health.TakeDamage(new DamageInfo(20, Vector2.left)));
        }

        [UnityTest]
        public IEnumerator Swing_SweepsAnArcThenHides()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var sword = new GameObject("Sword").AddComponent<SpriteRenderer>();
            sword.transform.SetParent(player.transform, false);
            player.SetVisuals(sword, null);
            player.SetAim(Vector2.right);

            player.TryAttack();
            Assert.IsTrue(sword.enabled);
            var startAngle = sword.transform.localEulerAngles.z;
            Assert.Greater(sword.transform.localPosition.y, 0.1f, "Savurma nişanın bir yanından başlar");

            yield return new WaitForSeconds(player.SwingVisualSeconds * 0.7f);
            Assert.AreNotEqual(startAngle, sword.transform.localEulerAngles.z, "Kılıç dönmeli (saplama değil savurma)");
            Assert.Less(sword.transform.localPosition.y, 0.1f, "Öbür yana geçmeli");

            yield return new WaitForSeconds(player.SwingVisualSeconds);
            Assert.IsFalse(sword.enabled);
        }

        [UnityTest]
        public IEnumerator ShieldBash_ShowsShieldPushedForward()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var shield = new GameObject("Shield").AddComponent<SpriteRenderer>();
            shield.transform.SetParent(player.transform, false);
            player.SetVisuals(null, shield);
            player.SetAim(Vector2.left);
            player.SetBlocking(true);

            player.TryShieldBash();
            yield return null;

            Assert.IsTrue(shield.enabled, "Kalkan Darbesi görünür olmalı");
            Assert.Less(shield.transform.localPosition.x, -0.5f, "Kalkan nişan yönüne itilmeli");

            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(shield.enabled);
        }

        [UnityTest]
        public IEnumerator ShieldBash_StunsEnemyAndHasCooldown()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var enemy = world.CreateTarget(new Vector2(0.9f, 0f), Faction.Enemy);
            yield return new WaitForFixedUpdate();

            Assert.IsFalse(player.TryShieldBash(), "Kalkan tutulmadan Kalkan Darbesi yapılamaz");
            player.SetBlocking(true);
            Assert.IsTrue(player.TryShieldBash());
            Assert.AreEqual(1, player.LastHitCount);
            Assert.IsFalse(player.TryShieldBash(), "Kalkan Darbesi bekleme süresinde");

            yield return TestWorld.WaitPhysics(0.6f);
            Assert.IsTrue(enemy.GetComponent<Stagger>().IsStunned, "Düşman hâlâ sersem olmalı");
            Assert.Greater(enemy.transform.position.x, 1.2f, "Düşman geri itilmiş olmalı");
        }
    }
}
