using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Ametist takımı (Ekipman_Listesi.txt 30-31): uçan yaratıklara karşı hasar, yavaşlık, altın, azaltma, güç küresi.</summary>
    public class AmethystSetTests : EquipmentEffectTestBase
    {
        private Health Bat(Vector2 at)
        {
            var bat = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Bat.prefab"),
                at, Quaternion.identity);
            created.Add(bat);
            var controller = bat.GetComponent<EnemyController>();
            typeof(EnemyController).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(controller, null);
            Assert.IsTrue(controller.IsFlying, "Yarasa uçar");
            return bat.GetComponent<Health>();
        }

        [TearDown]
        public void ResetHooks()
        {
            EnemyController.SpeedModifier = null;
            EquipmentEffects.BonusGoldFor = null;
        }

        [Test]
        public void AmethystSword_MoreDamage_SlowsFlyers_ExtraGold()
        {
            Player(out var equipment, out var effects);
            var bat = Bat(Origin + Vector2.right * 4f);
            var goblin = Enemy(Origin + Vector2.left * 2f);
            equipment.Equip(Load("amethyst_sword"), EquipmentTier.White);
            Assert.AreEqual(120, effects.ModifyOutgoing(bat, 100), "Beyazda %20");
            Assert.AreEqual(100, effects.ModifyOutgoing(goblin, 100));
            equipment.Equip(Load("amethyst_sword"), EquipmentTier.Orange);
            Assert.AreEqual(150, effects.ModifyOutgoing(bat, 100), "Turuncuda %20 + %30");
            var controller = bat.GetComponent<EnemyController>();
            Assert.AreEqual(0.65f, effects.AmethystSpeedFactor(controller), 0.001f, "%35 yavaş");
            Assert.AreEqual(6, effects.AmethystBonusGold(bat));
            Assert.AreEqual(0, effects.AmethystBonusGold(goblin));
        }

        [Test]
        public void AmethystShield_ReducesFlyerDamage_SetHalvesIt()
        {
            Player(out var equipment, out var effects);
            var bat = Bat(Origin + Vector2.up);
            equipment.Equip(Load("amethyst_shield"), EquipmentTier.Green);
            Assert.AreEqual(14, effects.Filter(HitFrom(bat, 20)).Amount, "%20 sonra -2");
            equipment.Equip(Load("amethyst_sword"), EquipmentTier.Purple);
            Assert.AreEqual(7, effects.Filter(HitFrom(bat, 20)).Amount, "Takımda yarısı");
        }

        [Test]
        public void PowerOrb_DropsByChance_AndBuffsOnPickup()
        {
            var player = Player(out var equipment, out var effects);
            equipment.Equip(Load("amethyst_shield"), EquipmentTier.Orange);
            effects.Roll = () => 0.5f;
            Assert.IsNull(effects.TryDropPowerOrb(Origin), "%20 tutmazsa düşmez");
            effects.Roll = () => 0.01f;
            var orb = effects.TryDropPowerOrb(Origin + Vector2.right * 3f);
            Assert.IsNotNull(orb);
            created.Add(orb.gameObject);
            Assert.IsFalse(orb.TryCollect(), "Uzaktayken alınmaz");
            player.transform.position = orb.transform.position;
            Assert.IsTrue(orb.TryCollect());
            Assert.AreEqual(0, effects.LastPowerOrbKind, "Roll 0.01: hasar güçlenmesi");
            Assert.IsTrue(effects.IsBoosted(EquipmentEffects.PowerOrbKey));
        }
    }
}
