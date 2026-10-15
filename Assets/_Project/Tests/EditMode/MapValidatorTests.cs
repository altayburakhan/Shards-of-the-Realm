using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MapValidatorTests
    {
        /// <summary>
        /// Geçerli küçük harita:  ########
        ///                        #S....E#
        ///                        ########
        /// </summary>
        private static MapData ValidCorridor()
        {
            var map = new MapData(8, 3);
            map.Fill(new RectInt(1, 1, 6, 1), CellType.Corridor);
            map.Start = new Vector2Int(1, 1);
            map.Exit = new Vector2Int(6, 1);
            return map;
        }

        [Test]
        public void ValidMap_HasNoProblems()
        {
            CollectionAssert.IsEmpty(MapValidator.Validate(ValidCorridor()));
            Assert.IsTrue(MapValidator.IsValid(ValidCorridor()));
        }

        [Test]
        public void GeneratedMap_HasNoProblems()
        {
            CollectionAssert.IsEmpty(MapValidator.Validate(MapGenerator.Generate(3UL, null)));
        }

        [Test]
        public void StartInWall()
        {
            var map = ValidCorridor();
            map.Set(1, 1, CellType.Wall);
            CollectionAssert.Contains(MapValidator.Validate(map), MapProblem.StartNotWalkable);
        }

        [Test]
        public void ExitInWall()
        {
            var map = ValidCorridor();
            map.Set(6, 1, CellType.Wall);
            CollectionAssert.Contains(MapValidator.Validate(map), MapProblem.ExitNotWalkable);
        }

        [Test]
        public void StartEqualsExit()
        {
            var map = ValidCorridor();
            map.Exit = map.Start;
            CollectionAssert.Contains(MapValidator.Validate(map), MapProblem.StartIsExit);
        }

        [Test]
        public void WallBlocksTheWay()
        {
            var map = ValidCorridor();
            map.Set(3, 1, CellType.Wall);
            CollectionAssert.Contains(MapValidator.Validate(map), MapProblem.ExitUnreachable);
        }

        [Test]
        public void HoleInBorder()
        {
            var map = ValidCorridor();
            map.Set(0, 1, CellType.Floor);
            CollectionAssert.Contains(MapValidator.Validate(map), MapProblem.BorderNotWall);
        }

        [Test]
        public void IsolatedPocket_IsReportedEvenIfExitIsReachable()
        {
            var map = new MapData(8, 5);
            map.Fill(new RectInt(1, 1, 6, 1), CellType.Corridor);
            map.Start = new Vector2Int(1, 1);
            map.Exit = new Vector2Int(6, 1);
            map.Set(3, 3, CellType.Floor);

            var problems = MapValidator.Validate(map);
            CollectionAssert.Contains(problems, MapProblem.IsolatedArea);
            CollectionAssert.DoesNotContain(problems, MapProblem.ExitUnreachable);
        }

        [Test]
        public void RoomTouchingBorder()
        {
            var map = ValidCorridor();
            map.Rooms.Add(new RectInt(0, 0, 3, 3));
            CollectionAssert.Contains(MapValidator.Validate(map), MapProblem.RoomOutsideInterior);
        }

        [Test]
        public void SecretDoorThatIsNotADoor()
        {
            var map = ValidCorridor();
            map.SecretDoors.Add(new Vector2Int(3, 1));
            map.SecretRooms.Add(new RectInt(1, 1, 1, 1));
            CollectionAssert.Contains(MapValidator.Validate(map), MapProblem.SecretRoomInvalid);
        }

        [Test]
        public void SecretRoomWithoutDoor()
        {
            var map = ValidCorridor();
            map.SecretRooms.Add(new RectInt(1, 1, 1, 1));
            CollectionAssert.Contains(MapValidator.Validate(map), MapProblem.SecretRoomInvalid);
        }

        [Test]
        public void DeadEndInsideWall()
        {
            var map = ValidCorridor();
            map.DeadEnds.Add(new Vector2Int(3, 0));
            CollectionAssert.Contains(MapValidator.Validate(map), MapProblem.DeadEndNotWalkable);
        }
    }
}
