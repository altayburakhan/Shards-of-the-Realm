using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Upgrades;

namespace ShardsOfTheRealm.Tests
{
    public class PlayerStatsTests
    {
        [Test]
        public void Defaults_AttackSpeedIsOneOthersZero()
        {
            var stats = new PlayerStats();
            Assert.AreEqual(1f, stats.Get(PlayerStat.AttackSpeed));
            Assert.AreEqual(0f, stats.Get(PlayerStat.CritChance));
        }

        [Test]
        public void Formula_AddThenMultiply_OrderIndependent()
        {
            var a = new PlayerStats();
            a.SetBase(PlayerStat.AttackDamage, 10f);
            a.AddModifiers(new[] { StatModifier.Multiply(PlayerStat.AttackDamage, 2f), StatModifier.Add(PlayerStat.AttackDamage, 5f) });

            var b = new PlayerStats();
            b.SetBase(PlayerStat.AttackDamage, 10f);
            b.AddModifiers(new[] { StatModifier.Add(PlayerStat.AttackDamage, 5f), StatModifier.Multiply(PlayerStat.AttackDamage, 2f) });

            Assert.AreEqual(30f, a.Get(PlayerStat.AttackDamage), 0.0001f, "(10 + 5) × 2");
            Assert.AreEqual(a.Get(PlayerStat.AttackDamage), b.Get(PlayerStat.AttackDamage));
        }

        [Test]
        public void Percents_AddUp_InsteadOfMultiplying()
        {
            var stats = new PlayerStats();
            stats.SetBase(PlayerStat.AttackDamage, 10f);
            for (var i = 0; i < 3; i++)
                stats.AddModifiers(new[] { StatModifier.Multiply(PlayerStat.AttackDamage, 1.2f) });
            // Yetenek bonusları üst üste bindikçe azalır (SHA-5): 20 + 20×0.85 + 20×0.85² = +%51.45 (×1.73 de +%60 da değil).
            var stacked = 0.2f * (1f + PlayerStats.StackFalloff + PlayerStats.StackFalloff * PlayerStats.StackFalloff);
            Assert.AreEqual(10f * (1f + stacked), stats.Get(PlayerStat.AttackDamage), 0.0001f, "Üç kez +%20, azalarak");
            Assert.Less(stats.Get(PlayerStat.AttackDamage), 16f, "Düz toplamdan az");

            stats.SetGroup("heavy", new[] { StatModifier.Multiply(PlayerStat.AttackDamage, 2f) });
            Assert.AreEqual(10f * (2f + stacked), stats.Get(PlayerStat.AttackDamage), 0.0001f, "Ekipman gibi yetenek dışı +%100 tam sayılır");

            stats.SetBase(PlayerStat.AttackSpeed, 1f);
            stats.SetGroup("slow", new[] { StatModifier.Multiply(PlayerStat.AttackSpeed, 0.4f), StatModifier.Multiply(PlayerStat.AttackSpeed, 1.15f) });
            Assert.AreEqual(0.55f, stats.Get(PlayerStat.AttackSpeed), 0.0001f, "-%60 ve +%15 = -%45");
        }

        [Test]
        public void Results_AreClamped()
        {
            var stats = new PlayerStats();
            stats.SetBase(PlayerStat.MaxHealth, 10f);
            stats.AddModifiers(new[]
            {
                StatModifier.Add(PlayerStat.MaxHealth, -50f),
                StatModifier.Add(PlayerStat.CritChance, 3f),
                StatModifier.Add(PlayerStat.BlockReduction, 2f),
            });

            Assert.AreEqual(1f, stats.Get(PlayerStat.MaxHealth));
            Assert.AreEqual(1f, stats.Get(PlayerStat.CritChance));
            Assert.AreEqual(1f, stats.Get(PlayerStat.BlockReduction), 0.0001f, "Blok en fazla %100 keser (Sağlam Kalkan Tier 2)");
        }

        [Test]
        public void Changed_FiresOnModifiers()
        {
            var stats = new PlayerStats();
            var changes = 0;
            stats.Changed += () => changes++;
            stats.AddModifiers(new[] { StatModifier.Add(PlayerStat.MoveSpeed, 1f) });
            Assert.AreEqual(1, changes);
        }
    }
}
