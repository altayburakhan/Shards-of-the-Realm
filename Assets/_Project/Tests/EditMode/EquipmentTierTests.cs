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
        public void Roll_OnlyWhiteInTheFirstEightRooms_ThenAllTiers()
        {
            var seen = new bool[EquipmentTiers.Count];
            for (var seed = 0UL; seed < 2000UL; seed++)
            {
                for (var room = 1; room <= EquipmentTierOdds.WhiteOnlyRooms; room++)
                    Assert.AreEqual(EquipmentTier.White, EquipmentTierOdds.Roll(room, seed), $"bölüm {room}");
                var tier = EquipmentTierOdds.Roll(EquipmentTierOdds.WhiteOnlyRooms + 1, seed);
                Assert.AreEqual(tier, EquipmentTierOdds.Roll(EquipmentTierOdds.WhiteOnlyRooms + 1, seed), "Aynı seed aynı tier");
                seen[(int)tier] = true;
            }
            CollectionAssert.AreEqual(new[] { true, true, true, true, true }, seen, "Sonra beş tier de düşebilir");
        }

        [Test]
        public void Luck_MakesBetterTiersMoreLikely()
        {
            int NonWhite(float luck)
            {
                var count = 0;
                for (var seed = 0UL; seed < 2000UL; seed++)
                    if (EquipmentTierOdds.Roll(10, seed, luck) != EquipmentTier.White)
                        count++;
                return count;
            }
            Assert.Greater(NonWhite(1f), NonWhite(0f));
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
                StringAssert.Contains("Mavi tier", text);
                StringAssert.Contains("Hasar +3", text);
                StringAssert.Contains(ColorUtility.ToHtmlStringRGB(EquipmentTiers.ColorOf(EquipmentTier.Blue)), text);
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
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
                var layers = iconGo.GetComponentsInChildren<SpriteRenderer>();
                Assert.AreEqual(1 + TierGlow.Layers.Length, layers.Length, "İki katman aura");
                Assert.Less(layers[1].sortingOrder, iconGo.GetComponent<SpriteRenderer>().sortingOrder, "Eşyanın arkasında");

                pickup.SetItem(iron, EquipmentTier.White);
                Assert.IsFalse(glow.IsShown);
                Assert.IsFalse(layers[1].enabled);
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
