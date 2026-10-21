using System.Reflection;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class HiddenChestTests
    {
        private static void Call(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        [Test]
        public void HiddenChest_InvisibleUntilHit_OneSwordHitOpensIt()
        {
            var go = new GameObject("HiddenChest");
            go.AddComponent<BoxCollider2D>().isTrigger = true;
            var renderer = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(go.transform, false);
            var chest = go.AddComponent<Chest>();
            var health = go.AddComponent<Health>();
            var hidden = go.AddComponent<HiddenChest>();
            var sparkle = HiddenChest.CreateSparkle(go.transform, null, 4);
            hidden.Configure(renderer, sparkle);
            Call(hidden, "Awake");
            Call(hidden, "OnEnable");

            Assert.IsFalse(renderer.enabled, "görünmez");
            Assert.IsFalse(chest.OpenOnTouch, "üstünden geçmek açmaz");
            Assert.AreEqual(Faction.Enemy, health.Faction, "kılıç vurabilsin");
            Assert.IsFalse(health.CountsAsKill, "açmak düşman öldürmek sayılmaz");
            Assert.Less(HiddenChest.SparkleColor.a, 0.5f, "parıltı soluk");

            var opened = false;
            chest.Opened += _ => opened = true;
            health.TakeDamage(new DamageInfo(1, Vector2.right, 0f, null));

            Assert.IsTrue(hidden.IsRevealed);
            Assert.IsTrue(renderer.enabled, "vurulunca görünür");
            Assert.IsTrue(opened && chest.IsOpened, "tek vuruşta açılır");

            Object.DestroyImmediate(go);
        }
    }
}
