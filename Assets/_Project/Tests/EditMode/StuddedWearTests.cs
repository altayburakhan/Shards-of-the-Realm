using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Çivili takımı: Perçin Dikeni, Çivili Yumruk, Dikenli Taban.</summary>
    public class StuddedWearTests : WearTestBase
    {
        [Test]
        public void RivetThorns_HitMeleeAttacker_HalfOnBlock_PiercesArmor()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("studded_leather"), EquipmentTier.Orange);
            var wear = Wear(player);
            var enemy = Enemy(Origin + Vector2.right);
            Invoke(wear, "RivetOnHurt", new DamageInfo(10, Vector2.left, 0f, enemy.gameObject));
            Assert.AreEqual(enemy.Max - 12, enemy.Current, "Turuncu: 12 geri teper");
            Assert.Greater(DamageResistances.Of(enemy, DamageType.Physical) * -1f, 0.1f, "Zırh Delme: fiziksel direnç düşer");

            var far = Enemy(Origin + new Vector2(6f, 0f));
            Invoke(wear, "RivetOnHurt", new DamageInfo(10, Vector2.left, 0f, far.gameObject));
            Assert.AreEqual(far.Max, far.Current, "Uzaktan (ok) geri tepmez");
        }

        [Test]
        public void Holes_StackAndLowerPhysicalResistance_UpToMax()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("studded_gloves"), EquipmentTier.Orange);
            var wear = Wear(player);
            DamageResistances.Clock = () => now;
            try
            {
                var enemy = Enemy(Origin + Vector2.right);
                for (var i = 0; i < 6; i++)
                    Invoke(wear, "OpenHole", enemy);
                Assert.AreEqual(4, WearEffects.HolesOn(enemy, now), "Turuncu: en fazla 4");
                Assert.AreEqual(-0.24f, DamageResistances.Of(enemy, DamageType.Physical), 0.001f, "4 x %6");
                Assert.IsTrue(enemy.TryGetComponent(out Bleeding bleeding) && bleeding.IsBleeding, "Dolunca kanar");
                now += 4f;
                Assert.AreEqual(0f, DamageResistances.Of(enemy, DamageType.Physical), 0.001f, "Süresi geçince geçer");
            }
            finally
            {
                DamageResistances.Clock = () => Time.time;
            }
        }

        [Test]
        public void Shred_DoesNotPierceImmunity()
        {
            var go = new GameObject("Immune");
            created.Add(go);
            go.AddComponent<Health>();
            var resistances = go.AddComponent<DamageResistances>();
            resistances.Set(DamageType.Blood, 1f);
            resistances.ShredFor("x", DamageType.Blood, 0.5f, 10f);
            Assert.AreEqual(1f, resistances.Get(DamageType.Blood));
        }
    }
}
