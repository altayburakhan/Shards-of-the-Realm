using System.Linq;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Yankı: türetme ve tepkimeyle dolar; doluyken ışınlanma hayalet bırakır ve bar boşalır.</summary>
    public class MageEchoTests
    {
        private GameObject mage;
        private float now;

        [SetUp]
        public void Setup()
        {
            now = 0f;
            MageEcho.Clock = () => now;
            mage = new GameObject("Mage");
        }

        [TearDown]
        public void Cleanup()
        {
            MageEcho.Clock = () => Time.time;
            Object.DestroyImmediate(mage);
        }

        [Test]
        public void FullEcho_OnBlink_LeavesCastingGhost_AndEmpties()
        {
            var echo = mage.AddComponent<MageEcho>();
            echo.Add(MageEcho.Max);
            Assert.IsTrue(echo.IsFull);
            echo.LeaveEcho(new Vector2(2f, 1f));
            Assert.AreEqual(0f, echo.Current);
            Assert.AreEqual(new Vector2(2f, 1f), echo.ActiveGhosts.Single());
            echo.Add(MageEcho.PerReaction);
            Assert.AreEqual(0f, echo.Current, "Hayalet sürerken Yankı dolmaz");
            now += MageEcho.GhostSeconds + 0.1f;
            Assert.IsFalse(echo.HasGhost);
        }

        [Test]
        public void NotFull_OnBlink_LeavesOnlyFaintEcho()
        {
            var echo = mage.AddComponent<MageEcho>();
            echo.Add(MageEcho.PerCombine);
            echo.LeaveEcho(Vector2.zero);
            Assert.IsFalse(echo.HasGhost, "Soluk Yankı büyü atmaz");
            Assert.AreEqual(MageEcho.PerCombine, echo.Current);
        }
    }
}
