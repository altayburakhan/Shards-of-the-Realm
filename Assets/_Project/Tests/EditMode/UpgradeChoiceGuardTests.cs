using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Yükseltme seçimi açılır açılmaz gelen tıklamalar yok sayılır (Roadmap 25: mimik ölürken saldırı spamı).</summary>
    public class UpgradeChoiceGuardTests
    {
        [Test]
        public void Screen_IgnoresClicks_RightAfterOpening()
        {
            var go = new GameObject("UpgradeScreen", typeof(RectTransform));
            var upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
            try
            {
                var screen = go.AddComponent<UpgradeChoiceScreen>();
                screen.Show(new List<UpgradeDefinition> { upgrade });
                Assert.IsTrue(screen.IsShown);
                Assert.IsTrue(screen.IsGuarded, "açılır açılmaz korumalı");
                Assert.IsFalse(screen.ClickCard(0), "tıklama yok sayılır");
                Assert.IsTrue(screen.IsShown, "ekran açık kalır");
                Assert.Greater(UpgradeChoiceScreen.DefaultInputGuardSeconds, 0.3f);
                screen.InputGuardSeconds = 0f;
                Assert.IsFalse(screen.IsGuarded, "süre dolunca tıklanabilir");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(upgrade);
            }
        }

        [Test]
        public void Guard_LastsWhileClicksKeepComing_SHA12()
        {
            var go = new GameObject("UpgradeScreen", typeof(RectTransform));
            var upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
            try
            {
                var screen = go.AddComponent<UpgradeChoiceScreen>();
                screen.Show(new List<UpgradeDefinition> { upgrade });
                var opened = Time.realtimeSinceStartup;
                var guard = UpgradeChoiceScreen.DefaultInputGuardSeconds;
                // Oyuncu saldırı tuşuna art arda basıyor: süre dolsa da basışlar sürdükçe koruma kalkmaz.
                var lastPress = opened;
                for (var i = 0; i * 0.1f < guard * 3f; i++)
                {
                    lastPress = opened + i * 0.1f;
                    screen.NotePress(lastPress);
                }
                Assert.IsTrue(screen.GuardedAt(lastPress + 0.1f), "Tıklamaya devam ederken korumalı");
                Assert.IsFalse(screen.GuardedAt(lastPress + UpgradeChoiceScreen.QuietSeconds + 0.01f), "Durunca açılır");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(upgrade);
            }
        }
    }
}
