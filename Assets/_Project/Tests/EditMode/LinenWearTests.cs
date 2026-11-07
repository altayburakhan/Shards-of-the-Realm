using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Keten takımı (Ekipman_Listesi.txt): Gambeson'un dolgusu, Keten Eldiven'in Serisi, Keten Ayakkabı, takım bonusu.</summary>
    public class LinenWearTests : EquipmentEffectTestBase
    {
        private float now;

        private WearEffects Wear(GameObject player)
        {
            var wear = player.GetComponent<WearEffects>() ?? player.AddComponent<WearEffects>();
            typeof(WearEffects).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(wear, null);
            wear.Clock = () => now;
            wear.Roll = () => 0f;
            return wear;
        }

        private static void Invoke(WearEffects wear, string method, params object[] args) =>
            typeof(WearEffects).GetMethod(method, System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(wear, args);

        [Test]
        public void WearSets_ArmorNeedsBootsAndGloves_OthersNeedArmor()
        {
            Assert.IsTrue(WearSets.IsActive("gambeson", "gambeson", "linen_shoes", "linen_gloves"));
            Assert.IsFalse(WearSets.IsActive("gambeson", "gambeson", "linen_shoes", null));
            Assert.IsTrue(WearSets.IsActive("linen_gloves", "gambeson", null, "linen_gloves"));
            Assert.IsFalse(WearSets.IsActive("linen_gloves", "chainmail", null, "linen_gloves"));
            Assert.IsTrue(WearSets.IsActive("iron_boots", "breastplate", "iron_boots", null), "Göğüslük Demir'le");
        }

        [Test]
        public void Padding_FillsAfterQuietSeconds_ReducesNextHit()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("gambeson"), EquipmentTier.Orange);
            var wear = Wear(player);
            now = 10f;
            Invoke(wear, "PaddingOnHurt");
            now = 12f;
            Assert.IsFalse(wear.PaddingFull, "Turuncu: 3 sn sonra dolar");
            Assert.AreEqual(20, wear.Filter(new DamageInfo(20, Vector2.down)).Amount);
            now = 13f;
            Assert.IsTrue(wear.PaddingFull);
            Assert.AreEqual(12, wear.Filter(new DamageInfo(20, Vector2.down)).Amount, "Turuncu: 8 azaltır");
            Assert.IsFalse(wear.PaddingFull, "Emince boşalır");
            Assert.AreEqual(5, wear.Filter(new DamageInfo(5, Vector2.down)).Amount, "Boş dolgu azaltmaz");
        }

        [Test]
        public void Streak_BuildsOnConsecutiveHits_ResetsAfterPause_DoubleHitsWhenFull()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("linen_gloves"), EquipmentTier.Orange);
            var wear = Wear(player);
            var enemy = Enemy(Origin + Vector2.right);
            for (var i = 0; i < 7; i++)
            {
                now = 1f + i * 0.5f;
                Invoke(wear, "StreakOnHit", enemy, Vector2.right, 10);
            }
            Assert.AreEqual(5, wear.Streak, "En fazla 5");
            Assert.IsTrue(wear.StreakFull);
            Assert.Less(enemy.Current, enemy.Max, "Dolu Seri: ikinci vuruş (zar 0)");
            now += 2f;
            wear.Tick();
            Assert.AreEqual(0, wear.Streak, "Ara verince söner");
        }

        [Test]
        public void WearSet_StreakFillsPadding_OnlyWithGambeson()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("linen_gloves"), EquipmentTier.Orange);
            var wear = Wear(player);
            Assert.AreEqual(0f, equipment.WearSetEffect(EquipmentEffect.WearSetStreakPaddingEarly), "Gambeson yokken takım yok");
            equipment.Equip(Load("gambeson"), EquipmentTier.White);
            Assert.GreaterOrEqual(equipment.WearSetEffect(EquipmentEffect.WearSetStreakPaddingEarly), WearEffects.InstantFill);
            Assert.AreEqual(0f, equipment.WearSetEffect(EquipmentEffect.WearSetPaddingPush), "Beyaz Gambeson'da itme yok");
        }

        [Test]
        public void Tooltips_ShowWearSetPartners()
        {
            var text = UI.EquipmentPanel.Describe(Load("gambeson"), EquipmentTier.Orange);
            StringAssert.Contains(Core.Localization.Loc.GetOr("equipment.linen_shoes.name", "linen_shoes"), text);
            StringAssert.Contains(Core.Localization.Loc.GetOr("equipment.gambeson.name", "gambeson"),
                UI.EquipmentPanel.Describe(Load("linen_gloves"), EquipmentTier.Purple));
        }
    }
}
