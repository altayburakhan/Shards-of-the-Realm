using NUnit.Framework;
using ShardsOfTheRealm.Generation;

namespace ShardsOfTheRealm.Tests
{
    public class GenerationSettingsTests
    {
        [Test]
        public void Defaults_AreValid()
        {
            var settings = new GenerationSettings();
            var before = (settings.width, settings.height, settings.mainPathWidth, settings.mainPathWander);

            settings.Validate();

            Assert.AreEqual(before, (settings.width, settings.height, settings.mainPathWidth, settings.mainPathWander));
        }

        [Test]
        public void Validate_ClampsPathWidthAndWander()
        {
            var settings = new GenerationSettings { mainPathWidth = 9, mainPathWander = 5f };
            settings.Validate();

            Assert.AreEqual(GenerationSettings.MaxPathWidth, settings.mainPathWidth);
            Assert.AreEqual(GenerationSettings.MaxWander, settings.mainPathWander);

            settings = new GenerationSettings { mainPathWidth = 0, mainPathWander = -1f };
            settings.Validate();

            Assert.AreEqual(1, settings.mainPathWidth);
            Assert.AreEqual(0f, settings.mainPathWander);
        }

        [Test]
        public void Validate_NaNWanderBecomesZero()
        {
            var settings = new GenerationSettings { mainPathWander = float.NaN };
            settings.Validate();
            Assert.AreEqual(0f, settings.mainPathWander);
        }

        [Test]
        public void Validate_TooSmallMapIsEnlarged()
        {
            var settings = new GenerationSettings { width = 3, height = 3 };
            settings.Validate();

            Assert.GreaterOrEqual(settings.width, GenerationSettings.MinWidth);
            Assert.GreaterOrEqual(settings.height, GenerationSettings.MinHeight);
        }

        [Test]
        public void Validate_ClampsRoomAndBranchCounts()
        {
            var settings = new GenerationSettings { roomCount = 99, branchCount = -4 };
            settings.Validate();

            Assert.AreEqual(GenerationSettings.MaxRooms, settings.roomCount);
            Assert.AreEqual(0, settings.branchCount);
        }

        [Test]
        public void Validate_RoomMaxIsNeverBelowMin()
        {
            var settings = new GenerationSettings { roomMinSize = 6, roomMaxSize = 2 };
            settings.Validate();

            Assert.AreEqual(6, settings.roomMinSize);
            Assert.AreEqual(6, settings.roomMaxSize);
        }

        [Test]
        public void Validate_RoomsCannotBeBiggerThanAThirdOfTheMap()
        {
            var settings = new GenerationSettings { width = 30, height = 18, roomMinSize = 50, roomMaxSize = 80 };
            settings.Validate();

            Assert.AreEqual(6, settings.roomMaxSize);
            Assert.AreEqual(6, settings.roomMinSize);
        }

        [Test]
        public void Validate_BranchLengthsAndChance()
        {
            var settings = new GenerationSettings { branchMinLength = 0, branchMaxLength = -5, branchRoomChance = 2f };
            settings.Validate();

            Assert.AreEqual(2, settings.branchMinLength);
            Assert.AreEqual(2, settings.branchMaxLength);
            Assert.AreEqual(1f, settings.branchRoomChance);
        }

        [Test]
        public void Clone_IsIndependentCopy()
        {
            var original = new GenerationSettings { width = 40 };
            var copy = original.Clone();
            copy.width = 99;

            Assert.AreEqual(40, original.width);
        }
    }
}
