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
            foreach (var frame in SandboxSceneBuilder.BodyRunBlockFrames())
                Assert.IsTrue(names.Contains(frame.name), frame.name);
            Assert.AreEqual(384, sockets.Frames.Count);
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
        public void SouthBlock_KeepsSwordHand_AndShieldCoversTheFront()
        {
            var sockets = Sockets();
            Assert.AreEqual(PixelArtTextureImporter.CharacterPixelsPerUnit, sockets.PixelsPerUnit, "Soketler görsellerle aynı ölçekte");
            var idleShield = FrameOf(sockets, "body_idle_south_0").shield;
            var previousDistance = float.MaxValue;
            for (var i = 0; i < 4; i++)
            {
                var idle = FrameOf(sockets, $"body_idle_south_{i}");
                var block = FrameOf(sockets, $"body_block_south_{i}");
                Assert.AreEqual(idle.weapon, block.weapon, $"{i}: kılıç eli yerinden oynamaz");
                Assert.AreEqual(idle.weaponAngle, block.weaponAngle, $"{i}: kılıç açısı aynı");
                Assert.IsTrue(block.shieldFront, $"{i}: kalkan önde");
                var distance = Mathf.Abs(block.shield.x - sockets.FrameCenter);
                Assert.LessOrEqual(distance, previousDistance, $"{i}: kalkan gövdenin önüne doğru kayar");
                previousDistance = distance;
            }
            Assert.Less(previousDistance, 5f, "Son karede kalkan gövdenin ortasında");
            Assert.Greater(Mathf.Abs(idleShield.x - sockets.FrameCenter), 10f, "Beklemede kalkan yanda");
        }

        [Test]
        public void IdleAndRun_HandsDoNotSwapSides()
        {
            // Kollar sallansa da kılıç eli ile kalkan eli gövdenin ortasına göre hep aynı tarafta kalır.
            var sockets = Sockets();
            foreach (var dir in new[] { "south", "south-west", "north-west", "north", "south-east", "north-east" })
            {
                var idle = FrameOf(sockets, $"body_idle_{dir}_0");
                var weaponSide = Mathf.Sign(idle.weapon.x - idle.shield.x);
                for (var i = 0; i < 4; i++)
                {
                    var run = FrameOf(sockets, $"body_run_{dir}_{i}");
                    Assert.AreEqual(weaponSide, Mathf.Sign(run.weapon.x - run.shield.x), $"{dir} koşu {i}");
                    // Kol sallanabilir; eşleştirme bundan uzaktaki eli "görünmüyor" sayar (sockets.py MISS).
                    Assert.Less(Vector2.Distance(run.weapon, idle.weapon), 14f, $"{dir} koşu {i}: kılıç eli yerinden kopmaz");
                }
            }
            foreach (var dir in new[] { "west", "east" })
            {
                var idle = FrameOf(sockets, $"body_idle_{dir}_0");
                for (var i = 0; i < 4; i++)
                {
                    var run = FrameOf(sockets, $"body_run_{dir}_{i}");
                    Assert.AreEqual(idle.shield.x, run.shield.x, 0.01f, $"{dir} koşu {i}: yandan kalkan gövdeyle gider, kolla sallanmaz");
                    Assert.IsFalse(run.shieldFront, "Yandan kalkan gövdenin arkasında");
                }
            }
        }

        [Test]
        public void Attack_SwordSweepsAnArc_ShieldArmStaysPut()
        {
            // Saldırı iskeletle üretildi: kılıç eli yay çizer, kalkan kolu yerinde durur (kalkan kaybolmaz, sıçramaz).
            var sockets = Sockets();
            foreach (var dir in Facing8.Names)
            {
                var first = FrameOf(sockets, $"body_attack_{dir}_0");
                var minAngle = float.MaxValue;
                var maxAngle = float.MinValue;
                for (var i = 0; i < 4; i++)
                {
                    var attack = FrameOf(sockets, $"body_attack_{dir}_{i}");
                    Assert.AreEqual(first.shield, attack.shield, $"{dir} saldırı {i}: kalkan eli yerinde");
                    Assert.IsTrue(attack.weaponVisible, $"{dir} saldırı {i}: kılıç görünür");
                    var unwrapped = first.weaponAngle + Mathf.DeltaAngle(first.weaponAngle, attack.weaponAngle);
                    minAngle = Mathf.Min(minAngle, unwrapped);
                    maxAngle = Mathf.Max(maxAngle, unwrapped);
                }
                Assert.Greater(maxAngle - minAngle, 120f, $"{dir}: kılıç geniş bir yay çizer");
                var strike = FrameOf(sockets, $"body_attack_{dir}_2");
                Assert.Greater(Vector2.Distance(first.weapon, strike.weapon), 15f, $"{dir}: kılıç eli bir yandan öbür yana gider");
            }
        }

        [Test]
        public void SideBlock_SwordStaysInTheHiddenHand_BehindTheBody_PointingDownBack()
        {
            // Yandan blokta kılıç eli gövdenin arkasında: kılıç havada değil, bekleme duruşundaki elde kalır ve sırta doğru iner.
            var sockets = Sockets();
            var idle = FrameOf(sockets, "body_idle_west_0");
            for (var i = 0; i < 4; i++)
            {
                var block = FrameOf(sockets, $"body_block_west_{i}");
                Assert.IsTrue(block.weaponVisible, $"Sol blok {i}: kılıç görünür");
                Assert.IsFalse(block.weaponFront, $"Sol blok {i}: kılıç gövdenin arkasında");
                Assert.AreEqual(idle.weapon.x, block.weapon.x, 1f, $"Sol blok {i}: kılıç bekleme duruşundaki elde");
                Assert.Greater(block.weapon.x, sockets.FrameCenter, $"Sol blok {i}: tutma noktası sırt tarafında");
                Assert.That(block.weaponAngle, Is.InRange(-80f, -10f), $"Sol blok {i}: kılıç sırta doğru aşağı");

                var east = FrameOf(sockets, $"body_block_east_{i}");
                Assert.That(east.weaponAngle, Is.InRange(-170f, -100f), $"Sağ blok {i}: aynası");
            }
        }

        [Test]
        public void UpAndDown_SwordAndShieldSwapped_ByMirroringTheBody()
        {
            var sockets = Sockets();
            foreach (var anim in new[] { "idle", "run", "attack", "block" })
            {
                for (var i = 0; i < 4; i++)
                {
                    foreach (var dir in new[] { "south", "north" })
                    {
                        // Yukarı blok aynalanmaz: aynalanınca kalkan kalkan kol kılıç tarafına geçiyordu.
                        var flipped = !(anim == "block" && dir == "north");
                        Assert.AreEqual(flipped, FrameOf(sockets, $"body_{anim}_{dir}_{i}").bodyFlip, $"{anim} {dir} {i}");
                    }
                    Assert.IsFalse(FrameOf(sockets, $"body_{anim}_west_{i}").bodyFlip, $"{anim} west {i}: yanlar aynalanmaz");
                }
            }
            Assert.Less(FrameOf(sockets, "body_idle_south_0").weapon.x, sockets.FrameCenter, "Aşağı bakarken kılıç solda");
            Assert.Greater(FrameOf(sockets, "body_idle_south_0").shield.x, sockets.FrameCenter, "Aşağı bakarken kalkan sağda");
            Assert.Greater(FrameOf(sockets, "body_idle_north_0").weapon.x, sockets.FrameCenter, "Yukarı bakarken kılıç sağda");
            for (var i = 0; i < 4; i++)
            {
                var block = FrameOf(sockets, $"body_block_north_{i}");
                Assert.Less(block.shield.x, sockets.FrameCenter, $"Yukarı blok {i}: kalkan sol elde");
                Assert.IsTrue(block.weaponVisible, $"Yukarı blok {i}: kılıç görünür");
                if (i == 0)
                    Assert.AreEqual(FrameOf(sockets, "body_idle_north_0").weapon, block.weapon, "İlk karede kılıç bekleme duruşundaki yerinde");
                else
                    Assert.Greater(block.weapon.x, block.shield.x + 20f, $"Yukarı blok {i}: kılıç kalkanın sağında");
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var rig = go.GetComponent<EquipmentRig>();
                var body = go.transform.Find("Sprite").GetComponent<SpriteRenderer>();
                body.sprite = FrameOf(sockets, "body_run_north_1").body;
                rig.Apply();
                Assert.IsTrue(body.flipX, "Yukarı koşarken gövde aynalı");
                body.sprite = FrameOf(sockets, "body_run_west_1").body;
                rig.Apply();
                Assert.IsFalse(body.flipX, "Sola dönünce aynalama kalkar");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BackViews_ShieldStaysOnArm_NotFloating()
        {
            var sockets = Sockets();
            foreach (var dir in new[] { "north-west", "north-east", "north" })
            {
                for (var i = 0; i < 4; i++)
                {
                    var block = FrameOf(sockets, $"body_block_{dir}_{i}");
                    Assert.IsFalse(block.shieldFront, $"{dir} kalkan {i}: öne uzatılan kalkan gövdenin arkasında, kol üstünden geçer");
                    if (i > 0)
                    {
                        var previous = FrameOf(sockets, $"body_block_{dir}_{i - 1}");
                        Assert.Less(Vector2.Distance(previous.shield, block.shield), 18f, $"{dir} kalkan {i}: kalkan kalkan kolu izler, öbür ele sıçramaz");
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

                body.sprite = FrameOf(sockets, "body_attack_south-west_2").body;
                rig.Apply();
                Assert.Greater(rig.Weapon.sortingOrder, rig.Shield.sortingOrder, "İkisi de öndeyken kılıç kalkanın üstünde");

                body.sprite = FrameOf(sockets, "body_idle_north_0").body;
                rig.Apply();
                Assert.Less(rig.Weapon.sortingOrder, body.sortingOrder, "Arkadan bakışta kılıç gövdenin arkasında");

                body.sprite = FrameOf(sockets, "body_block_north_2").body;
                rig.Apply();
                Assert.IsTrue(rig.Weapon.enabled, "Yukarı blokta kılıç sağ elde görünür");
                Assert.IsTrue(rig.Shield.enabled);
                Assert.Less(rig.Shield.sortingOrder, body.sortingOrder, "Arkadan blokta öne uzatılan kalkan gövdenin arkasında");

                body.sprite = FrameOf(sockets, "body_block_south-west_2").body;
                rig.Apply();
                Assert.IsFalse(rig.Weapon.enabled, "Silah eli gövdenin arkasındayken kılıç gizli");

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
