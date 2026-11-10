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
            // Fire+Water → Steam; Water+Earth → Poison; Fire+Lightning → Thunder; türetilmişler birleşmez.
            queue.Add(MagicElement.Fire);
            queue.Add(MagicElement.Water);
            queue.Add(MagicElement.Water);
            queue.Add(MagicElement.Earth);
            queue.Add(MagicElement.Fire);
            queue.Add(MagicElement.Lightning);
            CollectionAssert.AreEqual(new[] { MagicElement.Steam, MagicElement.Poison, MagicElement.Thunder }, queue.Elements);
            queue.Add(MagicElement.Earth);
            CollectionAssert.AreEqual(new[] { MagicElement.Poison, MagicElement.Thunder, MagicElement.Earth }, queue.Elements);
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
            queue.Add(MagicElement.Fire);
            queue.Add(MagicElement.Water);
            queue.Add(MagicElement.Earth);
            queue.Add(MagicElement.Earth);
            Assert.AreEqual(MagicElement.Earth, queue.Build().Value.Dominant);
            queue.Clear();
            queue.Add(MagicElement.Fire);
            queue.Add(MagicElement.Water);
            queue.Add(MagicElement.Earth);
            Assert.AreEqual(MagicElement.Earth, queue.Build().Value.Dominant, "Buhar ve Toprak eşit: son eklenen");
        }

        [Test]
        public void EveryPair_Derives_AndCombinesWithLatestMatch()
        {
            Assert.AreEqual(MagicElement.Steam, ElementRecipes.Combine(MagicElement.Water, MagicElement.Fire));
            Assert.AreEqual(MagicElement.Poison, ElementRecipes.Combine(MagicElement.Earth, MagicElement.Water));
            Assert.AreEqual(MagicElement.Magma, ElementRecipes.Combine(MagicElement.Fire, MagicElement.Earth));
            Assert.AreEqual(MagicElement.Storm, ElementRecipes.Combine(MagicElement.Lightning, MagicElement.Water));
            Assert.AreEqual(MagicElement.Thunder, ElementRecipes.Combine(MagicElement.Fire, MagicElement.Lightning));
            Assert.AreEqual(MagicElement.Crystal, ElementRecipes.Combine(MagicElement.Earth, MagicElement.Lightning));
            Assert.IsNull(ElementRecipes.Combine(MagicElement.Fire, MagicElement.Fire));

            var queue = new ElementQueue();
            var combined = -1;
            queue.Combined += (slot, _) => combined = slot;
            queue.Add(MagicElement.Fire);
            queue.Add(MagicElement.Fire);
            queue.Add(MagicElement.Water);
            CollectionAssert.AreEqual(new[] { MagicElement.Fire, MagicElement.Steam }, queue.Elements);
            Assert.AreEqual(1, combined);
        }

        [Test]
        public void Derived_HitHarder_AndCarryTheirEffect()
        {
            ElementSpell Pair(MagicElement a, MagicElement b)
            {
                var q = new ElementQueue();
                q.Add(a);
                q.Add(b);
                return q.Build().Value;
            }
            var steam = Pair(MagicElement.Fire, MagicElement.Water);
            Assert.AreEqual(ElementSpell.DerivedDamage, steam.Damage());
            Assert.Greater(steam.BlindSeconds, 0f);
            Assert.AreEqual(DamageType.Water, steam.Type);
            var poison = Pair(MagicElement.Water, MagicElement.Earth);
            Assert.Greater(poison.PoisonDamagePerSecond, 0);
            Assert.Greater(poison.HealBlock, 0f);
            Assert.AreEqual(DamageType.Poison, poison.Type);
            Assert.Greater(Pair(MagicElement.Fire, MagicElement.Earth).GroundSeconds, 0f);
            Assert.Greater(Pair(MagicElement.Water, MagicElement.Lightning).ChainJumps, 0);
            var thunder = Pair(MagicElement.Fire, MagicElement.Lightning);
            Assert.Greater(thunder.StunSeconds, 0f);
            Assert.AreEqual(DamageType.Sound, thunder.Type);
            var crystal = Pair(MagicElement.Earth, MagicElement.Lightning);
            Assert.IsTrue(crystal.IgnoresArmor);
            Assert.IsTrue(crystal.Pierces);
            Assert.AreEqual(DamageType.Physical, crystal.Type);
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
