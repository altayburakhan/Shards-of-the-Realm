using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MetaIntersectionTests
    {
        [Test]
        public void Intersection_NeedsBothNeighbours_AtLevelOne()
        {
            var recovery = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            recovery.id = "recovery";
            var thirdHit = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            thirdHit.id = "third_hit";
            var leech = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            leech.requires = recovery;
            leech.requiresLevel = 1;
            leech.requiresAlso = thirdHit;
            leech.requiresAlsoLevel = 1;
            leech.costs = new List<int> { 100 };
            try
            {
                var data = new ProgressData();
                Assert.IsFalse(MetaShop.IsUnlocked(leech, data));
                data.SetLevel("recovery", 1);
                Assert.IsFalse(MetaShop.IsUnlocked(leech, data), "Tek komşu yetmez");
                data.SetLevel("third_hit", 1);
                Assert.IsTrue(MetaShop.IsUnlocked(leech, data), "İkisi de 1. seviyede");
            }
            finally
            {
                Object.DestroyImmediate(recovery);
                Object.DestroyImmediate(thirdHit);
                Object.DestroyImmediate(leech);
            }
        }

        [Test]
        public void Catalog_HasSevenIntersections_BetweenNeighbours()
        {
            var catalog = MetaUpgradeBuilder.GetOrCreateCatalog(SandboxSceneBuilder.DefaultRoot);
            var top = catalog.upgrades.FindAll(u => u != null && u.tier == 2);
            Assert.AreEqual(7, top.Count, "Üst sıra: 5 kesişim, 2 uç (SHA-178: 3 dal)");
            Assert.AreEqual(5, top.FindAll(u => u.requiresAlso != null).Count);
            var leech = catalog.Find(MetaUpgradeBuilder.BloodLeech);
            Assert.AreEqual(MetaUpgradeBuilder.Recovery, leech.requires.id, "Toparlanma'nın sağ üstü");
            Assert.AreEqual(MetaUpgradeBuilder.ThirdHit, leech.requiresAlso.id, "3. Darbe'nin sol üstü");
            Assert.IsNull(catalog.Find(MetaUpgradeBuilder.LastBreath).requiresAlso, "Sol uç tek komşulu");
            Assert.IsNull(catalog.Find(MetaUpgradeBuilder.LuckyEscape).requiresAlso, "Sağ uç tek komşulu");
            Assert.IsNull(catalog.Find(MetaUpgradeBuilder.Roll), "Takla dalı kalktı");
        }

        [Test]
        public void Catalog_FourthRow_MergesNeighbouringIntersections_WithStrongBaseStats()
        {
            var catalog = MetaUpgradeBuilder.GetOrCreateCatalog(SandboxSceneBuilder.DefaultRoot);
            var row = catalog.upgrades.FindAll(u => u != null && u.tier == 3);
            Assert.AreEqual(6, row.Count, "Yedi kesişimin arasında altı");
            foreach (var upgrade in row)
            {
                Assert.IsNotNull(upgrade.requiresAlso, upgrade.id);
                Assert.AreEqual(2, upgrade.requires.tier, upgrade.id);
                Assert.AreEqual(2, upgrade.requiresAlso.tier, upgrade.id);
                Assert.GreaterOrEqual(upgrade.MaxLevel, 4, "Çok seviyeli");
            }
            var heart = catalog.Find(MetaUpgradeBuilder.GiantHeart);
            Assert.AreEqual(MetaUpgradeBuilder.LastBreath, heart.requires.id, "Son Nefes ile İkinci Rüzgâr birleşir");
            Assert.AreEqual(MetaUpgradeBuilder.SecondWind, heart.requiresAlso.id);
            Assert.AreEqual(MetaEffect.MaxHealthPercent, heart.effect);
            Assert.AreEqual(1f, heart.ValueAt(heart.MaxLevel), 0.001f, "5 seviyede +%100 can");
            var blade = catalog.Find(MetaUpgradeBuilder.MasterBlade);
            Assert.AreEqual(6, blade.MaxLevel);
            Assert.AreEqual(MetaEffect.AttackDamagePercent, blade.effect);
            Assert.AreEqual(0.15f, blade.valuePerLevel, 0.001f, "Seviye başına +%15 hasar");
        }

        [Test]
        public void NewStats_BecomePlayerModifiers()
        {
            var catalog = ScriptableObject.CreateInstance<MetaUpgradeCatalog>();
            var crit = Make("crit", MetaEffect.CritChance, 0.03f);
            var speed = Make("speed", MetaEffect.MoveSpeed, 0.04f);
            var swift = Make("swift", MetaEffect.AttackSpeed, 0.05f);
            catalog.upgrades.AddRange(new[] { crit, speed, swift });
            try
            {
                var modifiers = MetaProgression.Modifiers(catalog, _ => 2);
                var stats = new PlayerStats();
                stats.SetBase(PlayerStat.MoveSpeed, 5f);
                stats.AddModifiers(modifiers);
                Assert.AreEqual(0.06f, stats.Get(PlayerStat.CritChance), 0.0001f);
                Assert.AreEqual(5f * 1.08f, stats.Get(PlayerStat.MoveSpeed), 0.0001f);
                Assert.AreEqual(1.1f, stats.Get(PlayerStat.AttackSpeed), 0.0001f);
                Assert.AreEqual("+%3 kritik", string.Format("+%{0} kritik", MetaUpgradeDefinition.FormatValue(crit.ShownValue)));
            }
            finally
            {
                Object.DestroyImmediate(crit);
                Object.DestroyImmediate(speed);
                Object.DestroyImmediate(swift);
                Object.DestroyImmediate(catalog);
            }
        }

        private static MetaUpgradeDefinition Make(string id, MetaEffect effect, float value)
        {
            var upgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            upgrade.id = id;
            upgrade.effect = effect;
            upgrade.valuePerLevel = value;
            upgrade.costs = new List<int> { 1, 1, 1 };
            return upgrade;
        }

        private static (GameObject go, Health health, MetaPerks perks) Player()
        {
            var go = new GameObject("Player", typeof(Rigidbody2D));
            var health = go.AddComponent<Health>();
            health.Configure(100, Faction.Player, 0f);
            var perks = go.AddComponent<MetaPerks>();
            // Editörde AddComponent OnEnable çalıştırmaz: olaylara elle bağlanır.
            typeof(MetaPerks).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(perks, null);
            return (go, health, perks);
        }

        [Test]
        public void LastBreath_SavesOncePerRoom()
        {
            var (go, health, perks) = Player();
            try
            {
                perks.LastBreath = true;
                health.TakeDamage(new DamageInfo(500, Vector2.right));
                Assert.IsFalse(health.IsDead, "İlk ölümcül vuruş savuşturuldu");
                Assert.IsTrue(perks.LastBreathUsed);
                health.TakeDamage(new DamageInfo(500, Vector2.right));
                Assert.IsTrue(health.IsDead, "Bölümde ikincisi savuşturulmaz");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SecondWind_HealsOverThreeSeconds_WhenLow_OncePerRoom()
        {
            var (go, health, perks) = Player();
            try
            {
                perks.SecondWind = 0.3f;
                health.TakeDamage(new DamageInfo(80, Vector2.right));
                Assert.AreEqual(20, health.Current);
                for (var t = 0f; t <= MetaPerks.SecondWindSeconds + 0.6f; t += MetaPerks.SecondWindTick)
                    perks.Tick(Time.time + t);
                Assert.AreEqual(50, health.Current, 1, "3 sn'de azami canın %30'u");
                Assert.IsTrue(perks.SecondWindUsed);
                perks.ResetRoom();
                Assert.IsFalse(perks.SecondWindUsed, "Yeni bölümde yeniden");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Blast_HitsEnemiesAround()
        {
            var (go, _, perks) = Player();
            var enemy = new GameObject("Enemy", typeof(CircleCollider2D));
            var enemyHealth = enemy.AddComponent<Health>();
            enemyHealth.Configure(50, Faction.Enemy, 0f);
            enemy.transform.position = new Vector3(1f, 0f, 0f);
            try
            {
                Physics2D.SyncTransforms();
                perks.DodgeBlast = 10;
                Assert.AreEqual(1, perks.Blast());
                Assert.AreEqual(40, enemyHealth.Current);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void InvulnerableHit_IsReportedAsEvaded()
        {
            var (go, health, _) = Player();
            try
            {
                var evaded = 0;
                health.Evaded += _ => evaded++;
                health.GrantInvulnerability(1f);
                Assert.AreEqual(0, health.TakeDamage(new DamageInfo(10, Vector2.right)));
                Assert.AreEqual(1, evaded, "Taklada atlatılan vuruş (Şanslı Kaçış dinler)");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
