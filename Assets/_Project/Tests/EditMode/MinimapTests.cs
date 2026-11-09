using NUnit.Framework;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests.EditMode
{
    public class MinimapTests
    {
        [Test]
        public void Uv_CentersThePlayer_AndSlidesWithinACell()
        {
            var center = new Vector2Int(20, 30);
            var origin = center - Vector2Int.one * (Minimap.Radius + 1);
            var size = (float)Minimap.TextureSize;

            var middle = Minimap.UvFor(new Vector2(20.5f, 30.5f), origin);
            Assert.AreEqual(1f / size, middle.x, 1e-5f, "Hücre ortasında pencere bir hücre içeriden başlar");
            Assert.AreEqual(Minimap.Window / size, middle.width, 1e-5f);
            Assert.AreEqual(1f, middle.xMax + 1f / size, 1e-5f, "İki yanda eşit pay");

            var edge = Minimap.UvFor(new Vector2(20.95f, 30.5f), origin);
            Assert.Greater(edge.x, middle.x, "Sağa yürüyünce pencere hücre içinde kayar");
            Assert.LessOrEqual(edge.xMax, 1f, "Doku dışına taşmaz");
        }
    }
}
