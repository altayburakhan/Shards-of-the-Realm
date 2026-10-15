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
        public void Clone_IsIndependentCopy()
        {
            var original = new GenerationSettings { width = 40 };
            var copy = original.Clone();
            copy.width = 99;

            Assert.AreEqual(40, original.width);
        }
    }
}
