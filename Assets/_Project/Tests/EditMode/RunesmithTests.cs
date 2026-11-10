using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Rünbilimci: çatal yönleri, mermi sekmesi, gecikmeli rün ve tuzak, Ayna Rünü'nün hayaletleri.</summary>
    public class RunesmithTests
    {
        private readonly List<GameObject> created = new List<GameObject>();
        private float now;

        [SetUp]
        public void Setup()
        {
            now = 0f;
            MageEcho.Clock = () => now;
        }

        [TearDown]
        public void Cleanup()
        {
            MageEcho.Clock = () => Time.time;
            foreach (var go in created)
                if (go != null)
                    Object.DestroyImmediate(go);
            created.Clear();
            foreach (var rune in MageRune.Active.ToArray())
                if (rune != null)
                    Object.DestroyImmediate(rune.gameObject);
            MageRune.Active.Clear();
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            created.Add(go);
            return go;
        }

        [Test]
        public void ForkDirections_SpreadAroundAim()
        {
            var dirs = MageCasting.ForkDirections(Vector2.right, 3).ToArray();
            Assert.AreEqual(3, dirs.Length);
            Assert.AreEqual(Vector2.right.x, dirs[1].x, 0.001f, "Ortadaki nişana bakar");
            Assert.Greater(Vector2.Angle(dirs[0], dirs[2]), 2f * MageCasting.ForkSpreadDegrees - 0.1f);
        }

        [Test]
        public void Bolt_BouncesOffWall_InsteadOfVanishing()
        {
            var wall = Make("Wall");
            wall.transform.position = new Vector2(1f, 0f);
            var wallCollider = wall.AddComponent<BoxCollider2D>();
            var bolt = Make("Bolt");
            bolt.AddComponent<Rigidbody2D>();
            bolt.AddComponent<CircleCollider2D>();
            var projectile = bolt.AddComponent<Projectile>();
            projectile.Bounces = 1;
            projectile.BounceDamageBonus = 0.5f;
            projectile.Launch(Vector2.right, 5f, 10, 0f, Faction.Enemy, null);
            Assert.IsFalse(projectile.Hit(wallCollider), "Sekme hakkı varken sönmez");
            Assert.AreEqual(0, projectile.Bounces);
            Assert.AreEqual(15, projectile.Damage);
            Assert.Less(projectile.Direction.x, 0f, "Duvardan geri döner");
        }

        [Test]
        public void Mine_LinksPairs_AndRemovesLinksWhenGone()
        {
            var mage = Make("Mage");
            mage.AddComponent<Health>();
            var casting = mage.AddComponent<MageCasting>();
            var spell = new ElementSpell(new[] { MagicElement.Earth });
            var a = MageRune.Spawn(casting, spell, Vector2.zero, 10, false, 0f, true, null, 0);
            var b = MageRune.Spawn(casting, spell, Vector2.right, 10, false, 0f, true, null, 0);
            var c = MageRune.Spawn(casting, spell, Vector2.up, 10, false, 0f, true, null, 0);
            MageRune.Link(new[] { a, b, c }, 0.3f);
            Assert.AreEqual(2, a.Links.Count);
            Assert.IsFalse(a.IsArmed);
            a.Tick(MageRune.ArmSeconds + 0.01f);
            Assert.IsTrue(a.IsArmed);
            c.Remove();
            Assert.AreEqual(1, a.Links.Count);
        }

        [Test]
        public void DelayedRune_ExplodesAfterFuse()
        {
            var mage = Make("Mage");
            mage.AddComponent<Health>();
            var casting = mage.AddComponent<MageCasting>();
            var rune = MageRune.Spawn(casting, new ElementSpell(new[] { MagicElement.Fire }), Vector2.zero, 10, false, 1f,
                false, null, 0);
            rune.Tick(0.5f);
            Assert.IsTrue(MageRune.Active.Contains(rune));
            rune.Tick(0.6f);
            Assert.IsFalse(MageRune.Active.Contains(rune), "Fitil bitince patlar");
        }

        [Test]
        public void MirrorRune_LongerGhost_SecondGhost_AndFinale()
        {
            var echo = Make("Mage").AddComponent<MageEcho>();
            var values = new Dictionary<PlayerStat, float>
            {
                { PlayerStat.MirrorSeconds, 1f }, { PlayerStat.MirrorGhosts, 2f }, { PlayerStat.MirrorFinale, 3f },
            };
            echo.StatSource = stat => values.TryGetValue(stat, out var v) ? v : 0f;
            Assert.AreEqual(MageEcho.GhostSeconds + 1f, echo.GhostDuration);
            echo.Add(MageEcho.Max);
            echo.LeaveEcho(Vector2.zero);
            now += 0.5f;
            echo.LeaveEcho(Vector2.one);
            Assert.AreEqual(2, echo.ActiveGhosts.Count(), "Aynı anda 2 Yankı");
            now += 0.5f;
            echo.LeaveEcho(Vector2.left);
            Assert.AreEqual(2, echo.ActiveGhosts.Count(), "Üçüncüsü soluk kalır");
        }
    }
}
