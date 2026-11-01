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
            // Kodun varsayılan dengesiyle (Unity'deki ayar dosyasından bağımsız).
            using (new DefaultBalance())
            {
                var carry = 0f;
                // 30 can, tik başına %4: 1.2, beş tikte altı can (küsurat taşınır).
                var healed = 0;
                for (var i = 0; i < 5; i++)
                    healed += EnemyElite.RegenStep(30, false, ref carry);
                Assert.AreEqual(6, healed);
                Assert.AreEqual(0, EnemyElite.RegenStep(30, true, ref carry), "Can doluyken yenilenmez");
                Assert.AreEqual(0f, carry, "Doluyken küsurat birikmez");
                Assert.AreEqual(4, EnemyElite.RegenStep(100, false, ref carry), "100 can: tik başına 4");
            }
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
        public void WaterElite_RegensFourPercentEveryHalfSecond_EvenWhileHit()
        {
            // Kodun varsayılan dengesiyle (Unity'deki ayar dosyasından bağımsız).
            using (new DefaultBalance())
            {
                var (go, health, elite) = Elite(EliteElement.Water);
                var reported = 0;
                System.Action<Health, int> onRegen = (target, healed) => reported += target == health ? healed : 0;
                EnemyElite.AnyRegenerated += onRegen;
                try
                {
                    health.TakeDamage(new DamageInfo(50, Vector2.right));
                    elite.TickRegen(0.5f);
                    Assert.AreEqual(54, health.Current);
                    health.TakeDamage(new DamageInfo(10, Vector2.right));
                    elite.TickRegen(1.5f);
                    Assert.AreEqual(56, health.Current, "Vurulsa da yenilemeye devam eder: 44 + 3 tik × 4");
                    Assert.AreEqual(16, reported, "Her yenileme hasar yazısına bildirilir (+4 × 4)");
                }
                finally
                {
                    EnemyElite.AnyRegenerated -= onRegen;
                    Object.DestroyImmediate(go);
                }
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
