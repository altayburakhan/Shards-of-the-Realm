using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class PlayerDodgeTests
    {
        [Test]
        public void Direction_FollowsMovement_ElseAim()
        {
            Assert.AreEqual(Vector2.left, PlayerDodge.ChooseDirection(Vector2.left, Vector2.up));
            Assert.AreEqual(Vector2.up, PlayerDodge.ChooseDirection(Vector2.zero, Vector2.up), "Duruyorsa fareye doğru");
            Assert.AreEqual(Vector2.down, PlayerDodge.ChooseDirection(Vector2.zero, Vector2.zero));
        }

        [Test]
        public void Roll_PlaysTheRollAnimationInItsDirection_SwordAndShieldHidden()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var player = Object.Instantiate(prefab);
            try
            {
                var roll = SandboxSceneBuilder.BodyFrames("roll");
                Assert.AreEqual(Facing8.Count * 4, roll.Length, "8 yön, 4 kare");
                var body = player.transform.Find("Sprite").GetComponent<SpriteRenderer>();
                var rig = player.GetComponent<EquipmentRig>();
                rig.Apply();
                Assert.IsTrue(rig.Weapon.enabled && rig.Shield.enabled, "Takla öncesi elde");

                player.GetComponent<PlayerAnimationDriver>().PlayRoll(Vector2.left, 0.2f);
                StringAssert.StartsWith("body_roll_west_", body.sprite.name, "Yuvarlanma yönünde takla");
                rig.Apply();
                Assert.IsFalse(rig.Weapon.enabled, "Taklada kılıç görünmez");
                Assert.IsFalse(rig.Shield.enabled, "Taklada kalkan görünmez");
                Assert.AreEqual(Quaternion.identity, body.transform.localRotation, "Gövde artık döndürülmez");
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void DodgeKey_IsSpace_AndClearHealIs15Percent()
        {
            var action = PlayerInputReader.CreateDodgeAction();
            try
            {
                Assert.AreEqual("<Keyboard>/space", action.bindings[0].path);
            }
            finally
            {
                action.Dispose();
            }
            Assert.AreEqual(0.15f, DungeonRun.RoomClearHealFraction);
        }
    }
}
