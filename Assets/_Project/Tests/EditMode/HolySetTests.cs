using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kutsal takımı (Ekipman_Listesi.txt 19): ölümsüzlere fazla hasar, iyileşme engeli, korku, ölümsüz hasarı azaltma.</summary>
    public class HolySetTests : EquipmentEffectTestBase
    {
        private readonly List<GameObject> skeletons = new List<GameObject>();

        [TearDown]
        public void RemoveSkeletons()
        {
            foreach (var s in skeletons)
                if (s != null)
                    Object.DestroyImmediate(s);
            skeletons.Clear();
            Health.HealBlocked = null;
            EnemyController.FearSource = null;
        }

        private EnemyController Skeleton(EquipmentEffects effects, Vector2 at)
        {
            var go = Object.Instantiate(effects.SkeletonPrefab, at, Quaternion.identity);
            skeletons.Add(go);
            var enemy = go.GetComponent<EnemyController>();
            typeof(EnemyController).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(enemy, null);
            Physics2D.SyncTransforms();
            return enemy;
        }

        [Test]
        public void HolySword_TripleOnUndead_HalfOnLiving()
        {
            Player(out var equipment, out var effects);
            var undead = Skeleton(effects, Origin + Vector2.up);
            var living = Enemy(Origin + Vector2.down);
            Assert.IsTrue(undead.IsUndead, "İskelet ölümsüz");
            equipment.Equip(Load("holy_sword"), EquipmentTier.White);
            Assert.AreEqual(30, effects.ModifyOutgoing(undead.GetComponent<Health>(), 10), "Ölümsüze %200 fazla");
            Assert.AreEqual(5, effects.ModifyOutgoing(living, 10), "Canlıya %50 az");
        }

        [Test]
        public void HolySword_NearbyUndeadCannotHeal_KillsHealAndBlast()
        {
            var player = Player(out var equipment, out var effects);
            var undead = Skeleton(effects, Origin + Vector2.up).GetComponent<Health>();
            var other = Skeleton(effects, Origin + new Vector2(3f, 0f)).GetComponent<Health>();
            undead.TakeDamageOverTime(10, null);
            equipment.Equip(Load("holy_sword"), EquipmentTier.Green);
            effects.UpdateHoly();
            Assert.AreEqual(0, undead.Heal(5), "8 birim içindeki ölümsüz iyileşemez");

            equipment.Equip(Load("holy_sword"), EquipmentTier.Blue);
            var health = player.GetComponent<Health>();
            health.TakeDamageOverTime(20, null);
            var before = health.Current;
            var otherBefore = other.Current;
            Assert.AreEqual(1, effects.HolyOnKill(undead), "Çevredeki ölümsüze vurur");
            Assert.AreEqual(otherBefore - 10, other.Current, "10 hasar");
            Assert.AreEqual(before + 3, health.Current, "Ölümsüz öldürmek 3 can");
        }

        [Test]
        public void HolySword_FromPurple_UndeadFleeAndCannotAttack()
        {
            Player(out var equipment, out var effects);
            var near = Skeleton(effects, Origin + new Vector2(2f, 0f));
            var far = Skeleton(effects, Origin + new Vector2(9f, 0f));
            equipment.Equip(Load("holy_sword"), EquipmentTier.Blue);
            effects.UpdateHoly();
            Assert.IsFalse(near.Flee(), "Mavide korku yok");
            equipment.Equip(Load("holy_sword"), EquipmentTier.Purple);
            effects.UpdateHoly();
            Assert.IsTrue(near.Flee(), "6 birim içindeki ölümsüz kaçar");
            Assert.Greater(near.GetComponent<Rigidbody2D>().linearVelocity.x, 0f, "Oyuncudan uzağa");
            Assert.IsFalse(far.Flee());
        }

        [Test]
        public void HolyShield_LessUndeadDamage_SetMakesThemHarmless()
        {
            Player(out var equipment, out var effects);
            var undead = Skeleton(effects, Origin + Vector2.up).GetComponent<Health>();
            var living = Enemy(Origin + Vector2.down);
            equipment.Equip(Load("holy_shield"), EquipmentTier.Purple);
            Assert.AreEqual(70, effects.Filter(HitFrom(undead, 100)).Amount, "Morda %30");
            Assert.AreEqual(100, effects.Filter(HitFrom(living, 100)).Amount);
            equipment.Equip(Load("holy_sword"), EquipmentTier.Purple);
            Assert.AreEqual(35, effects.Filter(HitFrom(undead, 100)).Amount, "Takım: %50 daha az");
            equipment.Equip(Load("holy_sword"), EquipmentTier.Orange);
            Assert.AreEqual(0, effects.Filter(HitFrom(undead, 100)).Amount, "Turuncu takım: hiç hasar veremez");
        }

        [Test]
        public void HolyShield_OrangeBlockedUndeadHeals()
        {
            var player = Player(out var equipment, out var effects);
            var undead = Skeleton(effects, Origin + Vector2.up).GetComponent<Health>();
            var health = player.GetComponent<Health>();
            health.TakeDamageOverTime(30, null);
            var before = health.Current;
            equipment.Equip(Load("holy_shield"), EquipmentTier.Orange);
            effects.OnBlocked(HitFrom(undead, 12));
            Assert.AreEqual(before + 12, health.Current, "Bloklanan ölümsüz vuruşu kadar can");
        }
    }
}
