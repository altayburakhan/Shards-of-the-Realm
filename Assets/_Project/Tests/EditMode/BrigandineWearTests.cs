using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Brigandin takımı: Savaş Yarası, Öfke, Son Koşu.</summary>
    public class BrigandineWearTests : WearTestBase
    {
        [Test]
        public void Wound_BelowThreshold_HitsHarder_FuryStacks()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("brigandine"), EquipmentTier.Orange);
            equipment.Equip(Load("brigandine_gloves"), EquipmentTier.Orange);
            var wear = Wear(player);
            var health = player.GetComponent<Health>();
            health.Configure(100, Faction.Player, 0f);
            Assert.AreEqual(100, wear.ModifyOutgoing(null, 100), "Tam canda ek yok");
            health.TakeDamageOverTime(60, null);
            Assert.IsTrue(wear.IsWounded);
            Assert.AreEqual(120, wear.ModifyOutgoing(null, 100), "Eşik altı: %20");
            for (var i = 0; i < 2; i++)
                Invoke(wear, "FuryOnHurt");
            Assert.AreEqual(4, wear.Fury, "Takım: eşik altında iki kat");
            Assert.AreEqual(Mathf.RoundToInt(100 * 1.2f * 1.16f), wear.ModifyOutgoing(null, 100));
            now = 10f;
            wear.Tick();
            Assert.AreEqual(4, wear.Fury, "Turuncu takım: eşik altında sönmez");
        }

        [Test]
        public void LastRun_RefillsDodgeOncePerRoom()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("brigandine_boots"), EquipmentTier.Orange);
            var wear = Wear(player);
            var health = player.GetComponent<Health>();
            health.Configure(100, Faction.Player, 0f);
            wear.Tick();
            health.TakeDamageOverTime(60, null);
            Assert.IsTrue(wear.IsLastRun);
            wear.Tick();
            Assert.IsTrue((bool)typeof(WearEffects).GetField("lastRunUsedThisRoom",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(wear));
            wear.OnRoomStarted();
            Assert.IsFalse((bool)typeof(WearEffects).GetField("lastRunUsedThisRoom",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(wear));
        }
    }
}
