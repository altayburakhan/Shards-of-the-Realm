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
        public const string MossGolemId = "MossGolem";
        public const string TempleWaspId = "TempleWasp";
        public const string SerpentPriestessId = "SerpentPriestess";
        public const string ThornvineId = "Thornvine";
        /// <summary>Yılan Rahibenin çağırdığı küçük yılan (rastgele çıkmaz).</summary>
        public const string SnakelingId = "Snakeling";

        public const string JavelinSpritePath = SandboxSceneBuilder.EnemyFramesFolder + "javelin.png";
        public static string JavelinPrefabPath(string root) => $"{root}/Prefabs/Enemies/Javelin.prefab";
        public const string ThornSpritePath = SandboxSceneBuilder.EnemyFramesFolder + "thorn.png";
        public static string ThornPrefabPath(string root) => $"{root}/Prefabs/Enemies/Thorn.prefab";

        /// <summary>(kimlik, kare klasörü, kare öneki, türler).</summary>
        public static readonly (string id, string folder, string prefix, EnemyTags tags)[] Types =
        {
            (FrogfolkId, "Frogfolk", "frogfolk", EnemyTags.Living | EnemyTags.Animal),
            (LizardSpearmanId, "LizardSpearman", "lizard_spearman", EnemyTags.Living),
            (SporelingId, "Sporeling", "sporeling", EnemyTags.Living),
            (LizardJavelineerId, "LizardJavelineer", "lizard_javelineer", EnemyTags.Living | EnemyTags.Ranged),
            (MossGolemId, "MossGolem", "moss_golem", EnemyTags.None),
            (TempleWaspId, "TempleWasp", "temple_wasp", EnemyTags.Living | EnemyTags.Animal | EnemyTags.Flying),
            (SerpentPriestessId, "SerpentPriestess", "serpent_priestess", EnemyTags.Living | EnemyTags.Ranged),
            (ThornvineId, "Thornvine", "thornvine", EnemyTags.Living | EnemyTags.Ranged),
        };

        private static readonly (string id, string folder, string prefix, EnemyTags tags) SnakelingType =
            (SnakelingId, "Snakeling", "snakeling", EnemyTags.Living | EnemyTags.Animal);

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
            // Yosun Golemi: yavaş, çok dayanıklı; oymalı taş levhası önden gelen vuruşları karşılar (EnemyShield).
            [MossGolemId] = d =>
            {
                d.displayName = "Yosun Golemi";
                d.firstRoom = 5;
                d.maxHealth = 110;
                d.colliderRadius = 0.4f;
                d.moveSpeed = 1.4f;
                d.aggroRange = 7f;
                d.attackRange = 1.2f;
                d.attackDamage = 24;
                d.attackWindup = 0.65f;
                d.attackRecovery = 0.9f;
                d.attackCooldown = 1.6f;
                d.attackKnockback = 7f;
            },
            // Tapınak Arısı: uçar (çukurları aşar), çok hızlı ve kırılgan; iğnesi zehirler.
            [TempleWaspId] = d =>
            {
                d.displayName = "Tapınak Arısı";
                d.firstRoom = 6;
                d.maxHealth = 18;
                d.colliderRadius = 0.24f;
                d.moveSpeed = 4.2f;
                d.aggroRange = 8f;
                d.attackRange = 1f;
                d.attackDamage = 9;
                d.attackWindup = 0.3f;
                d.attackRecovery = 0.4f;
                d.attackCooldown = 1f;
                d.attackKnockback = 2f;
                d.flying = true;
                d.poisonSeconds = 3f;
                d.poisonDamage = 3;
                d.poisonTickSeconds = 0.5f;
            },
            // Yılan Rahibe: kendisi vurmaz; uzaktan yanına küçük yılanlar çağırır, uzak durur (EnemyNecromancer).
            [SerpentPriestessId] = d =>
            {
                d.displayName = "Yılan Rahibe";
                d.firstRoom = 7;
                d.maxHealth = 45;
                d.moveSpeed = 2.2f;
                d.aggroRange = 9f;
                d.attackRange = 6f;
                d.attackDamage = 0;
                // Tıslama (SHA-282): kendisi vurmaz ama yaklaşanı zehirli halkayla iter.
                d.techniqueDamage = 22;
                d.attackWindup = 0.9f;
                d.attackRecovery = 0.6f;
                d.attackCooldown = 6f;
                d.attackKnockback = 0f;
                d.ranged = true;
            },
            // Diken Sarmaşığı: yerinden kıpırdamaz (itilmez de); uzaktan sık diken atar.
            [ThornvineId] = d =>
            {
                d.displayName = "Diken Sarmaşığı";
                d.firstRoom = 8;
                d.maxHealth = 65;
                d.colliderRadius = 0.36f;
                d.moveSpeed = 0f;
                d.aggroRange = 7f;
                d.attackRange = 7f;
                d.attackDamage = 12;
                d.attackWindup = 0.5f;
                d.attackRecovery = 0.3f;
                d.attackCooldown = 1.2f;
                d.attackKnockback = 2f;
                d.ranged = true;
                d.projectileSpeed = 8f;
            },
            // Küçük yılan: hızlı, kırılgan, ısırığı zehirler; yalnız Yılan Rahibe çağırır.
            [SnakelingId] = d =>
            {
                d.displayName = "Küçük Yılan";
                d.firstRoom = 99;
                d.maxHealth = 14;
                d.colliderRadius = 0.2f;
                d.moveSpeed = 3.4f;
                d.aggroRange = 8f;
                d.attackRange = 0.7f;
                d.attackDamage = 6;
                d.attackWindup = 0.3f;
                d.attackRecovery = 0.35f;
                d.attackCooldown = 0.9f;
                d.attackKnockback = 2f;
                d.poisonSeconds = 2f;
                d.poisonDamage = 2;
                d.poisonTickSeconds = 0.5f;
            },
        };

        /// <summary>Bütün tapınak düşmanlarının prefab'ları (Types sırasıyla).</summary>
        public static GameObject[] Build(string root)
        {
            SandboxSceneBuilder.EnsureFolder(root + "/Prefabs/Enemies");
            SandboxSceneBuilder.EnsureFolder(root + "/Data/Enemies");
            var javelin = CreateProjectilePrefab(JavelinPrefabPath(root), "Javelin", JavelinSpritePath, 0.1f);
            var thorn = CreateProjectilePrefab(ThornPrefabPath(root), "Thorn", ThornSpritePath, 0.08f);
            var snakeling = CreateEnemy(root, SnakelingType, null);

            var prefabs = new GameObject[Types.Length];
            for (var i = 0; i < Types.Length; i++)
            {
                var id = Types[i].id;
                prefabs[i] = CreateEnemy(root, Types[i], id == ThornvineId ? thorn : javelin);
                if (id == SporelingId)
                    AddSporeCloud(prefabs[i]);
                else if (id == MossGolemId)
                    EditPrefab(prefabs[i], go => { if (go.GetComponent<EnemyShield>() == null) go.AddComponent<EnemyShield>(); });
                else if (id == SerpentPriestessId)
                    EditPrefab(prefabs[i], go =>
                    {
                        if (!go.TryGetComponent(out EnemyNecromancer summoner))
                            summoner = go.AddComponent<EnemyNecromancer>();
                        summoner.Configure(snakeling, SandboxSceneBuilder.EffectFrames("RootVines", "rootvines"), LightingBuilder.UnlitMaterial());
                    });
                else if (id == ThornvineId)
                    // Kök salmış: konumu donuk, itme ve çekme onu oynatmaz.
                    EditPrefab(prefabs[i], go => go.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeAll);
            }
            AddTechniques(prefabs);
            return prefabs;
        }

        /// <summary>Her tapınak düşmanının özel hamlesi (SHA-282), Types sırasıyla.</summary>
        public static readonly (string id, TechniqueKind kind)[] Techniques =
        {
            (FrogfolkId, TechniqueKind.Leap),
            (LizardSpearmanId, TechniqueKind.Lunge),
            (SporelingId, TechniqueKind.SporeBurst),
            (LizardJavelineerId, TechniqueKind.FanVolley),
            (MossGolemId, TechniqueKind.GroundSlam),
            (TempleWaspId, TechniqueKind.DiveSting),
            (SerpentPriestessId, TechniqueKind.SerpentHiss),
            (ThornvineId, TechniqueKind.ThornNova),
        };

        /// <summary>Prefab'lara EnemyTechnique ekler (varsa türünü yazar).</summary>
        public static void AddTechniques(GameObject[] prefabs)
        {
            foreach (var prefab in prefabs)
            {
                if (prefab == null || !prefab.TryGetComponent(out EnemyController controller) || controller.Definition == null)
                    continue;
                var id = controller.Definition.id;
                foreach (var (techniqueId, kind) in Techniques)
                {
                    if (techniqueId != id)
                        continue;
                    EditPrefab(prefab, go =>
                    {
                        if (!go.TryGetComponent(out EnemyTechnique technique))
                            technique = go.AddComponent<EnemyTechnique>();
                        technique.Configure(kind);
                    });
                }
            }
        }

        private static GameObject CreateEnemy(string root, (string id, string folder, string prefix, EnemyTags tags) type, GameObject projectile)
        {
            var (id, folder, prefix, tags) = type;
            var definition = SandboxSceneBuilder.GetOrCreateEnemyDefinition(SandboxSceneBuilder.EnemyDefinitionPath(root, id), id, d =>
            {
                Defaults[id](d);
                d.tags = tags;
                d.tint = Color.white;
            });
            var idle = SandboxSceneBuilder.EnemyFrames(folder, prefix, "idle");
            definition.sprite = idle.Length > 0 ? Facing8.Slice(idle, Facing8.South)[0] : null;
            if (definition.ranged && projectile != null)
                definition.projectile = projectile;
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssetIfDirty(definition);
            return SandboxSceneBuilder.CreateEnemyPrefab(SandboxSceneBuilder.EnemyPrefabPath(root, id), definition, idle,
                SandboxSceneBuilder.EnemyFrames(folder, prefix, "run"), SandboxSceneBuilder.EnemyFrames(folder, prefix, "attack"));
        }

        private static void EditPrefab(GameObject prefab, Action<GameObject> edit)
        {
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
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

        /// <summary>Ciritçinin ciriti, sarmaşığın dikeni: okla aynı mermi, kendi görseli.</summary>
        private static GameObject CreateProjectilePrefab(string path, string name, string spritePath, float radius)
        {
            var projectile = new GameObject(name);
            var body = projectile.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = projectile.AddComponent<CircleCollider2D>();
            collider.radius = radius;
            collider.isTrigger = true;
            SandboxSceneBuilder.AddSpriteChild(projectile, "Sprite", SandboxSceneBuilder.LoadSprite(spritePath), 6);
            projectile.AddComponent<Projectile>();
            return SandboxSceneBuilder.SavePrefab(projectile, path);
        }
    }
}
