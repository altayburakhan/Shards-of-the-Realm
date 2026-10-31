using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ShadowHunterTests
    {
        [Test]
        public void CannotDie_ThreeHitsRepel_ThenReturnsSomewhereElse()
        {
            var go = new GameObject("Hunter", typeof(Rigidbody2D), typeof(CircleCollider2D));
            var health = go.AddComponent<Health>();
            health.Configure(100, Faction.Enemy, 0f);
            var hunter = go.AddComponent<ShadowHunter>();
            hunter.Dress();
            var repelled = 0;
            hunter.Repelled += (_, times, __) => repelled = times;
            hunter.Reappear = () => new Vector3(20f, 5f, 0f);
            try
            {
                health.TakeDamage(new DamageInfo(500, Vector2.right));
                Assert.AreEqual(100, health.Current, "Vuruş canını düşürmez");
                Assert.AreEqual(1, hunter.Hits);
                health.TakeDamageOverTime(1000, null);
                Assert.IsFalse(health.IsDead, "Süreli hasar da öldüremez");

                health.TakeDamage(new DamageInfo(10, Vector2.right));
                health.TakeDamage(new DamageInfo(10, Vector2.right));
                Assert.AreEqual(1, repelled, "Üçüncü vuruşta püskürür");
                Assert.IsTrue(hunter.IsAway);
                Assert.IsFalse(go.GetComponent<Collider2D>().enabled, "Kaçarken vurulamaz");

                hunter.Tick(Time.time + ShadowHunter.FleeSeconds + 0.1f);
                Assert.IsFalse(hunter.IsAway, "Süre bitince döner");
                Assert.AreEqual(new Vector3(20f, 5f, 0f), go.transform.position, "Uzak bir yerde");
                Assert.IsTrue(go.GetComponent<Collider2D>().enabled);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
