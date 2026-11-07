using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>SHA-11: melek, sunak, Kehanet Taşı gibi özel nesneler üst üste ya da yan yana çıkmaz.</summary>
    public class FeatureSpacingTests
    {
        [Test]
        public void SpecialObjects_KeepTheirDistance()
        {
            var go = new GameObject("Spawner");
            try
            {
                var director = go.AddComponent<SpawnDirector>();
                var streams = new[]
                {
                    OracleStone.OracleStream, AngelPlacement.AngelStream, BloodAltar.AltarStream, ChallengeShrine.ShrineStream,
                    CursedChest.CursedStream,
                };
                for (var seed = 1UL; seed <= 15UL; seed++)
                {
                    var map = MapGenerator.Generate(seed, new GenerationSettings());
                    director.Clear();
                    foreach (var stream in streams)
                        director.PickFeatureCell(map, seed, stream, null);
                    var cells = director.FeatureCells;
                    for (var i = 0; i < cells.Count; i++)
                    for (var j = i + 1; j < cells.Count; j++)
                    {
                        var gap = Mathf.Max(Mathf.Abs(cells[i].x - cells[j].x), Mathf.Abs(cells[i].y - cells[j].y));
                        Assert.Greater(gap, 0, $"tohum {seed}: üst üste");
                    }
                    // Haritada yer varsa aralarında boşluk kalır.
                    var close = 0;
                    for (var i = 0; i < cells.Count; i++)
                    for (var j = i + 1; j < cells.Count; j++)
                    {
                        if (Mathf.Max(Mathf.Abs(cells[i].x - cells[j].x), Mathf.Abs(cells[i].y - cells[j].y)) <= SpawnDirector.FeatureSpacing)
                            close++;
                    }
                    Assert.AreEqual(0, close, $"tohum {seed}: yan yana");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
