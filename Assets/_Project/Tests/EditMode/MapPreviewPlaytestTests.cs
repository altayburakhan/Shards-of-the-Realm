using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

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
        public void ClearRequest_IsSavedToDisk()
        {
            MapPreviewPlaytest.Prepare(9UL, null, TestPath);
            MapPreviewPlaytest.ClearRequest(TestPath);

            // Diskten yeniden yükle: bellekteki nesne değil, kaydedilen dosya kontrol edilmeli.
            Resources.UnloadAsset(AssetDatabase.LoadAssetAtPath<PlaytestRequest>(TestPath));
            AssetDatabase.ImportAsset(TestPath, ImportAssetOptions.ForceUpdate);
            var reloaded = AssetDatabase.LoadAssetAtPath<PlaytestRequest>(TestPath);

            Assert.IsFalse(reloaded.IsPending);
            StringAssert.Contains("pending: 0", System.IO.File.ReadAllText(TestPath));
        }

        [Test]
        public void ClearRequest_MissingFile_DoesNothing()
        {
            Assert.DoesNotThrow(() => MapPreviewPlaytest.ClearRequest(TestFolder + "/Missing.asset"));
        }

        [Test]
        public void Prepare_IsSavedToDiskAsPending()
        {
            MapPreviewPlaytest.Prepare(9UL, null, TestPath);
            StringAssert.Contains("pending: 1", System.IO.File.ReadAllText(TestPath));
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
