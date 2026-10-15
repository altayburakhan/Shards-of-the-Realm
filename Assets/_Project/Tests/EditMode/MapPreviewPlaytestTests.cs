using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;

namespace ShardsOfTheRealm.Tests
{
    public class MapPreviewPlaytestTests
    {
        private const string TestFolder = "Assets/_Project/__PlaytestTest";
        private const string TestPath = TestFolder + "/Request.asset";

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(TestFolder);

        [Test]
        public void Prepare_CreatesAssetWithPendingRequest()
        {
            MapPreviewPlaytest.Prepare(55UL, new GenerationSettings { branchCount = 7 }, TestPath);

            var saved = AssetDatabase.LoadAssetAtPath<PlaytestRequest>(TestPath);
            Assert.IsNotNull(saved);
            Assert.IsTrue(saved.TryConsume(out var seed, out var settings));
            Assert.AreEqual(55UL, seed);
            Assert.AreEqual(7, settings.branchCount);
        }

        [Test]
        public void GetOrCreate_ReusesExistingAsset()
        {
            var first = MapPreviewPlaytest.GetOrCreateRequest(TestPath);
            var second = MapPreviewPlaytest.GetOrCreateRequest(TestPath);
            Assert.AreSame(first, second);
        }

        [Test]
        public void Prepare_OverwritesPreviousRequest()
        {
            MapPreviewPlaytest.Prepare(1UL, null, TestPath);
            var request = MapPreviewPlaytest.Prepare(2UL, null, TestPath);

            request.TryConsume(out var seed, out _);
            Assert.AreEqual(2UL, seed);
        }
    }
}
