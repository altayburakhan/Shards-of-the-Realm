using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Elementçi: geniş çubuk, üçlü türetme, üçlülerin hasarı ve biçimi, biriken yanık, iz süresi.</summary>
    public class ElementalistTests
    {
        [Test]
        public void WideBar_HoldsMore_AndKnowsWhenFull()
        {
            var queue = new ElementQueue { Capacity = 5 };
            foreach (var e in new[] { MagicElement.Fire, MagicElement.Fire, MagicElement.Fire, MagicElement.Fire })
                queue.Add(e);
            Assert.AreEqual(4, queue.Count);
            Assert.IsFalse(queue.IsFull);
            queue.Add(MagicElement.Fire);
            Assert.IsTrue(queue.IsFull);
            queue.Capacity = 3;
            Assert.AreEqual(3, queue.Count, "Yuva azalınca fazlası en eskiden düşer");
        }

        [Test]
        public void TripleCombos_OnlyWithAlchemy()
        {
            var plain = new ElementQueue();
            plain.Add(MagicElement.Water);
            plain.Add(MagicElement.Earth);
            plain.Add(MagicElement.Fire);
            Assert.AreEqual(MagicElement.Poison, plain[0], "Simyasız zehir ateşle birleşmez");
            Assert.AreEqual(2, plain.Count);

            var alchemy = new ElementQueue { AllowTriples = true };
            alchemy.Add(MagicElement.Water);
            alchemy.Add(MagicElement.Earth);
            alchemy.Add(MagicElement.Fire);
            Assert.AreEqual(1, alchemy.Count);
            Assert.AreEqual(MagicElement.RotFlame, alchemy[0]);

            Assert.AreEqual(MagicElement.StormCloud, ElementRecipes.Combine(MagicElement.Steam, MagicElement.Lightning, true));
            Assert.AreEqual(MagicElement.Obsidian, ElementRecipes.Combine(MagicElement.Water, MagicElement.Magma, true));
            Assert.AreEqual(MagicElement.Prism, ElementRecipes.Combine(MagicElement.Crystal, MagicElement.Fire, true));
            Assert.IsNull(ElementRecipes.Combine(MagicElement.Steam, MagicElement.Lightning), "Tepkimeler ikili kalır");
        }

        [Test]
        public void Triples_DamageAndShape()
        {
            var prism = new ElementSpell(new[] { MagicElement.Prism });
            Assert.AreEqual(ElementSpell.TripleDamage, prism.Damage());
            Assert.AreEqual(Mathf.RoundToInt(ElementSpell.TripleDamage * 1.2f * 1.4f), prism.Damage(1f, 0.2f, 0.4f));
            Assert.AreEqual(SpellForm.Beam, SpellShape.For(prism, false), "Prizma ışın");
            Assert.IsTrue(prism.IgnoresArmor);
            Assert.AreEqual(SpellForm.Boulder, SpellShape.For(new ElementSpell(new[] { MagicElement.Obsidian }), false));
            var rot = new ElementSpell(new[] { MagicElement.RotFlame });
            Assert.Greater(rot.BurnDamagePerSecond, 0, "Çürük Alev yakar");
            Assert.Greater(rot.PoisonDamagePerSecond, 0, "ve zehirler");
            Assert.AreEqual(DamageType.Rot, rot.Type);
            Assert.IsTrue(rot.HasTriple);
            Assert.AreEqual(Mathf.RoundToInt(ElementSpell.DerivedDamage * 1.2f), new ElementSpell(new[] { MagicElement.Steam }).Damage(1f, 0.2f));
        }

        [Test]
        public void Burn_StacksUpToLimit()
        {
            var go = new GameObject("Enemy", typeof(Health));
            try
            {
                var health = go.GetComponent<Health>();
                var burn = Burn.IgniteStacking(health, 3f, 2, null, 3);
                Assert.AreEqual(2, burn.DamagePerTick);
                Burn.IgniteStacking(health, 3f, 2, null, 3);
                Burn.IgniteStacking(health, 3f, 2, null, 3);
                Burn.IgniteStacking(health, 3f, 2, null, 3);
                Assert.AreEqual(3, burn.Stacks);
                Assert.AreEqual(6, burn.DamagePerTick, "En fazla 3 kat");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Marks_CustomDurationAndPaint()
        {
            var now = 0f;
            ElementMarks.Clock = () => now;
            var go = new GameObject("Enemy", typeof(Health));
            try
            {
                var marks = go.AddComponent<ElementMarks>();
                marks.Receive(MagicElement.Poison, out _, 8f);
                now = 7f;
                Assert.IsTrue(marks.Has(MagicElement.Poison), "Bataklık Ruhu: 8 sn");
                Assert.IsFalse(marks.Paint(MagicElement.Lightning), "İz varken boyanmaz");
                now = 9f;
                Assert.IsTrue(marks.Paint(MagicElement.Lightning));
                Assert.IsTrue(marks.Has(MagicElement.Lightning));
            }
            finally
            {
                ElementMarks.Clock = () => Time.time;
                Object.DestroyImmediate(go);
            }
        }
    }
}
