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
            Assert.AreEqual(InventoryStyle.RarityOf(false, Color.red), InventoryStyle.RarityOf(false, Color.green), "Tier'siz parça hep bronz");
            var faded = InventoryStyle.RarityOf(true, Color.green);
            Assert.Less(faded.g - faded.r, 1f, "Tier rengi soluk (griye çekilir)");

            System.Func<string, EquipmentDefinition> load = id =>
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>($"Assets/_Project/Data/Equipment/{id}.asset");
            Assert.IsTrue(InventoryStyle.IsTilted(load("wooden_sword")), "Kılıç çapraz");
            Assert.IsFalse(InventoryStyle.IsTilted(load("iron_shield")), "Kalkan dik");
        }
    }
}
