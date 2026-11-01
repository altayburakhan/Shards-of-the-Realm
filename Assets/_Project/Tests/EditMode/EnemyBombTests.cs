using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyBombTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in created)
                if (obj != null)
                    Object.DestroyImmediate(obj);
            created.Clear();
        }

        private Health Target(string name, Faction faction, Vector2 position)
        {
            var go = new GameObject(name, typeof(CircleCollider2D));
            created.Add(go);
            go.transform.position = position;
            var health = go.AddComponent<Health>();
            health.Configure(100, faction, 0f);
            return health;
        }

        [Test]
        public void Explode_HitsPlayerFully_EnemiesByHalf_OutOfRangeNot_AndDies()
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            created.Add(definition);
            definition.maxHealth = 12;
            definition.attackDamage = 20;
            var bomber = new GameObject("Bomber", typeof(Rigidbody2D), typeof(CircleCollider2D));
            created.Add(bomber);
            var health = bomber.AddComponent<Health>();
            var controller = bomber.AddComponent<EnemyController>();
            controller.SetDefinition(definition);
            var bomb = bomber.AddComponent<EnemyBomb>();

            var player = Target("Player", Faction.Player, new Vector2(1f, 0f));
            var goblin = Target("Goblin", Faction.Enemy, new Vector2(0f, 1f));
            var far = Target("Far", Faction.Player, new Vector2(EnemyBomb.Radius + 2f, 0f));
            Physics2D.SyncTransforms();

            var struck = bomb.Explode();
            Assert.AreEqual(80, player.Current, "Oyuncuya tam hasar");
            Assert.AreEqual(90, goblin.Current, "Öteki düşmana yarı hasar");
            Assert.AreEqual(100, far.Current, "Alan dışı");
            Assert.AreEqual(2, struck.Count);
            Assert.IsTrue(health.IsDead, "Patlayan ölür");
            Assert.IsTrue(bomb.HasExploded);
            Assert.AreEqual(0, bomb.Explode().Count, "İkinci kez patlamaz");
        }

        [Test]
        public void Bomber_IsBuiltFromItsOwnArt_WithBomb()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.EnemyPrefabPath(SandboxSceneBuilder.DefaultRoot, SandboxSceneBuilder.GoblinBomberId));
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<EnemyBomb>());
            var definition = prefab.GetComponent<EnemyController>().Definition;
            Assert.AreEqual("Bombacı Goblin", definition.displayName);
            Assert.AreEqual(5, definition.firstRoom);
            Assert.AreEqual(Color.white, definition.tint, "Kendi çizimi var, boyanmaz");
            StringAssert.StartsWith("goblin_bomber_", definition.sprite.name);
            Assert.IsTrue(definition.Has(EnemyTags.Goblin));
        }
    }
}
