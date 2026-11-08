using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class PlayerGritTests
    {
        private GameObject player;

        [TearDown]
        public void TearDown()
        {
            if (player != null)
                Object.DestroyImmediate(player);
        }

        private PlayerGrit Grit()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            player = Object.Instantiate(prefab);
            // Editörde Awake/OnEnable çalışmaz: elle.
            foreach (var behaviour in player.GetComponents<MonoBehaviour>())
                behaviour.GetType().GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                                                       System.Reflection.BindingFlags.NonPublic)?.Invoke(behaviour, null);
            var grit = player.GetComponent<PlayerGrit>();
            Assert.IsNotNull(grit, "Oyuncu prefabında Gerilim var");
            typeof(PlayerGrit).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance |
                                                     System.Reflection.BindingFlags.NonPublic).Invoke(grit, null);
            return grit;
        }

        [Test]
        public void BlockedDamage_FillsUpToHalfOfMaxHealth_PerfectBlockDoubles()
        {
            var grit = Grit();
            var health = player.GetComponent<Health>();
            Assert.AreEqual(health.Max * 0.5f, grit.Max, 0.01f, "Sınır azami canın yarısı");

            Assert.AreEqual(8f, grit.GainFor(8, false));
            Assert.AreEqual(16f, grit.GainFor(8, true), "Kusursuz blok iki kat");

            // Önden gelen vuruş kalkanla karşılanır: kesilen kısım bara dolar.
            var combat = player.GetComponent<PlayerCombat>();
            combat.SetBlocking(true);
            var hit = new DamageInfo(20, -combat.Aim, 0f, null);
            var left = combat.Filter(hit);
            Assert.Greater(hit.Amount - left.Amount, 0, "Kalkan hasarın bir kısmını keser");
            Assert.AreEqual((hit.Amount - left.Amount) * grit.PerfectMultiplier, grit.Current, 0.01f,
                "Kalkan vuruştan hemen önce kalktı: kusursuz blok, kesilen hasarın iki katı dolar");

            grit.Add(1000f);
            Assert.AreEqual(grit.Max, grit.Current, 0.01f, "Sınırı geçmez");
            grit.CapBonus = 0.25f;
            Assert.AreEqual(health.Max * 0.5f * 1.25f, grit.Max, 0.01f, "Sağlam Kalkan sınırı büyütür");
        }

        [Test]
        public void Decays_AfterDelay_AndSpendEmptiesIt()
        {
            var grit = Grit();
            grit.Add(40f);
            var start = Time.time;
            grit.Tick(1f, start + grit.DecayDelay - 0.5f);
            Assert.AreEqual(40f, grit.Current, 0.01f, "Gecikme dolmadan erimez");
            grit.Tick(1f, start + grit.DecayDelay + 0.5f);
            Assert.AreEqual(40f * (1f - grit.DecayPerSecond), grit.Current, 0.01f, "Sonra her saniye %30 erir");

            var spent = grit.Spend();
            Assert.AreEqual(40f * (1f - grit.DecayPerSecond), spent, 0.01f);
            Assert.AreEqual(0f, grit.Current);
        }

        [Test]
        public void SturdyShieldTierThree_RaisesTheCap()
        {
            var grit = Grit();
            var upgrades = player.GetComponent<Gameplay.Upgrades.PlayerUpgrades>();
            var sturdy = AssetDatabase.LoadAssetAtPath<Gameplay.Upgrades.UpgradeDefinition>("Assets/_Project/Data/Upgrades/sturdy_shield.asset");
            upgrades.Apply(sturdy);
            upgrades.Apply(sturdy);
            Assert.AreEqual(0f, grit.CapBonus, "İlk iki kademe sınırı değiştirmez");
            upgrades.Apply(sturdy);
            Assert.AreEqual(0.25f, grit.CapBonus, 0.001f, "3. kademe: sınır %25 büyük");
        }

        [Test]
        public void SturdyShield_BuildsMoreGritPerTier()
        {
            var grit = Grit();
            var upgrades = player.GetComponent<Gameplay.Upgrades.PlayerUpgrades>();
            var sturdy = AssetDatabase.LoadAssetAtPath<Gameplay.Upgrades.UpgradeDefinition>("Assets/_Project/Data/Upgrades/sturdy_shield.asset");
            var expected = new[] { 0.2f, 0.3f, 0.4f };
            foreach (var bonus in expected)
            {
                upgrades.Apply(sturdy);
                Assert.AreEqual(bonus, grit.GainBonus, 0.001f);
                Assert.AreEqual(10f * (1f + bonus), grit.GainFor(10, false), 0.01f);
                Assert.AreEqual(20f * (1f + bonus), grit.GainFor(10, true), 0.01f, "Kusursuz blokta da artar");
            }
        }

        [Test]
        public void PerfectBlock_StunsTwoFourEightSeconds()
        {
            var block = AssetDatabase.LoadAssetAtPath<Gameplay.Upgrades.UpgradeDefinition>("Assets/_Project/Data/Upgrades/perfect_block.asset");
            var expected = new[] { 2f, 4f, 8f };
            for (var tier = 1; tier <= 3; tier++)
            {
                var stun = 0f;
                foreach (var modifier in block.ModifiersAt(tier))
                    if (modifier.stat == Gameplay.Upgrades.PlayerStat.PerfectBlockStunSeconds)
                        stun = modifier.value;
                Assert.AreEqual(expected[tier - 1], stun, 0.001f, $"{tier}. kademe");
            }
        }
    }
}
