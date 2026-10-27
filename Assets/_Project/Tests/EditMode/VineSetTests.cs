using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Sarmaşık takımı (Ekipman_Listesi.txt 6): sabitleme, Z sarmaşığı, takımda sabitleme başına can.</summary>
    public class VineSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void Root_StopsWalking_ButNotForever()
        {
            var enemy = Enemy(Origin + Vector2.up);
            Assert.AreEqual(1f, Root.SpeedFactorOf(enemy));
            var root = Root.Apply(enemy, 1f);
            Assert.IsTrue(root.IsRooted);
            Assert.AreEqual(0f, Root.SpeedFactorOf(enemy), "Sabitken yürüyemez");
            root.EndNow();
            Assert.AreEqual(1f, Root.SpeedFactorOf(enemy));
        }

        [Test]
        public void VineSword_RootsByChance_FromBlue()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.up);

            equipment.Equip(Load("vine_sword"), EquipmentTier.Green);
            effects.Roll = () => 0f;
            effects.OnSwordHit(enemy, 5);
            Assert.IsFalse(Root.IsRootedNow(enemy), "Yeşilde sabitlemez");

            equipment.Equip(Load("vine_sword"), EquipmentTier.Blue);
            effects.Roll = () => 0.2f;
            effects.OnSwordHit(enemy, 5);
            Assert.IsFalse(Root.IsRootedNow(enemy), "%15'in dışında");
            effects.Roll = () => 0.1f;
            effects.OnSwordHit(enemy, 5);
            Assert.AreEqual(0.4f, enemy.GetComponent<Root>().Remaining, 0.01f, "Mavide 0.4 sn");

            equipment.Equip(Load("vine_sword"), EquipmentTier.Orange);
            Assert.AreEqual(0.4f, equipment.Effect(EquipmentEffect.HitRootChance), 0.001f);
            Assert.AreEqual(0.8f, equipment.Effect(EquipmentEffect.HitRootSeconds), 0.001f);
        }

        [Test]
        public void VineLash_RootsEveryoneOnTheLine_FromPurple()
        {
            Player(out var equipment, out var effects);
            var near = Enemy(Origin + new Vector2(1.5f, 0f));
            var far = Enemy(Origin + new Vector2(4.5f, 0.1f));
            var aside = Enemy(Origin + new Vector2(2f, 1.5f));

            equipment.Equip(Load("vine_sword"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasSpecial, "Z mordan itibaren");

            equipment.Equip(Load("vine_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.VineLash, effects.Special);
            Assert.AreEqual(2, effects.VineLash(Origin, Vector2.right), "İnce çizgideki iki düşman");
            Assert.AreEqual(1f, near.GetComponent<Root>().Remaining, 0.01f);
            Assert.IsTrue(Root.IsRootedNow(far));
            Assert.IsFalse(Root.IsRootedNow(aside), "Çizginin yanındaki değil");
            Assert.IsNotNull(Object.FindAnyObjectByType<EffectFlipbook>(), "Sarmaşık efekti");
            StringAssert.Contains("Sarmaşık", effects.SpecialDescription);

            equipment.Equip(Load("vine_sword"), EquipmentTier.Orange);
            effects.VineLash(Origin, Vector2.right);
            Assert.AreEqual(2f, near.GetComponent<Root>().Remaining, 0.01f, "Turuncuda 2 sn");
        }

        [Test]
        public void VineShield_RootsBlockedAttacker_ByChance()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("vine_shield"), EquipmentTier.Blue);
            effects.Roll = () => 0.6f;
            effects.OnBlocked(HitFrom(attacker));
            Assert.IsFalse(Root.IsRootedNow(attacker), "%50'nin dışında");
            effects.Roll = () => 0.4f;
            effects.OnBlocked(HitFrom(attacker));
            Assert.AreEqual(1f, attacker.GetComponent<Root>().Remaining, 0.01f, "Mavide 1 sn");
        }

        [Test]
        public void VineSet_HealsPerRootedEnemy()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            var enemy = Enemy(Origin + Vector2.up);
            health.TakeDamageOverTime(20, null);
            var hurt = health.Current;

            equipment.Equip(Load("vine_sword"), EquipmentTier.Orange);
            effects.RootEnemy(enemy, 1f);
            Assert.AreEqual(hurt, health.Current, "Kalkan yokken takım bonusu yok");

            equipment.Equip(Load("vine_shield"), EquipmentTier.Orange);
            effects.RootEnemy(enemy, 1f);
            Assert.AreEqual(hurt + 3, health.Current, "Turuncu takımda 3 can (iki parçanın büyüğü)");
        }
    }
}
