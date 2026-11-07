using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Deri takımı: Av Kokusu, Sıkı Kavrayış, İz Sürücü.</summary>
    public class LeatherWearTests : WearTestBase
    {
        [Test]
        public void Hunt_KillsHealAndStack_FullStacksEmpowerFirstHit()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("leather_cuirass"), EquipmentTier.Orange);
            var wear = Wear(player);
            var health = player.GetComponent<Health>();
            health.Configure(100, Faction.Player, 0f);
            health.TakeDamageOverTime(50, null);
            now = 1f;
            for (var i = 0; i < 4; i++)
                Invoke(wear, "LeatherOnKill");
            Assert.AreEqual(62, health.Current, "Turuncu: öldürme başına 3 can");
            Assert.AreEqual(3, wear.HuntStacks, "En fazla 3 kat");
            Assert.AreEqual(15, wear.ModifyOutgoing(null, 10), "Dolu katlarda 1,5 kat");
            Assert.AreEqual(0, wear.HuntStacks, "Vuruş katları sıfırlar");
            Assert.AreEqual(10, wear.ModifyOutgoing(null, 10));
            Invoke(wear, "LeatherOnKill");
            now = 5f;
            wear.Tick();
            Assert.AreEqual(0, wear.HuntStacks, "3 sn sonra söner");
        }

        [Test]
        public void CritKill_EarnsGold_TrapsHurtLess()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("leather_gloves"), EquipmentTier.Orange);
            equipment.Equip(Load("leather_boots"), EquipmentTier.Orange);
            var wear = Wear(player);
            var earned = 0;
            void Earn(int amount) => earned += amount;
            WearEffects.GoldEarned += Earn;
            try
            {
                var enemy = Enemy(Origin + Vector2.right, 5);
                enemy.TakeDamage(new DamageInfo(10, Vector2.right));
                Invoke(wear, "LeatherOnCrit", enemy);
                Assert.AreEqual(2, earned, "Turuncu: kritikle öldürme 2 altın (zar 0)");
            }
            finally
            {
                WearEffects.GoldEarned -= Earn;
            }
            var trap = new GameObject("Trap");
            created.Add(trap);
            trap.AddComponent<FakeHazard>();
            Assert.AreEqual(7, wear.Filter(new DamageInfo(10, Vector2.down, 0f, trap)).Amount, "Turuncu: tuzak %30 az");
            Assert.AreEqual(10, wear.Filter(new DamageInfo(10, Vector2.down)).Amount);
        }

        [Test]
        public void WearSet_LeatherPiecesNeedTheCuirass()
        {
            Player(out var equipment, out _);
            equipment.Equip(Load("leather_boots"), EquipmentTier.Orange);
            Assert.AreEqual(0f, equipment.WearSetEffect(EquipmentEffect.WearSetHuntSeconds));
            equipment.Equip(Load("leather_cuirass"), EquipmentTier.White);
            Assert.AreEqual(2f, equipment.WearSetEffect(EquipmentEffect.WearSetHuntSeconds));
        }

        private class FakeHazard : MonoBehaviour, IHazardZone
        {
        }
    }
}
