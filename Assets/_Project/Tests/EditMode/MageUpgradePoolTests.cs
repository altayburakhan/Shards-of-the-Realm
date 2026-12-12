using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// Teklif havuzu sınıfa göre: büyücüye hiçbir savaşçı yükseltmesi çıkmaz; Güç ve Seri Kılıç'ın yerine Büyü Gücü ve
    /// Hızlı Söz aynı değerlerle çıkar; diğer genel yükseltmeler iki sınıfa da çıkar.
    /// </summary>
    public class MageUpgradePoolTests
    {
        private static UpgradeDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"Assets/_Project/Data/Upgrades/{id}.asset");

        [Test]
        public void MageNeverGetsWarriorUpgrades()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { "Assets/_Project/Data/Upgrades" }))
            {
                var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (upgrade.classId == PlayerClasses.Warrior)
                    Assert.IsFalse(upgrade.IsAvailableFor(PlayerClasses.Mage), upgrade.id);
            }
            Assert.IsFalse(Load("strength").IsAvailableFor(PlayerClasses.Mage));
            Assert.IsFalse(Load("quick_blade").IsAvailableFor(PlayerClasses.Mage));
        }

        [Test]
        public void MageCounterparts_MatchWarriorValues()
        {
            foreach (var (warriorId, mageId) in new[] { ("strength", "spell_power"), ("quick_blade", "quick_word") })
            {
                var warrior = Load(warriorId);
                var mage = Load(mageId);
                Assert.IsNotNull(mage, mageId);
                Assert.IsTrue(mage.IsAvailableFor(PlayerClasses.Mage));
                Assert.IsFalse(mage.IsAvailableFor(PlayerClasses.Warrior));
                Assert.AreEqual(warrior.maxStacks, mage.maxStacks);
            }
            // SHA-217: alt sınıfa özel değerler.
            Assert.AreEqual(PlayerStat.ElementPower, Load("spell_power").modifiers[0].stat);
            Assert.AreEqual("Elementalist", Load("spell_power").subclass);
            var quickWord = Load("quick_word");
            Assert.AreEqual(Load("quick_blade").modifiers[0].stat, quickWord.modifiers[0].stat);
            Assert.AreEqual(PlayerStat.RunePower, quickWord.modifiers[1].stat);
            Assert.AreEqual("Runesmith", quickWord.subclass);
        }

        [Test]
        public void SharedGeneralUpgrades_ForBothClasses()
        {
            foreach (var id in new[] { "agility", "vitality", "keen_eye", "healing", "physical_resistance" })
            {
                Assert.IsTrue(Load(id).IsAvailableFor(PlayerClasses.Mage), id);
                Assert.IsTrue(Load(id).IsAvailableFor(PlayerClasses.Warrior), id);
            }
        }
    }
}
