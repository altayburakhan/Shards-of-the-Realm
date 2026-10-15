using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MapPreviewWindowTests
    {
        private MapPreviewWindow window;

        [SetUp]
        public void SetUp() => window = ScriptableObject.CreateInstance<MapPreviewWindow>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(window);

        [Test]
        public void OnCreate_ShowsAValidMap()
        {
            Assert.IsNotNull(window.CurrentMap);
            Assert.IsTrue(MapValidator.IsValid(window.CurrentMap));
        }

        [Test]
        public void Regenerate_ShowsSameMapAsGenerator()
        {
            window.Seed = 777UL;
            window.Settings.roomCount = 6;
            window.Regenerate();

            var expected = MapGenerator.Generate(777UL, new GenerationSettings { roomCount = 6 });
            Assert.AreEqual(expected.ComputeHash(), window.CurrentMap.ComputeHash());
        }

        [Test]
        public void Seed_SupportsFullUlongRange()
        {
            window.Seed = ulong.MaxValue;
            Assert.AreEqual(ulong.MaxValue, window.Seed);
        }

        [Test]
        public void Regenerate_ReportsAttempts()
        {
            window.Regenerate();
            Assert.AreEqual(1, window.LastReport.Attempts);
        }
    }
}
