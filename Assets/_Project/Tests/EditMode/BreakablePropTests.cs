using NUnit.Framework;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class BreakablePropTests
    {
        [Test]
        public void GoldFor_SometimesDrops_OneToThree_SameSeedSameGold()
        {
            var drops = 0;
            for (var seed = 0UL; seed < 1000UL; seed++)
            {
                var gold = BreakableProp.GoldFor(seed);
                Assert.AreEqual(gold, BreakableProp.GoldFor(seed));
                if (gold == 0)
                    continue;
                drops++;
                Assert.That(gold, Is.InRange(BreakableProp.GoldMin, BreakableProp.GoldMax));
            }
            Assert.That(drops, Is.InRange(230, 370), "Yaklaşık %30'unda altın");
        }

        [Test]
        public void Prefabs_BreakInOneHit_LeaveRubble_AndDoNotCountAsKills()
        {
            var root = SandboxSceneBuilder.DefaultRoot;
            foreach (var name in new[] { "barrel_a", "barrel_b", "pot", "jug" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.BreakablePrefabPath(root, name));
                Assert.IsNotNull(prefab, name);
                var instance = Object.Instantiate(prefab);
                try
                {
                    var prop = instance.GetComponent<BreakableProp>();
                    var health = instance.GetComponent<Health>();
                    Assert.AreEqual(Faction.Enemy, health.Faction, "Kılıç vurabilsin");
                    Assert.IsTrue(instance.GetComponent<Collider2D>().isTrigger, "Yolu kapatmaz");
                    Assert.AreEqual(name.StartsWith("barrel") ? SfxId.Breakable : SfxId.PotBreak, prop.BreakSound);

                    var broken = 0;
                    prop.Broken += _ => broken++;
                    var renderer = instance.GetComponentInChildren<SpriteRenderer>();
                    var before = renderer.sprite;
                    prop.Break();
                    prop.Break();
                    Assert.AreEqual(1, broken, "Bir kez kırılır");
                    Assert.IsTrue(prop.IsBroken);
                    Assert.AreNotEqual(before, renderer.sprite, "Yerinde kırıntı kalır");
                    Assert.IsFalse(instance.GetComponent<Collider2D>().enabled, "Kırıntıya vurulmaz");
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            }
        }
    }
}
