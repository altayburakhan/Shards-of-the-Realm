using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Generation;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyRosterTests
    {
        // Oyundaki sıra (Variant): İskelet, Goblin, Okçu Goblin, Yarasa; ilk çıktıkları bölümler.
        private static readonly int[] FirstRooms = { 2, 1, 9, 12 };

        [Test]
        public void Density_GrowsEveryRoom()
        {
            Assert.AreEqual(1f, EnemyRoster.DensityMultiplier(1), 0.0001f);
            Assert.AreEqual(1f + EnemyRoster.DensityGrowthPerRoom, EnemyRoster.DensityMultiplier(2), 0.0001f);
            Assert.AreEqual(2.05f, EnemyRoster.DensityMultiplier(16), 0.0001f);
            for (var room = 2; room <= 16; room++)
                Assert.Greater(EnemyRoster.DensityMultiplier(room), EnemyRoster.DensityMultiplier(room - 1));
        }

        [Test]
        public void FirstRoom_OnlyGoblins()
        {
            CollectionAssert.AreEqual(new[] { 0f, 1f, 0f, 0f }, EnemyRoster.Weights(FirstRooms, 1));
        }

        [Test]
        public void NewestCreature_ComesLeast()
        {
            // 2. bölüm: goblin 2, iskelet 1.
            CollectionAssert.AreEqual(new[] { 1f, 2f, 0f, 0f }, EnemyRoster.Weights(FirstRooms, 2));
            // 9. bölüm: goblin 3, iskelet 2, okçu 1.
            CollectionAssert.AreEqual(new[] { 2f, 3f, 1f, 0f }, EnemyRoster.Weights(FirstRooms, 9));
            // 12. bölümden sonra hepsi: %40 goblin, %30 iskelet, %20 okçu, %10 yarasa.
            CollectionAssert.AreEqual(new[] { 3f, 4f, 2f, 1f }, EnemyRoster.Weights(FirstRooms, 16));
        }

        [Test]
        public void NothingUnlocked_FallsBackToEarliest()
        {
            CollectionAssert.AreEqual(new[] { 1f, 0f }, EnemyRoster.Weights(new[] { 3, 5 }, 1));
        }

        [Test]
        public void PickWeighted_FollowsWeights_AndSkipsZero()
        {
            var weights = new[] { 3f, 4f, 2f, 1f };
            var counts = new int[4];
            var random = new SeededRandom(99UL);
            const int rolls = 20000;
            for (var i = 0; i < rolls; i++)
                counts[EnemyRoster.PickWeighted(weights, random.NextFloat())]++;

            Assert.AreEqual(0.3f, counts[0] / (float)rolls, 0.02f);
            Assert.AreEqual(0.4f, counts[1] / (float)rolls, 0.02f);
            Assert.AreEqual(0.2f, counts[2] / (float)rolls, 0.02f);
            Assert.AreEqual(0.1f, counts[3] / (float)rolls, 0.02f);

            for (var i = 0; i < 100; i++)
                Assert.AreEqual(1, EnemyRoster.PickWeighted(new[] { 0f, 1f, 0f }, i / 100f));
        }

        [Test]
        public void Planner_UsesWeights()
        {
            var map = MapGenerator.Generate(4242UL, new GenerationSettings());
            var plan = SpawnPlanner.Plan(map, 4242UL, new GenerationSettings(), null, 4, EnemyRoster.Weights(FirstRooms, 1));
            Assert.Greater(plan.Count(SpawnKind.Enemy), 0);
            foreach (var enemy in plan.OfKind(SpawnKind.Enemy))
                Assert.AreEqual(1, enemy.Variant, "1. bölümde yalnızca goblin");
        }
    
        [Test]
        public void HealthAndDamage_GrowEveryRoomFromFirstRoom()
        {
            using (new DefaultBalance())
            {
                Assert.AreEqual(1f, EnemyRoster.HealthMultiplier(1, 1), 1e-4f);
                Assert.AreEqual(1.12f, EnemyRoster.HealthMultiplier(1, 2), 1e-4f, "ilk bölümlerde +%12 (SHA-237)");
                Assert.AreEqual(1.6f, EnemyRoster.HealthMultiplier(1, 6), 1e-4f, "6. bölüme kadar yavaş");
                Assert.AreEqual(1.85f, EnemyRoster.HealthMultiplier(1, 7), 1e-4f, "sonra her bölüm +%25");
                Assert.AreEqual(3.85f, EnemyRoster.HealthMultiplier(1, 15), 1e-4f, "Goblin 15. bölümde ×3.85");
                Assert.AreEqual(6.1f, EnemyRoster.HealthMultiplier(1, 24), 1e-4f);
                Assert.AreEqual(1.36f, EnemyRoster.HealthMultiplier(3, 6), 1e-4f, "balçık 3'ten 6'ya üç yavaş geçiş");
                Assert.AreEqual(1.75f, EnemyRoster.HealthMultiplier(9, 12), 1e-4f, "Okçu goblin kendi ilk bölümünden sayar");
                Assert.AreEqual(1f, EnemyRoster.HealthMultiplier(14, 13), 1e-4f);
                Assert.AreEqual(1f, EnemyRoster.DamageMultiplier(1, 1), 1e-4f);
                Assert.AreEqual(2.15f, EnemyRoster.DamageMultiplier(1, 24), 1e-4f, "her bölüm +%5 (SHA-5)");
                Assert.AreEqual(1f, EnemyRoster.DamageMultiplier(14, 13), 1e-4f);
            }
        }

        [Test]
        public void ScaleHealth_UsesOwnCopy_EliteStacksOnTop()
        {
            var shared = UnityEngine.ScriptableObject.CreateInstance<Gameplay.Enemies.EnemyDefinition>();
            shared.maxHealth = 30;
            var go = new UnityEngine.GameObject("Enemy", typeof(UnityEngine.Rigidbody2D));
            go.AddComponent<Gameplay.Combat.Health>();
            var controller = go.AddComponent<Gameplay.Enemies.EnemyController>();
            controller.SetDefinition(shared);
            var balance = new DefaultBalance();
            try
            {
                controller.ScaleHealth(EnemyRoster.HealthMultiplier(2, 12));
                Assert.AreEqual(89, controller.Definition.maxHealth, "30 × 2.98 (4 bölüm × %12 + 6 bölüm × %25; SHA-237)");
                Assert.AreEqual(30, shared.maxHealth, "Ortak tanım değişmez");
                go.AddComponent<Gameplay.Enemies.EnemyElite>().Configure(EliteElement.Earth, null);
                Assert.AreEqual(249, controller.Definition.maxHealth, "Toprak eliti: 89 × 2.8");
            }
            finally
            {
                balance.Dispose();
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(shared);
            }
        }
    }
}
