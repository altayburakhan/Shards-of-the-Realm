using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Magma takımı (Ekipman_Listesi.txt 8): yakma, Z magma, R alev halkası, takımda azami cana göre yanma.</summary>
    public class MagmaSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void MagmaSword_BurnsWhatItHits_LongerFromBlue()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("magma_sword"), EquipmentTier.White);
            effects.OnSwordHit(enemy, 5);
            var burn = enemy.GetComponent<Burn>();
            Assert.IsTrue(burn.IsBurning);
            Assert.AreEqual(2f, burn.Remaining, 0.01f, "Temel 2 sn");
            Assert.AreEqual(4, burn.DamagePerTick, "Saniyede 4 hasar");

            equipment.Equip(Load("magma_sword"), EquipmentTier.Blue);
            effects.OnSwordHit(enemy, 5);
            Assert.AreEqual(3f, burn.Remaining, 0.01f, "Mavide 3 sn");
        }

        [Test]
        public void MagmaSpray_HitsAndBurnsTheCone_OrangeAddsToBurning()
        {
            Player(out var equipment, out var effects);
            var ahead = Enemy(Origin + new Vector2(2f, 0f));
            var behind = Enemy(Origin + new Vector2(-2f, 0f));

            equipment.Equip(Load("magma_sword"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasSpecial);
            equipment.Equip(Load("magma_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.MagmaSpray, effects.Special);
            Assert.AreEqual(1, effects.MagmaSpray(Origin, Vector2.right));
            Assert.AreEqual(75, ahead.Current, "25 hasar");
            Assert.AreEqual(3f, ahead.GetComponent<Burn>().Remaining, 0.01f, "3 sn yanar");
            Assert.AreEqual(100, behind.Current);
            Assert.IsNotNull(Object.FindAnyObjectByType<EffectFlipbook>(), "Magma efekti");

            equipment.Equip(Load("magma_sword"), EquipmentTier.Orange);
            effects.MagmaSpray(Origin, Vector2.right);
            Assert.AreEqual(40, ahead.Current, "Turuncuda 35 hasar");
            Assert.AreEqual(6f, ahead.GetComponent<Burn>().Remaining, 0.01f, "Yanana eklenir: 3 + 3");
        }

        [Test]
        public void MagmaShield_BurnsBlockedAttacker()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("magma_shield"), EquipmentTier.White);
            effects.OnBlocked(HitFrom(attacker));
            var burn = attacker.GetComponent<Burn>();
            Assert.AreEqual(2f, burn.Remaining, 0.01f);
            Assert.AreEqual(3, burn.DamagePerTick, "Saniyede 3 hasar");
            equipment.Equip(Load("magma_shield"), EquipmentTier.Blue);
            effects.OnBlocked(HitFrom(attacker));
            Assert.AreEqual(3f, burn.Remaining, 0.01f, "Mavide 3 sn");
        }

        [Test]
        public void FireAura_FromPurple_BurnsNearbyEverySecond()
        {
            Player(out var equipment, out var effects);
            var near = Enemy(Origin + new Vector2(1f, 0f));
            var far = Enemy(Origin + new Vector2(4f, 0f));

            equipment.Equip(Load("magma_shield"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasShieldSpecial, "R mordan itibaren");
            equipment.Equip(Load("magma_shield"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.ShieldSpecial.FireAura, effects.ShieldAbility);
            StringAssert.Contains("Alev halkası", effects.ShieldSpecialDescription);

            Assert.IsTrue(effects.TryShieldSpecial());
            Assert.IsTrue(effects.IsFireAuraActive);
            Assert.IsTrue(Burn.IsBurningNow(near), "Yakındaki yanar");
            Assert.IsFalse(Burn.IsBurningNow(far));
            Assert.AreEqual(2, Object.FindObjectsByType<EffectFlipbook>(FindObjectsSortMode.None).Length,
                "Halkanın arkası ve önü");
            Assert.IsFalse(effects.TryShieldSpecial(), "Beklemede");
            Assert.AreEqual(0, effects.TickFireAura(), "Saniyesi dolmadan yeniden yakmaz");
        }

        [Test]
        public void MagmaSet_BurningEnemiesTakeMaxHealthPercent()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.up, 200);
            Burn.Ignite(enemy, 3f, 2, null);
            var burn = enemy.GetComponent<Burn>();

            equipment.Equip(Load("magma_sword"), EquipmentTier.Orange);
            effects.UpdateMagmaSet();
            burn.Tick(1f);
            Assert.AreEqual(198, enemy.Current, "Kalkan yokken yalnız yanma");

            equipment.Equip(Load("magma_shield"), EquipmentTier.Purple);
            effects.UpdateMagmaSet();
            burn.Tick(1f);
            Assert.AreEqual(198 - 2 - 6, enemy.Current, "Turuncu takımda azami canın %3'ü (6) eklenir");
            Assert.AreEqual(1, Burn.MaxHealthBonus(10, 0.02f), "En az 1");
        }
    }
}
