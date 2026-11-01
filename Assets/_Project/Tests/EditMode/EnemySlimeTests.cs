using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EnemySlimeTests
    {
        [Test]
        public void BigSlime_SplitsIntoTwoSmall_WhenItDies_SmallOnesDoNotSplit()
        {
            var root = SandboxSceneBuilder.DefaultRoot;
            var big = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.EnemyPrefabPath(root, SandboxSceneBuilder.SlimeId));
            var small = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.EnemyPrefabPath(root, SandboxSceneBuilder.SlimeSmallId));
            Assert.IsNotNull(big.GetComponent<EnemySlime>().SplitPrefab, "Büyük balçık bölünür");
            Assert.AreSame(small, big.GetComponent<EnemySlime>().SplitPrefab);
            Assert.IsNull(small.GetComponent<EnemySlime>().SplitPrefab, "Küçük bölünmez");
            Assert.IsNotNull(big.GetComponent<EnemyController>().Definition.sprite);

            var parent = new GameObject("Spawned");
            try
            {
                var slime = Object.Instantiate(big, parent.transform);
                var component = slime.GetComponent<EnemySlime>();
                typeof(EnemySlime).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance |
                                                         System.Reflection.BindingFlags.NonPublic).Invoke(component, null);
                var health = slime.GetComponent<Health>();
                health.Configure(10, Faction.Enemy, 0f);
                health.TakeDamage(new DamageInfo(100, Vector2.right));
                Assert.AreEqual(1 + EnemySlime.SplitCount, parent.transform.childCount, "Ölünce iki küçük balçık");
                foreach (Transform child in parent.transform)
                {
                    if (child.gameObject != slime)
                        Assert.IsTrue(child.GetComponent<Health>().IsInvulnerable, "Bölünürken hasar almaz");
                }
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }
    }
}
