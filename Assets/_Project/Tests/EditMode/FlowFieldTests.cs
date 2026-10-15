using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class FlowFieldTests
    {
        /// <summary>
        /// U şeklinde koridor (12x12): sol kol x=2, alt kol y=2, sağ kol x=9; kollar y=2..9.
        /// Sol üst (2,9) ile sağ üst (9,9) arasında kaya var.
        /// </summary>
        private static MapData UShape()
        {
            var map = new MapData(12, 12);
            map.Fill(new RectInt(2, 2, 1, 8), CellType.Corridor);
            map.Fill(new RectInt(2, 2, 8, 1), CellType.Corridor);
            map.Fill(new RectInt(9, 2, 1, 8), CellType.Corridor);
            return map;
        }

        [Test]
        public void NotComputed_GivesNoDirection()
        {
            var field = new FlowField(UShape());
            Assert.IsFalse(field.HasTarget);
            Assert.IsFalse(field.TryGetNextCell(new Vector2Int(2, 9), out _));
        }

        [Test]
        public void Distance_FollowsTheCorridorNotStraightLine()
        {
            var field = new FlowField(UShape());
            field.Compute(new Vector2Int(9, 9));

            Assert.AreEqual(0, field.DistanceAt(new Vector2Int(9, 9)));
            Assert.AreEqual(21, field.DistanceAt(new Vector2Int(2, 9)), "7 aşağı + 7 sağa + 7 yukarı");
            Assert.AreEqual(-1, field.DistanceAt(new Vector2Int(5, 9)), "Kaya");
        }

        [Test]
        public void FirstStep_GoesAwayFromTargetAroundTheWall()
        {
            var field = new FlowField(UShape());
            field.Compute(new Vector2Int(9, 9));

            Assert.IsTrue(field.TryGetNextCell(new Vector2Int(2, 9), out var next));
            Assert.AreEqual(new Vector2Int(2, 8), next, "Hedef sağda ama yol aşağıdan geçiyor");
        }

        [Test]
        public void FollowingSteps_ReachesTarget()
        {
            var map = UShape();
            var field = new FlowField(map);
            field.Compute(new Vector2Int(9, 9));

            var cell = new Vector2Int(2, 9);
            for (var step = 0; step < 30 && cell != field.Target; step++)
            {
                Assert.IsTrue(field.TryGetNextCell(cell, out var next));
                Assert.IsTrue(map.IsWalkable(next), $"Adım {step}: duvara girdi {next}");
                cell = next;
            }
            Assert.AreEqual(field.Target, cell);
        }

        [Test]
        public void Diagonal_DoesNotCutWallCorner()
        {
            // Alt sol köşe (2,2): (3,3) çapraz ama (3,3) kaya; (2,3)->(3,2) çaprazı köşeden kesmek olur.
            var map = UShape();
            var field = new FlowField(map);
            field.Compute(new Vector2Int(3, 2));

            Assert.IsTrue(field.TryGetNextCell(new Vector2Int(2, 3), out var next));
            Assert.AreEqual(new Vector2Int(2, 2), next, "Köşeden çapraz geçmemeli, önce aşağı inmeli");
        }

        [Test]
        public void Diagonal_AllowedInOpenRoom()
        {
            var map = new MapData(8, 8);
            map.Fill(new RectInt(1, 1, 6, 6), CellType.Floor);
            var field = new FlowField(map);
            field.Compute(new Vector2Int(5, 5));

            Assert.IsTrue(field.TryGetNextCell(new Vector2Int(2, 2), out var next));
            Assert.AreEqual(new Vector2Int(3, 3), next);
        }

        [Test]
        public void AtTargetOrUnreachable_NoDirection()
        {
            var map = UShape();
            map.Set(6, 6, CellType.Floor); // kopuk tek hücre
            var field = new FlowField(map);
            field.Compute(new Vector2Int(9, 9));

            Assert.IsFalse(field.TryGetNextCell(new Vector2Int(9, 9), out _), "Hedefte");
            Assert.IsFalse(field.TryGetNextCell(new Vector2Int(6, 6), out _), "Ulaşılamaz");
            Assert.IsFalse(field.TryGetNextCell(new Vector2Int(5, 9), out _), "Duvar");
        }

        [Test]
        public void GeneratedMaps_EveryWalkableCellLeadsToTarget()
        {
            for (ulong seed = 0; seed < 20; seed++)
            {
                var map = MapGenerator.Generate(seed, null);
                var field = new FlowField(map);
                field.Compute(map.Exit);

                var cell = map.Start;
                var steps = 0;
                while (cell != map.Exit && steps < map.Width * map.Height)
                {
                    Assert.IsTrue(field.TryGetNextCell(cell, out cell), $"seed {seed}: {cell} çıkmaz");
                    steps++;
                }
                Assert.AreEqual(map.Exit, cell, $"seed {seed}");
            }
        }
    }
}
