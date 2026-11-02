using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class DungeonSceneBuilderTests
    {
        private const string TestRoot = "Assets/_Project/__DungeonBuilderTest";
        private DungeonLevel level;

        [OneTimeSetUp]
        public void BuildOnce()
        {
            DungeonSceneBuilder.Build(TestRoot, 7UL);
            level = Object.FindAnyObjectByType<DungeonLevel>();
        }

        [OneTimeTearDown]
        public void Cleanup() => AssetDatabase.DeleteAsset(TestRoot);

        private static Vector3 CenterOf(Vector2Int cell) => new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

        [Test]
        public void Level_IsWiredUp()
        {
            Assert.IsNotNull(level);
            Assert.IsNotNull(level.Painter);
            Assert.IsTrue(level.Painter.TileSet.IsComplete);
            Assert.IsNotNull(level.Player.GetComponent<PlayerMovement>());
            Assert.IsNotNull(level.Exit);
            Assert.AreSame(level.Player, level.FollowCamera.Follow);
        }

        [Test]
        public void SharedTileSet_NeverPointsIntoTheTemporaryTestFolder()
        {
            // Test klasörü silinince setteki bağlantılar kopmasın (bir kez oldu: zemin boş kaldı).
            var set = AssetDatabase.LoadAssetAtPath<MapTileSet>(DungeonSceneBuilder.TileSetPath);
            var tiles = new System.Collections.Generic.List<Object> { set.floor, set.wall, set.wallFaceSingle, set.pit };
            tiles.AddRange(set.floorDetails);
            tiles.AddRange(set.floorAtlas);
            tiles.AddRange(set.wallFaceLower);
            tiles.AddRange(set.wallFaceUpper);
            // Kenar çeşitli duvar üstünde oluşmayan bileşimler (kayaya bakan kenar açık sayılamaz) bilerek boş.
            foreach (var top in set.wallTops)
                if (top != null)
                    tiles.Add(top);
            tiles.AddRange(set.faceDecorUpper);
            tiles.AddRange(set.faceDecorLower);
            tiles.AddRange(set.wallProps);
            tiles.AddRange(set.openProps);
            tiles.AddRange(set.wallDecor);
            foreach (var tile in tiles)
            {
                Assert.IsNotNull(tile);
                StringAssert.DoesNotStartWith(TestRoot, AssetDatabase.GetAssetPath(tile));
            }
        }

        [Test]
        public void Floor_IsOneSeamlessTexture_RepeatingEveryAtlasSize()
        {
            var set = AssetDatabase.LoadAssetAtPath<MapTileSet>(DungeonSceneBuilder.TileSetPath);
            var n = set.floorAtlasSize;
            Assert.AreEqual(DungeonTilesBuilder.FloorAtlasSize, n);
            Assert.AreEqual(n * n, set.floorAtlas.Length);
            var here = set.FloorAt(CellType.Floor, new Vector2Int(3, 5));
            Assert.AreSame(here, set.FloorAt(CellType.Corridor, new Vector2Int(3 + n, 5 - n)), "n hücrede bir tekrar");
            Assert.AreNotSame(here, set.FloorAt(CellType.Floor, new Vector2Int(4, 5)), "Komşu hücre dokunun komşu parçası");
            Assert.AreSame(set.floorAtlas[(n - 1) * n], set.FloorAt(CellType.Floor, new Vector2Int(0, 0)),
                "Hücre (0,0) dokunun sol alt parçası (doku satırları üstten sayılır)");
        }

        [Test]
        public void Walls_UseTheSeamlessRockMaterial()
        {
            var renderer = level.Painter.WallTilemap.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>();
            Assert.AreEqual(DungeonTilesBuilder.RockShaderName, renderer.sharedMaterial.shader.name);
            Assert.IsNotNull(renderer.sharedMaterial.GetTexture("_RockTex"), "Kaya dokusu bağlı");
            Assert.IsNotNull(level.Painter.TileSet.rockFill, "Derindeki kaya da çizilir");
        }

        [Test]
        public void DecorLayer_IsWired_WallPropsAreBreakableObjectsNow()
        {
            Assert.IsNotNull(level.Painter.DecorTilemap);
            Assert.IsNotEmpty(level.Painter.TileSet.openProps, "Oda ortasındaki iskelet ve kan lekesi karo");
            Assert.IsNotEmpty(level.Painter.TileSet.wallDecor, "Duvar dibindeki kafes ve zincirli iskelet karo");
            Assert.IsEmpty(level.Painter.TileSet.wallProps, "Fıçı ve küpler kırılabilir nesne (BreakableProp)");
        }

        [Test]
        public void BossRoom_HasBossPrefabAndHiddenHealthBar()
        {
            var run = Object.FindAnyObjectByType<DungeonRun>();
            Assert.IsTrue(run.HasBossRoom);
            Assert.IsNotNull(run.BossPrefab);
            Assert.IsNotNull(run.BossPrefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossController>());
            Assert.IsNotNull(run.BossPrefab.GetComponent<ShardsOfTheRealm.Gameplay.Combat.DeathHandler>());

            var bar = Object.FindAnyObjectByType<BossHealthBar>(FindObjectsInactive.Include);
            Assert.IsNotNull(bar);
            Assert.IsFalse(bar.IsShown);
            Assert.IsNotNull(Object.FindAnyObjectByType<RunDebugKeys>(), "F9 kısayolu sahnede olmalı");
        }

        [Test]
        public void Level_IsPreviewedWithRequestedSeed()
        {
            // Önizleme, run seed'i 7 olan run'ın ilk bölümüdür.
            var firstRoomSeed = new RunProgress(7UL, DungeonRun.DefaultRoomCount).CurrentMapSeed;
            var expected = MapGenerator.Generate(firstRoomSeed, new GenerationSettings());

            Assert.AreEqual(firstRoomSeed, level.Seed);
            Assert.AreEqual(expected.ComputeHash(), level.CurrentMap.ComputeHash());
            Assert.Greater(level.Painter.FloorTilemap.GetUsedTilesCount(), 0);
        }

        [Test]
        public void PlayerAndExit_AreAtStartAndExit()
        {
            Assert.AreEqual(CenterOf(level.CurrentMap.Start), level.Player.position);
            Assert.AreEqual(CenterOf(level.CurrentMap.Exit), level.Exit.transform.position);
        }

        [Test]
        public void Walls_HaveCollider()
        {
            var walls = level.Painter.WallTilemap;
            Assert.IsNotNull(walls.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>());
            Assert.IsNotNull(walls.GetComponent<CompositeCollider2D>());
        }

        [Test]
        public void Exit_IsTriggerWithSprite()
        {
            Assert.IsTrue(level.Exit.GetComponent<Collider2D>().isTrigger);
            Assert.IsNotNull(level.Exit.GetComponentInChildren<SpriteRenderer>().sprite);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.ExitPrefabPath(TestRoot)));
        }

        [Test]
        public void Ui_IsPresent()
        {
            Assert.IsNotNull(Object.FindAnyObjectByType<PlayerHud>());
            Assert.IsNull(Object.FindAnyObjectByType<GameOverScreen>(), "Dungeon'da ölüm ekranı RunEndScreen'in işi");
            Assert.AreEqual(RunHud.FormatRoom(0), Object.FindAnyObjectByType<RunHud>().Text);

            var fader = Object.FindAnyObjectByType<ScreenFader>();
            Assert.IsNotNull(fader);
            Assert.AreEqual(0f, fader.Alpha, "Kararma başta görünmez olmalı");
            Assert.Greater(fader.FadeInOnStart, 0f, "Sahne siyahtan açılmalı");
        }

        [Test]
        public void Run_DrivesTheLevel()
        {
            var run = level.GetComponent<DungeonRun>();

            Assert.IsNotNull(run);
            Assert.AreSame(level, run.Level);
            Assert.AreEqual(DungeonRun.DefaultRoomCount, run.RoomCount);
            Assert.IsNotNull(run.PlaytestRequest, "Map Preview'dan oynayabilmek için istek bağlı olmalı");
        }

        [Test]
        public void RunEndScreen_IsHiddenOnTopAndShowsSummary()
        {
            var screen = Object.FindAnyObjectByType<RunEndScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen);
            Assert.IsFalse(screen.IsShown);
            var canvas = screen.GetComponent<Canvas>();
            Assert.IsTrue(canvas.overrideSorting && canvas.sortingOrder > 0, "Kararmanın üstünde çizilmeli");
            Assert.IsNotNull(screen.GetComponent<UnityEngine.UI.GraphicRaycaster>(), "Buton tıklanabilmeli");

            try
            {
                screen.Show(true);
                Assert.IsTrue(screen.IsShown);
                Assert.AreEqual(RunSummary.VictoryTitle, screen.TitleText);
                var run = Object.FindAnyObjectByType<DungeonRun>();
                Assert.AreEqual($"Seed: {run.RunSeed}", screen.SeedText);
                Assert.AreEqual(screen.LastSummary.Progress, screen.ProgressText, "Bölüm ayrı, büyük yazıda");
                Assert.AreEqual("0", screen.KillsText);
                Assert.AreEqual(screen.LastSummary.Upgrades.Count.ToString(), screen.UpgradesText);
            }
            finally
            {
                screen.Hide();
                Time.timeScale = 1f;
            }
        }

        [Test]
        public void CombineScreen_IsPresentHiddenAndClickable()
        {
            var screen = Object.FindAnyObjectByType<ScrollCombineScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen);
            Assert.IsFalse(screen.IsShown);
            Assert.IsNotNull(Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>(), "Fare tıklamaları için EventSystem gerekli");
            var canvas = screen.GetComponentInParent<Canvas>(true);
            Assert.IsNotNull(canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>(), "Butonlara tıklanabilmesi için Canvas'ta GraphicRaycaster gerekli");
            Assert.LessOrEqual(screen.PreferredContentHeight, ScrollCombineScreen.ReferenceHeight, "pencere ekrana sığar");
            foreach (var scroll in DungeonSceneBuilder.LoadStartingScrolls())
            {
                Assert.IsNotNull(scroll.icon, scroll.id + " parşömeninin PixelLab simgesi");
                Assert.AreEqual(scroll.displayName.Split(' ')[0], ScrollCombineScreen.ShortName(scroll), "kartın altında kısa ad");
            }
            var upgradeScreen = Object.FindAnyObjectByType<UpgradeChoiceScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(upgradeScreen);
            Assert.LessOrEqual(upgradeScreen.PreferredContentHeight, UpgradeChoiceScreen.ReferenceHeight, "ödül kartları ekrana sığar");
            foreach (var upgrade in DungeonSceneBuilder.LoadUpgrades())
                Assert.IsNotNull(upgrade.icon, upgrade.id + " yükseltmesinin PixelLab simgesi");
        }

        [Test]
        public void Run_KnowsAllProjectSynergies()
        {
            var run = level.GetComponent<DungeonRun>();
            Assert.AreEqual(DungeonSceneBuilder.LoadSynergies().Count, run.Synergies.Count);
            Assert.GreaterOrEqual(run.Synergies.Count, 4);
        }

        [Test]
        public void Music_ExploreAmbienceAndBoss_CrossfadeStep()
        {
            var music = Object.FindAnyObjectByType<DungeonMusic>();
            Assert.IsNotNull(music, "Zindanda müzik var");
            Assert.IsNotNull(music.ExploreClip);
            Assert.IsNotNull(music.AmbienceClip);
            Assert.IsNotNull(music.BossClip);
            Assert.AreEqual(DungeonMusic.Mode.Explore, music.Current);
            Assert.AreEqual(0.5f, DungeonMusic.Step(0f, 1f, 1f, DungeonMusic.CrossfadeSeconds), 1e-4f, "2 sn geçişin yarısı");
            Assert.AreEqual(1f, DungeonMusic.Step(0.9f, 1f, 1f, DungeonMusic.CrossfadeSeconds), 1e-4f, "Hedefi aşmaz");
        }

        [Test]
        public void Run_Has24Rooms_MadSoldier8_Minotaur16_CursedKnightLast()
        {
            var run = level.GetComponent<DungeonRun>();
            Assert.AreEqual(24, run.RoomCount);
            Assert.AreEqual(8, run.MidBosses[0].afterRoom);
            Assert.AreEqual(16, run.MidBosses[1].afterRoom);
            var knight = run.BossPrefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossController>();
            Assert.AreEqual(DungeonSceneBuilder.CursedKnightName, knight.Name);
            Assert.IsTrue(knight.Knight.frontShield, "ön kalkan");
            Assert.IsNotNull(run.BossPrefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossShield>());
            Assert.IsTrue(knight.Tuning.throwShieldOnEnrage);
            Assert.Greater(knight.Knight.echoCount, 0, "yankılı kılıç");
            CollectionAssert.AreEquivalent(new[]
            {
                ShardsOfTheRealm.Gameplay.Enemies.BossAttack.PhantomStrike, ShardsOfTheRealm.Gameplay.Enemies.BossAttack.BladeRain,
                ShardsOfTheRealm.Gameplay.Enemies.BossAttack.SoulChain,
            }, knight.Tuning.specials, "hücum ve yere vuruş yok (öteki bosslara benzemesin)");
            var vfx = knight.KnightVfx;
            foreach (var frames in new[] { vfx.echoSlash, vfx.phantomDash, vfx.phantomPoof, vfx.bladeSigil, vfx.bladeImpact,
                         vfx.chainHead, vfx.hexSkulls })
                Assert.Greater(frames.Length, 0, "PixelLab efekt kareleri");
            Assert.IsNotNull(vfx.ghostBlade, "hayalet kılıç");
            Assert.IsNotNull(vfx.chainLink, "zincir halkası");
            Assert.IsNotNull(vfx.material, "ışıktan etkilenmez");
            Assert.AreEqual(2, knight.Definition.shardIndex, "tabletin 3. parçası");
            Assert.IsNotNull(run.MidBosses[0].prefab);
            var soldier = run.MidBosses[0].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossController>();
            Assert.AreEqual("Deli Asker", soldier.Name);
            // Sayısal değerler Unity'den düzenlenir (Data/Bosses): prefab asset'teki değerleri kullanır.
            foreach (var boss in new[] { soldier, run.MidBosses[1].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossController>(), run.BossPrefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossController>() })
            {
                Assert.IsNotNull(boss.Definition, boss.Name);
                Assert.AreEqual(boss.Definition.moveSpeed, boss.MoveSpeed, 0.001f);
                Assert.AreEqual(boss.Definition.slashDamage, boss.SlashDamage);
                Assert.AreEqual(boss.Definition.chargeDamage, boss.ChargeDamage);
                Assert.AreEqual(boss.Definition.tuning.slashReach, boss.Tuning.slashReach, 0.001f);
            }
            Assert.IsTrue(soldier.Tuning.randomOrder, "saldırılar rastgele sırayla");
            Assert.IsFalse(soldier.Tuning.stunOnWall, "öfkesizken duvara çarpınca sersemlemez");
            // Kendi insan sesi; canavar kükremesi Minotor'da kalır.
            Assert.AreEqual(Core.Audio.SfxId.MadSoldierBattleCry, soldier.Sounds.charge);
            Assert.AreEqual(Core.Audio.SfxId.MadSoldierDeath, soldier.Sounds.death);
            Assert.AreEqual(Core.Audio.SfxId.None, soldier.Sounds.deathRoar);
            Assert.AreEqual(Core.Audio.SfxId.BossRoar,
                run.MidBosses[1].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossController>().Sounds.charge);
            Assert.IsNotEmpty(EditorTools.AudioBuilder.LoadClips(Core.Audio.SfxId.MadSoldierBattleCry));
            var animations = run.MidBosses[0].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossAnimationDriver>();
            Assert.IsNotNull(animations);
            Assert.IsTrue(animations.HasSlam, "yere vuruşun kendi animasyonu");
            Assert.IsTrue(animations.HasCharge, "hücumun kendi animasyonu");
            Assert.IsTrue(animations.HasStun, "sersemlemenin kendi animasyonu");
            Assert.AreEqual(8 * 8, run.MidBosses[0].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Animation.SpriteFrameAnimator>().IdleFrameCount,
                "8 yön × 8 karelik bekleme animasyonu");
            var effects = run.MidBosses[0].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossEffects>();
            Assert.IsNotNull(effects, "yere vuruş ve hücum efektleri");
            Assert.IsTrue(effects.HasSlamEffect, "yere vuruşun PixelLab efekti");
            Assert.IsTrue(effects.HasStunEffect, "sersemleme yıldızları");
            Assert.Less(animations.SlamHoldFrame, animations.SlamStrikeFrame);
            var minotaur = run.MidBosses[1].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossController>();
            Assert.IsNotNull(minotaur);
            Assert.AreEqual(DungeonSceneBuilder.MinotaurName, minotaur.Name);
            Assert.IsTrue(minotaur.Tuning.slashIsBasic, "menzildeyse sürekli normal vuruş");
            CollectionAssert.AreEquivalent(new[] { ShardsOfTheRealm.Gameplay.Enemies.BossAttack.Spin,
                ShardsOfTheRealm.Gameplay.Enemies.BossAttack.Charge, ShardsOfTheRealm.Gameplay.Enemies.BossAttack.Stomp },
                minotaur.Tuning.specials);
            Assert.IsTrue(minotaur.Tuning.randomOrder);
            Assert.IsTrue(minotaur.ChargePushesAside);
            Assert.IsFalse(minotaur.Tuning.stunOnWall);
            Assert.Greater(minotaur.Tuning.stompWaveSpeed, 0f, "sarsıntı dalga dalga ilerler");
            var minotaurAnimations = run.MidBosses[1].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossAnimationDriver>();
            Assert.IsNotNull(minotaurAnimations);
            Assert.AreEqual(3, minotaurAnimations.HoldFrame, "8 karelik vuruş: balta 3. karede havada");
            Assert.AreEqual(4, minotaurAnimations.StrikeFrame);
            var timing = minotaurAnimations.AttackFrameSeconds;
            Assert.AreEqual(8, timing.Length, "balta vuruşunun her karesinin kendi süresi var");
            Assert.Less(ShardsOfTheRealm.Gameplay.Animation.SpriteFrameAnimator.SecondsUntilFrame(4, 0f, timing),
                minotaur.Tuning.slashTelegraph, "balta uyarı bitmeden tepeye çıkar");
            Assert.Greater(timing[4], timing[3], "iniş karesi bir an ekranda kalır");
            Assert.Greater(timing[7], timing[5], "toparlanış yavaşlayarak biter");
            Assert.Greater(run.MidBosses[1].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossEffects>().SlashShake, 0f,
                "balta inince kamera sarsılır");
            Assert.Greater(run.MidBosses[1].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossEffects>().StompShake, 0f,
                "sarsıntıda her dalgada kamera sarsılır");
            Assert.IsTrue(minotaurAnimations.HasSlam, "ayakla yere vuruş animasyonu");
            Assert.AreEqual(3, minotaurAnimations.SlamHoldFrame);
            Assert.AreEqual(4, minotaurAnimations.SlamStrikeFrame);
            Assert.IsTrue(minotaurAnimations.HasCharge, "boğa hücumu animasyonu");
            Assert.IsTrue(minotaurAnimations.HasSpin, "dönme animasyonu");
            Assert.IsTrue(minotaurAnimations.HasStun, "sersemleme animasyonu");
            Assert.IsTrue(run.MidBosses[1].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossEffects>().HasStompEffect,
                "sarsıntı dalgasının PixelLab efekti");
            Assert.IsTrue(run.MidBosses[1].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossEffects>().HasStunEffect,
                "dönmeden sonra sersemleme yıldızları");
            Assert.IsTrue(run.MidBosses[1].prefab.GetComponent<ShardsOfTheRealm.Gameplay.Enemies.BossEffects>().HasSpinEffect,
                "dönerken kasırga efekti");
        }

        [Test]
        public void SpawnDirector_IsWiredWithAllPrefabs()
        {
            var run = level.GetComponent<DungeonRun>();
            var director = run.SpawnDirector;

            Assert.IsNotNull(director);
            Assert.AreEqual(SandboxSceneBuilder.EnemyTypes.Length, director.EnemyPrefabCount, "İskelet, Goblin, Okçu Goblin, Yarasa");
            Assert.IsTrue(director.HasChestAndTrapPrefabs);
            Assert.AreEqual(0, director.transform.childCount, "Editörde yerleşim yapılmamalı; oyunda yapılır");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.ChestPrefabPath(TestRoot)));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.TrapPrefabPath(TestRoot)));
        }

        [Test]
        public void FlowField_IsWiredToSpawnDirector()
        {
            var flowField = level.GetComponent<PlayerFlowField>();
            Assert.IsNotNull(flowField);
            Assert.AreSame(flowField, level.GetComponent<DungeonRun>().SpawnDirector.Navigation);
        }

        [Test]
        public void Chests_HaveOpenSpriteAndLootTable()
        {
            var chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.ChestPrefabPath(TestRoot));
            var chest = chestPrefab.GetComponent<Chest>();
            Assert.IsNotNull(chest);
            Assert.IsNotNull(chest.OpenSprite);

            var director = level.GetComponent<DungeonRun>().SpawnDirector;
            Assert.AreEqual(DungeonSceneBuilder.LoadAllScrolls().Count, director.LootTable.Count, "Kural parşömenleri de ganimette");
            Assert.IsTrue(director.HasScrollPickupPrefab, "Yerdeki parşömenler için prefab bağlı olmalı");
            Assert.AreEqual(4, director.BreakablePrefabCount, "İki fıçı, küp ve testi kırılabilir");
            var pickup = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.ScrollPickupPrefabPath(TestRoot));
            Assert.IsNotNull(pickup.GetComponent<ScrollPickup>());
            Assert.IsNotNull(pickup.GetComponentInChildren<SpriteRenderer>().sprite);
        }

        [Test]
        public void GuardedTreasure_LocksEachChest_UntilItsEliteGuardianDies()
        {
            var director = level.GetComponent<DungeonRun>().SpawnDirector;
            var synergy = ScrollSynergy.Create("guarded", "Korunan Hazine", new[] { "treasure", "war" },
                SynergyFeature.GuardedChests);
            try
            {
                director.Spawn(level.CurrentMap, level.Seed, new GenerationSettings { chestChance = 1f },
                    new[] { synergy });
                var locked = new List<Chest>();
                foreach (var chest in Object.FindObjectsByType<Chest>(FindObjectsInactive.Exclude))
                {
                    if (chest.Locked)
                        locked.Add(chest);
                }
                Assert.Greater(locked.Count, 0, "Sandıklar kilitli");
                Assert.IsFalse(locked[0].Open(), "Muhafız yaşarken açılmaz");

                var guardians = new List<EnemyElite>(Object.FindObjectsByType<EnemyElite>(FindObjectsInactive.Exclude));
                Assert.GreaterOrEqual(guardians.Count, locked.Count, "Her sandığa elit bir muhafız");
                foreach (var guardian in guardians)
                    guardian.GetComponent<Health>().TakeDamage(new DamageInfo(100000, Vector2.zero));
                foreach (var chest in locked)
                    Assert.IsFalse(chest.Locked, "Muhafızı ölünce kilit açılır");
            }
            finally
            {
                director.Clear();
                Object.DestroyImmediate(synergy);
            }
        }

        [Test]
        public void HiddenRiches_RelicsBecomeMapFragments_AndMarkTheHiddenChest()
        {
            var run = level.GetComponent<DungeonRun>();
            var director = run.SpawnDirector;
            var synergy = ScrollSynergy.Create("riches", "Saklı Zenginlik", new[] { "treasure", "exploration" },
                SynergyFeature.HiddenChest);
            try
            {
                run.Rules.Prepare(new List<RoomRule> { RoomRule.Relics });
                run.Rules.MapFragments = true;
                director.Spawn(level.CurrentMap, level.Seed, new GenerationSettings(), new[] { synergy });
                run.Rules.Begin(director.Enemies.Remaining, level.Seed);

                var relics = Object.FindObjectsByType<RelicPickup>(FindObjectsInactive.Exclude);
                Assert.AreEqual(RelicHunt.RelicCount, relics.Length);
                foreach (var relic in relics)
                    Assert.IsTrue(relic.IsFragment, "Yadigârlar harita parçası");
                var hidden = Object.FindAnyObjectByType<HiddenChest>(FindObjectsInactive.Include);
                Assert.IsNotNull(hidden, "Saklı sandık var");
                foreach (var relic in relics)
                    relic.Collect();
                Assert.IsTrue(hidden.IsMarked, "Üç parça saklı sandığın yerini gösterir");
                Assert.AreEqual(0, run.Rules.RunRelics.Count, "Parçalar güç vermez");
            }
            finally
            {
                run.Rules.ClearRules();
                run.Rules.MapFragments = false;
                director.Clear();
                Object.DestroyImmediate(synergy);
            }
        }

        [Test]
        public void DangerousLabyrinth_BringsAShadowHunter_NotCountedAsRoomEnemy()
        {
            var director = level.GetComponent<DungeonRun>().SpawnDirector;
            var synergy = ScrollSynergy.Create("labyrinth", "Tehlikeli Labirent", new[] { "war", "exploration", "mystery" },
                SynergyFeature.HuntingEnemies);
            try
            {
                director.Spawn(level.CurrentMap, level.Seed, new GenerationSettings { enemyDensity = 0f }, new[] { synergy });
                var hunter = Object.FindAnyObjectByType<ShadowHunter>();
                Assert.IsNotNull(hunter, "Gölge Avcı geldi");
                Assert.AreEqual(0, director.Enemies.Remaining, "Bölüm sayısına katılmaz");
                Assert.IsFalse(hunter.GetComponent<Health>().CountsAsKill);
            }
            finally
            {
                director.Clear();
                Object.DestroyImmediate(synergy);
            }
        }

        [Test]
        public void LostRuins_LinkedPortalPairs_AndATreasureChestByTheFarthest()
        {
            var director = level.GetComponent<DungeonRun>().SpawnDirector;
            var synergy = DungeonSceneBuilder.LoadSynergies().Find(s => s.id == "lost_ruins");
            Assert.IsNotNull(synergy, "Kayıp Harabeler asset'i kuruldu");
            CollectionAssert.AreEquivalent(new[] { "exploration", "mystery" }, synergy.requiredScrollIds);
            try
            {
                director.Spawn(level.CurrentMap, level.Seed, new GenerationSettings { chestChance = 0f }, new[] { synergy });
                var portals = Object.FindObjectsByType<RuinPortal>(FindObjectsInactive.Exclude);
                Assert.AreEqual(SpawnDirector.RuinPortalPairs * 2, portals.Length);
                foreach (var portal in portals)
                {
                    Assert.IsNotNull(portal.Partner, "Her kapının eşi var");
                    Assert.AreSame(portal, portal.Partner.Partner);
                }
                Assert.Greater(Object.FindObjectsByType<Chest>(FindObjectsInactive.Exclude).Length, 0, "Harabenin sandığı");
            }
            finally
            {
                director.Clear();
            }
        }

        [Test]
        public void EquipmentDrops_AreWired_AndPromptStartsHidden()
        {
            var director = level.GetComponent<DungeonRun>().SpawnDirector;
            Assert.IsTrue(director.HasEquipmentPickupPrefab, "Düşmandan düşen silah/kalkan için prefab bağlı olmalı");
            Assert.AreEqual(10 + EquipmentBuilder.Candidates.Length * 2, director.EquipmentPool.Count,
                "Demir, altın, meteorit, buz, sarmaşık ve adaylardan eklenen bütün takımlar");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.EquipmentPickupPrefabPath(TestRoot));
            Assert.IsNotNull(prefab.GetComponent<EquipmentPickup>());
            Assert.IsNotNull(prefab.GetComponent<DropToss>(), "Düşerken savrulur");
            Assert.IsTrue(prefab.GetComponent<Collider2D>().isTrigger);
            var prompt = prefab.GetComponentInChildren<TMPro.TextMeshPro>(true);
            Assert.IsNotNull(prompt, "Altında tuş ipucu");
            Assert.IsFalse(prompt.gameObject.activeSelf, "İpucu oyuncu yaklaşınca görünür");
            foreach (var c in "[E] Al: Meteorit Kılıç Kalkan Altın")
                Assert.IsTrue(prompt.font.HasCharacter(c), $"Fontta '{c}' yok");
        }

        [Test]
        public void Player_CanInteractWithE()
        {
            Assert.IsNotNull(level.Player.GetComponent<PlayerInteractor>(), "Yerdeki eşyayı odaklayan bileşen");
            var action = PlayerInputReader.CreateInteractAction();
            try
            {
                Assert.IsTrue(System.Array.Exists(action.bindings.ToArray(), b => b.path == "<Keyboard>/e"));
            }
            finally
            {
                action.Dispose();
            }
        }

        [Test]
        public void TrapPrefab_HasTrapBehaviour()
        {
            var trapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.TrapPrefabPath(TestRoot));
            Assert.IsNotNull(trapPrefab.GetComponent<Trap>());
            Assert.IsTrue(trapPrefab.GetComponent<Collider2D>().isTrigger);
        }

        [Test]
        public void SecretWall_CrackHintsWhenThePlayerIsNear()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.SecretWallPrefabPath(TestRoot));
            var wall = Object.Instantiate(prefab).GetComponent<SecretWall>();
            try
            {
                wall.transform.position = new Vector3(100f, 100f, 0f);
                var crack = wall.GetComponentInChildren<SpriteRenderer>();
                wall.TickHint(new Vector2(120f, 100f), 0f);
                Assert.IsFalse(wall.IsHinting);
                var far = crack.color.a;
                Assert.Greater(far, 0.4f, "Uzaktan da seçilir");
                var brightest = 0f;
                for (var t = 0f; t < SecretWall.PulseSeconds; t += 0.1f)
                {
                    wall.TickHint(new Vector2(102f, 100f), t);
                    brightest = Mathf.Max(brightest, crack.color.a);
                }
                Assert.IsTrue(wall.IsHinting, "Yakında ipucu canlanır");
                Assert.Greater(brightest, far + 0.3f, "Nabız gibi parlar");
            }
            finally
            {
                Object.DestroyImmediate(wall.gameObject);
            }
        }

        [Test]
        public void SecretWallPrefab_IsBreakableAndWired()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.SecretWallPrefabPath(TestRoot));
            Assert.IsNotNull(prefab.GetComponent<SecretWall>());
            Assert.IsFalse(prefab.GetComponent<Collider2D>().isTrigger, "İçinden geçilmemeli");
            Assert.IsTrue(level.GetComponent<DungeonRun>().SpawnDirector.HasSecretWallPrefab);
        }

        [Test]
        public void HiddenChestPrefab_IsInvisibleSparklingAndWired()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.HiddenChestPrefabPath(TestRoot));
            Assert.IsNotNull(prefab.GetComponent<HiddenChest>());
            Assert.IsNotNull(prefab.GetComponent<HiddenChest>().Sparkle, "yerini belli eden parıltı");
            Assert.IsTrue(prefab.GetComponent<Collider2D>().isTrigger, "içinden geçilir");
            foreach (var behaviour in prefab.GetComponentsInChildren<Behaviour>())
                Assert.AreNotEqual("Light2D", behaviour.GetType().Name, "normal sandığın ışığı onu ele verirdi");
            Assert.IsTrue(level.GetComponent<DungeonRun>().SpawnDirector.HasHiddenChestPrefab);
        }

        [Test]
        public void Run_HasUpgradePoolAndPlayerUpgrades()
        {
            var run = level.GetComponent<DungeonRun>();
            Assert.AreEqual(DungeonSceneBuilder.LoadUpgrades().Count, run.UpgradePool.Count);
            Assert.GreaterOrEqual(run.UpgradePool.Count, 8);
            Assert.AreSame(level.Player.GetComponent<ShardsOfTheRealm.Gameplay.Upgrades.PlayerUpgrades>(), run.PlayerUpgrades);
        }

        [Test]
        public void DamageNumbers_UsePixelFont()
        {
            var numbers = Object.FindAnyObjectByType<DamageNumbers>();
            Assert.IsNotNull(numbers);
            Assert.IsNotNull(numbers.Font);
            Assert.AreEqual(DamageFontBuilder.FontAssetPath(TestRoot), AssetDatabase.GetAssetPath(numbers.Font));
            Assert.IsTrue(DamageFontBuilder.IsUsable(numbers.Font), "Atlas tek sayfa, sabit ve tüm rakamları içermeli");
            Assert.IsNotNull(numbers.RotIcon, "Çürüme simgesi");
        }

        [Test]
        public void Hud_HasHealthBarSkillsAndUpgrades_NoScrollsOrEquipment()
        {
            var hud = Object.FindAnyObjectByType<PlayerHud>();
            Assert.IsTrue(hud.HasBar);
            Assert.AreEqual(1f, hud.BarFraction, "Can dolu başlar");

            Assert.AreEqual(SkillBar.SlotCount, Object.FindAnyObjectByType<SkillBar>().BuiltSlots);

            Assert.IsNull(Object.FindAnyObjectByType<ScrollCounter>(), "Parşömenler HUD'da yok (ayrı düğme gelecek)");
            Assert.IsNotNull(Object.FindAnyObjectByType<PauseMenu>(), "Esc menüsü (Oyuna Dön, Ayarlar, Ana Menüye Dön)");
            Assert.IsNull(Object.FindAnyObjectByType<EquipmentPanel>(), "Eldeki kılıç/kalkan HUD'da yok (envanter ekranı gelecek)");
            var hudPanel = Object.FindAnyObjectByType<SkillBar>().transform.parent;
            Assert.AreEqual(HudBuilder.HudPanelName, hudPanel.name);
            var plaqueLabel = hudPanel.parent.Find("RoomPlaque/Label").GetComponent<UnityEngine.UI.Text>();
            Assert.AreEqual(Object.FindAnyObjectByType<RunHud>().Text, plaqueLabel.text, "Bölüm yazısı sağ üstteki plakada");

            var icons = Object.FindAnyObjectByType<UpgradeIcons>();
            Assert.AreEqual(0, icons.IconCount);
            Assert.IsFalse(icons.IsTooltipShown);
        }

        [Test]
        public void LootToast_IsPresentAndHidden()
        {
            var toast = Object.FindAnyObjectByType<LootToast>();
            Assert.IsNotNull(toast);
            Assert.IsFalse(toast.IsShowing);
            Assert.IsFalse(toast.Panel.gameObject.activeSelf, "Levha gizli başlar");
            Assert.AreEqual(Vector2.zero, toast.Panel.anchorMin, "Sol altta");
        }

        [Test]
        public void LootToast_SlidesIn_Holds_SlidesOut()
        {
            var slide = LootToast.SlideSeconds;
            Assert.AreEqual(0f, LootToast.SlideAmount(0f, 2f));
            Assert.Greater(LootToast.SlideAmount(slide / 2f, 2f), 0.5f, "Hızlı girip yavaşlar");
            Assert.AreEqual(1f, LootToast.SlideAmount(slide + 1f, 2f), "Bekler");
            Assert.That(LootToast.SlideAmount(slide * 1.5f + 2f, 2f), Is.InRange(0.01f, 0.99f), "Çıkıyor");
            Assert.AreEqual(0f, LootToast.SlideAmount(slide * 2f + 2f, 2f), "Kenara girdi");
        }

        [Test]
        public void Run_StartsWithOneScrollOfEachType()
        {
            var run = level.GetComponent<DungeonRun>();
            var ids = new System.Collections.Generic.List<string>();
            foreach (var scroll in run.StartingScrolls)
                ids.Add(scroll.id);

            CollectionAssert.AreEquivalent(DungeonSceneBuilder.StartingScrollIds, ids);
        }

        [Test]
        public void Lighting_ShadowsTorchesGlowsAndPostProcessing()
        {
            var walls = level.Painter.WallTilemap.GetComponent<UnityEngine.Rendering.Universal.ShadowCaster2D>();
            Assert.IsNotNull(walls, "Duvarlar gölge düşürmeli");

            var torches = Object.FindAnyObjectByType<WallTorches>();
            Assert.IsNotNull(torches, "Duvar meşalesi yerleştirici olmalı");

            var exitGlow = level.Exit.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>(true);
            Assert.IsNotNull(exitGlow, "Çıkış parlamalı");
            level.Exit.SetLocked(true);
            Assert.IsFalse(exitGlow.enabled, "Kilitli çıkışın ışığı sönük");
            level.Exit.SetLocked(false);
            Assert.IsTrue(exitGlow.enabled);

            var volume = Object.FindAnyObjectByType<UnityEngine.Rendering.Volume>();
            Assert.IsNotNull(volume);
            Assert.IsTrue(volume.sharedProfile.Has<UnityEngine.Rendering.Universal.Bloom>());
            Assert.IsTrue(volume.sharedProfile.Has<UnityEngine.Rendering.Universal.Vignette>());
            Assert.IsTrue(volume.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments adjustments));
            Assert.IsTrue(adjustments.colorFilter.overrideState, "Lavanta tonu");
            Assert.AreEqual(LightingBuilder.VoidColor, Camera.main.backgroundColor, "Duvar ötesi karanlığa karışmalı");
            var ambient = System.Array.Find(Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(),
                l => l.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global);
            Assert.AreEqual(LightingBuilder.AmbientColor, ambient.color);
            Assert.Greater(ambient.color.r, ambient.color.g, "Ortam ışığı morumsu (yeşil en düşük değil, kırmızı yeşilden fazla)");
            Assert.IsTrue(Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing);
        }

        [Test]
        public void Pits_LayerIsTrigger_AndTrapsUseSpikeSprites()
        {
            var pits = level.Painter.PitTilemap;
            Assert.IsNotNull(pits);
            Assert.IsTrue(pits.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>().isTrigger, "Çukurun içinden geçilmeli (düşmek için)");
            Assert.IsNotNull(pits.GetComponent<PitHazard>());
            Assert.IsNotNull(level.Painter.TileSet.pit);

            var trapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.TrapPrefabPath(TestRoot));
            var renderer = trapPrefab.GetComponentInChildren<SpriteRenderer>();
            Assert.AreEqual(DungeonSceneBuilder.TrapSpritePath, AssetDatabase.GetAssetPath(renderer.sprite));
        }

        [Test]
        public void WallTorchPrefab_IsAnimatedBrazierOverTwoFaceRows_AndExitIsStairs()
        {
            var torch = AssetDatabase.LoadAssetAtPath<GameObject>(LightingBuilder.WallTorchPrefabPath(TestRoot));
            var loop = torch.GetComponentInChildren<SpriteLoop>();
            Assert.IsNotNull(loop, "Alev animasyonu olmalı");
            Assert.AreEqual(LightingBuilder.WallTorchFrameCount, loop.Frames.Length);
            foreach (var frame in loop.Frames)
            {
                Assert.IsNotNull(frame);
                Assert.AreEqual(2f, frame.bounds.size.y, 0.001f, "Ocak 2 sıra (32 px) boyunda");
            }
            Assert.AreEqual(0.5f, loop.transform.localPosition.y, 0.001f, "Alt yüzün ortasından yarım hücre yukarı");
            Assert.IsNotNull(torch.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>());

            var exitRenderer = level.Exit.GetComponentInChildren<SpriteRenderer>();
            Assert.AreEqual(DungeonSceneBuilder.ExitSpritePath, AssetDatabase.GetAssetPath(exitRenderer.sprite));
        }
    }
}
