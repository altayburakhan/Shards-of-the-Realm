using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Levha takımı: Sarsılmaz, Kale Duruşu, Ağır El, Sarsıntı.</summary>
    public class PlateWearTests : WearTestBase
    {
        [Test]
        public void Unshakable_NoKnockback_BigHitsReduced_StunsShorter()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("plate_armor"), EquipmentTier.Orange);
            var wear = Wear(player);
            var hit = wear.Filter(new DamageInfo(30, Vector2.down, 5f));
            Assert.AreEqual(22, hit.Amount, "20'den büyük vuruş 8 azalır");
            Assert.AreEqual(0f, hit.Knockback, 0.001f, "Savrulmaz");
            Assert.AreEqual(15, wear.Filter(new DamageInfo(15, Vector2.down)).Amount, "Küçük vuruş aynı");
            Assert.AreEqual(0.5f, StatusDuration.Scale(player.transform, StatusKind.Stun), 0.001f);
        }

        [Test]
        public void Bulwark_GrowsWhileStill_CappedAndFadesAfterDodge()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("plate_armor"), EquipmentTier.Orange);
            var wear = Wear(player);
            for (var i = 0; i <= 10; i++)
            {
                now = i;
                wear.Tick();
            }
            Assert.AreEqual(15f, wear.Bulwark, 0.01f, "Saniyede 3, en fazla 15");
        }

        [Test]
        public void HeavyHand_EveryThirdSwing()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("plate_gauntlets"), EquipmentTier.Orange);
            var wear = Wear(player);
            var combat = player.GetComponent<Gameplay.Player.PlayerCombat>();
            var index = typeof(Gameplay.Player.PlayerCombat).GetProperty("SwingIndex");
            var results = new int[6];
            for (var i = 0; i < 6; i++)
            {
                index.SetValue(combat, i + 1);
                results[i] = wear.ModifyOutgoing(null, 100);
            }
            CollectionAssert.AreEqual(new[] { 100, 100, 140, 100, 100, 140 }, results, "Her 3. savurma %40");
        }
    }
}
