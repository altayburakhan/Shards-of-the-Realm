using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class ChestTests
    {
        private TestWorld world;
        private Chest chest;
        private SpriteRenderer sprite;
        private Sprite openSprite;
        private int openedCount;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            var go = world.Track(new GameObject("Chest"));
            go.transform.position = new Vector3(5f, 0f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 0.8f);
            sprite = go.AddComponent<SpriteRenderer>();
            openSprite = world.Track(Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f));
            chest = go.AddComponent<Chest>();
            chest.Configure(sprite, openSprite);
            openedCount = 0;
            chest.Opened += c => openedCount++;
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private IEnumerator Walk(GameObject walker, Vector2 position)
        {
            walker.GetComponent<Rigidbody2D>().position = position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        [Test]
        public void Collider_IsTrigger()
        {
            Assert.IsTrue(chest.GetComponent<Collider2D>().isTrigger);
        }

        [UnityTest]
        public IEnumerator Player_OpensOnTouch_Once()
        {
            var player = world.CreateBody("Player", Vector2.zero);
            player.tag = "Player";

            yield return Walk(player, new Vector2(5f, 0f));
            yield return Walk(player, Vector2.zero);
            yield return Walk(player, new Vector2(5f, 0f));

            Assert.IsTrue(chest.IsOpened);
            Assert.AreEqual(1, openedCount, "Bir kez açılmalı");
            Assert.AreSame(openSprite, sprite.sprite, "Açık sandık görseline dönmeli");
        }

        [UnityTest]
        public IEnumerator Enemy_DoesNotOpen()
        {
            var enemy = world.CreateBody("Enemy", Vector2.zero);
            yield return Walk(enemy, new Vector2(5f, 0f));

            Assert.IsFalse(chest.IsOpened);
            Assert.AreEqual(0, openedCount);
        }

        [Test]
        public void Open_ReportsLoot()
        {
            var scroll = world.Track(ScrollDefinition.Create("treasure", "Hazine"));
            chest.Loot = scroll;
            Chest reported = null;
            chest.Opened += c => reported = c;

            Assert.IsTrue(chest.Open());
            Assert.AreSame(scroll, reported.Loot);
            Assert.IsFalse(chest.Open(), "İkinci kez açılmaz");
        }
    }
}
