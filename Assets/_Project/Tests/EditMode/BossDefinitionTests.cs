using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class BossDefinitionTests
    {
        [Test]
        public void Definition_DrivesTheBoss_EnrageWidensSlashAndCharge()
        {
            var definition = ScriptableObject.CreateInstance<BossDefinition>();
            definition.displayName = "Test";
            definition.moveSpeed = 3.3f;
            definition.slashDamage = 31;
            definition.slashArc = 100f;
            definition.chargeWidth = 1.5f;
            definition.enragedSlashArcBonus = 20f;
            definition.enragedSlashReach = 2.6f;
            definition.enragedChargeWidthMultiplier = 1.4f;
            definition.tuning.slashReach = 2.2f;
            var go = new GameObject("Boss", typeof(Rigidbody2D));
            try
            {
                go.AddComponent<Health>();
                var boss = go.AddComponent<BossController>();
                boss.SetDefinition(definition);
                Assert.AreEqual("Test", boss.Name);
                Assert.AreEqual(3.3f, boss.MoveSpeed, 1e-4f);
                Assert.AreEqual(31, boss.SlashDamage);
                Assert.AreEqual(100f, boss.SlashArc, 1e-4f);
                Assert.AreEqual(2.2f, boss.SlashReach, 1e-4f);
                Assert.AreEqual(1.5f, boss.ChargeWidth, 1e-4f);

                boss.Pattern.Enrage();
                Assert.AreEqual(120f, boss.SlashArc, 1e-4f, "Öfkede koni 20 derece geniş");
                Assert.AreEqual(2.6f, boss.SlashReach, 1e-4f);
                Assert.AreEqual(1.5f * 1.4f, boss.ChargeWidth, 1e-4f);

                var copy = ScriptableObject.CreateInstance<BossDefinition>();
                boss.FillDefinition(copy);
                Assert.AreEqual(31, copy.slashDamage, "Kurucu varsayılanları asset'e yazar");
                Assert.AreEqual(1.4f, copy.enragedChargeWidthMultiplier, 1e-4f);
                Object.DestroyImmediate(copy);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(definition);
            }
        }
    }
}
