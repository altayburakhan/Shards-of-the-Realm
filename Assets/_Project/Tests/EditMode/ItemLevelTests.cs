using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Eşya seviyesi: tier eklemeleri bulunduğu bölüme göre ölçeklenir (ItemLevel).</summary>
    public class ItemLevelTests
    {
        private static EquipmentDefinition Sword()
        {
            var item = ScriptableObject.CreateInstance<EquipmentDefinition>();
            item.displayName = "Deneme Kılıcı";
            item.modifiers.Add(StatModifier.Add(PlayerStat.AttackDamage, 3f));
            item.tiers[(int)EquipmentTier.Blue].modifiers.Add(StatModifier.Add(PlayerStat.AttackDamage, 12f));
            item.tiers[(int)EquipmentTier.Blue].modifiers.Add(StatModifier.Multiply(PlayerStat.AttackSpeed, 1.5f));
            return item;
        }

        [Test]
        public void Scale_GrowsWithLevel_FullFromFullLevel()
        {
            Assert.AreEqual(ItemLevel.Floor, ItemLevel.Scale(0), 1e-4f);
            Assert.Less(ItemLevel.Scale(2), ItemLevel.Scale(10));
            Assert.AreEqual(1f, ItemLevel.Scale(ItemLevel.Full), 1e-4f);
            Assert.AreEqual(1f, ItemLevel.Scale(30), 1e-4f, "sonrası sabit");
        }

        [Test]
        public void TierBonus_Scales_BaseValuesDoNot()
        {
            var item = Sword();
            try
            {
                var low = item.ModifiersFor(EquipmentTier.Blue, 1);
                Assert.AreEqual(3f, low[0].value, "temel değer ölçeklenmez");
                Assert.AreEqual(Mathf.Round(12f * ItemLevel.Scale(1)), low[1].value, "tier eklemesi ölçeklenir, tam sayı kalır");
                Assert.AreEqual(1f + 0.5f * ItemLevel.Scale(1), low[2].value, 1e-4f, "çarpanın değişimi ölçeklenir");
                var full = item.ModifiersFor(EquipmentTier.Blue, ItemLevel.Full);
                Assert.AreEqual(12f, full[1].value);
                Assert.AreEqual(12f, item.ModifiersFor(EquipmentTier.Blue)[1].value, "seviyesiz parça tam güç");
                Assert.AreEqual(1f, ItemLevel.Apply(StatModifier.Add(PlayerStat.MaxHealth, 1f), 0).value, "sıfırlanmaz");
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void Level_FollowsItem_ThroughPickupBagAndEquip_AndShowsInTooltip()
        {
            var item = Sword();
            item.weaponSprite = Sprite.Create(new Texture2D(4, 4), new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            var player = new GameObject("Player", typeof(Gameplay.Animation.EquipmentRig));
            var ground = new GameObject("Pickup", typeof(BoxCollider2D));
            try
            {
                var equipment = player.AddComponent<PlayerEquipment>();
                var bag = player.AddComponent<EquipmentBag>();
                var pickup = ground.AddComponent<EquipmentPickup>();
                pickup.SetItem(item, EquipmentTier.Blue, 3);
                pickup.Interact(player);
                Assert.AreEqual(3, bag[0].level, "çantaya seviyesiyle girer");
                bag.EquipFrom(0);
                Assert.AreEqual(3, equipment.WeaponLevel, "seviyesiyle takılır");

                var text = EquipmentPanel.Describe(item, EquipmentTier.Blue, 3);
                StringAssert.Contains("Seviye 3", text);
                StringAssert.Contains("Hasar +" + Mathf.Round(12f * ItemLevel.Scale(3)), text);
                StringAssert.DoesNotContain("Seviye", EquipmentPanel.Describe(item, EquipmentTier.White, 3), "beyazda seviye yazmaz");
            }
            finally
            {
                Object.DestroyImmediate(ground);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(item.weaponSprite.texture);
                Object.DestroyImmediate(item.weaponSprite);
                Object.DestroyImmediate(item);
            }
        }
    }
}
