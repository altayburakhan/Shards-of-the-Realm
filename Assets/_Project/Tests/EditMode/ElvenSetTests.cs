using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Elf takımı (Ekipman_Listesi.txt 12): saldırı hızı, Z atılma, fazladan takla, takımda atılma sonrası hız.</summary>
    public class ElvenSetTests : EquipmentEffectTestBase
    {
        private static float Product(EquipmentDefinition item, EquipmentTier tier, PlayerStat stat)
        {
            var total = 1f;
            foreach (var modifier in item.ModifiersFor(tier))
                if (modifier.stat == stat && modifier.operation == StatOperation.Multiply)
                    total *= modifier.value;
            return total;
        }

        [Test]
        public void ElvenSword_AttackSpeed_GrowsWithTier()
        {
            var sword = Load("elven_sword");
            Assert.AreEqual(1.02f, Product(sword, EquipmentTier.White, PlayerStat.AttackSpeed), 0.001f, "Temel %2");
            Assert.AreEqual(1.02f * 1.08f, Product(sword, EquipmentTier.Blue, PlayerStat.AttackSpeed), 0.001f);
            Assert.AreEqual(1.02f * 1.30f, Product(sword, EquipmentTier.Orange, PlayerStat.AttackSpeed), 0.001f);
            Assert.AreEqual(1.10f, Product(Load("elven_shield"), EquipmentTier.Orange, PlayerStat.MoveSpeed), 0.001f,
                "Kalkan turuncuda hareket hızı %10");
        }

        /// <summary>EditMode'da Awake çalışmaz: takla, hareket ve savaş bileşenleri elle başlatılır.</summary>
        private static PlayerDodge Awaken(GameObject player)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            foreach (var component in new MonoBehaviour[] { player.GetComponent<PlayerMovement>(),
                         player.GetComponent<PlayerCombat>(), player.GetComponent<PlayerDodge>() })
                component.GetType().GetMethod("Awake", flags)?.Invoke(component, null);
            return player.GetComponent<PlayerDodge>();
        }

        [Test]
        public void ElvenShield_GivesAnExtraRoll()
        {
            var player = Player(out var equipment, out var effects);
            var dodge = Awaken(player);
            Assert.AreEqual(1, dodge.MaxCharges);
            Assert.IsTrue(dodge.TryDodge(Vector2.right));
            Assert.Greater(dodge.CooldownRemaining, 0f, "Tek hak: beklemeye girer");

            var other = Player(out var otherEquipment, out var otherEffects);
            var otherDodge = Awaken(other);
            otherEquipment.Equip(Load("elven_shield"), EquipmentTier.White);
            typeof(EquipmentEffects).GetMethod("UpdateElfSet", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(otherEffects, null);
            Assert.AreEqual(2, otherDodge.MaxCharges, "Elf Kalkanı: fazladan takla hakkı");
            Assert.IsTrue(otherDodge.TryDodge(Vector2.right));
            Assert.AreEqual(1, otherDodge.Charges);
            Assert.AreEqual(0f, otherDodge.CooldownRemaining, "Bir hak daha var");
        }

        [Test]
        public void ElfDash_FromPurple_HitsEnemiesOnThePath()
        {
            Player(out var equipment, out var effects);
            var onPath = Enemy(Origin + new Vector2(2f, 0f));
            var beyond = Enemy(Origin + new Vector2(4f, 0f));

            equipment.Equip(Load("elven_sword"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasSpecial);
            equipment.Equip(Load("elven_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.ElfDash, effects.Special);
            Assert.AreEqual(1, effects.ElfDash(Vector2.right), "3 birimlik yoldaki düşman");
            Assert.AreEqual(80, onPath.Current, "20 hasar");
            Assert.AreEqual(100, beyond.Current);

            equipment.Equip(Load("elven_sword"), EquipmentTier.Orange);
            Assert.AreEqual(2, effects.ElfDash(Vector2.right), "Turuncuda 4.5 birim");
            Assert.AreEqual(50, onPath.Current, "30 hasar");
        }

        [Test]
        public void ElvenSet_DashingGivesMoveSpeed()
        {
            Player(out var equipment, out var effects);
            equipment.Equip(Load("elven_sword"), EquipmentTier.Orange);
            effects.OnDashed();
            Assert.IsFalse(effects.HasDashSpeed, "Kalkan yokken yok");
            equipment.Equip(Load("elven_shield"), EquipmentTier.Purple);
            effects.OnDashed();
            Assert.IsTrue(effects.HasDashSpeed);
            Assert.AreEqual(0.25f, equipment.SetEffect(EquipmentEffect.SetDashSpeedBoost), 0.001f, "İki parçanın büyüğü");
            Assert.AreEqual(3f, equipment.SetEffect(EquipmentEffect.SetDashSpeedSeconds), 0.001f);
        }
    }
}
