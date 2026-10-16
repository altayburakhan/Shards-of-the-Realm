using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class SpawnDirectorTests
    {
        private TestWorld world;
        private DungeonLevel level;
        private GameObject player;
        private SpawnDirector director;
        private EnemyDefinition definition;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            level = world.CreateLevel(out player, out _);

            definition = world.CreateDefinition();
            var enemyTemplate = CreateEnemyTemplate("SkeletonTemplate");
            var goblinTemplate = CreateEnemyTemplate("GoblinTemplate");
            var chestTemplate = CreateChestTemplate("ChestTemplate");
            var trapTemplate = CreatePropTemplate("TrapTemplate");

            director = world.Track(new GameObject("Director")).AddComponent<SpawnDirector>();
            director.Configure(level.Painter, new[] { enemyTemplate, goblinTemplate }, chestTemplate, trapTemplate);
            director.SetScrollPickupPrefab(CreateScrollTemplate("ScrollTemplate"));
        }

        private GameObject CreateScrollTemplate(string name)
        {
            var scroll = world.Track(new GameObject(name));
            scroll.AddComponent<CircleCollider2D>();
            scroll.AddComponent<ScrollPickup>();
            scroll.SetActive(false);
            return scroll;
        }

        private List<ScrollPickup> SpawnedScrolls()
        {
            var scrolls = new List<ScrollPickup>();
            foreach (var go in director.Spawned)
            {
                if (go != null && go.TryGetComponent(out ScrollPickup pickup))
                    scrolls.Add(pickup);
            }
            return scrolls;
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        /// <summary>Prefab yerine sahnede pasif bir şablon (Instantiate aynı şekilde kopyalar).</summary>
        private GameObject CreateEnemyTemplate(string name)
        {
            var enemy = world.CreateEnemy(new Vector2(-50f, -50f), definition, null);
            enemy.name = name;
            var sprite = new GameObject("Sprite");
            sprite.transform.SetParent(enemy.transform, false);
            sprite.AddComponent<SpriteRenderer>();
            enemy.gameObject.AddComponent<HitFlash>();
            enemy.gameObject.SetActive(false);
            return enemy.gameObject;
        }

        private GameObject CreateChestTemplate(string name)
        {
            var chest = world.Track(new GameObject(name));
            chest.AddComponent<BoxCollider2D>();
            chest.AddComponent<SpriteRenderer>();
            chest.AddComponent<Chest>();
            chest.SetActive(false);
            return chest;
        }

        private GameObject CreatePropTemplate(string name)
        {
            var prop = world.Track(new GameObject(name));
            prop.AddComponent<SpriteRenderer>();
            prop.SetActive(false);
            return prop;
        }

        private SpawnPlan Spawn(ulong seed, GenerationSettings settings = null, IReadOnlyList<ScrollSynergy> synergies = null)
        {
            settings ??= new GenerationSettings();
            level.ApplySettings(settings);
            level.Build(seed);
            return director.Spawn(level.CurrentMap, seed, level.Settings, synergies);
        }

        private int CountSpawned(string templatePrefix)
        {
            var count = 0;
            foreach (var go in director.Spawned)
            {
                if (go != null && go.name.StartsWith(templatePrefix))
                    count++;
            }
            return count;
        }

        [Test]
        public void Spawn_CreatesOneObjectPerPlanPoint()
        {
            var plan = Spawn(7UL, new GenerationSettings { chestChance = 1f, trapChance = 0.2f });

            Assert.AreEqual(plan.Points.Count, director.Spawned.Count);
            Assert.AreEqual(plan.Count(SpawnKind.Chest), CountSpawned("ChestTemplate"));
            Assert.AreEqual(plan.Count(SpawnKind.Trap), CountSpawned("TrapTemplate"));
            Assert.AreEqual(plan.Count(SpawnKind.Enemy), CountSpawned("SkeletonTemplate") + CountSpawned("GoblinTemplate"));
        }

        [Test]
        public void SpawnedObjects_AreActiveAtCellCentersUnderDirector()
        {
            var plan = Spawn(7UL);

            for (var i = 0; i < plan.Points.Count; i++)
            {
                var go = director.Spawned[i];
                var cell = plan.Points[i].Cell;
                Assert.IsTrue(go.activeSelf);
                Assert.AreEqual(new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f), go.transform.position);
                Assert.AreSame(director.transform, go.transform.parent);
            }
        }

        [Test]
        public void Variant_PicksEnemyPrefab()
        {
            var plan = Spawn(7UL, new GenerationSettings { enemyDensity = 10f });
            for (var i = 0; i < plan.Points.Count; i++)
            {
                if (plan.Points[i].Kind != SpawnKind.Enemy)
                    continue;
                var expected = plan.Points[i].Variant == 0 ? "SkeletonTemplate" : "GoblinTemplate";
                StringAssert.StartsWith(expected, director.Spawned[i].name);
            }
        }

        [UnityTest]
        public IEnumerator Respawn_RemovesPreviousRoomObjects()
        {
            Spawn(7UL);
            var old = new List<GameObject>(director.Spawned);

            var plan = Spawn(8UL);
            yield return null;

            foreach (var go in old)
                Assert.IsTrue(go == null, "Önceki bölümün nesnesi silinmeli");
            Assert.AreEqual(plan.Points.Count, director.transform.childCount);
        }

        [UnityTest]
        public IEnumerator EliteEnemies_AreStrongerAndKeepTintAfterHit()
        {
            var eliteSynergy = world.Track(ScrollSynergy.Create("elite", "Elit", new[] { "a", "b" }, SynergyFeature.EliteEnemies));
            Spawn(3UL, new GenerationSettings { enemyDensity = 15f }, new[] { eliteSynergy });

            GameObject elite = null;
            foreach (var go in director.Spawned)
            {
                if (go.name.Contains("(Elit)"))
                {
                    elite = go;
                    break;
                }
            }
            Assert.IsNotNull(elite, "Yüksek yoğunlukta en az bir elit düşman çıkmalı");

            var health = elite.GetComponent<Health>();
            Assert.AreEqual(Mathf.RoundToInt(definition.maxHealth * director.EliteHealthMultiplier), health.Max);
            Assert.AreEqual(30, definition.maxHealth, "Ortak tanım değişmemeli");

            var sprite = elite.GetComponentInChildren<SpriteRenderer>();
            Assert.AreEqual(director.EliteTint, sprite.color);

            health.TakeDamage(new DamageInfo(1, Vector2.right));
            yield return TestWorld.WaitPhysics(0.2f);
            yield return null;
            Assert.AreEqual(director.EliteTint, sprite.color, "Vurulduktan sonra elit rengi geri gelmeli");
        }

        [Test]
        public void SpawnedEnemies_GetNavigation()
        {
            var navigation = level.gameObject.AddComponent<PlayerFlowField>();
            navigation.Configure(level, player.transform);
            director.Navigation = navigation;

            var plan = Spawn(7UL);
            var enemies = 0;
            for (var i = 0; i < plan.Points.Count; i++)
            {
                if (plan.Points[i].Kind != SpawnKind.Enemy)
                    continue;
                Assert.AreSame(navigation, director.Spawned[i].GetComponent<EnemyController>().Navigation);
                enemies++;
            }
            Assert.Greater(enemies, 0);
        }

        private ScrollDefinition[] LootPool() => new[]
        {
            world.Track(ScrollDefinition.Create("war", "Savaş")),
            world.Track(ScrollDefinition.Create("treasure", "Hazine")),
        };

        private System.Collections.Generic.List<Chest> SpawnedChests()
        {
            var chests = new System.Collections.Generic.List<Chest>();
            foreach (var go in director.Spawned)
            {
                if (go != null && go.TryGetComponent(out Chest chest))
                    chests.Add(chest);
            }
            return chests;
        }

        [Test]
        public void GroundScrolls_GetDeterministicLootFromPool()
        {
            var pool = LootPool();
            director.SetLootTable(pool);
            Spawn(7UL);

            var scrolls = SpawnedScrolls();
            Assert.That(scrolls.Count, Is.InRange(SpawnPlanner.MinGroundScrolls, SpawnPlanner.MaxGroundScrolls));
            var expected = LootRoller.RollScrolls(scrolls.Count, pool, 7UL);
            for (var i = 0; i < scrolls.Count; i++)
                Assert.AreSame(expected[i], scrolls[i].Scroll);
        }

        [Test]
        public void ChestGivesNoScroll_PickupDoes()
        {
            director.SetLootTable(LootPool());
            var run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, 3, 0.2f, false);
            run.StartOnPlay = false;
            run.SpawnDirector = director;
            ScrollDefinition gained = null;
            run.LootGained += s => gained = s;

            var settings = new GenerationSettings { chestChance = 1f };
            level.ApplySettings(settings);
            run.StartRun(7UL);

            var before = run.Inventory.Count;
            SpawnedChests()[0].Open();
            Assert.AreEqual(before, run.Inventory.Count, "Sandıktan parşömen çıkmamalı");

            var pickup = SpawnedScrolls()[0];
            pickup.Collect();
            pickup.Collect();
            Assert.AreEqual(before + 1, run.Inventory.Count, "Parşömen bir kez alınmalı");
            Assert.AreSame(pickup.Scroll, gained);
        }

        [Test]
        public void OpeningChest_PausesWithUpgradeOffer_ChoosingAppliesAndResumes()
        {
            director.SetLootTable(LootPool());
            var upgrades = player.AddComponent<ShardsOfTheRealm.Gameplay.Upgrades.PlayerUpgrades>();
            var vitality = world.Track(ShardsOfTheRealm.Gameplay.Upgrades.UpgradeDefinition.Create("vitality", "Dayanıklılık",
                ShardsOfTheRealm.Gameplay.Upgrades.StatModifier.Add(ShardsOfTheRealm.Gameplay.Upgrades.PlayerStat.MaxHealth, 20f)));

            var run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, 3, 0.2f, false);
            run.StartOnPlay = false;
            run.SpawnDirector = director;
            run.PlayerUpgrades = upgrades;
            run.SetUpgradePool(new[] { vitality });
            System.Collections.Generic.IReadOnlyList<ShardsOfTheRealm.Gameplay.Upgrades.UpgradeDefinition> offered = null;
            run.UpgradeOfferRequested += offer => offered = offer;

            level.ApplySettings(new GenerationSettings { chestChance = 1f });
            run.StartRun(7UL);
            SpawnedChests()[0].Open();

            Assert.IsTrue(run.IsAwaitingUpgradeChoice);
            Assert.AreEqual(0f, Time.timeScale, "Seçim sırasında oyun durmalı");
            Assert.AreEqual(1, offered.Count);

            Assert.IsTrue(run.ChooseUpgrade(0));
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1, upgrades.Owned.Count);
        }

        [Test]
        public void WithoutChoiceScreen_NoOfferAndNoPause()
        {
            var upgrades = player.AddComponent<ShardsOfTheRealm.Gameplay.Upgrades.PlayerUpgrades>();
            var run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, 3, 0.2f, false);
            run.StartOnPlay = false;
            run.SpawnDirector = director;
            run.PlayerUpgrades = upgrades;
            run.SetUpgradePool(new[] { world.Track(ShardsOfTheRealm.Gameplay.Upgrades.UpgradeDefinition.Create("x", "X")) });

            level.ApplySettings(new GenerationSettings { chestChance = 1f });
            run.StartRun(7UL);
            SpawnedChests()[0].Open();

            Assert.IsFalse(run.IsAwaitingUpgradeChoice);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void NormalEnemies_AreNotElite()
        {
            Spawn(3UL, new GenerationSettings { enemyDensity = 15f });
            foreach (var go in director.Spawned)
                StringAssert.DoesNotContain("(Elit)", go.name);
        }

        [UnityTest]
        public IEnumerator Run_SpawnsOnStartAndOnEveryNewRoom()
        {
            var run = level.gameObject.AddComponent<DungeonRun>();
            run.Configure(level, 3, 0.2f, false);
            run.StartOnPlay = false;
            run.SpawnDirector = director;

            run.StartRun(77UL);
            var firstPlan = director.LastPlan;
            Assert.IsNotNull(firstPlan);
            Assert.Greater(director.Spawned.Count, 0);

            yield return TestWorld.WalkIntoExit(level, player);
            yield return TestWorld.WaitPhysics(0.3f);

            Assert.AreEqual(1, run.Progress.RoomIndex);
            Assert.AreNotSame(firstPlan, director.LastPlan, "Yeni bölümde yeniden yerleşim yapılmalı");
        }
    }
}
