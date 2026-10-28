using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Lanetli Kılıç (Ekipman_Listesi.txt 29): tiersiz; öldürmek Ruh Laneti biriktirir, hasar verir ve aldırır.</summary>
    public class CursedSwordTests : EquipmentEffectTestBase
    {
        [Test]
        public void CursedSword_HasNoTiers()
        {
            Player(out var equipment, out _);
            var sword = Load("cursed_sword");
            Assert.IsFalse(sword.hasTiers);
            equipment.Equip(sword, EquipmentTier.Orange);
            Assert.AreEqual(EquipmentTier.White, equipment.WeaponTier, "Hep beyaz takılır");
        }

        [Test]
        public void Kills_StackCurse_ThatStaysAfterSwap()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            effects.StealSoul();
            Assert.AreEqual(0, effects.CurseStacks, "Kılıç yokken birikmez");
            equipment.Equip(Load("cursed_sword"));
            effects.StealSoul();
            effects.StealSoul();
            Assert.AreEqual(2, effects.CurseStacks);
            Assert.AreEqual(102, effects.ModifyOutgoing(attacker, 100), "Lanet başına +1 hasar");
            Assert.AreEqual(11, effects.Filter(HitFrom(attacker, 10)).Amount, "2 lanet: alınan +1");

            equipment.Equip(Load("swamp_sword"));
            effects.StealSoul();
            Assert.AreEqual(2, effects.CurseStacks, "Başka kılıçla birikmez ama kalır");
            Assert.AreEqual(102, effects.ModifyOutgoing(attacker, 100));
        }

        [Test]
        public void HalfPointsOfTakenDamage_Accumulate()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("cursed_sword"));
            effects.StealSoul();
            Assert.AreEqual(10, effects.Filter(HitFrom(attacker, 10)).Amount, "Yarım birikir");
            Assert.AreEqual(11, effects.Filter(HitFrom(attacker, 10)).Amount, "İki yarım bir tam");
        }
    }
}
