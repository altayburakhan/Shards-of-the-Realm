using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Gölge takımı: Gölge Örtüsü, Gölge Bıçağı, Sessiz Adım.</summary>
    public class ShadowWearTests : WearTestBase
    {
        [Test]
        public void ShadowAfterDodge_FirstHitStronger_HidesFromArchers_LessDamage()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("shadow_armor"), EquipmentTier.Orange);
            var wear = Wear(player);
            Assert.IsFalse(wear.InShadow);
            Invoke(wear, "ShadowOnDodge");
            Assert.IsTrue(wear.InShadow);
            Assert.IsTrue(wear.HiddenFromRanged);
            Assert.IsTrue(player.GetComponent<Gameplay.Player.PlayerCombat>().ForceNextCrit, "Mordan itibaren kesin kritik");
            var enemy = Enemy(Origin + Vector2.right);
            Assert.AreEqual(150, wear.ModifyOutgoing(enemy, 100), "Turuncu: ilk vuruş %50");
            Assert.AreEqual(100, wear.ModifyOutgoing(enemy, 100), "Sonrakiler normal");
            Assert.AreEqual(80, wear.Filter(new DamageInfo(100, Vector2.down)).Amount, "Gölge'de %20 az");
            now = 3f;
            Assert.IsFalse(wear.InShadow, "2,5 sn sonra biter");
        }

        [Test]
        public void SilentStep_ShortensAwareness()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("shadow_boots"), EquipmentTier.Orange);
            var wear = Wear(player);
            Assert.AreEqual(0.65f, wear.AwarenessScale, 0.001f);
            Assert.AreSame(wear, player.GetComponent<IStealth>());
        }
    }
}
