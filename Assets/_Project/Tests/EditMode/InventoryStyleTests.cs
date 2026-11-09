using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests.EditMode
{
    public class InventoryStyleTests
    {
        [Test]
        public void Gradient_FadesUp_RaritiesAreFaded_AndOnlyWeaponsTilt()
        {
            var gradient = InventoryStyle.Gradient.texture;
            Assert.Greater(gradient.GetPixel(0, 0).a, 0.9f, "Renk geçişi altta tam");
            Assert.Less(gradient.GetPixel(0, gradient.height - 1).a, 0.05f, "Üstte sönük");
            Assert.AreSame(InventoryStyle.Gradient, InventoryStyle.Gradient, "Bir kez üretilir");
            Assert.AreEqual(InventoryStyle.RarityOf(false, Color.red), InventoryStyle.RarityOf(false, Color.green), "Tier'siz parça hep efsane renginde");
            Assert.AreNotEqual(InventoryStyle.RarityOf(true, EquipmentTiers.ColorOf(EquipmentTier.White)), InventoryStyle.RarityOf(false, Color.white),
                "Efsane beyaz tierle karışmaz");
            var faded = InventoryStyle.RarityOf(true, Color.green);
            Assert.Less(faded.g - faded.r, 1f, "Tier rengi soluk (griye çekilir)");

            System.Func<string, EquipmentDefinition> load = id =>
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>($"Assets/_Project/Data/Equipment/{id}.asset");
            Assert.IsTrue(InventoryStyle.IsTilted(load("wooden_sword")), "Kılıç çapraz");
            Assert.IsFalse(InventoryStyle.IsTilted(load("iron_shield")), "Kalkan dik");
        }

        [Test]
        public void MenuArt_IsThere_AndTiledArtHasBorders()
        {
            foreach (var name in new[] { "menu_corner", "menu_crest", "inv_ring_l", "inv_ring_s", "inv_disc_s", "inv_glow_l", "inv_glyph_ring", "inv_glyph_necklace" })
                Assert.IsNotNull(InventoryStyle.Art(name), name);
            foreach (var name in new[] { "menu_window", "menu_panel", "menu_chamfer", "menu_gloss", "inv_cell_frame" })
                Assert.AreNotEqual(Vector4.zero, InventoryStyle.Art(name).border, name + " dilimli");
        }

        [Test]
        public void Accessories_AreSmall_AndAtTheBottom()
        {
            foreach (GameMenu.DollSlot slot in System.Enum.GetValues(typeof(GameMenu.DollSlot)))
            {
                if (GameMenu.IsAccessory(slot))
                {
                    Assert.Less(GameMenu.DollSizeOf(slot), GameMenu.DollSizeOf(GameMenu.DollSlot.Armor), slot + " küçük");
                    foreach (GameMenu.DollSlot main in System.Enum.GetValues(typeof(GameMenu.DollSlot)))
                    {
                        if (!GameMenu.IsAccessory(main))
                            Assert.Less(GameMenu.DollPosition(slot).y, GameMenu.DollPosition(main).y, slot + " en altta");
                    }
                }
            }
        }
    }
}
