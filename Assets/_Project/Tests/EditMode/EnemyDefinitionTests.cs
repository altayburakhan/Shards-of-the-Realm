using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyDefinitionTests
    {
        private EnemyDefinition definition;

        [SetUp]
        public void SetUp() => definition = ScriptableObject.CreateInstance<EnemyDefinition>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(definition);

        [Test]
        public void Validate_FixesNonsenseValues()
        {
            definition.maxHealth = -10;
            definition.moveSpeed = -1f;
            definition.attackDamage = -3;
            definition.attackRange = 0f;
            definition.attackWindup = -1f;

            definition.Validate();

            Assert.AreEqual(1, definition.maxHealth);
            Assert.AreEqual(0f, definition.moveSpeed);
            Assert.AreEqual(0, definition.attackDamage);
            Assert.Greater(definition.attackRange, 0f);
            Assert.AreEqual(0f, definition.attackWindup);
        }

        [Test]
        public void Validate_AggroRangeIsAtLeastAttackRange()
        {
            definition.attackRange = 3f;
            definition.aggroRange = 1f;

            definition.Validate();

            Assert.GreaterOrEqual(definition.aggroRange, definition.attackRange);
        }

        [Test]
        public void Validate_KeepsSensibleValues()
        {
            definition.maxHealth = 30;
            definition.moveSpeed = 1.8f;

            definition.Validate();

            Assert.AreEqual(30, definition.maxHealth);
            Assert.AreEqual(1.8f, definition.moveSpeed);
        }
    }
}
