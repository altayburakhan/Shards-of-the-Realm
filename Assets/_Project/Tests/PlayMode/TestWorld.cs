using System.Collections;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// PlayMode testleri için küçük bir dünya kurucu: karakter oluşturur ve test sonunda temizler.
    /// </summary>
    public class TestWorld
    {
        private readonly List<Object> created = new List<Object>();

        public T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        public void Cleanup()
        {
            foreach (var obj in created)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            created.Clear();
        }

        public GameObject CreateBody(string name, Vector2 position, bool kinematic = false)
        {
            var go = Track(new GameObject(name));
            go.transform.position = position;
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            if (kinematic)
                body.bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<CircleCollider2D>().radius = 0.3f;
            return go;
        }

        public Health CreateTarget(Vector2 position, Faction faction, int maxHealth = 50, float invulnerability = 0f, bool kinematic = false)
        {
            var go = CreateBody("Target", position, kinematic);
            go.AddComponent<Stagger>();
            var health = go.AddComponent<Health>();
            health.Configure(maxHealth, faction, invulnerability);
            return health;
        }

        /// <summary>Sağa bakan, 100 canlı bir oyuncu.</summary>
        public PlayerCombat CreatePlayer(Vector2 position)
        {
            var go = CreateBody("Player", position);
            go.AddComponent<Stagger>();
            go.AddComponent<Health>().Configure(100, Faction.Player, 0f);
            var movement = go.AddComponent<PlayerMovement>();
            var combat = go.AddComponent<PlayerCombat>();

            movement.SetMoveInput(Vector2.right);
            movement.SetMoveInput(Vector2.zero);
            return combat;
        }

        public EnemyDefinition CreateDefinition(float aggro = 5f, float range = 0.9f, float windup = 0.2f, int damage = 10)
        {
            var definition = Track(ScriptableObject.CreateInstance<EnemyDefinition>());
            definition.maxHealth = 30;
            definition.moveSpeed = 3f;
            definition.aggroRange = aggro;
            definition.attackRange = range;
            definition.attackWindup = windup;
            definition.attackRecovery = 0.2f;
            definition.attackCooldown = 0.5f;
            definition.attackDamage = damage;
            definition.attackKnockback = 0f;
            return definition;
        }

        public EnemyController CreateEnemy(Vector2 position, EnemyDefinition definition, Transform target)
        {
            var go = CreateBody("Enemy", position);
            go.AddComponent<Stagger>();
            go.AddComponent<Health>();
            var enemy = go.AddComponent<EnemyController>();
            enemy.SetDefinition(definition);
            enemy.Target = target;
            return enemy;
        }

        public static IEnumerator WaitPhysics(float seconds)
        {
            var end = Time.time + seconds;
            do
            {
                yield return new WaitForFixedUpdate();
            } while (Time.time < end);
        }
    }
}
