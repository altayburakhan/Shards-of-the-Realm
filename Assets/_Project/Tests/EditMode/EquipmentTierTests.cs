using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EquipmentTierTests
    {
        [Test]
        public void Roll_FollowsTheRoomBrackets()
        {
            int[] Counts(int room)
            {
                var counts = new int[EquipmentTiers.Count];
                for (var seed = 0UL; seed < 4000UL; seed++)
                {
                    var tier = EquipmentTierOdds.Roll(room, seed);
                    Assert.AreEqual(tier, EquipmentTierOdds.Roll(room, seed), "Aynı seed aynı tier");
                    counts[(int)tier]++;
                }
                return counts;
            }
            const float rolls = 4000f;
            var first = Counts(2);
            Assert.AreEqual(0.85f, first[0] / rolls, 0.03f, "1-2: beyaz %85");
            Assert.AreEqual(0, first[3] + first[4], "1-2: mor ve turuncu yok");
            var second = Counts(3);
            Assert.AreEqual(0.7f, second[0] / rolls, 0.03f, "3-4: beyaz %70");
            Assert.AreEqual(0, second[3] + second[4], "3-4: mor ve turuncu yok");
            var fifth = Counts(5);
            Assert.AreEqual(0.55f, fifth[0] / rolls, 0.03f, "5-6: beyaz %55");
            Assert.AreEqual(0, fifth[4], "5-6: turuncu yok");
            Assert.AreEqual(0.35f, Counts(8)[0] / rolls, 0.03f, "7-8: beyaz %35");
            var ninth = Counts(9);
            Assert.AreEqual(0, ninth[0], "9. bölümden sonra beyaz yok");
            Assert.AreEqual(0.1f, ninth[3] / rolls, 0.02f, "9-12: mor %10");
            Assert.Greater(ninth[4], 0, "9-12: turuncu düşebilir");
            var deep = Counts(17);
            Assert.AreEqual(0, deep[0], "17+: beyaz yok");
            Assert.AreEqual(0.12f, deep[4] / rolls, 0.02f, "17+: turuncu %12");
        }

        [Test]
        public void NoSource_GivesPurpleOrOrangeTooEarly()
        {
            for (var seed = 0UL; seed < 1000UL; seed++)
            {
                for (var room = 1; room < EquipmentTierOdds.FirstOrangeRoom; room++)
                {
                    var max = room < EquipmentTierOdds.FirstPurpleRoom ? EquipmentTier.Blue : EquipmentTier.Purple;
                    Assert.LessOrEqual((int)EquipmentTierOdds.RollReward(room, seed, RewardGrade.Great, 5f), (int)max, "büyük ödül + Kamp şansı");
                    Assert.LessOrEqual((int)EquipmentTierOdds.RollCursed(room, seed), (int)max, "lanetli sandık");
                }
            }
        }

        [Test]
        public void Luck_MakesBetterTiersMoreLikely()
        {
            int NonWhite(float luck)
            {
                var count = 0;
                for (var seed = 0UL; seed < 2000UL; seed++)
                    if (EquipmentTierOdds.Roll(5, seed, luck) != EquipmentTier.White)
                        count++;
                return count;
            }
            Assert.Greater(NonWhite(1f), NonWhite(0f));
        }

        [Test]
        public void Luck_EmptiesLowerTierFirst()
        {
            var base3 = EquipmentTierOdds.WeightsFor(3);
            var half = EquipmentTierOdds.Shift(base3, 0.5f);
            Assert.AreEqual(base3[0] * 0.5f, half[0], 0.001f, "0.5: beyazın yarısı yeşile");
            for (var i = 2; i < base3.Length; i++)
                Assert.AreEqual(base3[i], half[i], "luck 1'e kadar mavi ve üstü değişmez");
            var past = EquipmentTierOdds.Shift(base3, 1.5f);
            Assert.AreEqual(0f, past[0], "1'den sonra beyaz yok");
            Assert.AreEqual((base3[0] + base3[1]) * 0.5f, past[1], 0.001f, "yeşilin yarısı maviye");
            Assert.AreEqual(base3[3], past[3], "mor 2'ye kadar değişmez");
            Assert.AreEqual(70f, EquipmentTierOdds.WeightsFor(3)[0], "dilim tablosu bozulmaz");
        }

        [Test]
        public void RewardLuck_GrowsWithRoom_GreatIsAtLeastGreen()
        {
            foreach (var grade in new[] { RewardGrade.Small, RewardGrade.Guaranteed, RewardGrade.Great })
            {
                for (var room = 2; room <= 30; room++)
                    Assert.GreaterOrEqual(EquipmentTierOdds.RewardLuck(room, grade), EquipmentTierOdds.RewardLuck(room - 1, grade));
                Assert.Greater(EquipmentTierOdds.RewardLuck(24, grade), EquipmentTierOdds.RewardLuck(1, grade));
            }
            Assert.Less(EquipmentTierOdds.RewardLuck(5, RewardGrade.Small), EquipmentTierOdds.RewardLuck(5, RewardGrade.Guaranteed));
            Assert.Less(EquipmentTierOdds.RewardLuck(5, RewardGrade.Guaranteed), EquipmentTierOdds.RewardLuck(5, RewardGrade.Great));

            var early = EquipmentTierOdds.RewardWeights(3, RewardGrade.Guaranteed);
            Assert.Greater(early[1], early[0], "erken garanti parça: çoğunlukla yeşil");
            Assert.AreEqual(EquipmentTierOdds.WeightsFor(3)[2], early[2], 0.001f, "erken ödül maviyi artırmaz");
            var mid = EquipmentTierOdds.RewardWeights(11, RewardGrade.Guaranteed);
            Assert.AreEqual(0f, mid[0], 0.001f, "11. bölümde garanti parça beyaz değil");
            Assert.Greater(mid[2], EquipmentTierOdds.WeightsFor(11)[2], "11. bölümde mavi şansı artar");
            var late = EquipmentTierOdds.RewardWeights(24, RewardGrade.Guaranteed);
            Assert.Greater(late[2], late[1], "24. bölümde garanti parça çoğunlukla mavi");

            for (var seed = 0UL; seed < 500UL; seed++)
                Assert.AreNotEqual(EquipmentTier.White, EquipmentTierOdds.RollReward(1, seed, RewardGrade.Great));
        }

        [Test]
        public void TierModifiers_AddToBaseValues_AndShowInTooltip()
        {
            var item = ScriptableObject.CreateInstance<EquipmentDefinition>();
            try
            {
                item.displayName = "Deneme Kılıcı";
                item.modifiers.Add(new StatModifier { stat = PlayerStat.AttackDamage, operation = StatOperation.Add, value = 2f });
                Assert.AreEqual(EquipmentTiers.Count, item.tiers.Length);
                item.tiers[(int)EquipmentTier.Blue].modifiers.Add(
                    new StatModifier { stat = PlayerStat.AttackDamage, operation = StatOperation.Add, value = 3f });

                Assert.AreEqual(1, item.ModifiersFor(EquipmentTier.White).Count);
                Assert.AreEqual(2, item.ModifiersFor(EquipmentTier.Blue).Count, "Mavi tierin eklemesi de işlenir");

                var text = EquipmentPanel.Describe(item, EquipmentTier.Blue);
                StringAssert.DoesNotContain("Mavi tier", text, "Tier yazılmaz, renginden anlaşılır");
                StringAssert.Contains("Hasar +3", text);
                StringAssert.Contains(ColorUtility.ToHtmlStringRGB(EquipmentTiers.ColorOf(EquipmentTier.Blue)), text);
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void TierGlowStyle_GrowsWithTier()
        {
            var green = TierGlow.StyleOf(EquipmentTier.Green);
            var blue = TierGlow.StyleOf(EquipmentTier.Blue);
            var purple = TierGlow.StyleOf(EquipmentTier.Purple);
            var orange = TierGlow.StyleOf(EquipmentTier.Orange);
            Assert.AreEqual(0, green.glowWidth);
            Assert.AreEqual(0f, green.shinePeriod);
            Assert.Greater(blue.glowWidth, green.glowWidth);
            Assert.Greater(blue.shinePeriod, 0f);
            Assert.IsTrue(purple.flicker);
            Assert.Greater(purple.sparkles, 0);
            Assert.IsTrue(blue.glint, "mavide pırıltı");
            Assert.IsTrue(orange.embers, "turuncuda közler");
            Assert.AreEqual(0, orange.sparkles, "turuncuda yıldız yok: mordan farklı");
            Assert.Greater(orange.glowAlpha, purple.glowAlpha, "turuncu mordan güçlü");
            Assert.Less(orange.shinePeriod, purple.shinePeriod, "turuncuda şerit daha sık");
            Assert.IsNotNull(TierGlow.LoadMaterial(), "Resources/TierAura malzemesi");
            Assert.AreEqual("Shards/SpriteTierAura", TierGlow.LoadMaterial().shader.name);
        }

        [Test]
        public void TierGlow_FromGreenUp_NotOnWhiteOrWooden()
        {
            var iron = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>("Assets/_Project/Data/Equipment/iron_sword.asset");
            var wooden = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>("Assets/_Project/Data/Equipment/wooden_sword.asset");
            Assert.IsFalse(TierGlow.Shows(iron, EquipmentTier.White), "Beyazda aura yok");
            Assert.IsTrue(TierGlow.Shows(iron, EquipmentTier.Green));
            Assert.IsTrue(TierGlow.Shows(iron, EquipmentTier.Orange));
            Assert.IsFalse(TierGlow.Shows(wooden, EquipmentTier.Orange), "Tahtada aura yok");

            var go = new GameObject("Pickup", typeof(BoxCollider2D));
            var iconGo = new GameObject("Icon", typeof(SpriteRenderer));
            iconGo.transform.SetParent(go.transform, false);
            try
            {
                var pickup = go.AddComponent<EquipmentPickup>();
                pickup.Configure(iconGo.GetComponent<SpriteRenderer>(), null);
                pickup.SetItem(iron, EquipmentTier.Blue);
                var glow = iconGo.GetComponent<TierGlow>();
                Assert.IsTrue(glow.IsShown);
                Assert.AreEqual(EquipmentTiers.ColorOf(EquipmentTier.Blue), glow.GlowColor);
                var icon = iconGo.GetComponent<SpriteRenderer>();
                Assert.IsTrue(glow.Aura.enabled, "kenar ve parıltı");
                Assert.IsTrue(glow.Shine.enabled, "mavide ışık şeridi");
                Assert.AreEqual(icon.sortingOrder, glow.Aura.sortingOrder, "aynı çizim sırası");
                Assert.Greater(glow.Aura.transform.position.z, icon.transform.position.z, "aura arkada");
                Assert.Less(glow.Shine.transform.position.z, icon.transform.position.z, "şerit önde");
                Assert.AreEqual(1, glow.SparkleCount, "mavide tek pırıltı (PixelLab)");
                pickup.SetItem(iron, EquipmentTier.Orange);
                Assert.AreEqual(1, glow.SparkleCount, "turuncuda yalnızca közler");
                var effects = TierEffects.Current;
                Assert.IsNotNull(effects, "Resources/TierEffects");
                Assert.Greater(effects.sparkles.Length, 0);
                Assert.Greater(effects.embers.Length, 0);
                Assert.Greater(effects.glint.Length, 0);

                pickup.SetItem(iron, EquipmentTier.Green);
                Assert.IsTrue(glow.Aura.enabled);
                Assert.IsFalse(glow.Shine.enabled, "yeşilde yalnızca kenar");

                pickup.SetItem(iron, EquipmentTier.White);
                Assert.IsFalse(glow.IsShown);
                Assert.IsFalse(glow.Aura.enabled);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Pickup_ShowsTierColor_AndSwapKeepsEachTier()
        {
            var iron = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>("Assets/_Project/Data/Equipment/iron_sword.asset");
            var gold = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>("Assets/_Project/Data/Equipment/gold_sword.asset");
            var player = new GameObject("Player", typeof(EquipmentRig));
            var ground = new GameObject("Pickup", typeof(BoxCollider2D));
            try
            {
                var equipment = player.AddComponent<PlayerEquipment>();
                equipment.Equip(gold, EquipmentTier.Purple);
                Assert.AreEqual(EquipmentTier.Purple, equipment.WeaponTier);

                var pickup = ground.AddComponent<EquipmentPickup>();
                pickup.SetItem(iron, EquipmentTier.Green);
                StringAssert.Contains(ColorUtility.ToHtmlStringRGB(EquipmentTiers.ColorOf(EquipmentTier.Green)), pickup.PromptText);
                StringAssert.Contains(iron.displayName, pickup.PromptText);

                pickup.Interact(player);
                Assert.AreSame(iron, equipment.Weapon);
                Assert.AreEqual(EquipmentTier.Green, equipment.WeaponTier, "Yerdekinin tieriyle takılır");
                Assert.AreSame(gold, pickup.Item, "Eldeki yere bırakılır");
                Assert.AreEqual(EquipmentTier.Purple, pickup.Tier, "Kendi tieriyle");
            }
            finally
            {
                Object.DestroyImmediate(ground);
                Object.DestroyImmediate(player);
            }
        }
    }
}
