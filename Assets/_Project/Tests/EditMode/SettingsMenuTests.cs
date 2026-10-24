using NUnit.Framework;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class SettingsMenuTests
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
        public void OpenPauses_SlidersShowPrefs_GiveUpAsksFirstThenKills()
        {
            var player = new GameObject("Player", typeof(Health));
            var input = player.AddComponent<BoxCollider2D>();
            var go = new GameObject("Settings", typeof(RectTransform));
            try
            {
                var health = player.GetComponent<Health>();
                health.Configure(10, Faction.Player, 0f);
                AudioPrefs.Effects = 0.4f;
                var menu = go.AddComponent<SettingsMenu>();
                menu.Bind(health, input, null, null, null);

                Assert.IsTrue(menu.Open());
                Assert.AreEqual(0f, Time.timeScale, "Oyun durur");
                Assert.IsFalse(input.enabled, "Oyuncu girişi kapalı");
                Assert.AreEqual(0.4f, menu.EffectsSlider.value, 1e-4f);

                Assert.IsFalse(menu.GiveUp(), "İlk basış onay ister");
                Assert.IsTrue(menu.IsConfirmingGiveUp);
                Assert.IsFalse(health.IsDead);
                Assert.IsTrue(menu.GiveUp());
                Assert.IsTrue(health.IsDead, "Pes etmek ölüm gibi");
                Assert.IsFalse(menu.IsOpen);
                Assert.AreEqual(1f, Time.timeScale);
                Assert.IsTrue(input.enabled);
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
