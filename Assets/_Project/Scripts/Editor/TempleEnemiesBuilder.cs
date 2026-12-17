using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Yosunlu Tapınak düşmanları (SHA-274..): tanımlar (yoksa varsayılanlarla; varsa Inspector ayarları korunur),
    /// prefab'lar ve özel davranışlar. Kareler PixelLab'den (Tools/enemy_art/source/&lt;ad&gt;), zindan düşmanlarıyla
    /// aynı boru hattı. Sıra = ilk çıktığı bölüm.
    /// </summary>
    public static class TempleEnemiesBuilder
    {
        public const string FrogfolkId = "Frogfolk";
        public const string LizardSpearmanId = "LizardSpearman";
        public const string SporelingId = "Sporeling";
        public const string LizardJavelineerId = "LizardJavelineer";

        public const string JavelinSpritePath = SandboxSceneBuilder.EnemyFramesFolder + "javelin.png";
        public static string JavelinPrefabPath(string root) => $"{root}/Prefabs/Enemies/Javelin.prefab";

        /// <summary>(kimlik, kare klasörü, kare öneki, türler).</summary>
        public static readonly (string id, string folder, string prefix, EnemyTags tags)[] Types =
        {
            (FrogfolkId, "Frogfolk", "frogfolk", EnemyTags.Living | EnemyTags.Animal),
            (LizardSpearmanId, "LizardSpearman", "lizard_spearman", EnemyTags.Living),
            (SporelingId, "Sporeling", "sporeling", EnemyTags.Living),
            (LizardJavelineerId, "LizardJavelineer", "lizard_javelineer", EnemyTags.Living | EnemyTags.Ranged),
        };

        /// <summary>Varsayılan değerler (bölge 2 zindandan ~1.5 kat güçlü başlar; ince ayar SHA-279).</summary>
        private static readonly Dictionary<string, Action<EnemyDefinition>> Defaults = new Dictionary<string, Action<EnemyDefinition>>
        {
            // Kurbağa Adam: iri ve inatçı; taş topuzunu ağır indirir, iyi geri iter.
            [FrogfolkId] = d =>
            {
                d.displayName = "Kurbağa Adam";
                d.firstRoom = 1;
                d.maxHealth = 60;
                d.colliderRadius = 0.34f;
                d.moveSpeed = 2.4f;
                d.aggroRange = 7f;
                d.attackRange = 1.1f;
                d.attackDamage = 13;
                d.attackWindup = 0.4f;
                d.attackRecovery = 0.4f;
                d.attackCooldown = 0.9f;
                d.attackKnockback = 6f;
            },
            // Kertenkele Mızrakçı: mızrağı uzun; menzilin dışından uzun bir hazırlıkla dürter.
            [LizardSpearmanId] = d =>
            {
                d.displayName = "Kertenkele Mızrakçı";
                d.firstRoom = 2;
                d.maxHealth = 70;
                d.moveSpeed = 2.2f;
                d.aggroRange = 7f;
                d.attackRange = 1.8f;
                d.attackDamage = 20;
                d.attackWindup = 0.55f;
                d.attackRecovery = 0.5f;
                d.attackCooldown = 1.3f;
                d.attackKnockback = 5f;
            },
            // Spor Mantarı: yavaş ve dayanıklı; kafa darbesi zehirler, ölünce yerinde zehirli spor bulutu kalır.
            [SporelingId] = d =>
            {
                d.displayName = "Spor Mantarı";
                d.firstRoom = 3;
                d.maxHealth = 75;
                d.colliderRadius = 0.32f;
                d.moveSpeed = 1.5f;
                d.aggroRange = 6f;
                d.attackRange = 0.9f;
                d.attackDamage = 14;
                d.attackWindup = 0.5f;
                d.attackRecovery = 0.4f;
                d.attackCooldown = 1.2f;
                d.attackKnockback = 3f;
                d.poisonSeconds = 2f;
                d.poisonDamage = 2;
                d.poisonTickSeconds = 0.5f;
            },
            // Kertenkele Ciritçi: uzaktan ağır ve yavaş cirit atar, yaklaşınca geri kaçar.
            [LizardJavelineerId] = d =>
            {
                d.displayName = "Kertenkele Ciritçi";
                d.firstRoom = 4;
                d.maxHealth = 40;
                d.moveSpeed = 2.4f;
                d.aggroRange = 8f;
                d.attackRange = 7f;
                d.attackDamage = 16;
                d.attackWindup = 0.7f;
                d.attackRecovery = 0.4f;
                d.attackCooldown = 2f;
                d.attackKnockback = 4f;
                d.ranged = true;
                d.projectileSpeed = 9f;
            },
        };

        /// <summary>Bütün tapınak düşmanlarının prefab'ları (Types sırasıyla).</summary>
        public static GameObject[] Build(string root)
        {
            SandboxSceneBuilder.EnsureFolder(root + "/Prefabs/Enemies");
            SandboxSceneBuilder.EnsureFolder(root + "/Data/Enemies");
            var javelin = CreateJavelinPrefab(JavelinPrefabPath(root));

            var prefabs = new GameObject[Types.Length];
            for (var i = 0; i < Types.Length; i++)
            {
                var (id, folder, prefix, tags) = Types[i];
                var definition = SandboxSceneBuilder.GetOrCreateEnemyDefinition(SandboxSceneBuilder.EnemyDefinitionPath(root, id), id, d =>
                {
                    Defaults[id](d);
                    d.tags = tags;
                    d.tint = Color.white;
                });
                var idle = SandboxSceneBuilder.EnemyFrames(folder, prefix, "idle");
                definition.sprite = idle.Length > 0 ? Facing8.Slice(idle, Facing8.South)[0] : null;
                if (definition.ranged)
                    definition.projectile = javelin;
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssetIfDirty(definition);
                prefabs[i] = SandboxSceneBuilder.CreateEnemyPrefab(SandboxSceneBuilder.EnemyPrefabPath(root, id), definition, idle,
                    SandboxSceneBuilder.EnemyFrames(folder, prefix, "run"), SandboxSceneBuilder.EnemyFrames(folder, prefix, "attack"));
                if (id == SporelingId)
                    AddSporeCloud(prefabs[i]);
            }
            return prefabs;
        }

        /// <summary>Spor bulutu: hayalet dumanının kareleri yeşile boyanır (SporeCloud).</summary>
        private static void AddSporeCloud(GameObject prefab)
        {
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            if (!root.TryGetComponent(out EnemySporeCloud cloud))
                cloud = root.AddComponent<EnemySporeCloud>();
            cloud.Configure(SandboxSceneBuilder.EffectFrames("GhostPuff", "ghostpuff"), LightingBuilder.UnlitMaterial());
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Ciritçinin ciriti: okla aynı mermi, daha uzun görsel.</summary>
        private static GameObject CreateJavelinPrefab(string path)
        {
            var javelin = new GameObject("Javelin");
            var body = javelin.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = javelin.AddComponent<CircleCollider2D>();
            collider.radius = 0.1f;
            collider.isTrigger = true;
            SandboxSceneBuilder.AddSpriteChild(javelin, "Sprite", SandboxSceneBuilder.LoadSprite(JavelinSpritePath), 6);
            javelin.AddComponent<Projectile>();
            return SandboxSceneBuilder.SavePrefab(javelin, path);
        }
    }
}
