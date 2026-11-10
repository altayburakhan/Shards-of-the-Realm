using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Atış biçimi: sol tık Toprak kaya, Yıldırım ışın, yoksa püskürtme; sağ tık halka; boyu element sayısı büyütür.</summary>
    public class SpellShapeTests
    {
        private static ElementSpell? Spell(params MagicElement[] elements)
        {
            var queue = new ElementQueue();
            foreach (var e in elements)
                queue.Add(e);
            return queue.Build();
        }

        [Test]
        public void Forward_PicksByPriority()
        {
            Assert.AreEqual(SpellForm.Boulder, SpellShape.For(Spell(MagicElement.Lightning, MagicElement.Earth), false));
            Assert.AreEqual(SpellForm.Beam, SpellShape.For(Spell(MagicElement.Water, MagicElement.Lightning), false), "Fırtına ışın");
            Assert.AreEqual(SpellForm.Spray, SpellShape.For(Spell(MagicElement.Fire, MagicElement.Lightning), false), "Gök Gürültüsü dalga");
            Assert.AreEqual(SpellForm.Boulder, SpellShape.For(Spell(MagicElement.Fire, MagicElement.Earth), false), "Magma lav topu");
            Assert.AreEqual(SpellForm.Spray, SpellShape.For(Spell(MagicElement.Fire, MagicElement.Water), false));
        }

        [Test]
        public void Around_IsRing_EmptyBarCastsNothing()
        {
            Assert.AreEqual(SpellForm.Ring, SpellShape.For(Spell(MagicElement.Water, MagicElement.Water), true));
            Assert.IsNull(SpellShape.For(null, true));
            Assert.AreEqual(SpellForm.Bolt, SpellShape.For(null, false));
        }

        [Test]
        public void MoreElements_BiggerShapes()
        {
            var one = Spell(MagicElement.Fire).Value;
            var three = Spell(MagicElement.Fire, MagicElement.Fire, MagicElement.Fire).Value;
            Assert.Greater(SpellShape.SprayLength(three), SpellShape.SprayLength(one));
            Assert.Greater(SpellShape.SprayArcDegrees(three), SpellShape.SprayArcDegrees(one));
            Assert.Greater(SpellShape.BeamReach(three), SpellShape.BeamReach(one));
            Assert.Greater(SpellShape.RingReach(three), SpellShape.RingReach(one));
        }
    }
}
