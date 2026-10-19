using System.Reflection;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Fighter yükseltmelerinin son tier'ında karakterde görünen efektler.</summary>
    public class MasteryVisualsTests
    {
        private GameObject player;
        private PlayerUpgrades upgrades;
        private MasteryVisuals visuals;

        private static UpgradeDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(WarriorUpgradesBuilder.PathOf(id));

        [SetUp]
        public void SetUp()
        {
            WarriorUpgradesBuilder.Apply();
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            upgrades = player.GetComponent<PlayerUpgrades>();
            // EditMode'da Awake çalışmaz: yükseltme bileşenleri elle uyandırılır.
            foreach (var component in new MonoBehaviour[] { upgrades, player.GetComponent<PlayerCombat>() })
                component.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(component, null);
            visuals = player.GetComponent<MasteryVisuals>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(player);

        private void Take(string id, int times)
        {
            for (var i = 0; i < times; i++)
                Assert.IsTrue(upgrades.Apply(Load(id)));
            visuals.Refresh();
        }

        [Test]
        public void FighterUpgrades_HaveTheirLastTierVisual()
        {
            Assert.IsNotNull(visuals, "Player'da son tier efektleri");
            Assert.AreEqual(MasteryVisual.RedSwingCore, Load("heavy_blow").masteryVisual);
            Assert.AreEqual(MasteryVisual.HandGlow, Load("sword_master").masteryVisual);
            Assert.AreEqual(MasteryVisual.BloodAura, Load("blood_passion").masteryVisual);
            Assert.AreEqual(MasteryVisual.WindSwirl, Load("wide_range").masteryVisual);
            Assert.AreEqual(MasteryVisual.None, Load("turtle").masteryVisual, "Sentinel'de yok");
        }

        [Test]
        public void HeavyBlow_LastTier_SwingTrailInnerSideTurnsRed()
        {
            var trail = player.GetComponent<SwingTrail>();
            Take("heavy_blow", 2);
            Assert.IsFalse(upgrades.HasMastery(MasteryVisual.RedSwingCore), "Tier 2'de yok");
            Assert.IsFalse(trail.RedCore);
            Take("heavy_blow", 1);
            Assert.IsTrue(trail.RedCore, "Tier 3'te izin içi kırmızı");

            var normal = SwingTrailArt.Frames(new SwingTrailArt.Style(120f, 1.1f, false, false), 52f)[2].texture;
            var red = SwingTrailArt.Frames(new SwingTrailArt.Style(120f, 1.1f, false, false, true), 52f)[2].texture;
            Assert.Less(Redness(Reddest(normal)), 0.1f, "Normal iz mavi-beyaz");
            Assert.Greater(Redness(Reddest(red)), 0.4f, "Kırmızı izde iç ton kırmızı");
        }

        private static float Redness(Color c) => c.r - (c.g + c.b) * 0.5f;

        private static Color Reddest(Texture2D texture)
        {
            var best = Color.clear;
            foreach (var pixel in texture.GetPixels())
            {
                if (pixel.a > 0f && Redness(pixel) > Redness(best))
                    best = pixel;
            }
            return best;
        }

        [Test]
        public void SwordMaster_LastTier_SmallYellowLightWrapsTheSwordHand()
        {
            Take("sword_master", 2);
            Assert.IsTrue(visuals.HandGlow == null || !visuals.HandGlow.gameObject.activeSelf, "Tier 2'de yok");
            Assert.IsFalse(visuals.HandLight.activeSelf, "Işık da kapalı");
            Take("sword_master", 1);
            var glow = visuals.HandGlow;
            Assert.IsNotNull(glow);
            Assert.IsTrue(glow.gameObject.activeSelf);
            Assert.AreSame(player.transform.Find("WeaponPivot"), glow.transform.parent, "Kılıç elinde (sağ el)");
            Assert.Greater(glow.color.r, glow.color.b + 0.3f, "Sarı");
            Assert.Greater(glow.color.g, glow.color.b + 0.3f, "Sarı");

            Assert.Less(glow.color.a, 0.5f, "Soluk, göze batmaz");

            var light = visuals.HandLight;
            Assert.IsNotNull(light, "Eli saran ışık");
            Assert.IsTrue(light.activeSelf);
            Assert.AreSame(glow.transform.parent, light.transform.parent, "Kılıç elinde");
            var light2D = light.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
            Assert.Less(light2D.pointLightOuterRadius, 0.5f, "Ufak");
            Assert.Greater(light2D.color.r, light2D.color.b + 0.3f, "Sarı");
        }

        [Test]
        public void BloodPassion_LastTier_RedAuraWrapsTheCharactersSilhouette_AndBreathes()
        {
            Take("blood_passion", 2);
            Assert.IsFalse(visuals.AuraActive, "Tier 2'de yok");
            Take("blood_passion", 1);
            Assert.IsTrue(visuals.AuraActive);
            var body = player.transform.Find("Sprite").GetComponent<SpriteRenderer>();
            Assert.AreEqual(MasteryVisuals.AuraCopyCount, visuals.Aura.Count);
            foreach (var copy in visuals.Aura)
            {
                Assert.AreSame(body.sprite, copy.sprite, "Gövdenin o anki karesinin silueti");
                Assert.Less(copy.sortingOrder, body.sortingOrder, "Gövdenin arkasında");
                Assert.Greater(copy.color.r, copy.color.g + 0.5f, "Kırmızı");
                Assert.Less(copy.color.a, 0.1f, "Saydam, az belirgin (kenarda kopyalar üst üste biner)");
                Assert.IsTrue(copy.transform.IsChildOf(body.transform), "Gövdeyle aynalanır, takla atar");
                Assert.AreEqual(LightingBuilder.SilhouetteShaderName, copy.sharedMaterial.shader.name);
            }

            // Nefes: genişleyip daralır, nefes alınca daha parlak.
            Assert.AreEqual(0f, MasteryVisuals.Breath(0f, 2f), 0.001f);
            Assert.AreEqual(1f, MasteryVisuals.Breath(1f, 2f), 0.001f);
            Assert.Greater(visuals.AuraReach(1f), visuals.AuraReach(0f));
            var narrow = visuals.Aura[0].transform.localPosition.magnitude;
            var dim = visuals.Aura[0].color.a;
            visuals.Tick(1.2f);
            Assert.Greater(visuals.Aura[0].transform.localPosition.magnitude, narrow, "Nefes alınca genişler");
            Assert.Greater(visuals.Aura[0].color.a, dim);
        }

        [Test]
        public void WideRange_LastTier_WindCirclesTheCharacter_InFrontBelowBehindAbove()
        {
            Take("wide_range", 3);
            Assert.IsTrue(visuals.WindActive);
            var body = player.transform.Find("Sprite").GetComponent<SpriteRenderer>();
            var streak = visuals.Wind[0];
            var before = streak.transform.localEulerAngles.z;
            visuals.Tick(0.1f);
            Assert.AreNotEqual(before, streak.transform.localEulerAngles.z, "Döner");

            Assert.IsTrue(MasteryVisuals.WindInFront(270f));
            Assert.IsFalse(MasteryVisuals.WindInFront(90f));
            var front = MasteryVisuals.WindInFront(streak.transform.localEulerAngles.z);
            Assert.AreEqual(front, streak.sortingOrder > body.sortingOrder, "Alt yarıda önde, üst yarıda arkada");
        }
    }
}
