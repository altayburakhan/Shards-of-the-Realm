using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Ekipman_Listesi.txt: ilk takımların tier değerleri ve takım bonusları.</summary>
    public class EquipmentSetTests
    {
        private readonly List<Object> created = new List<Object>();

        private static EquipmentDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));

        [TearDown]
        public void Cleanup()
        {
            foreach (var obj in created)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            created.Clear();
        }

        private GameObject Player()
        {
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            created.Add(player);
            player.transform.position = new Vector3(500f, 500f, 0f);
            return player;
        }

        private static float Total(EquipmentDefinition item, EquipmentTier tier, PlayerStat stat)
        {
            var total = 0f;
            foreach (var modifier in item.ModifiersFor(tier))
                if (modifier.stat == stat)
                    total += modifier.value;
            return total;
        }

        [Test]
        public void IronSword_TierDamageAddsToBase()
        {
            var iron = Load("iron_sword");
            Assert.AreEqual(3f, Total(iron, EquipmentTier.White, PlayerStat.AttackDamage));
            Assert.AreEqual(8f, Total(iron, EquipmentTier.Green, PlayerStat.AttackDamage));
            Assert.AreEqual(15f, Total(iron, EquipmentTier.Blue, PlayerStat.AttackDamage));
            Assert.AreEqual(25f, Total(iron, EquipmentTier.Purple, PlayerStat.AttackDamage));
            Assert.AreEqual(43f, Total(iron, EquipmentTier.Orange, PlayerStat.AttackDamage));
        }

        [Test]
        public void IronShield_TiersRaiseBashAndMaxHealth()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var bash = player.GetComponent<ShieldBash>();
            equipment.Equip(Load("iron_shield"), EquipmentTier.White);
            var baseDamage = bash.Damage;
            var baseStun = bash.StunSeconds;

            equipment.Equip(Load("iron_shield"), EquipmentTier.Purple);
            Assert.AreEqual(baseDamage + 40, bash.Damage);
            Assert.AreEqual(baseStun + 2f, bash.StunSeconds, 0.001f);
            Assert.AreEqual(50f, Total(Load("iron_shield"), EquipmentTier.Purple, PlayerStat.MaxHealth));
            Assert.AreEqual(100f, Total(Load("iron_shield"), EquipmentTier.Orange, PlayerStat.MaxHealth));
        }

        [Test]
        public void IronSet_FlatReduction_OnlyWithBothPieces_TakesHigherTier()
        {
            var player = Player();
            var equipment = player.GetComponent<PlayerEquipment>();
            var effects = player.GetComponent<EquipmentEffects>();
            Assert.IsNotNull(effects);
            var hit = new DamageInfo(20, Vector2.right);

            equipment.Equip(Load("iron_sword"), EquipmentTier.Orange);
            equipment.Equip(Load("wooden_shield"));
            Assert.AreEqual(20, effects.Filter(hit).Amount, "Kalkan başka takımdansa bonus yok");

            equipment.Equip(Load("iron_shield"), EquipmentTier.White);
            Assert.IsTrue(equipment.HasFullSet);
            Assert.AreEqual(10, effects.Filter(hit).Amount, "Turuncu kılıç: -10");

            equipment.Equip(Load("iron_sword"), EquipmentTier.Purple);
            Assert.AreEqual(14, effects.Filter(hit).Amount, "Mor kılıç, beyaz kalkan: -6");

            equipment.Equip(Load("iron_shield"), EquipmentTier.Orange);
            Assert.AreEqual(10, effects.Filter(hit).Amount, "İki parçadan büyüğü (birikmez)");
        }

        [Test]
        public void FlatReduction_LeavesAtLeastOne()
        {
            Assert.AreEqual(1, EquipmentEffects.ReduceFlat(5, 10f));
            Assert.AreEqual(0, EquipmentEffects.ReduceFlat(0, 10f));
            Assert.AreEqual(7, EquipmentEffects.ReduceFlat(7, 0f));
        }

        [Test]
        public void Tooltip_ListsTierEffectsAndSetBonus()
        {
            var text = EquipmentPanel.Describe(Load("iron_shield"), EquipmentTier.Orange);
            StringAssert.Contains("Azami can +100", text);
            StringAssert.Contains("Kalkan vuruşu +60 hasar", text);
            StringAssert.Contains("Takım bonusu: alınan hasar -10", text);
        }
    }
}
