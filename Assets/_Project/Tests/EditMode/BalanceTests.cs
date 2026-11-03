using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Dengeleme_Degerleri.txt'deki değerler oyuna işlendi mi?</summary>
    public class BalanceTests
    {
        private static UpgradeDefinition Upgrade(string id) =>
            AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"{DungeonSceneBuilder.UpgradeFolder}/{id}.asset");

        [Test]
        public void Warrior_StartingValues()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var combat = new SerializedObject(prefab.GetComponent<PlayerCombat>());
            Assert.AreEqual(10, combat.FindProperty("attackDamage").intValue, "Kılıç hasarı");
            // Unity'den ayarlandı (2026-11-01): bekleme 0.7, itme 4, savurmada her sonraki düşman %30 az.
            Assert.AreEqual(0.7f, combat.FindProperty("attackCooldown").floatValue, 0.0001f, "Saldırı bekleme süresi");
            Assert.AreEqual(4f, combat.FindProperty("attackKnockback").floatValue, 0.0001f, "İtme kuvveti");
            Assert.AreEqual(0.3f, combat.FindProperty("cleaveFalloff").floatValue, 0.0001f, "Her sonraki düşman %30 az");
            Assert.AreEqual(0.75f, combat.FindProperty("blockReduction").floatValue, 0.0001f);
            Assert.AreEqual(150f, combat.FindProperty("blockArc").floatValue, 0.0001f);
            Assert.AreEqual(4f, prefab.GetComponent<PlayerMovement>().MoveSpeed, 0.0001f, "Hareket hızı");
        }

        [Test]
        public void Cleave_FirstHitFull_EachNextTenPercentLess()
        {
            Assert.AreEqual(10, PlayerCombat.CleaveDamage(10, 0, 0.1f), "İlk vurulan tam hasar");
            Assert.AreEqual(9, PlayerCombat.CleaveDamage(10, 1, 0.1f));
            Assert.AreEqual(81, PlayerCombat.CleaveDamage(100, 2, 0.1f), "Azalma üst üste: %90'ın %90'ı");
            Assert.AreEqual(100, PlayerCombat.CleaveDamage(100, 5, 0f), "Azalma yoksa herkes aynı hasarı alır");
            Assert.AreEqual(1, PlayerCombat.CleaveDamage(1, 9, 0.1f), "En az 1 hasar");
        }

        [Test]
        public void RepeatedUpgrades_ComeUpLessOften()
        {
            Assert.AreEqual(1f, UpgradeRoller.Weight(0));
            Assert.AreEqual(0.75f, UpgradeRoller.Weight(1), 0.0001f);
            Assert.AreEqual(0.5625f, UpgradeRoller.Weight(2), 0.0001f);

            // Sınıfa özel ×0.6; sıradaki teklif son tier (Tier 3) ise ayrıca ×0.5.
            var general = UpgradeDefinition.Create("general", "Genel");
            var classUpgrade = UpgradeDefinition.Create("class", "Sınıf");
            classUpgrade.category = UpgradeCategory.Class;
            classUpgrade.tiers = new List<UpgradeTier> { new UpgradeTier(), new UpgradeTier(), new UpgradeTier() };
            try
            {
                Assert.AreEqual(1f, UpgradeRoller.Weight(general, 0));
                Assert.AreEqual(0.6f, UpgradeRoller.Weight(classUpgrade, 0), 0.0001f, "Tier 1");
                Assert.AreEqual(0.75f * 0.6f, UpgradeRoller.Weight(classUpgrade, 1), 0.0001f, "Tier 2");
                Assert.AreEqual(0.5625f * 0.6f * 0.5f, UpgradeRoller.Weight(classUpgrade, 2), 0.0001f, "Tier 3 çok daha zor");
            }
            finally
            {
                Object.DestroyImmediate(general);
                Object.DestroyImmediate(classUpgrade);
            }

            var taken = UpgradeDefinition.Create("taken", "Alındı");
            var fresh = UpgradeDefinition.Create("fresh", "Yeni");
            try
            {
                var pool = new[] { taken, fresh };
                int takenFirst = 0, freshFirst = 0;
                for (ulong seed = 0; seed < 2000; seed++)
                {
                    var first = UpgradeRoller.Roll(pool, null, u => u == taken ? 6 : 0, 1, seed)[0];
                    if (first == taken) takenFirst++; else freshFirst++;
                }
                // 6 kez alınmışın ağırlığı 0.75^6 ≈ 0.18: yaklaşık her 6.6 teklifte bir.
                Assert.Greater(freshFirst, takenFirst * 3, "Çok alınan yükseltme daha seyrek çıkar");
                Assert.Greater(takenFirst, 0, "Ama hâlâ çıkabilir");
                Assert.AreEqual(2, UpgradeRoller.Roll(pool, null, u => 3, 3, 1UL).Count, "Ağırlıklar seçimi tekrarlatmaz");
            }
            finally
            {
                Object.DestroyImmediate(taken);
                Object.DestroyImmediate(fresh);
            }
        }

        [Test]
        public void GeneralUpgrades_StackLimits()
        {
            foreach (var id in new[] { "strength", "quick_blade", "agility", "keen_eye", "vitality", "physical_resistance" })
                Assert.AreEqual(5, Upgrade(id).maxStacks, id);
            Assert.AreEqual(99, Upgrade("healing").maxStacks);
        }

        [Test]
        public void WarScroll_MoreEnemiesAndTraps_NoChestPenalty()
        {
            var war = AssetDatabase.LoadAssetAtPath<ScrollDefinition>($"{DungeonSceneBuilder.ScrollFolder}/war.asset");
            var byParameter = new Dictionary<GenerationParameter, GenerationModifier>();
            foreach (var m in war.modifiers)
                byParameter[m.parameter] = m;
            Assert.AreEqual(1.5f, byParameter[GenerationParameter.EnemyDensity].value, 0.0001f);
            Assert.AreEqual(1.3f, byParameter[GenerationParameter.TrapChance].value, 0.0001f);
            Assert.IsFalse(byParameter.ContainsKey(GenerationParameter.ChestChance), "Sandık cezası kalktı");
        }
    }
}
