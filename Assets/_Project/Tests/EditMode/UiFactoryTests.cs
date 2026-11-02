using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.Tests
{
    public class UiFactoryTests
    {
        private GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("Root", typeof(RectTransform));

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void Panel_ReportsPreferredHeightWithPaddingAndSpacing()
        {
            var panel = UiFactory.CreatePanel(root.transform, Color.black, 10f, new RectOffset(0, 0, 5, 5));
            UiFactory.CreateText(panel.transform, "A", "a", UiFactory.DefaultFont(), 12, 100f, 20f);
            UiFactory.CreateRow(panel.transform, "B", 100f, 30f);

            Assert.AreEqual(5 + 5 + 20 + 30 + 10, UiFactory.PreferredHeight(panel), 0.001f);
        }

        [Test]
        public void Button_HasLabelThatNeverDisappears()
        {
            var button = UiFactory.CreateButton(root.transform, "B", UiFactory.DefaultFont(), 12, 100f, 30f);
            UiFactory.SetLabel(button, "Merhaba");

            var label = button.GetComponentInChildren<Text>();
            Assert.AreEqual("Merhaba", label.text);
            Assert.AreEqual(VerticalWrapMode.Overflow, label.verticalOverflow);
        }

        [Test]
        public void UpgradeCard_ShowsNameDescriptionAndStacks()
        {
            var upgrade = UpgradeDefinition.Create("strength", "Güç", StatModifier.Multiply(PlayerStat.AttackDamage, 1.2f));
            upgrade.maxStacks = 5;

            Assert.AreEqual("Güç\n\nKılıç hasarı +%20\n\nSahip: 1/5", UpgradeChoiceScreen.CardText(upgrade, 1), "Sayı değerden gelir");
            Object.DestroyImmediate(upgrade);
        }

        [Test]
        public void UpgradeCard_KindAndLevelLines()
        {
            var strength = UpgradeDefinition.Create("strength", "Güç");
            strength.maxStacks = 10;
            Assert.AreEqual("Genel", UpgradeChoiceScreen.KindText(strength));
            Assert.AreEqual("Sahip: 2/10", UpgradeChoiceScreen.LevelText(strength, 2));
            strength.maxStacks = 99;
            Assert.AreEqual(string.Empty, UpgradeChoiceScreen.LevelText(strength, 2), "çok birikende sayı yazılmaz");

            var tiered = UpgradeDefinition.Create("heavy_blow", "Ağır Darbe");
            tiered.category = UpgradeCategory.Class;
            tiered.subclass = "Fighter";
            tiered.classId = "warrior";
            tiered.tiers.Add(new UpgradeTier());
            tiered.tiers.Add(new UpgradeTier());
            tiered.tiers.Add(new UpgradeTier());
            Assert.AreEqual("Savaşçı", UpgradeChoiceScreen.KindText(tiered), "alt dal yazı değil, armayla gösterilir");
            StringAssert.StartsWith("<color=#ffd673>Dövüşçü</color>\n", UpgradeChoiceScreen.TipText("Fighter"), "armanın üstünde adı ve açıklaması");
            StringAssert.Contains("Saldırı ve hasar odaklı yol.", UpgradeChoiceScreen.TipText("Fighter"));
            Assert.AreEqual("Kademe 2/3", UpgradeChoiceScreen.LevelText(tiered, 1), "alınacak kademe");
            Assert.AreEqual("Kademe 3/3", UpgradeChoiceScreen.LevelText(tiered, 3));
            Object.DestroyImmediate(strength);
            Object.DestroyImmediate(tiered);
        }
    }
}
