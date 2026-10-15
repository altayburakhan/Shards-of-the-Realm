using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class PlaytestRequestTests
    {
        private PlaytestRequest request;

        [SetUp]
        public void SetUp() => request = ScriptableObject.CreateInstance<PlaytestRequest>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(request);

        [Test]
        public void NewRequest_IsNotPending()
        {
            Assert.IsFalse(request.IsPending);
            Assert.IsFalse(request.TryConsume(out _, out _));
        }

        [Test]
        public void Request_IsConsumedExactlyOnce()
        {
            request.Request(777UL, new GenerationSettings { roomCount = 9 });

            Assert.IsTrue(request.TryConsume(out var seed, out var settings));
            Assert.AreEqual(777UL, seed);
            Assert.AreEqual(9, settings.roomCount);

            Assert.IsFalse(request.IsPending);
            Assert.IsFalse(request.TryConsume(out _, out _), "İkinci Play normal run olmalı");
        }

        [Test]
        public void ChangingSettingsAfterRequest_DoesNotAffectIt()
        {
            var settings = new GenerationSettings { width = 40 };
            request.Request(1UL, settings);
            settings.width = 99;

            request.TryConsume(out _, out var stored);
            Assert.AreEqual(40, stored.width);
        }

        [Test]
        public void FullUlongSeed_SurvivesRoundTrip()
        {
            request.Request(ulong.MaxValue, null);
            request.TryConsume(out var seed, out var settings);

            Assert.AreEqual(ulong.MaxValue, seed);
            Assert.IsNotNull(settings);
        }
    }
}
