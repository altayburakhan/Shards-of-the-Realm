using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Appearance;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ArmorTests
    {
        private static EquipmentDefinition Chainmail() =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath("chainmail"));

        [TestCase("gambeson")]
        [TestCase("leather_cuirass")]
        [TestCase("chainmail")]
        public void Armor_HasALayerForEveryNonRollFrame_Readable(string id)
        {
            var armor = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));
            Assert.IsNotNull(armor);
            Assert.AreEqual(EquipmentSlot.Armor, armor.slot);
            Assert.IsTrue(armor.IsValid);
            Assert.IsNotNull(armor.armorIcon, "Yerde ve menüde görünen resmi");
            var bodyFrames = AssetDatabase.FindAssets("t:Sprite", new[] { SandboxSceneBuilder.BodyFramesFolder.TrimEnd('/') });
            var rolls = AssetDatabase.FindAssets("body_roll t:Sprite", new[] { SandboxSceneBuilder.BodyFramesFolder.TrimEnd('/') });
            Assert.AreEqual(bodyFrames.Length - rolls.Length, armor.armorFrames.Length, "Takla dışındaki her kareye bir katman");
            foreach (var frame in armor.armorFrames)
                Assert.IsTrue(frame.texture.isReadable, frame.name);
        }

        [Test]
        public void WearingArmor_PastesTheLayerOnTheBody_TakingItOffRestores()
        {
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            try
            {
                var look = player.GetComponent<CharacterLook>();
                var equipment = player.GetComponent<PlayerEquipment>();
                var body = look.Body;
                look.Apply(new CharacterAppearance());
                var plain = body.sprite;

                var armor = Chainmail();
                equipment.Equip(armor, EquipmentTier.Blue);
                Assert.AreSame(armor, equipment.Armor);
                Assert.AreEqual(EquipmentTier.Blue, equipment.ArmorTier);
                Assert.IsTrue(look.HasArmor);
                Assert.AreNotSame(plain, body.sprite, "Zırhlı kopya");
                Assert.AreEqual(plain.name, body.sprite.name, "Kare adı korunur (saç, soketler)");

                Assert.IsNotNull(look.ArmorFor(body.sprite), "Bu karenin zırh katmanı var");

                // Yapıştırma: katmanın dolu pikselleri gövdeninkilerin yerine geçer, boşları gövdeyi bırakır.
                var pixels = new[] { new Color32(1, 1, 1, 255), new Color32(2, 2, 2, 255), new Color32(0, 0, 0, 0) };
                var top = new[] { new Color32(9, 9, 9, 255), new Color32(0, 0, 0, 0), new Color32(7, 7, 7, 200) };
                SpriteRecolor.PasteOver(pixels, top);
                Assert.AreEqual(new Color32(9, 9, 9, 255), pixels[0]);
                Assert.AreEqual(new Color32(2, 2, 2, 255), pixels[1], "Zırhın olmadığı yerde gövde");
                Assert.AreEqual(new Color32(7, 7, 7, 200), pixels[2]);

                equipment.UnequipArmor();
                Assert.IsNull(equipment.Armor);
                Assert.IsFalse(look.HasArmor);
                Assert.IsNull(look.ArmorFor(body.sprite));
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void ArmorOnTheGround_ShowsItsIcon_AndSwapsWithTheWornOne()
        {
            var armor = Chainmail();
            Assert.AreSame(armor.armorIcon, EquipmentPickup.IconOf(armor));
            Assert.IsTrue(TierGlow.Shows(armor, EquipmentTier.Orange), "Kılıç ve kalkan gibi yerde tier rengi görünür");
        }
    }
}
