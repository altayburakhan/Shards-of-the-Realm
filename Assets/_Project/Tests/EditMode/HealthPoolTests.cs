using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;

namespace ShardsOfTheRealm.Tests
{
    public class HealthPoolTests
    {
        [Test]
        public void StartsFull()
        {
            var pool = new HealthPool(30);
            Assert.AreEqual(30, pool.Current);
            Assert.IsFalse(pool.IsDead);
        }

        [Test]
        public void Damage_ReducesHealth()
        {
            var pool = new HealthPool(30);
            Assert.AreEqual(10, pool.TakeDamage(10));
            Assert.AreEqual(20, pool.Current);
        }

        [Test]
        public void Overkill_StopsAtZeroAndReportsActualDamage()
        {
            var pool = new HealthPool(30);
            Assert.AreEqual(30, pool.TakeDamage(999));
            Assert.AreEqual(0, pool.Current);
            Assert.IsTrue(pool.IsDead);
        }

        [Test]
        public void DeadPool_TakesNoMoreDamageAndCannotBeHealed()
        {
            var pool = new HealthPool(10);
            pool.TakeDamage(10);
            Assert.AreEqual(0, pool.TakeDamage(5));
            Assert.AreEqual(0, pool.Heal(5));
            Assert.AreEqual(0, pool.Current);
        }

        [Test]
        public void Heal_DoesNotExceedMax()
        {
            var pool = new HealthPool(30);
            pool.TakeDamage(5);
            Assert.AreEqual(5, pool.Heal(100));
            Assert.AreEqual(30, pool.Current);
        }

        [Test]
        public void NegativeAmounts_DoNothing()
        {
            var pool = new HealthPool(30);
            Assert.AreEqual(0, pool.TakeDamage(-5));
            Assert.AreEqual(0, pool.Heal(-5));
            Assert.AreEqual(30, pool.Current);
        }

        [Test]
        public void SetMax_IncreaseHealsTheDifference_DecreaseCaps()
        {
            var pool = new HealthPool(100);
            pool.TakeDamage(30);

            pool.SetMax(120);
            Assert.AreEqual(90, pool.Current, "70 + 20 artış");

            pool.SetMax(50);
            Assert.AreEqual(50, pool.Current);
        }

        [Test]
        public void SetMax_DoesNotReviveTheDead()
        {
            var pool = new HealthPool(10);
            pool.TakeDamage(10);
            pool.SetMax(50);
            Assert.IsTrue(pool.IsDead);
        }

        [Test]
        public void MaxBelowOne_IsClampedToOne()
        {
            Assert.AreEqual(1, new HealthPool(0).Max);
        }
    }
}
