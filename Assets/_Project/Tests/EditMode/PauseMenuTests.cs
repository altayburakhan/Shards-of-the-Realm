using NUnit.Framework;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class PauseMenuTests
    {
        private float master, effects, enemies;

        [SetUp]
        public void Remember()
        {
            master = AudioPrefs.Master;
            effects = AudioPrefs.Effects;
            enemies = AudioPrefs.Enemies;
        }

        [TearDown]
        public void Restore()
        {
            AudioPrefs.Master = master;
            AudioPrefs.Effects = effects;
            AudioPrefs.Enemies = enemies;
            Time.timeScale = 1f;
        }

        [Test]
        public void Prefs_AreClampedAndKept_EnemySoundsHaveTheirOwnSlider()
        {
            AudioPrefs.Effects = 1.7f;
            Assert.AreEqual(1f, AudioPrefs.Effects);
            AudioPrefs.Enemies = 0.25f;
            Assert.AreEqual(0.25f, AudioPrefs.Enemies, 1e-4f);
            AudioPrefs.Master = 0.5f;
            Assert.AreEqual(0.5f, AudioListener.volume, 1e-4f, "Ana ses her şeyi kısar");

            Assert.AreEqual(0.25f, SfxPlayer.GroupVolume(SfxId.GoblinDeath), 1e-4f);
            Assert.AreEqual(0.25f, SfxPlayer.GroupVolume(SfxId.BossRoar), 1e-4f);
            Assert.AreEqual(1f, SfxPlayer.GroupVolume(SfxId.SwordSwing), "Oyuncunun sesleri efekt");
            Assert.IsFalse(SfxPlayer.IsEnemySound(SfxId.UiClick));
        }

        [Test]
        public void Esc_OpensThreeButtons_SettingsHasSliders_MainMenuAsksFirst()
        {
            var player = new GameObject("Player", typeof(Health));
            var input = player.AddComponent<BoxCollider2D>();
            var go = new GameObject("Pause", typeof(RectTransform));
            try
            {
                var health = player.GetComponent<Health>();
                health.Configure(10, Faction.Player, 0f);
                AudioPrefs.Effects = 0.4f;
                var menu = go.AddComponent<PauseMenu>();
                menu.Bind(health, input, null, null, null);

                Assert.IsNull(go.transform.Find("SettingsButton"), "Köşede Ayarlar düğmesi yok, menü Esc ile");
                Assert.IsTrue(menu.Open());
                Assert.AreEqual(0f, Time.timeScale, "Oyun durur");
                Assert.IsFalse(input.enabled, "Oyuncu girişi kapalı");
                Assert.IsFalse(menu.IsShowingSettings, "Önce üç düğmeli menü");
                var window = go.transform.Find("Panel/Menu");
                foreach (var name in new[] { "Resume", "Settings", "MainMenu" })
                    Assert.IsNotNull(window.Find(name), name);

                menu.ShowSettings();
                Assert.IsTrue(menu.IsShowingSettings);
                Assert.AreEqual(0.4f, menu.EffectsSlider.value, 1e-4f, "Kaydırıcılar kayıtlı ayarda");
                menu.ShowMenu();
                Assert.IsFalse(menu.IsShowingSettings, "Geri menüye");

                Assert.IsFalse(menu.ReturnToMainMenu(), "İlk basış onay ister");
                Assert.IsTrue(menu.IsConfirmingMainMenu);
                Assert.IsTrue(menu.IsOpen);
                menu.ShowSettings();
                menu.ShowMenu();
                Assert.IsFalse(menu.IsConfirmingMainMenu, "Sayfa değişince onay sıfırlanır");

                menu.Close();
                Assert.AreEqual(1f, Time.timeScale, "Oyuna dön");
                Assert.IsTrue(input.enabled);

                Assert.IsTrue(menu.Open());
                menu.ReturnToMainMenu();
                Assert.IsTrue(menu.ReturnToMainMenu(), "İkinci basışta ana menüye");
                Assert.IsFalse(menu.IsOpen);
                Assert.AreEqual(1f, Time.timeScale);

                health.Kill();
                Assert.IsFalse(menu.Open(), "Ölünce açılmaz");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(player);
            }
        }
    }
}
