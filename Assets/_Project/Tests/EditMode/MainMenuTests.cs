using NUnit.Framework;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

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
            Assert.IsFalse(ClassCatalog.Select("ranger"), "Okçu henüz kilitli");
            Assert.IsFalse(ClassCatalog.Select("yok"));
            Assert.IsTrue(ClassCatalog.Select(PlayerUpgrades.MageClassId));
            Assert.AreEqual(PlayerUpgrades.MageClassId, Core.PlayerClasses.Selected, "Oyuncu kurulumu da seçimi görür");
            Assert.IsTrue(ClassCatalog.Select(PlayerUpgrades.WarriorClassId));
            Assert.AreEqual(PlayerUpgrades.WarriorClassId, ClassCatalog.SelectedClassId);
        }

        [Test]
        public void BuiltMenu_StartOpensClassSelect_LockedClassNotPlayable()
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
            Assert.AreEqual("Büyücü", menu.CardLabel(1), "Kartta yalnızca ad");
            StringAssert.Contains(MainMenuScreen.DescriptionHint, menu.ClassDescriptionText);
            menu.ShowClassDescription(0);
            StringAssert.Contains("Kılıç ve kalkan kuşanır", menu.ClassDescriptionText, "Üstüne gelince açıklama");
            StringAssert.Contains(Core.Localization.Loc.Get("class.warrior.feature_title"), menu.ClassDescriptionText,
                "Sınıf özelliği (Gerilim) anlatılır");
            StringAssert.Contains(Core.Localization.Loc.Get("class.controls_title"), menu.ClassDescriptionText, "Kontroller yazar");
            menu.ShowClassDescription(1);
            StringAssert.Contains("Yakında", menu.ClassDescriptionText);
            StringAssert.DoesNotContain(Core.Localization.Loc.Get("class.controls_title"), menu.ClassDescriptionText,
                "Kilitli sınıfta ayrıntı sütunları gizli");
            Assert.IsFalse(menu.ChooseClass(2), "Kilitli sınıf (Okçu) oyunu başlatmamalı");
            Assert.IsTrue(menu.ChooseClass(0));
        }

        [Test]
        public void BuiltMenu_PlaysMusic_FadingIn()
        {
            MainMenuSceneBuilder.Build(TestRoot);
            var music = Object.FindAnyObjectByType<MenuMusic>();
            Assert.IsNotNull(music?.Clip, "ana menüde müzik");
            Assert.AreEqual(AudioClipLoadType.Streaming, music.Clip.loadType, "uzun klip akıtılarak çalınmalı");

            Assert.AreEqual(0f, MenuMusic.FadeVolume(0f, 0.5f));
            Assert.AreEqual(0.25f, MenuMusic.FadeVolume(MenuMusic.FadeInSeconds * 0.5f, 0.5f), 1e-5f);
            Assert.AreEqual(0.5f, MenuMusic.FadeVolume(MenuMusic.FadeInSeconds * 10f, 0.5f));
        }

        [Test]
        public void BuiltMenu_GearOpensVolumeSettings_SlidersSavePrefs()
        {
            var music = AudioPrefs.Music;
            var master = AudioPrefs.Master;
            try
            {
                AudioPrefs.Music = 0.3f;
                MainMenuSceneBuilder.Build(TestRoot);
                var settings = Object.FindAnyObjectByType<MenuSettings>(FindObjectsInactive.Include);
                Assert.IsNotNull(settings?.GearButton.GetComponent<Image>().sprite, "sağ üstte çark");
                Assert.AreEqual(Vector2.one, ((RectTransform)settings.GearButton.transform).anchorMin, "sağ üst köşe");
                Assert.AreEqual(settings.transform.parent.childCount - 1,
                    settings.transform.parent.Find("Fade").GetSiblingIndex(), "kararma en üstte");
                Assert.IsFalse(settings.IsOpen);

                settings.Open();
                Assert.IsTrue(settings.IsOpen);
                Assert.AreEqual(0.3f, settings.MusicSlider.value, 1e-4f, "kaydırıcılar kayıtlı ayarda");
                Assert.IsNotNull(settings.MasterSlider);
                Assert.IsNotNull(settings.EffectsSlider);
                Assert.IsNotNull(settings.EnemiesSlider);
                // Editörde Awake çalışmaz: kaydırıcıları ayarlara o bağlar.
                typeof(MenuSettings).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(settings, null);
                settings.Open();
                settings.MasterSlider.value = 0.5f;
                Assert.AreEqual(0.5f, AudioPrefs.Master, 1e-4f);
                settings.Close();
                Assert.IsFalse(settings.IsOpen);
            }
            finally
            {
                AudioPrefs.Music = music;
                AudioPrefs.Master = master;
            }
        }
    }
}
