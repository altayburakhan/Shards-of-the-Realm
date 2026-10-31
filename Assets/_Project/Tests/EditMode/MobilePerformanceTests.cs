using NUnit.Framework;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MobilePerformanceTests
    {
        [Test]
        public void Resolution_CappedAt720Lines_KeepsAspect_AndStaysEven()
        {
            Assert.AreEqual(new Vector2Int(1600, 720), MobilePerformance.CappedResolution(2400, 1080));
            Assert.AreEqual(new Vector2Int(1280, 720), MobilePerformance.CappedResolution(1920, 1080));
            Assert.AreEqual(new Vector2Int(1100, 506), MobilePerformance.CappedResolution(1101, 507), "Küçük ekran büyümez, çift sayıya iner");
        }
    }
}
