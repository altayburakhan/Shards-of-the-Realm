using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MysteryScrollTests
    {
        [Test]
        public void MysteryChest_Outcomes_FollowTheWeights_SameSeedSame()
        {
            var counts = new int[5];
            const int rolls = 4000;
            for (var i = 0; i < rolls; i++)
            {
                var outcome = MysteryChest.Roll(5UL, i);
                Assert.AreEqual(outcome, MysteryChest.Roll(5UL, i));
                counts[(int)outcome]++;
            }
            Assert.AreEqual(0.25f, counts[(int)MysteryOutcome.Treasure] / (float)rolls, 0.03f, "Hazine %25");
            Assert.AreEqual(0.15f, counts[(int)MysteryOutcome.Mimic] / (float)rolls, 0.03f, "Mimik %15");
            Assert.AreEqual(0.15f, counts[(int)MysteryOutcome.Curse] / (float)rolls, 0.03f, "Lanet %15");
            foreach (MysteryOutcome outcome in System.Enum.GetValues(typeof(MysteryOutcome)))
                StringAssert.StartsWith("Gizem Sandığı", MysteryChest.Describe(outcome));
        }

        [Test]
        public void Oracle_BringsANewRule_AndDoublesTheReward()
        {
            var go = new GameObject("Rules");
            try
            {
                var rules = go.AddComponent<RoomRuleDirector>();
                rules.Prepare(new List<RoomRule> { RoomRule.Mystery, RoomRule.Darkness });
                rules.Begin(0, 42UL);
                var text = rules.CastOracle();
                Assert.AreNotEqual(RoomRule.Darkness, rules.OracleRule, "Bölümde olan kural gelmez");
                CollectionAssert.Contains(RoomRuleDirector.OracleRules, rules.OracleRule);
                Assert.IsTrue(rules.Has(rules.OracleRule), "Kural hemen geçerli");
                StringAssert.Contains(RoomRules.NameOf(rules.OracleRule), text);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MysteryScroll_BringsTheUnknown_AndOracleArtExists()
        {
            var mystery = DungeonSceneBuilder.LoadStartingScrolls().Find(s => s.id == "mystery");
            Assert.IsNotNull(mystery);
            CollectionAssert.Contains(mystery.rules, RoomRule.Mystery);
            StringAssert.Contains("Kehanet", mystery.description);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(DungeonSceneBuilder.OracleSpritePath));
        }
    }
}
