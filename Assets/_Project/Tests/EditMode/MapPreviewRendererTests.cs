using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MapPreviewRendererTests
    {
        private Texture2D texture;

        [TearDown]
        public void TearDown()
        {
            if (texture != null)
                Object.DestroyImmediate(texture);
        }

        /// <summary>
        /// 6x4:  ######
        ///       #..,E#
        ///       #S.+.#
        ///       ######   (+ (2,2) çıkmaz uç)
        /// </summary>
        private static MapData Sample()
        {
            var map = new MapData(6, 4);
            map.Fill(new RectInt(1, 1, 4, 2), CellType.Floor);
            map.Set(3, 1, CellType.Door);
            map.Set(3, 2, CellType.Corridor);
            map.Start = new Vector2Int(1, 1);
            map.Exit = new Vector2Int(4, 2);
            map.DeadEnds.Add(new Vector2Int(2, 2));
            return map;
        }

        [Test]
        public void EachCellTypeHasDistinctColor()
        {
            var colors = new[]
            {
                MapPreviewRenderer.ColorFor(CellType.Wall), MapPreviewRenderer.ColorFor(CellType.Floor),
                MapPreviewRenderer.ColorFor(CellType.Corridor), MapPreviewRenderer.ColorFor(CellType.Door),
            };
            CollectionAssert.AllItemsAreUnique(colors);
        }

        [Test]
        public void StartExitAndDeadEnd_OverrideCellColor()
        {
            var map = Sample();
            Assert.AreEqual(MapPreviewRenderer.StartColor, MapPreviewRenderer.ColorAt(map, map.Start));
            Assert.AreEqual(MapPreviewRenderer.ExitColor, MapPreviewRenderer.ColorAt(map, map.Exit));
            Assert.AreEqual(MapPreviewRenderer.DeadEndColor, MapPreviewRenderer.ColorAt(map, new Vector2Int(2, 2)));
            Assert.AreEqual(MapPreviewRenderer.FloorColor, MapPreviewRenderer.ColorAt(map, new Vector2Int(2, 1)));
        }

        [Test]
        public void Texture_HasMapSizeAndCrispPixels()
        {
            texture = MapPreviewRenderer.Render(Sample());

            Assert.AreEqual(6, texture.width);
            Assert.AreEqual(4, texture.height);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
        }

        [Test]
        public void Texture_IsNotUpsideDown()
        {
            var map = Sample();
            texture = MapPreviewRenderer.Render(map);

            Assert.AreEqual(MapPreviewRenderer.StartColor, (Color32)texture.GetPixel(1, 1), "Başlangıç alt satırda");
            Assert.AreEqual(MapPreviewRenderer.ExitColor, (Color32)texture.GetPixel(4, 2), "Çıkış üst satırda");
            Assert.AreEqual(MapPreviewRenderer.DoorColor, (Color32)texture.GetPixel(3, 1));
            Assert.AreEqual(MapPreviewRenderer.CorridorColor, (Color32)texture.GetPixel(3, 2));
            Assert.AreEqual(MapPreviewRenderer.WallColor, (Color32)texture.GetPixel(0, 3));
        }
    }
}
