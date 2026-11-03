using NUnit.Framework;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class BreakablePropTests
    {
        [Test]
        public void Loot_OneGold_FivePercentScroll_FivePercentPotion_SameSeedSame()
        {
            Assert.AreEqual(1, BreakableProp.Gold, "Hep 1 altın");
            var scroll = ScriptableObject.CreateInstance<ShardsOfTheRealm.Generation.ScrollDefinition>();
            try
            {
                var pool = new[] { scroll };
                int scrolls = 0, potions = 0;
                for (var seed = 0UL; seed < 4000UL; seed++)
                {
                    var dropped = LootRoller.RollBreakableScroll(pool, seed);
                    Assert.AreEqual(dropped, LootRoller.RollBreakableScroll(pool, seed));
                    if (dropped != null) scrolls++;
                    if (LootRoller.RollBreakablePotion(seed)) potions++;
                }
                Assert.AreEqual(0.05f, scrolls / 4000f, 0.015f, "%5 parşömen");
                Assert.AreEqual(0.05f, potions / 4000f, 0.015f, "%5 iksir");
            }
            finally
            {
                Object.DestroyImmediate(scroll);
            }
        }

        [Test]
        public void Prefabs_BreakInOneHit_Vanish_AndDoNotCountAsKills()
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
                    Assert.AreEqual(DungeonTilesBuilder.BreakablePropPath(name), AssetDatabase.GetAssetPath(renderer.sprite),
                        "Yeni çizim (PixelLab, 32 piksel = 1 karo)");
                    Assert.AreEqual(1f, renderer.sprite.bounds.size.x, 0.01f, "Bir karo genişliğinde");
                    prop.Break();
                    prop.Break();
                    Assert.AreEqual(1, broken, "Bir kez kırılır");
                    Assert.IsTrue(prop.IsBroken);
                    Assert.IsFalse(renderer.enabled, "Yerinde kırıntı kalmaz, kaybolur");
                    Assert.IsFalse(instance.GetComponent<Collider2D>().enabled, "Kırıktan sonra vurulmaz");
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            }
        }
    }
}
