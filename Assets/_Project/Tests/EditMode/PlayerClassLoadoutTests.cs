using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Tek oyuncu prefabı seçili sınıfa göre kurulur: büyücüde kılıç/kalkan kapalı, can ve hız büyücünün.</summary>
    public class PlayerClassLoadoutTests
    {
        private GameObject player;

        [TearDown]
        public void Cleanup()
        {
            PlayerClasses.Selected = PlayerClasses.Warrior;
            if (player != null)
                Object.DestroyImmediate(player);
        }

        private PlayerClassLoadout Spawn() =>
            (player = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"))).GetComponent<PlayerClassLoadout>();

        [Test]
        public void Mage_HasNoMeleeOrBlock_AndOwnBaseValues()
        {
            var loadout = Spawn();
            Assert.IsNotNull(loadout, "Oyuncu prefabında PlayerClassLoadout olmalı");
            loadout.Apply(PlayerClasses.Mage);

            var combat = player.GetComponent<PlayerCombat>();
            Assert.IsFalse(combat.MeleeEnabled);
            combat.SetBlocking(true);
            Assert.IsFalse(combat.IsBlocking, "Büyücü kalkan kaldıramaz");
            Assert.IsFalse(player.GetComponent<ShieldBash>().enabled);
            Assert.IsFalse(player.GetComponent<PlayerGrit>().enabled);
            Assert.AreEqual(loadout.MageMaxHealth, player.GetComponent<Health>().Max);
            Assert.AreEqual(PlayerUpgrades.MageClassId, player.GetComponent<PlayerUpgrades>().ClassId);
            Assert.AreEqual(4, combat.BaseAttackDamage, "Temel büyü oku 4 hasar");
            Assert.IsTrue(player.GetComponent<MageCasting>().enabled);
            var dodge = player.GetComponent<PlayerDodge>();
            Assert.IsTrue(dodge.Blinks, "Büyücü takla yerine ışınlanır");
            Assert.AreEqual(2.5f, dodge.CooldownSeconds, 0.001f);
        }

        [Test]
        public void Warrior_KeepsSwordAndShield()
        {
            var loadout = Spawn();
            loadout.Apply(PlayerClasses.Warrior);
            Assert.IsTrue(player.GetComponent<PlayerCombat>().MeleeEnabled);
            Assert.IsFalse(player.GetComponent<MageCasting>().enabled, "Savaşçı büyü atmaz");
            Assert.IsFalse(player.GetComponent<PlayerDodge>().Blinks, "Savaşçı takla atar");
            Assert.AreEqual(PlayerUpgrades.WarriorClassId, player.GetComponent<PlayerUpgrades>().ClassId);
        }
    }
}
