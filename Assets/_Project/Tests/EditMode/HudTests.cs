using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class HudTests
    {
        [Test]
        public void Cooldown_FillAndText()
        {
            Assert.AreEqual(1f, SkillBar.CooldownFill(4f, 4f));
            Assert.AreEqual(0.5f, SkillBar.CooldownFill(2f, 4f));
            Assert.AreEqual(0f, SkillBar.CooldownFill(0f, 4f));
            Assert.AreEqual("2.4", SkillBar.FormatCooldown(2.43f), "Türkçe sistemde de nokta");
            Assert.AreEqual("12", SkillBar.FormatCooldown(11.2f));
            Assert.AreEqual("", SkillBar.FormatCooldown(0.01f));
        }

        [Test]
        public void Upgrades_GroupedWithInitials()
        {
            var power = UpgradeDefinition.Create("power", "güç");
            var swift = UpgradeDefinition.Create("swift", "Çeviklik");
            try
            {
                var groups = UpgradeIcons.Group(new List<UpgradeDefinition> { power, swift, power });
                Assert.AreEqual(2, groups.Count);
                Assert.AreSame(power, groups[0].upgrade);
                Assert.AreEqual(2, groups[0].count);
                Assert.AreEqual("G", UpgradeIcons.Initial(power.displayName));
                Assert.AreEqual("İ", UpgradeIcons.Initial("isabet"), "Türkçe büyük İ");
            }
            finally
            {
                Object.DestroyImmediate(power);
                Object.DestroyImmediate(swift);
            }
        }

        [Test]
        public void ScrollColors_AreDistinct()
        {
            var ids = new[] { "war", "treasure", "exploration", "mystery" };
            var colors = new HashSet<Color>();
            foreach (var id in ids)
                colors.Add(ScrollPalette.For(id));
            Assert.AreEqual(4, colors.Count);
            Assert.AreEqual("×3", ScrollCounter.FormatCount(3));
        }

        [Test]
        public void SkillBar_HasSwordShieldDodgeSpecial_AndStunWobbleIsBounded()
        {
            Assert.AreEqual(6, SkillBar.SlotCount);
            Assert.AreEqual("Q", SkillBar.Keys[SkillBar.Potion]);
            Assert.AreEqual("Sol Tık", SkillBar.Keys[SkillBar.Sword]);
            Assert.AreEqual("Sağ Tık", SkillBar.Keys[SkillBar.Shield]);
            Assert.AreEqual("Boşluk", SkillBar.Keys[SkillBar.Dodge]);
            Assert.AreEqual("Z", SkillBar.Keys[SkillBar.Special]);
            Assert.AreEqual("R", SkillBar.Keys[SkillBar.ShieldSpecial]);
            var special = ShardsOfTheRealm.Gameplay.Player.PlayerInputReader.CreateSpecialAction();
            try
            {
                Assert.IsTrue(special.bindings.Count > 0 && special.bindings[0].path == "<Keyboard>/z", "Varsayılan özel tuş Z");
            }
            finally
            {
                special.Dispose();
            }
            for (var t = 0f; t < 1f; t += 0.05f)
                Assert.LessOrEqual(Mathf.Abs(ShardsOfTheRealm.Gameplay.Enemies.EnemyController.StunWobble(t)), 12f);
        }
    }
}
