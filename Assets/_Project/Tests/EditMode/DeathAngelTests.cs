using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using TMPro;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class DeathAngelTests
    {
        [Test]
        public void ShouldAppear_AtLeastOnceEveryThreeRooms()
        {
            var appearances = 0;
            var withoutAngel = 0;
            for (ulong seed = 0; seed < 300; seed++)
            {
                if (AngelPlacement.ShouldAppear(withoutAngel, seed))
                {
                    appearances++;
                    withoutAngel = 0;
                }
                else
                {
                    withoutAngel++;
                }
                Assert.Less(withoutAngel, AngelPlacement.GuaranteeEvery, "Üç bölüm üst üste meleksiz geçmez");
            }
            Assert.Greater(appearances, 300 / AngelPlacement.GuaranteeEvery);
            Assert.IsTrue(AngelPlacement.ShouldAppear(AngelPlacement.GuaranteeEvery - 1, 7UL), "İki meleksiz bölümden sonra kesin");
        }

        [Test]
        public void PickCell_RoomEdgeByAWall_AwayFromStartExitPlanAndProps()
        {
            for (ulong seed = 0; seed < 20; seed++)
            {
                var settings = new GenerationSettings();
                var map = MapGenerator.Generate(seed, settings);
                var plan = SpawnPlanner.Plan(map, seed, settings);
                var cell = AngelPlacement.PickCell(map, plan, seed);
                Assert.IsTrue(cell.HasValue, $"seed {seed}: melek için yer bulunmalı");
                var c = cell.Value;
                Assert.IsTrue(map.IsWalkable(c));
                Assert.AreNotEqual(map.Start, c);
                Assert.AreNotEqual(map.Exit, c);
                foreach (var point in plan.Points)
                    Assert.AreNotEqual(point.Cell, c, "Düşman, sandık ya da tuzakla aynı hücrede durmaz");
                Assert.AreEqual(CellType.Floor, map.Get(c), "Koridorda değil, odada");
                Assert.IsTrue(AngelPlacement.IsWallSide(map, c), "Odanın kenarında, duvar dibinde");
                var nearWall = false;
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    nearWall |= map.Get(c + d) == CellType.Wall;
                Assert.IsTrue(nearWall, "Bir yanı duvar");
                Assert.AreNotEqual(PropSpot.AgainstWall, DungeonTiling.PropSpotAt(map, c), "Fıçının yerinde durmaz");
                Assert.AreEqual(c, AngelPlacement.PickCell(map, plan, seed), "Aynı seed aynı yer");
            }
        }

        [Test]
        public void Talk_ShowsLineAndSecuredGold_OnlyOnce()
        {
            var go = new GameObject("Angel", typeof(CircleCollider2D));
            var speech = new GameObject("Speech").AddComponent<TextMeshPro>();
            speech.transform.SetParent(go.transform, false);
            var angel = go.AddComponent<DeathAngel>();
            angel.Configure(null, null, null, speech, null);

            try
            {
                Assert.IsTrue(angel.CanInteract);
                angel.Talk(42);
                Assert.IsFalse(angel.CanInteract, "Bir melekle bir kez konuşulur");
                StringAssert.Contains("+42 güvende", angel.Speech);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
