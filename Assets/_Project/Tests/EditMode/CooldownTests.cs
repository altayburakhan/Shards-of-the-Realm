using NUnit.Framework;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Tests
{
    public class CooldownTests
    {
        [Test]
        public void NewCooldown_IsReady()
        {
            Assert.IsTrue(new Cooldown(2f).IsReady(0f));
        }

        [Test]
        public void AfterUse_NotReadyUntilDurationPasses()
        {
            var cooldown = new Cooldown(2f);
            Assert.IsTrue(cooldown.TryUse(10f));

            Assert.IsFalse(cooldown.IsReady(11.9f));
            Assert.IsFalse(cooldown.TryUse(11.9f));
            Assert.IsTrue(cooldown.IsReady(12f));
        }

        [Test]
        public void Remaining_CountsDownToZero()
        {
            var cooldown = new Cooldown(2f);
            cooldown.TryUse(0f);

            Assert.AreEqual(1.5f, cooldown.Remaining(0.5f), 0.0001f);
            Assert.AreEqual(0f, cooldown.Remaining(5f));
        }

        [Test]
        public void Reset_MakesItReadyAgain()
        {
            var cooldown = new Cooldown(5f);
            cooldown.TryUse(0f);
            cooldown.Reset();
            Assert.IsTrue(cooldown.IsReady(0.1f));
        }

        [Test]
        public void NegativeDuration_IsTreatedAsZero()
        {
            var cooldown = new Cooldown(-3f);
            Assert.AreEqual(0f, cooldown.Duration);
            cooldown.TryUse(1f);
            Assert.IsTrue(cooldown.IsReady(1f));
        }
    }
}
