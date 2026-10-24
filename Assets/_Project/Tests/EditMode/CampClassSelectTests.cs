using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class CampClassSelectTests
    {
        [Test]
        public void CampButton_AsksClassFirst_ThenOpensCamp()
        {
            var go = new GameObject("Menu", typeof(RectTransform));
            try
            {
                var menu = go.AddComponent<MainMenuScreen>();
                menu.Bind("Assets/Creation.unity");
                menu.SetCampScene("Assets/Camp.unity");

                menu.ShowClassSelect(MainMenuScreen.ClassSelectFor.Camp);
                Assert.IsTrue(menu.IsClassSelectShown);
                Assert.AreEqual(MainMenuScreen.CampTitle, menu.ClassTitle);
                Assert.AreEqual("Assets/Camp.unity", menu.SceneAfterClass, "Sınıf seçilince Kamp açılır");

                menu.ShowClassSelect();
                Assert.AreEqual(MainMenuScreen.AdventureTitle, menu.ClassTitle);
                Assert.AreEqual("Assets/Creation.unity", menu.SceneAfterClass, "Başla: karakter yaratma");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Catalog_ForClass_FallsBackToFirst()
        {
            var warrior = ScriptableObject.CreateInstance<MetaUpgradeCatalog>();
            var mage = ScriptableObject.CreateInstance<MetaUpgradeCatalog>();
            mage.classId = "mage";
            try
            {
                var catalogs = new[] { warrior, mage };
                Assert.AreSame(mage, MetaUpgradeCatalog.ForClass(catalogs, "mage"));
                Assert.AreSame(warrior, MetaUpgradeCatalog.ForClass(catalogs, PlayerUpgrades.WarriorClassId));
                Assert.AreSame(warrior, MetaUpgradeCatalog.ForClass(catalogs, "ranger"), "Ağacı olmayan sınıf ilkini görür");
                Assert.IsNull(MetaUpgradeCatalog.ForClass(new MetaUpgradeCatalog[0], "mage"));
            }
            finally
            {
                Object.DestroyImmediate(warrior);
                Object.DestroyImmediate(mage);
            }
        }
    }
}
