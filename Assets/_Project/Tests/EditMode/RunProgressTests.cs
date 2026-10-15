using System;
using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;

namespace ShardsOfTheRealm.Tests
{
    public class RunProgressTests
    {
        [Test]
        public void StartsAtFirstRoom()
        {
            var progress = new RunProgress(10UL, 8);

            Assert.AreEqual(0, progress.RoomIndex);
            Assert.AreEqual(1, progress.DisplayRoomNumber);
            Assert.IsFalse(progress.IsComplete);
            Assert.IsFalse(progress.IsFinalRoom);
        }

        [Test]
        public void MapSeed_UsesDesignFormula()
        {
            var progress = new RunProgress(10UL, 8);
            Assert.AreEqual(MapGenerator.ComputeMapSeed(10UL, 0, 0UL), progress.CurrentMapSeed);

            progress.Advance(42UL);
            Assert.AreEqual(MapGenerator.ComputeMapSeed(10UL, 1, 42UL), progress.CurrentMapSeed);
        }

        [Test]
        public void EveryRoomHasDifferentSeed()
        {
            var progress = new RunProgress(10UL, 8);
            var seeds = new HashSet<ulong> { progress.CurrentMapSeed };
            while (progress.Advance())
                seeds.Add(progress.CurrentMapSeed);

            Assert.AreEqual(8, seeds.Count);
        }

        [Test]
        public void SameRunSeed_SameRoomSequence()
        {
            var a = new RunProgress(77UL, 5);
            var b = new RunProgress(77UL, 5);
            do
            {
                Assert.AreEqual(a.CurrentMapSeed, b.CurrentMapSeed);
                b.Advance();
            } while (a.Advance());
        }

        [Test]
        public void AdvancingPastFinalRoom_CompletesRun()
        {
            var progress = new RunProgress(1UL, 2);

            Assert.IsTrue(progress.Advance());
            Assert.IsTrue(progress.IsFinalRoom);
            Assert.IsFalse(progress.Advance());
            Assert.IsTrue(progress.IsComplete);
            Assert.AreEqual(1, progress.RoomIndex, "Tamamlanınca bölüm numarası taşmamalı");
            Assert.IsFalse(progress.Advance());
        }

        [Test]
        public void SingleRoomRun_CompletesAfterFirstExit()
        {
            var progress = new RunProgress(1UL, 1);
            Assert.IsTrue(progress.IsFinalRoom);
            Assert.IsFalse(progress.Advance());
            Assert.IsTrue(progress.IsComplete);
        }

        [Test]
        public void ZeroRooms_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunProgress(1UL, 0));
        }
    }
}
