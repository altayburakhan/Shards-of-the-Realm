using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EquipmentTuningTests
    {
        private static CharacterSockets Sockets() => AssetDatabase.LoadAssetAtPath<CharacterSockets>(CharacterSocketsBuilder.AssetPath);

        private static SocketFrame FrameOf(CharacterSockets sockets, string name)
        {
            foreach (var f in sockets.Frames)
                if (f.body != null && f.body.name == name)
                    return f;
            Assert.Fail(name + " yok");
            return default;
        }

        [Test]
        public void SocketFrames_KnowTheirDirectionAndAnimation()
        {
            CharacterSocketsBuilder.ParseName("body_runattack_north-east_2_1", out var d, out var pose);
            Assert.AreEqual(Facing8.NorthEast, d);
            Assert.AreEqual(EquipmentPose.Attack, pose, "Koşarken saldırı da saldırı");
            CharacterSocketsBuilder.ParseName("body_runblock_west_3_0", out d, out pose);
            Assert.AreEqual(Facing8.West, d);
            Assert.AreEqual(EquipmentPose.Block, pose);

            var sockets = Sockets();
            var east = FrameOf(sockets, "body_idle_east_0");
            Assert.AreEqual(Facing8.East, east.direction);
            Assert.AreEqual(EquipmentPose.Idle, east.pose);
            Assert.AreEqual(EquipmentPose.Bash, FrameOf(sockets, "body_bash_south_1").pose);
        }

        [TestCase("east")]
        [TestCase("west")]
        public void RunningSideways_FarHandSwingsOppositeToTheNearArm(string dir)
        {
            // Sağa koşarken kalkan, sola koşarken kılıç gövdenin arkasındaki elde: öbür kolun tersine sallanır.
            var sockets = Sockets();
            var frames = new SocketFrame[4];
            for (int i = 0; i < 4; i++)
                frames[i] = FrameOf(sockets, $"body_run_{dir}_{i}");
            float Far(SocketFrame f) => dir == "east" ? f.shield.x : f.weapon.x;
            float Near(SocketFrame f) => dir == "east" ? f.weapon.x : f.shield.x;
            float min = float.MaxValue, max = float.MinValue;
            foreach (var f in frames)
            {
                min = Mathf.Min(min, Far(f));
                max = Mathf.Max(max, Far(f));
            }
            Assert.Greater(max - min, 6f, "Uzak eldeki parça koşarken sallanır");
            Assert.AreEqual(Mathf.Sign(Near(frames[0]) - Near(frames[3])), -Mathf.Sign(Far(frames[0]) - Far(frames[3])),
                "Kollar zıt yöne sallanır");
        }

        [Test]
        public void Rules_MatchDirectionAndAnimation_OffsetsAddUp_LastLayerWins()
        {
            var settings = ScriptableObject.CreateInstance<EquipmentAdjustments>();
            try
            {
                settings.Rules.Add(new EquipmentAdjustments.Rule
                {
                    direction = EquipmentAdjustments.Direction.East, shieldOffset = new Vector2(2f, 1f),
                    shieldLayer = EquipmentAdjustments.Layer.Front,
                });
                settings.Rules.Add(new EquipmentAdjustments.Rule
                {
                    pose = EquipmentAdjustments.Pose.Idle, shieldOffset = new Vector2(1f, 0f), weaponAngle = 10f, shieldAngle = 15f,
                    shieldLayer = EquipmentAdjustments.Layer.Behind, shieldView = EquipmentAdjustments.ShieldView.Side,
                });

                var eastIdle = settings.Resolve(Facing8.East, EquipmentPose.Idle);
                Assert.AreEqual(new Vector2(3f, 1f), eastIdle.shieldOffset, "Uyan kuralların kaymaları toplanır");
                Assert.AreEqual(10f, eastIdle.weaponAngle);
                Assert.AreEqual(15f, eastIdle.shieldAngle);
                Assert.AreEqual(EquipmentAdjustments.Layer.Behind, eastIdle.shieldLayer, "Alttaki kural geçerli");
                Assert.AreEqual(2, eastIdle.shieldView);

                var eastRun = settings.Resolve(Facing8.East, EquipmentPose.Run);
                Assert.AreEqual(new Vector2(2f, 1f), eastRun.shieldOffset, "Bekleme kuralı koşuya uymaz");
                Assert.AreEqual(-1, eastRun.shieldView, "Görünüş değişmez");

                var west = settings.Resolve(Facing8.West, EquipmentPose.Attack);
                Assert.AreEqual(Vector2.zero, west.shieldOffset, "Başka yön ve animasyon etkilenmez");
                Assert.AreEqual(EquipmentAdjustments.Layer.Unchanged, west.shieldLayer);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Player_HasTuning_AndRigAppliesItImmediately()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var prefabTuning = prefab.GetComponent<EquipmentTuning>();
            Assert.IsNotNull(prefabTuning, "Player'da ince ayar bileşeni");
            Assert.AreEqual(EquipmentTuningEditor.AssetPath, AssetDatabase.GetAssetPath(prefabTuning.Adjustments), "Ayarlar asset'te");

            var go = Object.Instantiate(prefab);
            var settings = ScriptableObject.CreateInstance<EquipmentAdjustments>();
            try
            {
                go.GetComponent<EquipmentTuning>().Configure(settings);
                var rig = go.GetComponent<EquipmentRig>();
                var body = go.transform.Find("Sprite").GetComponent<SpriteRenderer>();
                var sockets = Sockets();
                body.sprite = FrameOf(sockets, "body_idle_east_0").body;
                rig.Apply();
                var shieldPivot = go.transform.Find("ShieldPivot");
                var before = shieldPivot.localPosition;
                Assert.Less(rig.Shield.sortingOrder, body.sortingOrder, "Sağa bakarken kalkan arkada");
                var swordAngle = go.transform.Find("WeaponPivot").localEulerAngles.z;

                settings.Rules.Add(new EquipmentAdjustments.Rule
                {
                    direction = EquipmentAdjustments.Direction.East, shieldOffset = new Vector2(-4f, 2f),
                    shieldLayer = EquipmentAdjustments.Layer.Front, shieldView = EquipmentAdjustments.ShieldView.Side,
                    shieldAngle = 20f, weaponAngle = 30f,
                });
                settings.MarkChanged();
                rig.Apply();     // kare değişmeden de yeniden yerleştirir
                var moved = shieldPivot.localPosition - before;
                Assert.AreEqual(-4f / sockets.PixelsPerUnit, moved.x, 0.0001f, "Piksel kadar sola");
                Assert.AreEqual(2f / sockets.PixelsPerUnit, moved.y, 0.0001f, "Piksel kadar yukarı");
                Assert.Greater(rig.Shield.sortingOrder, body.sortingOrder, "Önde çizilir");
                StringAssert.EndsWith("_west", rig.Shield.sprite.name, "Yan görünüş");
                Assert.AreEqual(20f, shieldPivot.localEulerAngles.z, 0.01f, "Kalkan döner");
                Assert.AreEqual(30f, Mathf.DeltaAngle(swordAngle, go.transform.Find("WeaponPivot").localEulerAngles.z), 0.01f, "Kılıç döner");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(settings);
            }
        }
    }
}
