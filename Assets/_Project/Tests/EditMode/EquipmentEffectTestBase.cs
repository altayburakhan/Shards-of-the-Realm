using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Takım testlerinin ortak kurulumu: oyuncu prefab'ı, eşya asset'leri, kukla düşmanlar; sonda hepsi silinir.</summary>
    public abstract class EquipmentEffectTestBase
    {
        protected static readonly Vector2 Origin = new Vector2(500f, 500f);
        protected readonly List<Object> created = new List<Object>();

        protected static EquipmentDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));

        [TearDown]
        public void CleanupCreated()
        {
            Burn.EnemyMaxHealthBonus = 0f;
            EquipmentEffects.ClearLinks();
            Burn.FireVulnerability = null;
            Health.IncomingAmplifier = null;
            foreach (var flipbook in Object.FindObjectsByType<EffectFlipbook>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(flipbook.gameObject);
            foreach (var obj in created)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            created.Clear();
        }

        protected GameObject Player(out PlayerEquipment equipment, out EquipmentEffects effects)
        {
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            created.Add(player);
            player.transform.position = Origin;
            equipment = player.GetComponent<PlayerEquipment>();
            effects = player.GetComponent<EquipmentEffects>();
            return player;
        }

        /// <summary>Sersemleyebilen kukla düşman (Health, çarpıştırıcı, Rigidbody2D, Stagger).</summary>
        protected Health Enemy(Vector2 position, int max = 100)
        {
            var go = new GameObject("Dummy", typeof(CircleCollider2D));
            created.Add(go);
            go.transform.position = position;
            go.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var health = go.AddComponent<Health>();
            health.Configure(max, Faction.Enemy, 0f);
            go.AddComponent<Stagger>();
            Physics2D.SyncTransforms();
            return health;
        }

        /// <summary>attacker'ın oyuncuya önden vurduğu bir vuruş (blok için).</summary>
        protected static DamageInfo HitFrom(Health attacker, int amount = 10) =>
            new DamageInfo(amount, Vector2.down, 0f, attacker.gameObject);
    }
}
