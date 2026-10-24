using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyEliteTests
    {
        [Test]
        public void EarthIsBiggest()
        {
            Assert.Greater(EnemyElite.ScaleOf(EliteElement.Earth), EnemyElite.ScaleOf(EliteElement.Fire));
            Assert.Greater(EnemyElite.ScaleOf(EliteElement.Fire), 1f, "Elitler biraz büyük");
        }

        [Test]
        public void GlowFalloff_SoftlyFadesToEdge()
        {
            Assert.AreEqual(1f, EnemyElite.GlowFalloff(0f), 1e-4f);
            Assert.Less(EnemyElite.GlowFalloff(0.5f), 0.5f);
            Assert.AreEqual(0f, EnemyElite.GlowFalloff(1f), 1e-4f);
        }

        [Test]
        public void FrameAt_Loops()
        {
            Assert.AreEqual(0, EnemyElite.FrameAt(0f, 12f, 12));
            Assert.AreEqual(6, EnemyElite.FrameAt(0.5f, 12f, 12));
            Assert.AreEqual(1, EnemyElite.FrameAt(13f / 12f + 0.001f, 12f, 12), "Döngü başa sarar");
        }

        [Test]
        public void EveryElementHasEffectFrames()
        {
            foreach (var aura in DungeonSceneBuilder.EliteAuras())
            {
                Assert.Greater(aura.FrameCount, 0, aura.element + " efekti yok");
                Assert.IsTrue(aura.front.Length > 0, aura.element + " ön katmanı yok");
            }
        }

        [Test]
        public void Configure_ScalesAndPlaysAuraAroundBody()
        {
            var go = new GameObject("Enemy", typeof(Rigidbody2D), typeof(Health));
            var sprite = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(go.transform, false);
            sprite.sortingOrder = 5;
            go.AddComponent<EnemyController>();
            var frame = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            var aura = new EnemyElite.AuraFrames
            {
                element = EliteElement.Earth,
                behind = new[] { frame, frame },
                front = new[] { frame },
            };

            try
            {
                var elite = go.AddComponent<EnemyElite>();
                elite.Configure(EliteElement.Earth, aura);

                Assert.AreEqual(EliteElement.Earth, elite.Element);
                Assert.AreEqual(EnemyElite.EarthScale, go.transform.localScale.x, 1e-4f);
                Assert.IsTrue(elite.AuraVisible);
                Assert.AreEqual(4, elite.Behind.sortingOrder, "Arka katman gövdenin arkasında");
                Assert.AreEqual(6, elite.Front.sortingOrder, "Ön katman gövdenin önünde");
                Assert.AreEqual(EnemyElite.StoneTint, sprite.color, "Toprak eliti taş renginde");
                Assert.AreEqual(3, elite.Glow.sortingOrder, "Parlama en arkada");
                Assert.LessOrEqual(elite.Glow.color.a, EnemyElite.GlowAlpha.y + 1e-4f, "Parlama çok hafif");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(frame);
            }
        }
    }
}
