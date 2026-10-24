using NUnit.Framework;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ExitIndicatorTests
    {
        private static readonly Vector2 Margin = new Vector2(0.05f, 0.05f);

        [Test]
        public void OnScreen_NoArrow()
        {
            Assert.IsFalse(ExitIndicator.TryPlaceOnEdge(new Vector2(0.3f, 0.7f), Margin, out _, out _));
        }

        [Test]
        public void OffScreenRight_ArrowOnRightEdgePointingRight()
        {
            Assert.IsTrue(ExitIndicator.TryPlaceOnEdge(new Vector2(2f, 0.5f), Margin, out var edge, out var angle));
            Assert.AreEqual(0.95f, edge.x, 1e-4f);
            Assert.AreEqual(0.5f, edge.y, 1e-4f);
            Assert.AreEqual(0f, angle, 1e-3f);
        }

        [Test]
        public void OffScreenDiagonal_StaysOnLineFromCenter()
        {
            Assert.IsTrue(ExitIndicator.TryPlaceOnEdge(new Vector2(-0.5f, 3.5f), Margin, out var edge, out var angle));
            // Önce üst kenara çarpar (y yönündeki sapma daha büyük); ok çıkışa giden çizginin üstünde kalır.
            Assert.AreEqual(0.95f, edge.y, 1e-4f);
            Assert.AreEqual(0.5f - 0.45f / 3f, edge.x, 1e-4f);
            Assert.AreEqual(Mathf.Atan2(3f, -1f) * Mathf.Rad2Deg, angle, 1e-3f);
        }
    }
}
