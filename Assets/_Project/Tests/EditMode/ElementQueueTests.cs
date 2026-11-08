using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Büyücünün element çubuğu: 3 yuva, en eski düşer, aynı element güçlenir, atış beklemesi uzar.</summary>
    public class ElementQueueTests
    {
        [Test]
        public void FullBar_DropsOldest()
        {
            var queue = new ElementQueue();
            queue.Add(MagicElement.Fire);
            queue.Add(MagicElement.Water);
            queue.Add(MagicElement.Lightning);
            queue.Add(MagicElement.Earth);
            Assert.AreEqual(ElementQueue.Capacity, queue.Count);
            Assert.AreEqual(MagicElement.Water, queue[0]);
            Assert.AreEqual(MagicElement.Earth, queue[2]);
        }

        [Test]
        public void EmptyBar_BuildsNoSpell()
        {
            Assert.IsNull(new ElementQueue().Build());
        }

        [Test]
        public void SameElement_StacksPowerAndSize()
        {
            var one = new ElementQueue();
            one.Add(MagicElement.Fire);
            var three = new ElementQueue();
            for (var i = 0; i < 3; i++)
                three.Add(MagicElement.Fire);
            var a = one.Build().Value;
            var b = three.Build().Value;
            Assert.AreEqual(ElementSpell.ElementDamage, a.Damage());
            Assert.AreEqual(3 * ElementSpell.ElementDamage, b.Damage());
            Assert.Greater(b.Scale, a.Scale);
            Assert.Greater(b.Range(7f), a.Range(7f));
            Assert.Greater(b.BurnSeconds, a.BurnSeconds);
            Assert.Greater(b.CooldownFactor, a.CooldownFactor);
            Assert.AreEqual(DamageType.Fire, b.Type);
        }

        [Test]
        public void Dominant_IsMostCommon_TieGoesToLatest()
        {
            var queue = new ElementQueue();
            queue.Add(MagicElement.Earth);
            queue.Add(MagicElement.Water);
            queue.Add(MagicElement.Earth);
            Assert.AreEqual(MagicElement.Earth, queue.Build().Value.Dominant);
            queue.Clear();
            queue.Add(MagicElement.Fire);
            queue.Add(MagicElement.Water);
            Assert.AreEqual(MagicElement.Water, queue.Build().Value.Dominant);
        }

        [Test]
        public void Elements_HaveOwnCharacter()
        {
            ElementSpell Of(MagicElement e)
            {
                var q = new ElementQueue();
                q.Add(e);
                return q.Build().Value;
            }
            Assert.Greater(Of(MagicElement.Lightning).SpeedFactor, Of(MagicElement.Fire).SpeedFactor);
            Assert.Less(Of(MagicElement.Earth).SpeedFactor, Of(MagicElement.Fire).SpeedFactor);
            Assert.Less(Of(MagicElement.Lightning).CooldownFactor, Of(MagicElement.Earth).CooldownFactor);
            Assert.Greater(Of(MagicElement.Earth).Knockback(1f), Of(MagicElement.Water).Knockback(1f));
            Assert.Greater(Of(MagicElement.Water).Slow, 0f);
            Assert.Greater(Of(MagicElement.Earth).ArmorBreak, 0f);
            Assert.AreEqual(0f, Of(MagicElement.Fire).Slow);
        }
    }
}
