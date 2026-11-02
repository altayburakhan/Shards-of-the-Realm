using System.Collections.Generic;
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
        public void HandMasks_FindTheFist_NearTheGrip()
        {
            var hands = HandMasksBuilder.Build(save: false);
            var sockets = Sockets();
            var frame = FrameOf(sockets, "body_idle_south_0");
            Assert.IsTrue(hands.TryGet(frame.body, out var hand), "Kılıç elinin yumruğu bulunur");
            Assert.Greater(hand.pixels.Length, 10, "Yumruk birkaç pikselden büyük");
            Assert.Less(Vector2.Distance(hand.center, hand.grip), HandMasksBuilder.HiltAhead + HandMasksBuilder.Radius,
                "Yumruk tutma noktasının yakınında");
            foreach (var pixel in hand.pixels)
                Assert.LessOrEqual(Vector2.Distance(new Vector2(83 - pixel.x, 83 - pixel.y), hand.center),
                    HandMasksBuilder.Radius + 1.5f, "Kola taşmaz");
            var front = 0;
            foreach (var f in sockets.Frames)
            {
                if (f.weaponFront && f.weaponVisible && f.body != null)
                    front++;
            }
            Assert.Greater(hands.Masks.Count, front / 2, "Kılıcın önde olduğu karelerin çoğunda yumruk bulunur");
        }

        [Test]
        public void HandMasks_EachAnimationDecidesOnce_NoPoppingFist()
        {
            var hands = HandMasksBuilder.Build(save: false);
            var byAnimation = new Dictionary<string, List<HandMask>>();
            foreach (var mask in hands.Masks)
            {
                var key = HandMasksBuilder.AnimationOf(mask.body.name);
                if (!byAnimation.TryGetValue(key, out var list))
                    byAnimation[key] = list = new List<HandMask>();
                list.Add(mask);
            }
            var sockets = Sockets();
            foreach (var pair in byAnimation)
            {
                var fronts = pair.Value.Where(m => FrameOf(sockets, m.body.name).weaponFront).ToList();
                Assert.IsTrue(pair.Value.All(m => m.steady == pair.Value[0].steady), $"{pair.Key}: tek karar");
                if (pair.Value[0].steady)
                    Assert.IsTrue(fronts.All(m => m.pixels.Length > 0), $"{pair.Key}: kendiliğinden çizilen yumruk her karede var");
            }
        }

        [Test]
        public void HandRuleUnder_SwordOverHand_GripStaysOnSocket()
        {
            var settings = ScriptableObject.CreateInstance<EquipmentAdjustments>();
            settings.Rules.Add(new EquipmentAdjustments.Rule
                { direction = EquipmentAdjustments.Direction.SouthWest, hand = EquipmentAdjustments.Hand.Under });
            Assert.AreEqual(EquipmentAdjustments.Hand.Under, settings.Resolve(5, EquipmentPose.Idle).hand);
            Assert.AreEqual(EquipmentAdjustments.Hand.Unchanged, settings.Resolve(6, EquipmentPose.Idle).hand);
            Object.DestroyImmediate(settings);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var player = Object.Instantiate(prefab);
            try
            {
                var rig = player.GetComponent<EquipmentRig>();
                rig.Hands = HandMasksBuilder.Build(save: false);
                var frame = FrameOf(Sockets(), "body_idle_south_0");
                Assert.AreEqual(HandMask.GripOf(frame.weapon, Vector2.zero),
                    rig.GripPoint(frame, Vector2.zero, EquipmentAdjustments.Hand.Under), "Kabza elin üstünde: düzeltme yok");
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void HandCover_DrawsFistOverFrontSword()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var player = Object.Instantiate(prefab);
            try
            {
                var rig = player.GetComponent<EquipmentRig>();
                rig.Hands = HandMasksBuilder.Build(save: false);
                var body = (SpriteRenderer)typeof(EquipmentRig)
                    .GetField("body", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(rig);
                var sockets = Sockets();
                var front = FrameOf(sockets, "body_idle_south_0");
                var behind = sockets.Frames.First(f => !f.weaponFront && f.weaponVisible && f.body != null);

                body.sprite = front.body;
                rig.Apply();
                rig.UpdateHandCover();
                Assert.IsNotNull(rig.HandCover);
                Assert.IsTrue(rig.HandCover.enabled, "Kılıç öndeyken yumruk kabzanın üstüne çizilir");
                Assert.AreEqual(body.sprite, rig.HandCover.sprite, "Gövdenin aynı karesi");
                Assert.AreEqual(rig.Weapon.sortingOrder + 1, rig.HandCover.sortingOrder, "Kılıcın bir üstünde");
                Assert.AreEqual(SpriteMaskInteraction.VisibleInsideMask, rig.HandCover.maskInteraction, "Yalnızca yumruk görünür");
                Assert.IsNotNull(rig.HandCoverMask.sprite, "Karenin el maskesi");
                Assert.AreEqual(body.flipX ? -1f : 1f, rig.HandCoverMask.transform.localScale.x, "Maske gövdeyle aynalanır");
                var offset = EquipmentTuningEditor.GetOrCreateAsset().Resolve(front.direction, front.pose).weaponOffset;
                rig.Hands.TryGet(front.body, out var hand);
                var centered = HandMask.GripOf(front.weapon, offset) + hand.Correction;
                Assert.AreEqual(centered, rig.GripPoint(front, offset), "Kabza yumruğun ortasında");
                Assert.AreEqual(centered + new Vector2(1f, 1f), rig.GripPoint(front, offset + new Vector2(1f, -1f)),
                    "İnce ayar kılıcı yumruğa göre kaydırır (sağ, aşağı)");
                rig.GripAtHandCenter = false;
                Assert.AreEqual(HandMask.GripOf(front.weapon, offset), rig.GripPoint(front, offset), "Kapalıyken soket + kayma");

                body.sprite = behind.body;
                rig.Apply();
                rig.UpdateHandCover();
                Assert.IsFalse(rig.HandCover.enabled, "Kılıç arkadayken el zaten önde");

                body.sprite = front.body;
                rig.Apply();
                rig.CoverHand = false;
                rig.UpdateHandCover();
                Assert.IsFalse(rig.HandCover.enabled, "Kapalı");
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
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
            foreach (var anim in new[] { "idle", "run", "attack", "block", "bash" })
            {
                foreach (var frame in SandboxSceneBuilder.BodyFrames(anim))
                    Assert.IsTrue(names.Contains(frame.name), frame.name);
            }
            foreach (var frame in SandboxSceneBuilder.BodyRunAttackFrames())
                Assert.IsTrue(names.Contains(frame.name), frame.name);
            foreach (var frame in SandboxSceneBuilder.BodyRunBlockFrames())
                Assert.IsTrue(names.Contains(frame.name), frame.name);
            Assert.AreEqual(416, sockets.Frames.Count);
        }

        /// <summary>
        /// El kuralı: kılıç her yönde karakterin sağ, kalkan sol elinde. Ekranda: kılıç kalkanın solunda (-1) ya da sağında
        /// (+1); yandan bakışta (0) sağ el sola bakarken uzak (kılıç gövdenin arkasında), sağa bakarken yakın taraftadır.
        /// </summary>
        private static readonly System.Collections.Generic.Dictionary<string, int> SwordSide =
            new System.Collections.Generic.Dictionary<string, int>
            {
                { "south", -1 }, { "south-west", -1 }, { "south-east", -1 },
                { "north", 1 }, { "north-west", 1 }, { "north-east", 1 },
                { "west", 0 }, { "east", 0 },
            };

        [Test]
        public void SwordInRightHand_ShieldInLeftHand_InEveryDirection()
        {
            var sockets = Sockets();
            foreach (var pair in SwordSide)
            {
                var dir = pair.Key;
                var frames = new System.Collections.Generic.List<string>();
                for (var i = 0; i < 4; i++)
                {
                    frames.Add($"body_idle_{dir}_{i}");
                    frames.Add($"body_run_{dir}_{i}");
                }
                frames.Add($"body_attack_{dir}_0");     // hazırlık: kılıç henüz kılıç tarafında
                // Kalkan göğse çekilir, kılıç bekleme elinde. Sol-aşağı vuruş kalkan duruşundan sürer (orada kalkan öndeki
                // kolda, ekranın solunda): kalkan öbür yana sıçramasın diye kural dışı.
                if (dir != "south-west")
                    frames.Add($"body_bash_{dir}_0");
                foreach (var name in frames)
                {
                    var f = FrameOf(sockets, name);
                    if (pair.Value != 0)
                        Assert.AreEqual(pair.Value, (int)Mathf.Sign(f.weapon.x - f.shield.x), $"{name}: kılıç sağ, kalkan sol elde");
                    else if (!name.Contains("bash"))
                        Assert.AreEqual(dir == "east", f.weaponFront, $"{name}: sağ el {(dir == "east" ? "yakın" : "uzak")} tarafta");
                }
            }
        }

        [Test]
        public void ShieldBash_ShieldGoesForward_SwordStaysInIdleHand()
        {
            // Kalkan vuruşu: kalkan önce gövdeye çekilir, sonra bakış yönünde öne itilir (en uzak 3. karede);
            // kılıç bekleme duruşundaki elde kalır. Aşağı/yukarı gövde saldırıdaki gibi aynalanır.
            var sockets = Sockets();
            // Soketler kare pikselinde, y aşağı doğru artar: aşağı bakışta öne = +y.
            var forward = new Dictionary<string, Vector2>
            {
                { "west", Vector2.left }, { "east", Vector2.right }, { "north", Vector2.down }, { "south", Vector2.up },
                { "south-west", new Vector2(-1f, 1f) }, { "north-west", new Vector2(-1f, -1f) },
                { "south-east", new Vector2(1f, 1f) }, { "north-east", new Vector2(1f, -1f) },
            };
            foreach (var pair in forward)
            {
                var dir = pair.Key;
                var idle = FrameOf(sockets, $"body_idle_{dir}_0");
                var windup = FrameOf(sockets, $"body_bash_{dir}_0");
                var strike = FrameOf(sockets, $"body_bash_{dir}_2");
                Assert.AreEqual(idle.bodyFlip, strike.bodyFlip, $"{dir}: aynalama bekleme duruşuyla aynı");
                for (var i = 0; i < 4; i++)
                {
                    var bash = FrameOf(sockets, $"body_bash_{dir}_{i}");
                    Assert.AreEqual(idle.weapon, bash.weapon, $"{dir} {i}: kılıç bekleme duruşundaki elde");
                    Assert.AreEqual(idle.weaponAngle, bash.weaponAngle, 0.01f);
                }
                var reach = Vector2.Dot(strike.shield - windup.shield, pair.Value.normalized);
                Assert.Greater(reach, 3f, $"{dir}: kalkan öne itilir");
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
            // Yandan uzak eldeki parça (sola bakarken kılıç, sağa bakarken kalkan) öbür kolla zıt sallanır, yerinden kopmaz.
            var westIdle = FrameOf(sockets, "body_idle_west_0");
            var eastIdle = FrameOf(sockets, "body_idle_east_0");
            for (var i = 0; i < 4; i++)
            {
                var west = FrameOf(sockets, $"body_run_west_{i}");
                Assert.AreEqual(westIdle.weapon.x, west.weapon.x, 8f, $"west koşu {i}: kılıç eli yerinden kopmaz");
                Assert.IsFalse(west.weaponFront, "Sola bakarken kılıç gövdenin arkasında");
                Assert.IsTrue(west.shieldFront, "Sola bakarken kalkan önde");
                var east = FrameOf(sockets, $"body_run_east_{i}");
                Assert.AreEqual(eastIdle.shield.x, east.shield.x, 8f, $"east koşu {i}: kalkan eli yerinden kopmaz");
                Assert.IsFalse(east.shieldFront, "Sağa bakarken kalkan gövdenin arkasında");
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
        public void SideBlock_Sword_IsTheIdleGripMirroredAcrossTheBody_BehindTheBody()
        {
            // Yandan blokta kılıç, bekleme duruşundaki elin karakterin merkezine (dikey eksen) göre aynasında tutulur,
            // yukarı-öne bakar ve gövdenin arkasında çizilir.
            var sockets = Sockets();
            for (var i = 0; i < 4; i++)
            {
                var block = FrameOf(sockets, $"body_block_west_{i}");
                Assert.IsTrue(block.weaponVisible, $"Sol blok {i}: kılıç görünür");
                Assert.IsFalse(block.weaponFront, $"Sol blok {i}: kılıç gövdenin arkasında");
                Assert.Less(block.weapon.x, sockets.FrameCenter, $"Sol blok {i}: tutma noktası bakış tarafında");
                Assert.That(block.weaponAngle, Is.InRange(100f, 150f), $"Sol blok {i}: kılıç yukarı-öne");

                // Sağa bakarken kılıç yakın (sağ) elde, önde; kalkanı uzak (sol) kol öne kaldırır.
                var east = FrameOf(sockets, $"body_block_east_{i}");
                Assert.IsTrue(east.weaponVisible && east.weaponFront, $"Sağ blok {i}: kılıç yakın elde, önde");
                Assert.Greater(east.shield.x, east.weapon.x, $"Sağ blok {i}: kalkan önde (bakış yönünde)");
            }
        }

        [Test]
        public void DiagonalDownBlock_SwordStaysInTheRightHand_OnTheLeftOfTheScreen()
        {
            // Aşağı-çapraz blokta kalkanı sol kol kaldırır; kılıç sağ elde, ekranın solunda kalır ve görünür.
            var sockets = Sockets();
            foreach (var dir in new[] { "south-west", "south-east" })
            {
                for (var i = 0; i < 4; i++)
                {
                    var block = FrameOf(sockets, $"body_block_{dir}_{i}");
                    Assert.IsTrue(block.weaponVisible, $"{dir} blok {i}: kılıç görünür");
                    Assert.Less(block.weapon.x, sockets.FrameCenter, $"{dir} blok {i}: kılıç ekranın solunda (sağ el)");
                }
            }
        }

        [Test]
        public void SideViews_ShieldFacesTheCamera_DiagonalBlocksRaiseTheSword()
        {
            var sockets = Sockets();
            // Yandan bakarken (bekleme, koşu, saldırı) kalkanın yüzü kameraya döner: sola bakarken önde, sağa bakarken arkada.
            foreach (var anim in new[] { "idle", "run", "attack" })
            {
                for (var i = 0; i < 4; i++)
                {
                    var west = FrameOf(sockets, $"body_{anim}_west_{i}");
                    var east = FrameOf(sockets, $"body_{anim}_east_{i}");
                    Assert.AreEqual(0, west.shieldView, $"{anim} sol {i}: kalkan ön görünüş");
                    Assert.AreEqual(0, east.shieldView, $"{anim} sağ {i}: kalkan ön görünüş");
                    Assert.IsTrue(west.shieldFront, $"{anim} sol {i}: kalkan önde");
                    Assert.IsFalse(east.shieldFront, $"{anim} sağ {i}: kalkan arkada");
                }
            }
            // Sol-yukarı ve sol-aşağı blokta kalkan kalkınca kılıç da gövdenin arkasından omuz hizasına kalkar.
            foreach (var dir in new[] { "north-west", "south-west" })
            {
                var idle = FrameOf(sockets, $"body_idle_{dir}_0");
                Assert.Less(Vector2.Distance(idle.weapon, FrameOf(sockets, $"body_block_{dir}_0").weapon), 8f,
                    $"{dir}: ilk karede kılıç bekleme elinde");
                for (var i = 1; i < 4; i++)
                {
                    var block = FrameOf(sockets, $"body_block_{dir}_{i}");
                    Assert.Less(block.weapon.y, idle.weapon.y - 6f, $"{dir} blok {i}: kılıç kalkar");
                    Assert.IsFalse(block.weaponFront, $"{dir} blok {i}: gövdenin arkasından");
                    Assert.That(block.weaponAngle, Is.InRange(60f, 120f), $"{dir} blok {i}: kılıç yukarı");
                }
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
                Assert.AreEqual(RigExpectation.WeaponPivot(go, sockets, front), pivot.localPosition, "Kılıç sağ elde (+ ince ayar)");
                Assert.IsTrue(rig.Weapon.enabled);
                Assert.Greater(rig.Weapon.sortingOrder, body.sortingOrder, "Önden bakışta kılıç önde");
                Assert.AreEqual(RigExpectation.ShieldSprite(go, "wooden_shield", front), rig.Shield.sprite.name);

                var both = FrameOf(sockets, "body_attack_south-west_2");
                body.sprite = both.body;
                rig.Apply();
                // İnce ayar kılıcı bu yönde gövdenin arkasına aldıysa kalkanla sıralaması sorulmaz.
                if (RigExpectation.TweakFor(go, both).weaponLayer != EquipmentAdjustments.Layer.Behind)
                    Assert.Greater(rig.Weapon.sortingOrder, rig.Shield.sortingOrder, "İkisi de öndeyken kılıç kalkanın üstünde");
                else
                    Assert.Less(rig.Weapon.sortingOrder, body.sortingOrder, "İnce ayar: kılıç gövdenin arkasında");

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
                Assert.IsTrue(rig.Weapon.enabled, "Aşağı-çapraz blokta kılıç sağ elde görünür");
                Assert.Less(rig.Weapon.sortingOrder, body.sortingOrder, "Kalkan kalkınca kılıç gövdenin arkasından yukarı kalkar");

                body.sprite = FrameOf(sockets, "body_idle_west_0").body;
                rig.Apply();
                Assert.Less(rig.Weapon.sortingOrder, body.sortingOrder, "Sola bakarken kılıç uzak (sağ) elde, gövdenin arkasında");
                Assert.Greater(rig.Shield.sortingOrder, body.sortingOrder, "Sola bakarken kalkan yakın (sol) elde, önde");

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
