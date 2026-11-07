using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>SHA-10: Kasa Odası'nın sandıkları ve iksiri çıkışın üstüne konmaz (çıkışa basmak bölümü bitirir).</summary>
    public class VaultPlacementTests
    {
        [Test]
        public void VaultChestsAndPotion_AreAwayFromTheExit()
        {
            for (var seed = 1UL; seed <= 20UL; seed++)
            {
                var map = MapGenerator.Generate(seed, new GenerationSettings());
                var cells = SpawnDirector.VaultCells(map, SpawnDirector.VaultChestCount);
                cells.Add(SpawnDirector.PotionCell(map, cells));
                Assert.AreEqual(cells.Count, new System.Collections.Generic.HashSet<Vector2Int>(cells).Count, "İksir sandığın üstünde değil");
                foreach (var cell in cells)
                {
                    Assert.AreNotEqual(map.Exit, cell, $"tohum {seed}: çıkışın üstünde değil");
                    Assert.GreaterOrEqual(Mathf.Max(Mathf.Abs(cell.x - map.Exit.x), Mathf.Abs(cell.y - map.Exit.y)), 2,
                        "Çıkıştan en az iki hücre uzak");
                    Assert.IsTrue(map.IsWalkable(cell));
                }
            }
        }
    }
}
