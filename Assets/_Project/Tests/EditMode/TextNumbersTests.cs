using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// Metinlerdeki sayılar standardı (Loc.cs, dil dosyalarının başı): oyundaki bir değerden gelen sayı metne elle
    /// yazılmaz, {0} {1}... olur; kod yalnızca sayıyı verir, yüzde ve işaret metindedir.
    /// </summary>
    public class TextNumbersTests
    {
        private static readonly Regex Placeholder = new Regex(@"\{(\d+)\}");
        private static readonly Regex Digit = new Regex(@"\d");

        private static Dictionary<string, string> Language(string code) =>
            Loc.Parse(File.ReadAllText(Loc.FilePath(code)));

        private static IEnumerable<string> Languages()
        {
            yield return "tr";
            yield return "en";
        }

        /// <summary>Yer tutucular atıldıktan sonra metinde rakam kalmamalı; en büyük yer tutucu verilen değer sayısından küçük.</summary>
        private static void AssertFilled(string key, string text, int argCount)
        {
            Assert.IsFalse(Digit.IsMatch(Placeholder.Replace(text, "")), $"{key}: sayı elle yazılmış → {{0}} kullan: \"{text}\"");
            foreach (Match match in Placeholder.Matches(text))
                Assert.Less(int.Parse(match.Groups[1].Value), argCount, $"{key}: {match.Value} için değer yok ({argCount} değer): \"{text}\"");
        }

        [Test]
        public void UpgradeTexts_TakeEveryNumberFromTheirValues()
        {
            foreach (var code in Languages())
            {
                var texts = Language(code);
                foreach (var guid in AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { DungeonSceneBuilder.UpgradeFolder }))
                {
                    var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                    for (var level = 1; level <= (upgrade.IsTiered ? upgrade.tiers.Count : 1); level++)
                    {
                        var key = upgrade.IsTiered ? $"upgrade.{upgrade.id}.tier{level}" : $"upgrade.{upgrade.id}.description";
                        Assert.IsTrue(texts.TryGetValue(key, out var text), $"{code}: {key} yok");
                        AssertFilled($"{code} {key}", text, upgrade.DescriptionArgs(level).Length);
                    }
                }
            }
        }

        [Test]
        public void CurseRelicRuleScrollAndSynergyTexts_TakeEveryNumberFromTheirValues()
        {
            foreach (var code in Languages())
            {
                var texts = Language(code);
                foreach (var pair in texts)
                {
                    if (pair.Key.StartsWith("curse.description."))
                        AssertFilled($"{code} {pair.Key}", pair.Value, 1);
                    else if (pair.Key.StartsWith("relic.effect."))
                        AssertFilled($"{code} {pair.Key}", pair.Value, 1);
                    else if (pair.Key.StartsWith("rule.description.") ||
                             (pair.Key.StartsWith("scroll.") && pair.Key.EndsWith(".description")) ||
                             (pair.Key.StartsWith("synergy.") && pair.Key.EndsWith(".description")))
                        AssertFilled($"{code} {pair.Key}", pair.Value, Generation.RuleValues.ArgsFor(pair.Key).Length);
                }
            }
        }

        /// <summary>
        /// Sayı yazılabilen metinler: oyun değeri olmayanlar. Buraya eklemeden önce düşün: sayı bir değerden geliyorsa
        /// {0} ile koddan doldur.
        /// </summary>
        private static bool MayHaveTypedNumbers(string key) =>
            key == "meta.third_hit.name"      // gelişimin adı ("3. Darbe"), değer değil
            || key.StartsWith("sandbox.");    // geliştirici paneli: tuş adı (F1) ve hile düğmeleri

        [Test]
        public void AllTexts_HaveNoTypedNumbers()
        {
            foreach (var code in Languages())
            {
                foreach (var pair in Language(code))
                {
                    if (MayHaveTypedNumbers(pair.Key))
                        continue;
                    // Yazı boyu ve renk kodu (<color=#ffd966>) oyun değeri değil.
                    var text = Regex.Replace(Placeholder.Replace(pair.Value, ""), @"<size=\d+>|<color=#[0-9a-fA-F]{6,8}>", "");
                    Assert.IsFalse(Digit.IsMatch(text), $"{code} {pair.Key}: sayı elle yazılmış → {{0}} kullan: \"{pair.Value}\"");
                }
            }
        }

        [Test]
        public void CurseAndRuleTexts_ShowTheirValues()
        {
            StringAssert.Contains(Loc.Percent(Gameplay.Upgrades.PlayerCurse.FrailtyMultiplier - 1f),
                Gameplay.Upgrades.PlayerCurse.DescriptionOf(CurseId.Frailty));
            StringAssert.Contains(Loc.Number(Generation.RuleValues.CursedArenaGold),
                Generation.RuleValues.Text("synergy.dangerous_mystery.description"));
            StringAssert.DoesNotContain("{", Generation.RoomRules.DescriptionOf(Generation.RoomRule.BloodMoon));
        }

        [Test]
        public void Number_AndPercent_GiveBareNumbers()
        {
            Assert.AreEqual("30", Loc.Number(30.000002f));
            Assert.AreEqual("0.5", Loc.Number(0.5f));
            Assert.AreEqual("15", Loc.Percent(0.15f));
            Assert.AreEqual("12.5", Loc.Percent(0.125f));
            Assert.AreEqual("30", Loc.Number(StatModifier.Multiply(PlayerStat.AttackDamage, 1.3f).ShownValue), "×1.3 → 30");
            Assert.AreEqual("60", Loc.Number(StatModifier.Multiply(PlayerStat.AttackSpeed, 0.4f).ShownValue), "×0.4 → 60 (işaret metinde)");
            Assert.AreEqual("10", Loc.Number(StatModifier.Add(PlayerStat.CritChance, 0.1f).ShownValue), "oran → yüzde");
            Assert.AreEqual("2", Loc.Number(StatModifier.Add(PlayerStat.Knockback, 2f).ShownValue), "birim olduğu gibi");
        }

        [Test]
        public void UpgradeDescription_FollowsTheValue()
        {
            var upgrade = UpgradeDefinition.Create("test_upgrade", "Test", StatModifier.Multiply(PlayerStat.AttackDamage, 1.45f));
            upgrade.description = "Kılıç hasarı +%{0}";
            try
            {
                Assert.AreEqual("Kılıç hasarı +%45", upgrade.DescriptionAt(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(upgrade);
            }
        }
    }
}
