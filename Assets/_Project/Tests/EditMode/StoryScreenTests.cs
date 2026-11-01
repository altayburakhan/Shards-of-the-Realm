using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Giriş hikâyesi: dört resim ve metin, ilk açılışta bir kez, menüden istenince yeniden.</summary>
    public class StoryScreenTests
    {
        [Test]
        public void Story_HasFourPicturesWithTexts()
        {
            var panels = IntroSceneBuilder.StoryPanels();
            Assert.AreEqual(4, panels.Length);
            Assert.AreEqual(panels.Length, IntroSceneBuilder.StoryKeys.Length);
            foreach (var panel in panels)
                Assert.IsNotNull(panel);
        }

        [Test]
        public void PlaysOnFirstLaunch_ThenOnlyWhenRequested()
        {
            var saved = PlayerPrefs.GetInt(StoryScreen.SeenPrefKey, 0);
            try
            {
                StoryScreen.ReplayRequested = false;
                PlayerPrefs.SetInt(StoryScreen.SeenPrefKey, 0);
                Assert.IsTrue(StoryScreen.ShouldPlay, "İlk açılış");
                PlayerPrefs.SetInt(StoryScreen.SeenPrefKey, 1);
                Assert.IsFalse(StoryScreen.ShouldPlay, "Görüldükten sonra oynamaz");
                StoryScreen.ReplayRequested = true;
                Assert.IsTrue(StoryScreen.ShouldPlay, "Menüden \"Hikâye\"");
            }
            finally
            {
                StoryScreen.ReplayRequested = false;
                PlayerPrefs.SetInt(StoryScreen.SeenPrefKey, saved);
            }
        }
    }
}
