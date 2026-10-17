using System.Linq;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EquipmentRigTests
    {
        private static CharacterSockets Sockets() => AssetDatabase.LoadAssetAtPath<CharacterSockets>(CharacterSocketsBuilder.AssetPath);

        private static SocketFrame FrameOf(CharacterSockets sockets, string spriteName) =>
            sockets.Frames.First(f => f.body != null && f.body.name == spriteName);

        [Test]
        public void ToLocal_ConvertsPixelFromTopLeftToUnitsAroundCenter()
        {
            var center = CharacterSockets.ToLocal(new Vector2(41.5f, 41.5f), 42f, 64f);
            Assert.AreEqual(Vector2.zero, center, "Karenin tam ortası");
            var right = CharacterSockets.ToLocal(new Vector2(73.5f, 41.5f), 42f, 64f);
            Assert.AreEqual(0.5f, right.x, 0.0001f, "32 piksel sağ = yarım birim");
            var below = CharacterSockets.ToLocal(new Vector2(41.5f, 73.5f), 42f, 64f);
            Assert.AreEqual(-0.5f, below.y, 0.0001f, "Aşağıdaki piksel eksi y");
        }

        [Test]
        public void GripOffset_PutsHiltOnThePivot()
        {
            var sword = AssetDatabase.LoadAssetAtPath<Sprite>(EquipmentBuilder.WeaponArtFolder + "wooden_sword.png");
            var offset = ShardsOfTheRealm.Gameplay.Equipment.EquipmentDefinition.GripOffset(sword, new Vector2(4f, 25f));
            Assert.AreEqual(0f, offset.x, 0.0001f);
            Assert.Greater(offset.y, 0f, "Kabza altta: görsel pivotun üstüne kayar");
        }

        [Test]
        public void Sockets_CoverEveryBodyFrame()
        {
            var sockets = Sockets();
            Assert.IsNotNull(sockets);
            var names = sockets.Frames.Select(f => f.body.name).ToHashSet();
            foreach (var anim in new[] { "idle", "run", "attack", "block" })
            {
                foreach (var frame in SandboxSceneBuilder.BodyFrames(anim))
                    Assert.IsTrue(names.Contains(frame.name), frame.name);
            }
            foreach (var frame in SandboxSceneBuilder.BodyRunAttackFrames())
                Assert.IsTrue(names.Contains(frame.name), frame.name);
            Assert.AreEqual(256, sockets.Frames.Count);
        }

        [Test]
        public void EastSockets_AreMirrorsOfWest()
        {
            var sockets = Sockets();
            foreach (var (east, west) in new[] { ("east", "west"), ("south-east", "south-west"), ("north-east", "north-west") })
            {
                foreach (var anim in new[] { "idle", "run", "attack", "block" })
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var e = FrameOf(sockets, $"body_{anim}_{east}_{i}");
                        var w = FrameOf(sockets, $"body_{anim}_{west}_{i}");
                        Assert.AreEqual(83f, e.weapon.x + w.weapon.x, 0.01f, $"{anim} {east} {i} silah");
                        Assert.AreEqual(w.weapon.y, e.weapon.y, 0.01f);
                        Assert.AreEqual(83f, e.shield.x + w.shield.x, 0.01f, $"{anim} {east} {i} kalkan");
                        Assert.AreEqual(0f, Mathf.DeltaAngle(180f - w.weaponAngle, e.weaponAngle), 0.1f, "Açı aynalı");
                        Assert.IsTrue(e.shieldFlip && !w.shieldFlip, "Doğu kalkanı aynalı görünüş");
                    }
                }
            }
        }

        [Test]
        public void Rig_PlacesWeaponAndShield_FrontBehindAndHidden()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var rig = go.GetComponent<EquipmentRig>();
                Assert.IsNotNull(rig, "Oyuncuda ekipman yerleştirici olmalı");
                var body = go.transform.Find("Sprite").GetComponent<SpriteRenderer>();
                var sockets = Sockets();

                var front = FrameOf(sockets, "body_idle_south_0");
                body.sprite = front.body;
                rig.Apply();
                var pivot = go.transform.Find("WeaponPivot");
                Assert.AreEqual((Vector3)sockets.ToLocal(front.weapon), pivot.localPosition, "Kılıç sağ elde");
                Assert.IsTrue(rig.Weapon.enabled);
                Assert.Greater(rig.Weapon.sortingOrder, body.sortingOrder, "Önden bakışta kılıç önde");
                Assert.AreEqual("wooden_shield_south", rig.Shield.sprite.name);

                body.sprite = FrameOf(sockets, "body_idle_north_0").body;
                rig.Apply();
                Assert.Less(rig.Weapon.sortingOrder, body.sortingOrder, "Arkadan bakışta kılıç gövdenin arkasında");

                body.sprite = FrameOf(sockets, "body_block_north_2").body;
                rig.Apply();
                Assert.IsFalse(rig.Weapon.enabled, "Silah eli gövdenin arkasındayken kılıç gizli");
                Assert.IsTrue(rig.Shield.enabled);
                Assert.Greater(rig.Shield.sortingOrder, body.sortingOrder, "Blokta kalkan önde");

                body.sprite = FrameOf(sockets, "body_idle_east_0").body;
                rig.Apply();
                Assert.IsTrue(rig.Shield.flipX, "Doğuya bakarken kalkan aynalı");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
