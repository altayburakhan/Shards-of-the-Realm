using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Tier'lı savaşçı yükseltmeleri: yeni tier öncekinin yerini alır.</summary>
    public class UpgradeTierTests
    {
        private GameObject player;
        private PlayerUpgrades upgrades;
        private PlayerCombat combat;

        private static UpgradeDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(WarriorUpgradesBuilder.PathOf(id));

        [SetUp]
        public void SetUp()
        {
            WarriorUpgradesBuilder.Apply();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            player = Object.Instantiate(prefab);
            upgrades = player.GetComponent<PlayerUpgrades>();
            combat = player.GetComponent<PlayerCombat>();
            // EditMode'da Awake çalışmaz: yükseltme bileşeni değerleri kurmak için elle uyandırılır.
            typeof(PlayerUpgrades).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(upgrades, null);
            typeof(PlayerCombat).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(combat, null);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(player);

        [Test]
        public void WarriorUpgrades_AreTiered_WithSubclasses()
        {
            foreach (var (id, subclass) in new[] { ("heavy_blow", "Fighter"), ("wide_range", "Fighter"),
                         ("sturdy_shield", "Sentinel"), ("face_to_face", "Sentinel") })
            {
                var upgrade = Load(id);
                Assert.IsNotNull(upgrade, id);
                Assert.IsTrue(upgrade.IsTiered, id);
                Assert.AreEqual(3, upgrade.MaxLevel, $"{id}: 3 tier");
                Assert.AreEqual(subclass, upgrade.subclass, id);
                Assert.AreEqual(PlayerUpgrades.WarriorClassId, upgrade.classId, id);
            }
            Assert.AreEqual("Sentinel", Load("counter_attack").subclass);
            Assert.IsNull(Load("kill_shield"), "Kill Shield artık Yüzyüze");
        }

        [Test]
        public void NextTier_ReplacesPrevious()
        {
            var heavy = Load("heavy_blow");
            Assert.IsTrue(upgrades.Apply(heavy));
            Assert.AreEqual(13f, combat.AttackDamage, 0.001f, "Tier 1: 10 × 1.3");
            Assert.AreEqual(7f, combat.Knockback, 0.001f, "İtme 5 + 2");

            Assert.IsTrue(upgrades.Apply(heavy));
            Assert.AreEqual(16f, combat.AttackDamage, 0.001f, "Tier 2: 10 × 1.6 (Tier 1'in ×1.3'ü gider)");
            Assert.AreEqual(8f, combat.Knockback, 0.001f, "İtme 5 + 3 (Tier 1'in +2'si gider)");
            Assert.AreEqual(0.5f / 0.8f, combat.AttackCooldownSeconds, 0.001f, "Saldırı hızı -%20");

            Assert.IsTrue(upgrades.Apply(heavy));
            Assert.AreEqual(20f, combat.AttackDamage, 0.001f, "Tier 3: ×2");
            Assert.AreEqual(0.5f, combat.AttackCooldownSeconds, 0.001f, "Tier 3'te saldırı hızı cezası yok");
            Assert.IsFalse(upgrades.CanTake(heavy), "3 tier bitti");
        }

        [Test]
        public void Tiers_KeepGeneralUpgrades()
        {
            upgrades.Apply(AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"{DungeonSceneBuilder.UpgradeFolder}/strength.asset"));
            upgrades.Apply(Load("heavy_blow"));
            upgrades.Apply(Load("heavy_blow"));
            Assert.AreEqual(10f * 1.2f * 1.6f, combat.AttackDamage, 0.001f, "Güç kalır, yalnızca Ağır Darbe tier'ı değişir");
        }

        [Test]
        public void WideRange_AndSturdyShield_ChangeReachAndBlock()
        {
            upgrades.Apply(Load("wide_range"));
            upgrades.Apply(Load("wide_range"));
            Assert.AreEqual(150f, combat.SwingArc, 0.001f, "120 + 30");
            Assert.AreEqual(3.1f, combat.AttackRange, 0.001f, "1.1 + 2");

            upgrades.Apply(Load("sturdy_shield"));
            Assert.AreEqual(0.9f, combat.BlockReduction, 0.001f);
            Assert.AreEqual(0.5f, combat.BlockMoveMultiplier, 0.001f, "Tier 1'de blokta hâlâ yavaş");
            upgrades.Apply(Load("sturdy_shield"));
            Assert.AreEqual(1f, combat.BlockReduction, 0.001f, "Tier 2: hasarın tamamı");
            Assert.AreEqual(1f, combat.BlockMoveMultiplier, 0.001f, "Tier 2: blokta yavaşlama yok");
        }

        [Test]
        public void FaceToFace_TierSetsDurationAndReduction()
        {
            upgrades.Apply(Load("face_to_face"));
            var shield = player.GetComponent<KillShield>();
            Assert.IsNotNull(shield);
            Assert.AreEqual(1f, shield.Seconds, 0.001f);
            Assert.AreEqual(0.3f, shield.Reduction, 0.001f);
            upgrades.Apply(Load("face_to_face"));
            upgrades.Apply(Load("face_to_face"));
            Assert.AreEqual(2f, shield.Seconds, 0.001f);
            Assert.AreEqual(0.9f, shield.Reduction, 0.001f, "Tier 3");
        }

        [Test]
        public void Card_ShowsNextTierAndSubclass()
        {
            var text = UpgradeChoiceScreen.CardText(Load("heavy_blow"), 1);
            StringAssert.Contains("Ağır Darbe [Fighter]", text);
            StringAssert.Contains("Tier 2/3", text);
            StringAssert.Contains("+%60", text, "Alınacak tier'ın açıklaması");
        }
    }
}
