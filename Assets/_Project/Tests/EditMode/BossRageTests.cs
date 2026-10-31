using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class BossRageTests
    {
        [Test]
        public void Scale_PopsAboveThenSettles_PulseStaysInRange()
        {
            Assert.AreEqual(1f, BossRage.ScaleAt(0f), 1e-4f);
            Assert.AreEqual(BossRage.PopPeak, BossRage.ScaleAt(BossRage.PopSeconds * 0.5f), 1e-4f);
            Assert.AreEqual(BossRage.GrowScale, BossRage.ScaleAt(BossRage.PopSeconds), 1e-4f);
            Assert.AreEqual(BossRage.GrowScale, BossRage.ScaleAt(10f), 1e-4f);
            for (var t = 0f; t < 3f; t += 0.1f)
            {
                Assert.GreaterOrEqual(BossRage.Pulse(t), 0f);
                Assert.LessOrEqual(BossRage.Pulse(t), 1f);
            }
        }

        [Test]
        public void Enrage_LightsGlowAndSteam_CalmTurnsThemOff()
        {
            var go = new GameObject("Boss");
            try
            {
                go.AddComponent<Health>();
                go.AddComponent<BossController>();
                var rage = go.AddComponent<BossRage>();
                rage.Enrage();
                Assert.IsTrue(rage.IsRaging);
                Assert.IsTrue(rage.Glow.enabled);
                Assert.IsTrue(rage.RageLight.enabled);
                Assert.Greater(rage.SteamEmitted, 0, "Öfke anında buhar patlaması");
                rage.Calm();
                Assert.IsFalse(rage.IsRaging);
                Assert.IsFalse(rage.Glow.enabled);
                Assert.IsFalse(rage.RageLight.enabled);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MadSoldier_HasRage_MinotaurDoesNot()
        {
            var root = SandboxSceneBuilder.DefaultRoot;
            var madSoldier = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.BossPrefabPath(root));
            Assert.IsNotNull(madSoldier.GetComponent<BossRage>());
            var minotaur = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.MinotaurPrefabPath(root));
            Assert.IsNull(minotaur.GetComponent<BossRage>(), "Minotor öfkelenmez");
        }
    }
}
