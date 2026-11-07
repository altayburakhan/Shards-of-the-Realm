using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyDamageTypeTests
    {
        [Test]
        public void Table_HasEveryEnemyAndBoss()
        {
            var table = Resources.Load<EnemyDamageTable>(EnemyDamageTable.ResourceName);
            Assert.IsNotNull(table, "Resources/EnemyDamageTypes var");
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Project/Data/Enemies" }))
            {
                var enemy = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(table.Find(enemy.id), enemy.id + " tabloda");
            }
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:BossDefinition", new[] { "Assets/_Project/Data/Bosses" }))
            {
                var boss = UnityEditor.AssetDatabase.LoadAssetAtPath<BossDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(table.Find(boss.name), boss.name + " tabloda");
            }
        }

        [Test]
        public void ApplyTo_WritesResistances_AndEliteBonus()
        {
            var table = ScriptableObject.CreateInstance<EnemyDamageTable>();
            var row = new EnemyDamageTable.Entry { id = "Test", attackType = DamageType.Poison };
            row.SetResistance(DamageType.Fire, -0.5f);
            row.SetResistance(DamageType.Poison, 1f);
            table.entries.Add(row);
            var go = new GameObject("Enemy");
            go.AddComponent<Health>().Configure(100, Faction.Enemy, 0f);
            EnemyDamageTable.Override(table);
            try
            {
                Assert.AreEqual(DamageType.Poison, EnemyDamageTable.AttackTypeOf("Test"));
                Assert.AreEqual(DamageType.Physical, EnemyDamageTable.AttackTypeOf("Unknown"));
                EnemyDamageTable.ApplyTo(go, "Test", EliteElement.Fire);
                var resistances = go.GetComponent<DamageResistances>();
                Assert.AreEqual(0f, resistances.Get(DamageType.Fire), 1e-5f, "Zayıflık + ateş eliti bonusu");
                Assert.AreEqual(1f, resistances.Get(DamageType.Poison), 1e-5f);
                Assert.AreEqual(0, go.GetComponent<Health>().TakeDamageOverTime(5, null, DamageKind.Poison), "Zehre bağışık");
            }
            finally
            {
                EnemyDamageTable.Override(null);
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(table);
            }
        }

        [Test]
        public void SkeletonsResistBloodAndPoison_WeakToSound_NoEnemyFullyImmune()
        {
            var table = Resources.Load<EnemyDamageTable>(EnemyDamageTable.ResourceName);
            var skeleton = table.Find("Skeleton");
            Assert.Greater(skeleton.Resistance(DamageType.Blood), 0.5f);
            Assert.Greater(skeleton.Resistance(DamageType.Poison), 0.5f);
            Assert.Less(skeleton.Resistance(DamageType.Sound), 0f);
            foreach (var entry in table.entries)
            {
                for (var i = 0; i < DamageTypes.Count; i++)
                    Assert.Less(entry.Resistance((DamageType)i), 1f, entry.id + " hiçbir kılıca bağışık değil");
            }
        }
    
        [Test]
        public void EncounterCard_ShowsAttackWeakAndResist()
        {
            var line = UI.EncounterScreen.DamageTypeLine("Slime");
            StringAssert.Contains(Core.Localization.Loc.Get("damage_type.poison"), line);
            StringAssert.Contains(Core.Localization.Loc.Get("damage_type.fire"), line);
            Assert.IsNull(UI.EncounterScreen.DamageTypeLine("NotAnEnemy"));
        }
    }
}
