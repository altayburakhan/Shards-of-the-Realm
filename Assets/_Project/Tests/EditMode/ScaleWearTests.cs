using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Pul takımı: Pul Uyumu, Pul Keskinliği, Kaygan Pullar.</summary>
    public class ScaleWearTests : WearTestBase
    {
        [Test]
        public void Adapt_GrantsTemporaryResistance_TwoTypesAtOrange()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("scale_mail"), EquipmentTier.Orange);
            var wear = Wear(player);
            DamageResistances.Clock = () => now;
            try
            {
                Invoke(wear, "Adapt", DamageType.Fire);
                Invoke(wear, "Adapt", DamageType.Poison);
                Invoke(wear, "Adapt", DamageType.Physical);
                Assert.AreEqual(0.3f, DamageResistances.Of(player.transform, DamageType.Fire), 0.001f);
                Assert.AreEqual(0.3f, DamageResistances.Of(player.transform, DamageType.Poison), 0.001f);
                Assert.AreEqual(0f, DamageResistances.Of(player.transform, DamageType.Physical), 0.001f, "Fiziksele uyum yok");
                now = 1f;
                Invoke(wear, "Adapt", DamageType.Water);
                Assert.AreEqual(0f, DamageResistances.Of(player.transform, DamageType.Fire), 0.001f, "En eski uyum düşer");
                Assert.IsTrue(wear.IsAdapted(DamageType.Water));
                now = 10f;
                Assert.AreEqual(0f, DamageResistances.Of(player.transform, DamageType.Water), 0.001f, "6 sn sonra biter");
                Assert.AreEqual(0.7f, wear.DurationScale(StatusKind.OverTime), 0.001f, "Turuncu: süreli hasar %30 kısa");
            }
            finally
            {
                DamageResistances.Clock = () => Time.time;
            }
        }

        [Test]
        public void Keen_WeakTargetsTakeMore_ResistanceWorksLess_ImmunityHolds()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("magma_sword"), EquipmentTier.White);
            equipment.Equip(Load("scale_gauntlets"), EquipmentTier.Orange);
            var wear = Wear(player);
            var weak = Enemy(Origin + Vector2.right);
            DamageResistances.On(weak.gameObject).Set(DamageType.Fire, -0.5f);
            Assert.AreEqual(115, wear.ModifyOutgoing(weak, 100), "Zayıfa %15");
            var strong = Enemy(Origin + Vector2.left);
            DamageResistances.On(strong.gameObject).Set(DamageType.Fire, 0.5f);
            var raw = wear.ModifyOutgoing(strong, 100);
            Assert.AreEqual(62, DamageResistances.Apply(raw, 0.5f), 1, "Direncin %25'i işlemez: %50 yerine %37,5");
            var immune = Enemy(Origin + Vector2.up);
            DamageResistances.On(immune.gameObject).Set(DamageType.Fire, 1f);
            Assert.AreEqual(100, wear.ModifyOutgoing(immune, 100));
        }

        [Test]
        public void SlickScales_ShortenSlowsOnThePlayer()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("scale_boots"), EquipmentTier.Orange);
            Wear(player);
            Assert.AreEqual(0.5f, StatusDuration.Scale(player.transform, StatusKind.Slow), 0.001f);
            Assert.AreEqual(0.5f, StatusDuration.Scale(player.transform, StatusKind.Root), 0.001f);
            Assert.AreEqual(1f, StatusDuration.Scale(player.transform, StatusKind.OverTime), 0.001f);
        }
    }
}
