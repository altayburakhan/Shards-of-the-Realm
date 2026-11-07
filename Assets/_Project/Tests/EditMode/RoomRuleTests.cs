using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.Tests
{
    public class RoomRuleTests
    {
        [Test]
        public void Collect_MergesRulesOfChosenScrolls_WithoutDuplicates()
        {
            var dark = ScrollDefinition.Create("darkness", "Karanlık");
            dark.rules.Add(RoomRule.Darkness);
            var moon = ScrollDefinition.Create("blood_moon", "Kan Ayı");
            moon.rules.Add(RoomRule.BloodMoon);
            var plain = ScrollDefinition.Create("war", "Savaş");
            try
            {
                var rules = RoomRules.Collect(new[] { dark, plain, moon, dark });
                CollectionAssert.AreEqual(new[] { RoomRule.Darkness, RoomRule.BloodMoon }, rules);
                Assert.AreEqual("Karanlık · Kan Ayı", RoomRules.Names(rules));
                Assert.IsEmpty(RoomRules.Collect(new[] { plain }));
                StringAssert.Contains("Kan Ayı", ScrollCombineScreen.DescribeEffects(new GenerationSettings(), new[] { moon }, null));
            }
            finally
            {
                Object.DestroyImmediate(dark);
                Object.DestroyImmediate(moon);
                Object.DestroyImmediate(plain);
            }
        }

        [Test]
        public void Prepare_SetsEnemyRules_Begin_DimsAndTintsLight_ClearRestores()
        {
            var go = new GameObject("Rules");
            var lightGo = new GameObject("Ambient");
            try
            {
                var director = go.AddComponent<SpawnDirector>();
                var light = lightGo.AddComponent<Light2D>();
                light.intensity = 0.4f;
                var rules = go.AddComponent<RoomRuleDirector>();
                rules.Configure(director, light, null);

                rules.Prepare(new[] { RoomRule.Darkness, RoomRule.GiantHunt, RoomRule.BoneLegion, RoomRule.BloodMoon });
                Assert.AreEqual(RoomRuleDirector.DarknessGold, director.EnemyGoldMultiplier);
                Assert.AreEqual(1f, director.MinEliteChance);
                Assert.AreEqual(Gameplay.Enemies.EnemyTags.Undead, director.RequiredEnemyTags);
                Assert.AreEqual(RoomRuleDirector.BloodMoonDamage, director.EnemyDamageMultiplier);
                Assert.AreEqual(RoomRuleDirector.BloodMoonHealth, director.EnemyHealthMultiplier, "Kan Ayı: düşmanlar daha canlı (SHA-15)");
                Assert.GreaterOrEqual(Generation.RuleValues.BloodMoonDamage, 1.5f, "Sert: hasar en az %50 artar");
                Assert.Greater(Generation.RuleValues.WarDamage, 1f, "Savaş parşömeni de düşmanları sertleştirir");
                Assert.Greater(Generation.RuleValues.WarHealth, 1f);
                rules.Begin(0, 1);
                Assert.Less(light.intensity, 0.4f * 0.5f, "Karanlık");
                Assert.AreEqual(RoomRuleDirector.BloodMoonColor, light.color);

                rules.ClearRules();
                Assert.AreEqual(0.4f, light.intensity, 1e-4f);
                Assert.AreEqual(1f, director.EnemyGoldMultiplier);
                Assert.AreEqual(0f, director.MinEliteChance);
                Assert.AreEqual(Gameplay.Enemies.EnemyTags.None, director.RequiredEnemyTags);
                rules.Prepare(new RoomRule[0]);
                Assert.AreEqual(1f, director.EnemyHealthMultiplier, "Kural yoksa can çarpanı sıfırlanır");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(lightGo);
            }
        }

        [Test]
        public void GoldRush_TimerRunsOut_NoReward_ClearInTime_Rewards()
        {
            var go = new GameObject("Rules");
            try
            {
                var rules = go.AddComponent<RoomRuleDirector>();
                var messages = new List<string>();
                rules.Announced += messages.Add;

                rules.Prepare(new[] { RoomRule.GoldRush });
                rules.Begin(4, 1);
                Assert.IsTrue(rules.IsTimerRunning);
                Assert.AreEqual(RoomRuleDirector.GoldRushSeconds(4), rules.TimeLeft);
                rules.Tick(rules.TimeLeft + 1f);
                Assert.IsFalse(rules.IsTimerRunning);
                StringAssert.Contains("Süre doldu", messages[0]);
                rules.OnEnemiesRemaining(0);
                Assert.AreEqual(1, messages.Count, "Süre dolunca ödül yok");

                rules.Prepare(new[] { RoomRule.GoldRush });
                rules.Begin(4, 2);
                rules.Tick(1f);
                rules.OnEnemiesRemaining(2);
                rules.OnEnemiesRemaining(0);
                StringAssert.Contains("altın", messages[1]);
                rules.OnEnemiesRemaining(0);
                Assert.AreEqual(2, messages.Count, "Ödül bir kez");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Banner_ShowsRulesThenFades_TimerTurnsRedAtTheEnd()
        {
            StringAssert.Contains("Karanlık", RoomRulesBanner.Format(new[] { RoomRule.Darkness }));
            Assert.AreEqual(string.Empty, RoomRulesBanner.Format(new RoomRule[0]));
            Assert.AreEqual("Altın Ateşi 0:42", RoomRulesBanner.FormatTimer(41.2f));
            StringAssert.Contains(RoomRulesBanner.UrgentColor, RoomRulesBanner.FormatTimer(9f));
        }

        [Test]
        public void RuleScrolls_AreBuilt_WithIconRuleAndInTheLootTable()
        {
            var all = DungeonSceneBuilder.LoadAllScrolls();
            Assert.AreEqual(DungeonSceneBuilder.StartingScrollIds.Length + DungeonSceneBuilder.RuleScrolls.Length, all.Count);
            foreach (var scroll in DungeonSceneBuilder.LoadRuleScrolls())
            {
                Assert.IsNotNull(scroll.icon, scroll.id + " simgesi");
                Assert.AreEqual(1, scroll.rules.Count, scroll.id);
                Assert.IsNotEmpty(scroll.description);
                Assert.AreNotEqual(Color.white, ScrollPalette.For(scroll.id), scroll.id + " rengi");
            }
        }

        [Test]
        public void MenuScrollCells_ShrinkToFitTheRow()
        {
            Assert.AreEqual(44f, GameMenu.ScrollCellFor(3, 300f));
            var cell = GameMenu.ScrollCellFor(9, 300f);
            Assert.LessOrEqual(cell * 9 + 8f * 8, 300f);
        }
    }
}
