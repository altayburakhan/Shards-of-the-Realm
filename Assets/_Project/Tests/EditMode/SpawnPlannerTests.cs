using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Generation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class SpawnPlannerTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in created)
                Object.DestroyImmediate(obj);
            created.Clear();
        }

        private static (MapData map, SpawnPlan plan) Plan(ulong seed, GenerationSettings settings = null,
            IReadOnlyList<ScrollSynergy> synergies = null)
        {
            settings ??= new GenerationSettings();
            var map = MapGenerator.Generate(seed, settings);
            return (map, SpawnPlanner.Plan(map, seed, settings, synergies));
        }

        private ScrollSynergy Synergy(SynergyFeature feature)
        {
            var synergy = ScrollSynergy.Create(feature.ToString(), feature.ToString(), new[] { "a", "b" }, feature);
            created.Add(synergy);
            return synergy;
        }

        [Test]
        public void GroundScrolls_OneOrTwo_AwayFromStart()
        {
            for (var seed = 1UL; seed <= 30UL; seed++)
            {
                var (map, plan) = Plan(seed);
                Assert.That(plan.Count(SpawnKind.Scroll), Is.InRange(SpawnPlanner.MinGroundScrolls, SpawnPlanner.MaxGroundScrolls));
                var distance = SpawnPlanner.WalkDistances(map, map.Start);
                foreach (var point in plan.OfKind(SpawnKind.Scroll))
                    Assert.GreaterOrEqual(distance[point.Cell.y * map.Width + point.Cell.x], SpawnPlanner.SafeDistance);
            }
        }

        [Test]
        public void SameInputs_SamePlan()
        {
            var a = Plan(7UL).plan.Points;
            var b = Plan(7UL).plan.Points;

            Assert.AreEqual(a.Count, b.Count);
            for (var i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Kind, b[i].Kind);
                Assert.AreEqual(a[i].Cell, b[i].Cell);
                Assert.AreEqual(a[i].Variant, b[i].Variant);
            }
        }

        [Test]
        public void DifferentSeeds_DifferentPlans()
        {
            var signatures = new HashSet<string>();
            for (ulong seed = 0; seed < 10; seed++)
            {
                var cells = new List<string>();
                foreach (var point in Plan(seed).plan.Points)
                    cells.Add($"{point.Kind}{point.Cell}");
                signatures.Add(string.Join(";", cells));
            }
            Assert.AreEqual(10, signatures.Count);
        }

        [Test]
        public void NothingOnWallsStartExitOrStacked()
        {
            var settings = new GenerationSettings { enemyDensity = 10f, chestChance = 1f, trapChance = 0.3f };
            for (ulong seed = 0; seed < 50; seed++)
            {
                var (map, plan) = Plan(seed, settings);
                var seen = new HashSet<Vector2Int>();
                foreach (var point in plan.Points)
                {
                    Assert.IsTrue(map.IsWalkable(point.Cell), $"seed {seed}: {point.Kind} duvarda {point.Cell}");
                    Assert.AreNotEqual(map.Start, point.Cell, $"seed {seed}: başlangıçta {point.Kind}");
                    Assert.AreNotEqual(map.Exit, point.Cell, $"seed {seed}: çıkışta {point.Kind}");
                    Assert.IsTrue(seen.Add(point.Cell), $"seed {seed}: aynı hücrede iki nesne {point.Cell}");
                }
            }
        }

        [Test]
        public void Enemies_RespectSafeDistance_IncludingGuards()
        {
            var guarded = new[] { Synergy(SynergyFeature.GuardedChests) };
            var settings = new GenerationSettings { enemyDensity = 15f, chestChance = 1f };
            for (ulong seed = 0; seed < 30; seed++)
            {
                var (map, plan) = Plan(seed, settings, guarded);
                var distance = SpawnPlanner.WalkDistances(map, map.Start);
                foreach (var enemy in plan.OfKind(SpawnKind.Enemy))
                    Assert.GreaterOrEqual(distance[enemy.Cell.y * map.Width + enemy.Cell.x], SpawnPlanner.SafeDistance,
                        $"seed {seed}: başlangıca çok yakın düşman {enemy.Cell}");
            }
        }

        [Test]
        public void WalkDistance_GoesAroundWalls()
        {
            // S.#E  — S ile E arasında duvar var; aşağıdan dolanmak gerekir.
            // ....
            var map = new MapData(6, 4);
            map.Fill(new RectInt(1, 1, 4, 2), CellType.Floor);
            map.Set(3, 2, CellType.Wall);
            map.Start = new Vector2Int(1, 2);
            map.Exit = new Vector2Int(4, 2);

            var distance = SpawnPlanner.WalkDistances(map, map.Start);

            Assert.AreEqual(5, distance[2 * map.Width + 4], "Düz çizgi 3, yürüyerek 5 adım");
            Assert.AreEqual(-1, distance[2 * map.Width + 3], "Duvar");
        }

        [Test]
        public void EnemyCount_FollowsDensity()
        {
            var (map, plan) = Plan(3UL, new GenerationSettings { enemyDensity = 4f });
            var expected = Mathf.RoundToInt(map.CountWalkable() * 4f / 100f);
            Assert.AreEqual(expected, plan.Count(SpawnKind.Enemy));
        }

        [Test]
        public void ZeroDensityAndChances_OnlyGroundScrollsAndTheOneChestRemain()
        {
            var (_, plan) = Plan(3UL, new GenerationSettings { enemyDensity = 0f, chestChance = 0f, trapChance = 0f });
            Assert.AreEqual(1, plan.Count(SpawnKind.Chest), "Sandık her bölümde kesin");
            Assert.AreEqual(plan.Count(SpawnKind.Scroll) + 1, plan.Points.Count, "Parşömenler ayarlardan bağımsız hep konur");
        }

        [Test]
        public void EveryFloorHasOneChest_ChestChanceIsTheChanceOfASecond()
        {
            int one = 0, two = 0;
            for (ulong seed = 0; seed < 30; seed++)
            {
                Assert.AreEqual(1, Plan(seed, new GenerationSettings { chestChance = 0f }).plan.Count(SpawnKind.Chest),
                    "Normal koşulda tam 1 sandık");
                Assert.AreEqual(2, Plan(seed, new GenerationSettings { chestChance = 1f }).plan.Count(SpawnKind.Chest),
                    "Olasılık %100 ise 2. sandık da çıkar");
                var count = Plan(seed, new GenerationSettings { chestChance = 0.5f }).plan.Count(SpawnKind.Chest);
                Assert.That(count, Is.InRange(1, 2), "En fazla 2 sandık");
                if (count == 1) one++; else two++;
            }
            Assert.Greater(one, 0);
            Assert.Greater(two, 0, "%50'de bazen 2. sandık");
        }

        [Test]
        public void TheChest_PrefersADeadEnd()
        {
            for (ulong seed = 0; seed < 20; seed++)
            {
                var (map, plan) = Plan(seed, new GenerationSettings { chestChance = 0f, enemyDensity = 0f });
                var freeDeadEnds = map.DeadEnds.Where(d => d != map.Start && d != map.Exit).ToList();
                if (freeDeadEnds.Count == 0)
                    continue;
                Assert.Contains(plan.OfKind(SpawnKind.Chest).First().Cell, freeDeadEnds, "Keşfe ödül: önce çıkmaz uçlar");
            }
        }

        [Test]
        public void Traps_OnlyOnCorridors()
        {
            var (map, plan) = Plan(5UL, new GenerationSettings { trapChance = 0.5f, enemyDensity = 0f });
            Assert.Greater(plan.Count(SpawnKind.Trap), 0);
            foreach (var trap in plan.OfKind(SpawnKind.Trap))
                Assert.AreEqual(CellType.Corridor, map.Get(trap.Cell));
        }

        [Test]
        public void Traps_NeverBlockAPassage()
        {
            for (ulong seed = 0; seed < 10; seed++)
            {
                var (map, plan) = Plan(seed, new GenerationSettings { trapChance = 1f, enemyDensity = 0f });
                var traps = new HashSet<Vector2Int>(plan.OfKind(SpawnKind.Trap).Select(t => t.Cell));
                Assert.AreEqual(Reachable(map, new HashSet<Vector2Int>()) - traps.Count, Reachable(map, traps),
                    "Tuzağa basmadan her yere gidilebilmeli (seed " + seed + ")");
            }
        }

        private static int Reachable(MapData map, HashSet<Vector2Int> blocked)
        {
            var seen = new HashSet<Vector2Int> { map.Start };
            var queue = new Queue<Vector2Int>(seen);
            var neighbors = new List<Vector2Int>();
            while (queue.Count > 0)
            {
                map.GetNeighbors4(queue.Dequeue(), neighbors);
                foreach (var next in neighbors)
                {
                    if (map.IsWalkable(next) && !blocked.Contains(next) && seen.Add(next))
                        queue.Enqueue(next);
                }
            }
            return seen.Count;
        }

        [Test]
        public void Variants_StayInRangeAndBothAppear()
        {
            var seen = new HashSet<int>();
            for (ulong seed = 0; seed < 20; seed++)
            {
                foreach (var enemy in Plan(seed).plan.OfKind(SpawnKind.Enemy))
                {
                    Assert.That(enemy.Variant, Is.InRange(0, SpawnPlanner.DefaultEnemyVariants - 1));
                    seen.Add(enemy.Variant);
                }
            }
            Assert.AreEqual(SpawnPlanner.DefaultEnemyVariants, seen.Count, "İki düşman türü de çıkmalı");
        }

        [Test]
        public void GuardedChests_PlannerAddsNoGuards_DirectorPlacesEliteGuardians()
        {
            var settings = new GenerationSettings { chestChance = 1f, enemyDensity = 0f };
            var (_, plan) = Plan(8UL, settings, new[] { Synergy(SynergyFeature.GuardedChests) });
            Assert.AreEqual(0, plan.Count(SpawnKind.Enemy), "Muhafızları SpawnDirector koyar (sandık başına bir elit)");
            Assert.Greater(plan.Count(SpawnKind.Chest), 0);
        }

        [Test]
        public void HiddenChest_OnlyWithSynergy_OneFarFromStart_RestUnchanged()
        {
            for (var seed = 1UL; seed <= 20UL; seed++)
            {
                var (map, normal) = Plan(seed);
                var hidden = Plan(seed, null, new[] { Synergy(SynergyFeature.HiddenChest) }).plan;

                Assert.IsFalse(normal.Points.Any(p => p.Hidden));
                var chests = hidden.Points.Where(p => p.Hidden).ToList();
                Assert.AreEqual(1, chests.Count, $"seed {seed}");
                Assert.AreEqual(SpawnKind.Chest, chests[0].Kind);

                var distance = SpawnPlanner.WalkDistances(map, map.Start);
                Assert.GreaterOrEqual(distance[chests[0].Cell.y * map.Width + chests[0].Cell.x], Mathf.Max(SpawnPlanner.SafeDistance, distance.Max() / 2));
                Assert.IsFalse(normal.Points.Any(p => p.Cell == chests[0].Cell), "başka nesnenin üstünde değil");

                Assert.AreEqual(normal.Points.Count + 1, hidden.Points.Count, "diğer yerleşim değişmez");
                for (var i = 0; i < normal.Points.Count; i++)
                    Assert.AreEqual(normal.Points[i].Cell, hidden.Points[i].Cell);
            }
        }

        [Test]
        public void WithoutGuardSynergy_NoGuards()
        {
            foreach (var enemy in Plan(8UL, new GenerationSettings { chestChance = 1f }).plan.OfKind(SpawnKind.Enemy))
                Assert.IsFalse(enemy.Guard);
        }

        [Test]
        public void EliteEnemies_RareWithoutSynergy_CommonWithIt_AlwaysWithElement()
        {
            var settings = new GenerationSettings { enemyDensity = 10f };
            int enemies = 0, withoutElite = 0, synergyEnemies = 0, withElite = 0;
            for (ulong seed = 0; seed < 40; seed++)
            {
                foreach (var e in Plan(seed, settings).plan.OfKind(SpawnKind.Enemy))
                {
                    enemies++;
                    withoutElite += e.Elite ? 1 : 0;
                }
                foreach (var e in Plan(seed, settings, new[] { Synergy(SynergyFeature.EliteEnemies) }).plan.OfKind(SpawnKind.Enemy))
                {
                    synergyEnemies++;
                    withElite += e.Elite ? 1 : 0;
                    Assert.AreEqual(e.Elite, e.Element != EliteElement.None);
                }
            }

            Assert.AreEqual(SpawnPlanner.BaseEliteChance, withoutElite / (float)enemies, 0.02f, "Her bölümde düşük ihtimal");
            Assert.AreEqual(SpawnPlanner.EliteChance, withElite / (float)synergyEnemies, 0.06f, "Tehlikeli Gizem ihtimali artırır");
        }

        [Test]
        public void SecretRooms_HaveGuaranteedChestAndNoEnemiesOrTraps()
        {
            var settings = new GenerationSettings { secretChance = 1f, branchCount = 6, chestChance = 0f, enemyDensity = 15f, trapChance = 0.5f };
            var checkedRooms = 0;
            for (ulong seed = 0; seed < 50; seed++)
            {
                var (map, plan) = Plan(seed, settings);
                for (var i = 0; i < map.SecretRooms.Count; i++)
                {
                    var room = map.SecretRooms[i];
                    var hasChest = false;
                    foreach (var point in plan.Points)
                    {
                        var inside = room.Contains(point.Cell) || point.Cell == map.SecretDoors[i];
                        if (!inside)
                            continue;
                        Assert.AreEqual(SpawnKind.Chest, point.Kind, $"seed {seed}: gizli odada {point.Kind}");
                        hasChest |= point.Cell == MapCarving.Center(room);
                    }
                    Assert.IsTrue(hasChest, $"seed {seed}: gizli odada sandık yok");
                    checkedRooms++;
                }
            }
            Assert.Greater(checkedRooms, 10);
        }

        [Test]
        public void SpawnPlanning_DoesNotChangeTheMap()
        {
            var map = MapGenerator.Generate(4UL, null);
            var before = map.ComputeHash();
            SpawnPlanner.Plan(map, 4UL, new GenerationSettings { enemyDensity = 10f, chestChance = 1f, trapChance = 1f });
            Assert.AreEqual(before, map.ComputeHash());
        }

        [Test]
        public void RealWarScroll_BringsMoreEnemiesThanTreasure()
        {
            var war = AssetDatabase.LoadAssetAtPath<ScrollDefinition>("Assets/_Project/Data/Scrolls/war.asset");
            var treasure = AssetDatabase.LoadAssetAtPath<ScrollDefinition>("Assets/_Project/Data/Scrolls/treasure.asset");

            int Enemies(ScrollDefinition scroll)
            {
                var settings = ScrollCombiner.Combine(new GenerationSettings(), new[] { scroll, scroll });
                var total = 0;
                for (ulong seed = 0; seed < 100; seed++)
                    total += Plan(seed, settings).plan.Count(SpawnKind.Enemy);
                return total;
            }

            int Chests(ScrollDefinition scroll)
            {
                var settings = ScrollCombiner.Combine(new GenerationSettings(), new[] { scroll, scroll });
                var total = 0;
                for (ulong seed = 0; seed < 100; seed++)
                    total += Plan(seed, settings).plan.Count(SpawnKind.Chest);
                return total;
            }

            Assert.Greater(Enemies(war), Enemies(treasure) * 2, "Savaş+Savaş, Hazine+Hazine'den çok daha kalabalık olmalı");
            Assert.Greater(Chests(treasure), Chests(war), "Hazine daha çok sandık getirmeli");
        }

        [Test]
        public void Enemies_StandInPacksInsideRooms_SameCount()
        {
            var settings = new GenerationSettings();
            int total = 0, inRooms = 0, packed = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var (map, plan) = Plan(seed * 7919, settings);
                var enemies = plan.OfKind(SpawnKind.Enemy).Select(p => p.Cell).ToList();
                Assert.AreEqual(Mathf.RoundToInt(map.CountWalkable() * settings.enemyDensity / 100f), enemies.Count,
                    "Sayı yoğunluktan; sürüler sayıyı değiştirmez");
                total += enemies.Count;
                inRooms += enemies.Count(e => map.Get(e) == CellType.Floor);
                packed += enemies.Count(e => enemies.Count(o => o != e &&
                    Mathf.Max(Mathf.Abs(o.x - e.x), Mathf.Abs(o.y - e.y)) <= SpawnPlanner.PackRadius * 2) >= 2);
            }
            Assert.Greater(inRooms, total * 0.65f, "Çoğu odalarda");
            Assert.Greater(packed, total * 0.75f, "Çoğu sürüde (yakınında en az iki arkadaşı var)");
        }
    }
}
