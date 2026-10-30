using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyShieldTests
    {
        [Test]
        public void IsFrontal_OnlyHitsFromTheFacingSide()
        {
            var facing = Vector2.down;
            // Saldıran aşağıda (kalkanın önünde): vuruş yukarı doğru gider.
            Assert.IsTrue(EnemyShield.IsFrontal(Vector2.up, facing), "Önden");
            Assert.IsTrue(EnemyShield.IsFrontal(new Vector2(0.6f, 0.8f), facing), "Önden, biraz çapraz");
            Assert.IsFalse(EnemyShield.IsFrontal(Vector2.left, facing), "Yandan");
            Assert.IsFalse(EnemyShield.IsFrontal(Vector2.down, facing), "Arkadan");
        }

        [Test]
        public void Filter_BlocksFrontalHits_NotDamageOverTime()
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var go = new GameObject("Soldier", typeof(Rigidbody2D));
            go.AddComponent<Health>();
            var controller = go.AddComponent<EnemyController>();
            controller.SetDefinition(definition);
            var shield = go.AddComponent<EnemyShield>();
            try
            {
                // Bakış yönü varsayılan olarak aşağı: saldıran aşağıda.
                var front = shield.Filter(new DamageInfo(50, Vector2.up, 10f));
                Assert.AreEqual(10, front.Amount, "Önden %20 geçer");
                Assert.AreEqual(2f, front.Knockback, 1e-4f);
                Assert.AreEqual(50, shield.Filter(new DamageInfo(50, Vector2.down, 10f)).Amount, "Arkadan tam");
                var poison = new DamageInfo(4, Vector2.up, 0f, null, kind: DamageKind.Poison);
                Assert.AreEqual(4, shield.Filter(poison).Amount, "Zehir kalkanla durmaz");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(definition);
            }
        }
    }
}
