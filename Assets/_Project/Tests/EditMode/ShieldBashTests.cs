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
        public void AnyShield_CanBash_IronShieldGivesHealthInstead()
        {
            foreach (var id in new[] { "iron_shield", "wooden_shield", "gold_shield", "meteorite_shield" })
                Assert.AreNotEqual(EquipmentAbility.ShieldBash, Load(id).ability, id + ": darbe kalkanın yeteneği değil");
            Assert.IsNotNull(bash, "Oyuncuda Kalkan Darbesi bileşeni");
            Assert.IsNotNull(player.GetComponent<PlayerGrit>(), "Darbe Gerilim harcar");

            var iron = Load("iron_shield");
            var white = iron.tiers[(int)EquipmentTier.White].modifiers;
            Assert.IsTrue(white.Exists(m => m.stat == Gameplay.Upgrades.PlayerStat.MaxHealth && Mathf.Approximately(m.value, 10f)),
                "Demir Kalkan beyazda +10 azami can");
        }

        [Test]
        public void Bash_NeedsRaisedShield_AndEnoughGrit_ThenWaitsForCooldown()
        {
            Wake();
            combat.SetAim(Vector2.left);
            equipment.Equip(Load("wooden_shield"));
            combat.SetBlocking(false);
            grit.Add(40f);
            Assert.IsFalse(bash.TryBash(), "Kalkan tutulmuyorsa vurmaz (sol tık kılıç saldırısıdır)");

            combat.SetBlocking(true);
            grit.Spend();
            grit.Add(bash.MinGrit - 1f);
            var empty = false;
            bash.NotEnoughGrit += () => empty = true;
            Assert.IsFalse(bash.TryBash(), "Gerilim yetmezse vurmaz");
            Assert.IsTrue(empty, "HUD'a haber verir");

            grit.Add(30f);
            Assert.IsTrue(bash.TryBash(), "Tahta kalkanla da: sağ tık basılıyken sol tık");
            Assert.AreEqual(0f, grit.Current, "Bütün Gerilim harcanır");
            Assert.IsTrue(bash.IsBashing);
            bash.Tick(bash.Duration);
            Assert.IsFalse(bash.IsBashing);
            grit.Add(30f);
            Assert.IsFalse(bash.TryBash(), "Bekleme süresi");
            Assert.Greater(bash.CooldownRemaining, 0f);
        }

        [Test]
        public void Bash_DamageGrowsWithSpentGrit_GivesAShield_AndStunsEnemiesInFront()
        {
            Wake();
            var front = Enemy(Vector3.left * 1.5f);
            var behind = Enemy(Vector3.right * 0.7f);
            Physics2D.SyncTransforms();
            equipment.Equip(Load("iron_shield"));
            combat.SetAim(Vector2.left);
            combat.SetBlocking(true);
            grit.Add(40f);

            Health hit = null;
            var dealt = 0;
            bash.HitLanded += (target, amount) => { hit = target; dealt = amount; };
            Assert.IsTrue(bash.TryBash());
            Assert.AreEqual(Mathf.RoundToInt(40f * bash.ShieldFraction), player.GetComponent<EquipmentEffects>().ShieldPoints,
                "Harcanan Gerilim'in yarısı kadar şilt");
            bash.Tick(bash.Duration * 0.25f);
            Assert.AreEqual(100, front.Current, "Kalkan öne gelmeden vurmaz");
            bash.Tick(bash.Duration * 0.5f);

            Assert.AreEqual(bash.DamageFor(40f), bash.Damage);
            Assert.AreEqual(45, bash.Damage, "5 + harcanan Gerilim");
            Assert.AreSame(front, hit, "Öndeki dar şeritte 1.5 birim ötedeki düşmana ulaşır");
            Assert.AreEqual(55, front.Current);
            Assert.AreEqual(45, dealt);
            Assert.IsTrue(front.GetComponent<Stagger>().IsStunned, "1 sn sersemler");
            Assert.AreEqual(100, behind.Current, "Arkadaki düşmana vurmaz");
        }

        private PlayerGrit grit;

        /// <summary>Darbenin kullandığı bileşenler (editörde Awake çalışmaz).</summary>
        private void Wake()
        {
            foreach (var behaviour in new MonoBehaviour[] { player.GetComponent<Health>(), player.GetComponent<PlayerGrit>(),
                         player.GetComponent<EquipmentEffects>(), equipment, bash })
                behaviour?.GetType().GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                                                        System.Reflection.BindingFlags.NonPublic)?.Invoke(behaviour, null);
            grit = player.GetComponent<PlayerGrit>();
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
