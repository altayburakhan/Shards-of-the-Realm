using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Şövalye takımı: Düello, Onur, Hücum.</summary>
    public class KnightWearTests : WearTestBase
    {
        [Test]
        public void Duel_FirstHitTargetIsRival_MoreDamageLessTaken_NewRivalOnDeath()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("knight_armor"), EquipmentTier.Orange);
            var wear = Wear(player);
            var first = Enemy(Origin + Vector2.right);
            var second = Enemy(Origin + new Vector2(3f, 0f));
            Assert.AreEqual(115, wear.ModifyOutgoing(first, 100), "Rakip'e %15");
            Assert.AreEqual(first, wear.Rival);
            Assert.AreEqual(100, wear.ModifyOutgoing(second, 100), "Rakip olmayana ek yok");
            Assert.AreEqual(85, wear.Filter(new DamageInfo(100, Vector2.left, 0f, first.gameObject)).Amount, "Rakip'ten %15 az");
            first.TakeDamage(new DamageInfo(1000, Vector2.right));
            Invoke(wear, "KnightOnKill", first);
            Assert.AreEqual(second, wear.Rival, "En yakın düşman yeni Rakip");
            Assert.IsTrue(player.GetComponent<Gameplay.Player.ShieldBash>().FreeNext, "Turuncu: bedava Kalkan Darbesi");
        }

        [Test]
        public void Honor_StacksOnSameTarget_OathStrikeWhenFull()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("knight_gauntlets"), EquipmentTier.Orange);
            var wear = Wear(player);
            var enemy = Enemy(Origin + Vector2.right);
            var results = new int[7];
            for (var i = 0; i < 7; i++)
                results[i] = wear.ModifyOutgoing(enemy, 100);
            CollectionAssert.AreEqual(new[] { 100, 104, 108, 112, 116, 150, 100 }, results, "5 kat, sonra Yemin Darbesi");
        }
    }
}
