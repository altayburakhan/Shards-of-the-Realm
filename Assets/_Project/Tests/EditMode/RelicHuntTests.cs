using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class RelicHuntTests
    {
        [Test]
        public void Cells_AreThree_Walkable_Spaced_AwayFromStartAndExit_SameSeedSame()
        {
            var settings = new GenerationSettings();
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var map = MapGenerator.Generate(seed, settings);
                var cells = RelicHunt.PickCells(map, seed);
                Assert.AreEqual(RelicHunt.RelicCount, cells.Count, $"seed {seed}: üç yadigâr");
                CollectionAssert.AreEqual(cells, RelicHunt.PickCells(map, seed), "Aynı seed aynı yerler");
                for (var i = 0; i < cells.Count; i++)
                {
                    Assert.IsTrue(map.IsWalkable(cells[i]));
                    Assert.AreNotEqual(map.Exit, cells[i]);
                    for (var j = i + 1; j < cells.Count; j++)
                    {
                        var d = Mathf.Abs(cells[i].x - cells[j].x) + Mathf.Abs(cells[i].y - cells[j].y);
                        Assert.GreaterOrEqual(d, RelicHunt.MinSpacing, "Birbirine yakın değil");
                    }
                }
            }
        }

        [Test]
        public void Bonuses_AreSpeedDamageOrHealth_AndGiveTheRightStat()
        {
            var seen = new bool[3];
            for (var i = 0; i < 60; i++)
            {
                var bonus = RelicHunt.RollBonus(7UL, i);
                Assert.AreEqual(bonus, RelicHunt.RollBonus(7UL, i));
                seen[(int)bonus] = true;
            }
            CollectionAssert.AreEqual(new[] { true, true, true }, seen, "Üç güç de çıkar");
            Assert.AreEqual(PlayerStat.MoveSpeed, RelicHunt.ModifierOf(RelicBonus.Speed).stat);
            Assert.AreEqual(PlayerStat.AttackDamage, RelicHunt.ModifierOf(RelicBonus.Damage).stat);
            Assert.AreEqual(PlayerStat.MaxHealth, RelicHunt.ModifierOf(RelicBonus.Health).stat);
        }

        [Test]
        public void ExplorationScroll_BringsTheRelicHunt_AndPrefabHasThreeLooks()
        {
            var exploration = DungeonSceneBuilder.LoadStartingScrolls().Find(s => s.id == "exploration");
            Assert.IsNotNull(exploration);
            CollectionAssert.Contains(exploration.rules, RoomRule.Relics);
            StringAssert.Contains("yadigâr", exploration.description);
            foreach (var path in DungeonSceneBuilder.RelicSpritePaths)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(path), path);
        }
    }
}
