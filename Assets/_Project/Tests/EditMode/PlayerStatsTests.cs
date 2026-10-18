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
