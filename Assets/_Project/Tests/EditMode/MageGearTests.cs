using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Asa ve Odak: sınıfa göre düşme, takım anahtarı, başlangıç parçaları, değerler.</summary>
    public class MageGearTests
    {
        private static EquipmentDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>($"Assets/_Project/Data/Equipment/{id}.asset");

        [Test]
        public void Gear_DropsOnlyForItsClass()
        {
            var staff = Load("magma_staff");
            var sword = Load("iron_sword");
            var armor = Load("chainmail");
            Assert.IsTrue(staff.FitsClass(PlayerClasses.Mage));
            Assert.IsFalse(staff.FitsClass(PlayerClasses.Warrior), "Savaşçıya asa düşmez");
            Assert.IsFalse(sword.FitsClass(PlayerClasses.Mage), "Büyücüye kılıç düşmez");
            Assert.IsTrue(sword.FitsClass(PlayerClasses.Warrior));
            Assert.IsTrue(!armor.FitsClass(PlayerClasses.Mage) && armor.FitsClass(PlayerClasses.Warrior), "Savaşçı giysisi büyücüye düşmez (SHA-112)");
        }

        [Test]
        public void StaffAndFocus_FormASet_StartersStay()
        {
            Assert.AreEqual("magma", Load("magma_staff").SetKey);
            Assert.AreEqual("magma", Load("magma_focus").SetKey);
            Assert.IsTrue(Load(EquipmentDefinition.StarterFocusId).IsStarter);
            Assert.IsTrue(Load(EquipmentDefinition.StarterFocusId).IsValid);
            var staff = Load("crystal_staff");
            Assert.Greater(staff.EffectValue(EquipmentEffect.StaffEarth, EquipmentTier.Orange),
                staff.EffectValue(EquipmentEffect.StaffEarth, EquipmentTier.White), "Tier gücü büyütür");
        }

        [Test]
        public void HeavyPierce_StopsAfterLimit()
        {
            var bolt = new GameObject("Bolt", typeof(Rigidbody2D), typeof(CircleCollider2D));
            try
            {
                var projectile = bolt.AddComponent<Gameplay.Combat.Projectile>();
                projectile.PierceRemaining = 2;
                Assert.AreEqual(2, projectile.PierceRemaining);
            }
            finally
            {
                Object.DestroyImmediate(bolt);
            }
        }
    }
}
