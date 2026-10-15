using System.Collections;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.Tilemaps;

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

        /// <summary>
        /// Çizici, "Player" etiketli oyuncu ve uzakta başlayan çıkış kapısıyla bir bölüm kurar (henüz Build edilmemiş).
        /// </summary>
        public DungeonLevel CreateLevel(out GameObject player, out ExitPortal exit)
        {
            var set = Track(ScriptableObject.CreateInstance<MapTileSet>());
            set.floor = Track(ScriptableObject.CreateInstance<Tile>());
            set.wall = Track(ScriptableObject.CreateInstance<Tile>());

            var grid = Track(new GameObject("Grid", typeof(Grid)));
            var painter = grid.AddComponent<MapTilePainter>();
            painter.Configure(CreateTilemap(grid, "Floor"), CreateTilemap(grid, "Walls"), set);

            player = CreateBody("Player", Vector2.zero);
            player.tag = "Player";

            // Kapı oyuncudan uzakta başlamalı; üst üste başlarlarsa test başlamadan tetiklenir.
            var exitGo = Track(new GameObject("Exit"));
            exitGo.transform.position = new Vector3(-100f, -100f, 0f);
            exitGo.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 0.8f);
            exit = exitGo.AddComponent<ExitPortal>();

            var level = Track(new GameObject("Level")).AddComponent<DungeonLevel>();
            level.Configure(painter, player.transform, exit, null, buildAtStart: false);
            return level;
        }

        private static Tilemap CreateTilemap(GameObject grid, string name)
        {
            var go = new GameObject(name, typeof(Tilemap));
            go.transform.SetParent(grid.transform, false);
            return go.GetComponent<Tilemap>();
        }

        /// <summary>Oyuncuyu bölümün çıkışına ışınlar ve fiziğin bunu fark etmesini bekler.</summary>
        public static IEnumerator WalkIntoExit(DungeonLevel level, GameObject player)
        {
            yield return new WaitForFixedUpdate();
            var exit = level.CurrentMap.Exit;
            player.GetComponent<Rigidbody2D>().position = new Vector2(exit.x + 0.5f, exit.y + 0.5f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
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
