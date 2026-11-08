using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Düşmandaki iz: 5 sn sürer, aynı element güçlendirir, başka element tepkimeye sokar ve izi harcar.</summary>
    public class ElementMarksTests
    {
        private GameObject enemy;
        private float now;

        [SetUp]
        public void Setup()
        {
            now = 0f;
            ElementMarks.Clock = () => now;
            enemy = new GameObject("Enemy");
            enemy.AddComponent<Health>();
        }

        [TearDown]
        public void Cleanup()
        {
            ElementMarks.Clock = () => Time.time;
            Object.DestroyImmediate(enemy);
        }

        [Test]
        public void WetEnemy_PlusFire_ReactsToSteam_AndConsumesMark()
        {
            var marks = ElementMarks.On(enemy.GetComponent<Health>());
            Assert.AreEqual(MarkOutcome.Marked, marks.Receive(MagicElement.Water, out _));
            Assert.IsTrue(marks.Has(MagicElement.Water));
            Assert.AreEqual(MarkOutcome.Reacted, marks.Receive(MagicElement.Fire, out var reaction));
            Assert.AreEqual(MagicElement.Steam, reaction);
            Assert.IsNull(marks.Mark);
        }

        [Test]
        public void SameElement_Strengthens_AndMarkExpires()
        {
            var marks = ElementMarks.On(enemy.GetComponent<Health>());
            marks.Receive(MagicElement.Fire, out _);
            Assert.AreEqual(MarkOutcome.Strengthened, marks.Receive(MagicElement.Magma, out _), "Magma Yanık izi bırakır");
            now += ElementMarks.MarkSeconds + 0.1f;
            Assert.IsNull(marks.Mark);
        }

        [Test]
        public void DerivedSpell_LeavesRootMark()
        {
            Assert.AreEqual(MagicElement.Water, ElementMarks.MarkOf(MagicElement.Steam));
            Assert.AreEqual(MagicElement.Lightning, ElementMarks.MarkOf(MagicElement.Storm));
            Assert.AreEqual(MagicElement.Earth, ElementMarks.MarkOf(MagicElement.Crystal));
            Assert.AreEqual(MagicElement.Poison, ElementMarks.MarkOf(MagicElement.Poison));
        }
    }
}
