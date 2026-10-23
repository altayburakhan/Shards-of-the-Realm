using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MainMenuTests
    {
        private const string TestRoot = "Assets/_Project/__MainMenuBuilderTest";

        [TearDown]
        public void Cleanup() => AssetDatabase.DeleteAsset(TestRoot);

        [Test]
        public void ClassCatalog_OnlyUnlockedClassCanBeSelected()
        {
            Assert.IsFalse(ClassCatalog.Select("mage"));
            Assert.IsFalse(ClassCatalog.Select("yok"));
            Assert.IsTrue(ClassCatalog.Select(PlayerUpgrades.WarriorClassId));
            Assert.AreEqual(PlayerUpgrades.WarriorClassId, ClassCatalog.SelectedClassId);
        }

        [Test]
        public void BuiltMenu_StartOpensClassSelect_OnlyWarriorPlayable()
        {
            MainMenuSceneBuilder.Build(TestRoot);
            var menu = Object.FindAnyObjectByType<MainMenuScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(menu);
            Assert.IsNotNull(menu.GetComponentInParent<Canvas>().GetComponent<UnityEngine.UI.GraphicRaycaster>(), "Butonlar tıklanabilmeli");
            Assert.IsNotNull(Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>());
            Assert.AreEqual(CharacterCreationSceneBuilder.ScenePath(TestRoot), menu.GameScenePath, "sınıf seçilince karakter yaratma");
            var cursor = Object.FindAnyObjectByType<SceneCursor>();
            Assert.IsNotNull(cursor?.Texture, "menüde PixelLab imleci");
            Assert.AreEqual(CursorBuilder.MenuHotspot, cursor.Hotspot);

            Assert.IsTrue(menu.IsMainShown);
            Assert.IsTrue(menu.HasFade, "Geçişler kararmayla yapılmalı");
            Assert.IsFalse(menu.IsFading);
            menu.ShowClassSelect();
            Assert.IsTrue(menu.IsClassSelectShown);
            Assert.IsFalse(menu.IsMainShown);

            Assert.AreEqual(ClassCatalog.All.Length, menu.ClassCardCount);
            Assert.IsTrue(menu.IsCardClickable(0));
            Assert.IsFalse(menu.IsCardClickable(1));
            StringAssert.Contains("Yakında", menu.CardLabel(1));
            Assert.IsFalse(menu.ChooseClass(1), "Kilitli sınıf oyunu başlatmamalı");
            Assert.IsTrue(menu.ChooseClass(0));
        }
    }
}
