using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Deniz takımı (Ekipman_Listesi.txt 20): Su Yükü ve Su Yenilemesi, Z su jeti, blokta geri itme.</summary>
    public class SeaSetTests : EquipmentEffectTestBase
    {
        private static void Swing(EquipmentEffects effects, Health target)
        {
            effects.OnAttacked(1);
            effects.OnSwordHit(target, 5);
        }

        [Test]
        public void SeaSword_StacksFill_NextAttackHealsAndHits()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            var target = Enemy(Origin + Vector2.right);
            health.TakeDamageOverTime(30, null);
            equipment.Equip(Load("sea_sword"), EquipmentTier.Blue);
            for (var i = 0; i < 6; i++)
                Swing(effects, target);
            Assert.AreEqual(6, effects.WaterStacks, "Mavide 6 yük");
            Assert.AreEqual(0, effects.WaterRegenPerSecondNow);
            Swing(effects, target);
            Assert.AreEqual(85, target.Current, "Dolunca sonraki saldırı 15 ek hasar");
            Assert.AreEqual(1, effects.WaterRegenPerSecondNow, "Su Yenilemesi saniyede 1");
            var before = health.Current;
            Assert.AreEqual(1, effects.TickWaterRegen(true));
            Assert.AreEqual(before + 1, health.Current);
        }

        [Test]
        public void WaterJet_FromPurple_PiercesAndStacksRegens()
        {
            Player(out var equipment, out var effects);
            var a = Enemy(Origin + new Vector2(2f, 0f));
            var b = Enemy(Origin + new Vector2(5f, 0.1f));
            var aside = Enemy(Origin + new Vector2(3f, 2f));
            equipment.Equip(Load("sea_sword"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasSpecial);
            equipment.Equip(Load("sea_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.WaterJet, effects.Special);
            Assert.AreEqual(2, effects.WaterJet(Origin, Vector2.right), "Delip geçer");
            Assert.AreEqual(75, a.Current, "25 hasar");
            Assert.AreEqual(75, b.Current);
            Assert.AreEqual(100, aside.Current);
            Assert.AreEqual(4, effects.WaterRegenPerSecondNow, "İki yenileme birikir: 2 + 2");
        }

        [Test]
        public void SeaShield_PushesBlockedAttackerBack()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.right);
            equipment.Equip(Load("sea_shield"), EquipmentTier.Orange);
            Assert.AreEqual(5f, equipment.Effect(EquipmentEffect.BlockPushDistance), 0.01f, "Temel 1 + turuncu 4");
            effects.OnBlocked(HitFrom(attacker));
            var stagger = attacker.GetComponent<Stagger>();
            Assert.IsTrue(stagger.IsStaggered, "Geri itilir");
        }

        [Test]
        public void SeaSet_RegenLasts_Longer()
        {
            Player(out var equipment, out var effects);
            equipment.Equip(Load("sea_sword"), EquipmentTier.Orange);
            equipment.Equip(Load("sea_shield"), EquipmentTier.Purple);
            Assert.AreEqual(3f, equipment.SetEffect(EquipmentEffect.SetWaterRegenSeconds), 0.01f, "Turuncu: 3 sn uzar");
            Assert.AreEqual(6f, equipment.Effect(EquipmentEffect.WaterRegenSeconds), 0.01f);
            effects.StartWaterRegen();
            Assert.AreEqual(4, effects.WaterRegenPerSecondNow);
        }

        [Test]
        public void WaterRegen_ShowsBubblesWhileItLasts()
        {
            Player(out var equipment, out var effects);
            Assert.Greater(effects.WaterRegenFrames.Length, 0, "Oyuncu prefabında kabarcık kareleri var");
            equipment.Equip(Load("sea_sword"), EquipmentTier.Green);
            Assert.IsFalse(effects.IsShowingWaterRegen);
            effects.StartWaterRegen();
            Assert.IsTrue(effects.IsShowingWaterRegen, "Yenileme sürerken kabarcıklar döner");
        }
    }
}
