using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class WaterEliteTests
    {
        [Test]
        public void RegenStep_CarriesFractions_StopsWhenFull()
        {
            var carry = 0f;
            // 30 can: tik başına 1.5, beş tikte yedi can (küsurat taşınır).
            var healed = 0;
            for (var i = 0; i < 5; i++)
                healed += EnemyElite.RegenStep(30, false, ref carry);
            Assert.AreEqual(7, healed);
            Assert.AreEqual(0, EnemyElite.RegenStep(30, true, ref carry), "Can doluyken yenilenmez");
            Assert.AreEqual(0f, carry, "Doluyken küsurat birikmez");
            Assert.AreEqual(5, EnemyElite.RegenStep(100, false, ref carry), "100 can: tik başına 5");
        }

        private static (GameObject go, Health health, EnemyElite elite) Elite(EliteElement element)
        {
            var go = new GameObject("Skeleton", typeof(Rigidbody2D));
            var health = go.AddComponent<Health>();
            go.AddComponent<EnemyController>();
            health.Configure(100, Faction.Enemy, 0f);
            var elite = go.AddComponent<EnemyElite>();
            elite.Configure(element, null);
            return (go, health, elite);
        }

        [Test]
        public void WaterElite_RegensFivePercentEveryPointThreeSeconds_EvenWhileHit()
        {
            var (go, health, elite) = Elite(EliteElement.Water);
            var reported = 0;
            System.Action<Health, int> onRegen = (target, healed) => reported += target == health ? healed : 0;
            EnemyElite.AnyRegenerated += onRegen;
            try
            {
                health.TakeDamage(new DamageInfo(50, Vector2.right));
                elite.TickRegen(0.3f);
                Assert.AreEqual(55, health.Current);
                health.TakeDamage(new DamageInfo(10, Vector2.right));
                elite.TickRegen(0.9f);
                Assert.AreEqual(60, health.Current, "Vurulsa da yenilemeye devam eder: 45 + 3 tik × 5");
                Assert.AreEqual(20, reported, "Her yenileme hasar yazısına bildirilir (+5 × 4)");
            }
            finally
            {
                EnemyElite.AnyRegenerated -= onRegen;
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void OtherElements_DoNotRegen()
        {
            var (go, health, elite) = Elite(EliteElement.Fire);
            try
            {
                health.TakeDamage(new DamageInfo(50, Vector2.right));
                elite.TickRegen(3f);
                Assert.AreEqual(50, health.Current);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
