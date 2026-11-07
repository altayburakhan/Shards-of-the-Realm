using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Zincir takımı: Halka Şıngırtısı, Karşı Vuruş, Sağlam Duruş.</summary>
    public class ChainWearTests : WearTestBase
    {
        [Test]
        public void PerfectBlock_GivesGrit_ReflectsAndStunsAttacker()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("chainmail"), EquipmentTier.Orange);
            var wear = Wear(player);
            var grit = player.GetComponent<PlayerGrit>();
            Assert.IsNotNull(grit, "Savaşçının Gerilimi var");
            var before = grit.Current;
            var enemy = Enemy(Origin + Vector2.right);
            Invoke(wear, "ChainOnBlock", enemy.gameObject, true);
            Assert.AreEqual(before + 3f, grit.Current, 0.01f, "Turuncu: +3 Gerilim");
            Assert.AreEqual(enemy.Max - 10, enemy.Current, "Kusursuz blok 10 hasar yansıtır");
            Invoke(wear, "ChainOnBlock", enemy.gameObject, false);
            Assert.AreEqual(enemy.Max - 10, enemy.Current, "Normal blok yansıtmaz");
        }

        [Test]
        public void Counter_FirstHitAfterBlock_IsStronger_ThenSpent()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("chain_gloves"), EquipmentTier.Orange);
            var wear = Wear(player);
            var enemy = Enemy(Origin + Vector2.right);
            Assert.AreEqual(10, wear.ModifyOutgoing(enemy, 10), "Blok yokken ek hasar yok");
            Invoke(wear, "ChainOnBlock", null, true);
            Assert.IsTrue(wear.CounterReady);
            Assert.AreEqual(15, wear.ModifyOutgoing(enemy, 10), "Turuncu: kusursuz bloktan sonra %50");
            Assert.AreEqual(10, wear.ModifyOutgoing(enemy, 10), "Bir kez");
            Invoke(wear, "ChainOnBlock", null, false);
            Assert.AreEqual(12, wear.ModifyOutgoing(enemy, 10), "Normal bloktan sonra %20");
        }

        [Test]
        public void ChainBoots_SetBonus_NeedsChainmail()
        {
            Player(out var equipment, out _);
            equipment.Equip(Load("chain_boots"), EquipmentTier.Orange);
            Assert.AreEqual(1f, equipment.WearEffect(EquipmentEffect.BlockKnockbackReduction));
            Assert.AreEqual(0f, equipment.WearSetEffect(EquipmentEffect.WearSetChainBlockGrit));
            equipment.Equip(Load("chainmail"), EquipmentTier.White);
            Assert.AreEqual(2f, equipment.WearSetEffect(EquipmentEffect.WearSetChainBlockGrit));
        }
    }
}
