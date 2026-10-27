using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ShieldBashTests
    {
        // Sahnedeki duvar ve düşmanlardan uzakta.
        private static readonly Vector3 Far = new Vector3(5000f, 5000f, 0f);

        private GameObject player;
        private PlayerCombat combat;
        private PlayerEquipment equipment;
        private ShieldBash bash;
        private readonly System.Collections.Generic.List<GameObject> spawned = new System.Collections.Generic.List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            player = Object.Instantiate(prefab, Far, Quaternion.identity);
            combat = player.GetComponent<PlayerCombat>();
            equipment = player.GetComponent<PlayerEquipment>();
            bash = player.GetComponent<ShieldBash>();
            // EditMode'da Awake çalışmaz.
            typeof(PlayerCombat).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(combat, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(player);
            foreach (var go in spawned)
                Object.DestroyImmediate(go);
            spawned.Clear();
        }

        private static EquipmentDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));

        private Health Enemy(Vector3 offset)
        {
            var go = new GameObject("Enemy", typeof(Rigidbody2D));
            go.transform.position = Far + offset;
            go.AddComponent<CircleCollider2D>().radius = 0.3f;
            var health = go.AddComponent<Health>();
            health.Configure(100, Faction.Enemy, 0f);
            go.AddComponent<Stagger>();
            spawned.Add(go);
            return health;
        }

        [Test]
        public void OnlyTheIronShield_GivesShieldBash()
        {
            Assert.AreEqual(EquipmentAbility.ShieldBash, Load("iron_shield").ability);
            foreach (var id in new[] { "wooden_shield", "gold_shield", "meteorite_shield", "wooden_sword", "iron_sword", "gold_sword", "meteorite_sword" })
                Assert.AreNotEqual(EquipmentAbility.ShieldBash, Load(id).ability, id);
            Assert.IsNotNull(bash, "Oyuncuda kalkan vuruşu bileşeni");
        }

        [Test]
        public void Bash_NeedsIronShield_AndRaisedShield_ThenWaitsForCooldown()
        {
            combat.SetAim(Vector2.left);
            equipment.Equip(Load("wooden_shield"));
            combat.SetBlocking(true);
            Assert.IsFalse(bash.TryBash(), "Tahta kalkanla kalkan vuruşu yok");

            equipment.Equip(Load("iron_shield"));
            combat.SetBlocking(false);
            Assert.IsFalse(bash.TryBash(), "Kalkan tutulmuyorsa vurmaz (sol tık kılıç saldırısıdır)");
            combat.SetBlocking(true);
            Assert.IsTrue(bash.TryBash(), "Sağ tık basılıyken sol tık: kalkan vuruşu");
            Assert.IsTrue(bash.IsBashing);
            bash.Tick(bash.Duration);
            Assert.IsFalse(bash.IsBashing);
            Assert.IsFalse(bash.TryBash(), "Bekleme süresi");
            Assert.Greater(bash.CooldownRemaining, 0f);
        }

        [Test]
        public void Bash_HitsWhenTheShieldIsForward_DamagesAndStunsEnemiesInFront()
        {
            var front = Enemy(Vector3.left * 0.7f);
            var behind = Enemy(Vector3.right * 0.7f);
            Physics2D.SyncTransforms();
            equipment.Equip(Load("iron_shield"));
            combat.SetAim(Vector2.left);
            combat.SetBlocking(true);

            Health hit = null;
            var dealt = 0;
            bash.HitLanded += (target, amount) => { hit = target; dealt = amount; };
            Assert.IsTrue(bash.TryBash());
            bash.Tick(bash.Duration * 0.25f);
            Assert.AreEqual(100, front.Current, "Kalkan öne gelmeden vurmaz");
            bash.Tick(bash.Duration * 0.5f);

            Assert.AreEqual(10, bash.Damage);
            Assert.AreEqual(90, front.Current, "Önündeki düşman 10 hasar alır");
            Assert.AreSame(front, hit);
            Assert.AreEqual(10, dealt);
            Assert.IsTrue(front.GetComponent<Stagger>().IsStunned, "1 sn sersemler");
            Assert.AreEqual(1f, bash.StunSeconds, 0.001f);
            Assert.AreEqual(100, behind.Current, "Arkadaki düşmana vurmaz");
        }

        [Test]
        public void Bash_PlaysItsAnimation_TowardTheAim()
        {
            var driver = player.GetComponent<PlayerAnimationDriver>();
            var animator = player.GetComponent<SpriteFrameAnimator>();
            driver.PlayBash(Vector2.left, bash.Duration);
            Assert.IsTrue(animator.IsPlayingClip);
            Assert.IsFalse(animator.IsHolding, "Bir kez oynar, sonra kalkan duruşuna döner");
            Assert.AreEqual("body_bash_west_0", animator.Target.sprite.name);
        }

        [Test]
        public void AfterBash_ShieldStaysRaised_InsteadOfLiftingAgain()
        {
            var driver = player.GetComponent<PlayerAnimationDriver>();
            var animator = player.GetComponent<SpriteFrameAnimator>();
            driver.PlayBash(Vector2.left, bash.Duration);
            animator.Tick(bash.Duration + 0.2f, 0f);
            Assert.IsFalse(animator.IsPlayingClip, "Vuruş bitti");

            driver.Tick(false, true, 10f, 0.35f, Vector2.left);
            Assert.AreEqual("body_block_west_3", animator.Target.sprite.name, "Kalkan kalkık kareden sürer");

            animator.StopHold();
            driver.Tick(false, false, 11f, 0.35f, Vector2.left);
            driver.Tick(false, true, 12f, 0.35f, Vector2.left);
            Assert.AreEqual("body_block_west_0", animator.Target.sprite.name, "Yeni kalkan duruşu baştan kalkar");
        }

        [Test]
        public void BashSockets_StartWhereTheRaisedShieldIs()
        {
            var sockets = AssetDatabase.LoadAssetAtPath<CharacterSockets>(CharacterSocketsBuilder.AssetPath);
            SocketFrame Frame(string name)
            {
                foreach (var f in sockets.Frames)
                    if (f.body != null && f.body.name == name)
                        return f;
                Assert.Fail(name);
                return default;
            }
            // Sol-aşağıda kalkan duruşu ekranın solunda: vuruş öbür yana sıçramaz, sola-aşağı itilir.
            var held = Frame("body_block_south-west_3");
            for (var i = 0; i < 4; i++)
            {
                var hit = Frame($"body_bash_south-west_{i}");
                Assert.Less(Vector2.Distance(held.shield, hit.shield), 5f, $"sol-aşağı {i}");
                Assert.AreEqual(held.shieldView, hit.shieldView);
            }
            Assert.Less(Frame("body_bash_south-west_2").shield.x, held.shield.x, "Vuruş anında sola itilmiş");
            // Sırtı dönükken ilk karede de kalkan başın yanında (kalkık duruşa yakın).
            Assert.Less(Vector2.Distance(Frame("body_block_north_3").shield, Frame("body_bash_north_0").shield), 5f);
            Assert.Less(Vector2.Distance(Frame("body_bash_north-east_1").shield, Frame("body_bash_north-east_0").shield), 5f);
        }
    }
}
