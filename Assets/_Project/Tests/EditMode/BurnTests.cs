using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class BurnTests
    {
        private static Health Target(int max)
        {
            var health = new GameObject("Player").AddComponent<Health>();
            health.Configure(max, Faction.Player, 0f);
            return health;
        }

        [Test]
        public void Burn_OneDamageEveryPointThreeSeconds_ForTwoSeconds_ReportedAsBurn()
        {
            var target = Target(100);
            var kinds = 0;
            target.Damaged += (hit, dealt) => kinds += hit.Kind == DamageKind.Burn ? 1 : 0;
            var burn = target.gameObject.AddComponent<Burn>();
            burn.Apply(EnemyElite.BurnSeconds, EnemyElite.BurnDamage, EnemyElite.BurnTickSeconds, null);
            Assert.IsTrue(burn.IsBurning);

            burn.Tick(0.3f);
            Assert.AreEqual(99, target.Current);
            for (var i = 0; i < 10; i++)
                burn.Tick(0.3f);
            Assert.AreEqual(94, target.Current, "2 sn: 6 tik × 1");
            Assert.AreEqual(6, kinds, "Her tik yanma hasarı olarak bildirilir");
            Assert.IsFalse(burn.IsBurning);

            Object.DestroyImmediate(target.gameObject);
        }

        [Test]
        public void OnlyFireElite_Burns()
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var go = new GameObject("Goblin", typeof(Rigidbody2D));
            go.AddComponent<Health>();
            var goblin = go.AddComponent<EnemyController>();
            goblin.SetDefinition(definition);
            var target = Target(100);

            try
            {
                goblin.ApplyHitEffects(target);
                Assert.IsFalse(target.TryGetComponent(out Burn _), "Normal düşman yakmaz");

                go.AddComponent<EnemyElite>().Configure(EliteElement.Water, null);
                goblin.ApplyHitEffects(target);
                Assert.IsFalse(target.TryGetComponent(out Burn _), "Su eliti yakmaz");

                Object.DestroyImmediate(go.GetComponent<EnemyElite>());
                go.AddComponent<EnemyElite>().Configure(EliteElement.Fire, null);
                goblin.ApplyHitEffects(target);
                Assert.IsTrue(target.GetComponent<Burn>().IsBurning, "Ateş eliti yakar");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(target.gameObject);
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void DamageNumbers_BurnOrangePoisonGreen_WithIcons()
        {
            Assert.IsTrue(DamageNumberStyle.HasIcon(DamageKind.Burn));
            Assert.IsTrue(DamageNumberStyle.HasIcon(DamageKind.Poison));
            Assert.IsTrue(DamageNumberStyle.HasIcon(DamageKind.Rot), "Çürüme de simgeli");
            Assert.AreEqual(DamageNumberStyle.RotColor, DamageNumberStyle.ColorFor(1, false, DamageKind.Rot));
            Assert.IsFalse(DamageNumberStyle.HasIcon(DamageKind.Hit));
            Assert.IsFalse(DamageNumberStyle.HasIcon(DamageKind.Bleed));
            Assert.AreEqual(DamageNumberStyle.BurnColor, DamageNumberStyle.ColorFor(1, false, DamageKind.Burn));
            Assert.AreEqual(DamageNumberStyle.PoisonColor, DamageNumberStyle.ColorFor(1, false, DamageKind.Poison));
            Assert.AreEqual(DamageNumberStyle.ColorFor(25, false), DamageNumberStyle.ColorFor(25, false, DamageKind.Hit));
        }
    }
}
