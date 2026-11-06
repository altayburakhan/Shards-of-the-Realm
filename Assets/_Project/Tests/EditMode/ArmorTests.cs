using System.Reflection;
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

        [Test]
        public void WarriorArmor_HasALayerForEveryNonRollFrame_Readable()
        {
            var layers = ClassArmor.Warrior;
            Assert.IsNotNull(layers);
            var bodyFrames = AssetDatabase.FindAssets("t:Sprite", new[] { SandboxSceneBuilder.BodyFramesFolder.TrimEnd('/') });
            var rolls = AssetDatabase.FindAssets("body_roll t:Sprite", new[] { SandboxSceneBuilder.BodyFramesFolder.TrimEnd('/') });
            Assert.AreEqual(bodyFrames.Length - rolls.Length, layers.Length, "Takla dışındaki her kareye bir katman");
            foreach (var frame in layers)
                Assert.IsTrue(frame.texture.isReadable, frame.name);
        }

        [Test]
        public void WornArmor_NeverChangesTheLook_OnlyItsStatsApply()
        {
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            try
            {
                var look = player.GetComponent<CharacterLook>();
                var equipment = player.GetComponent<PlayerEquipment>();
                typeof(CharacterLook).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(look, null);
                look.Apply(new CharacterAppearance());
                Assert.IsTrue(look.HasArmor, "Sınıfın sabit zırhı");
                var body = look.Body;
                var plain = body.sprite;
                Assert.IsNotNull(look.ArmorFor(plain), "Bu karenin zırh katmanı var");

                equipment.Equip(Chainmail(), EquipmentTier.Blue);
                Assert.AreSame(Chainmail(), equipment.Armor);
                Assert.AreEqual(EquipmentTier.Blue, equipment.ArmorTier);
                Assert.AreSame(plain, body.sprite, "Takılan zırh görünüşü değiştirmez");
                equipment.UnequipArmor();
                Assert.IsNull(equipment.Armor);
                Assert.IsTrue(look.HasArmor, "Çıkarınca da sabit zırh kalır");

                // Yapıştırma: katmanın dolu pikselleri gövdeninkilerin yerine geçer, boşları gövdeyi bırakır.
                var pixels = new[] { new Color32(1, 1, 1, 255), new Color32(2, 2, 2, 255), new Color32(0, 0, 0, 0) };
                var top = new[] { new Color32(9, 9, 9, 255), new Color32(0, 0, 0, 0), new Color32(7, 7, 7, 200) };
                SpriteRecolor.PasteOver(pixels, top);
                Assert.AreEqual(new Color32(9, 9, 9, 255), pixels[0]);
                Assert.AreEqual(new Color32(2, 2, 2, 255), pixels[1], "Zırhın olmadığı yerde gövde");
                Assert.AreEqual(new Color32(7, 7, 7, 200), pixels[2]);
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [TestCase("gambeson")]
        [TestCase("leather_cuirass")]
        [TestCase("chainmail")]
        [TestCase("studded_leather")]
        [TestCase("ring_mail")]
        [TestCase("scale_mail")]
        [TestCase("brigandine")]
        [TestCase("breastplate")]
        [TestCase("plate_armor")]
        [TestCase("knight_armor")]
        [TestCase("shadow_armor")]
        [TestCase("dragonscale_armor")]
        [TestCase("crystal_armor")]
        public void Armor_IsValid_HasIcon_AndDrops(string id)
        {
            var armor = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));
            Assert.IsNotNull(armor, id);
            Assert.AreEqual(EquipmentSlot.Armor, armor.slot);
            Assert.IsTrue(armor.IsValid);
            Assert.IsNotNull(armor.armorIcon, "Yerde ve menüde görünen resmi");
            Assert.IsNotEmpty(armor.modifiers);
            StringAssert.Contains(AssetDatabase.AssetPathToGUID(EquipmentBuilder.AssetPath(id)),
                System.IO.File.ReadAllText("Assets/_Project/Scenes/Dungeon.unity"), "Düşme havuzunda");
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
