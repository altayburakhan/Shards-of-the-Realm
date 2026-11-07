using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class DamageTypeTests
    {
        private static Health NewTarget(out DamageResistances resistances, out GameObject go)
        {
            go = new GameObject("Target");
            var health = go.AddComponent<Health>();
            health.Configure(1000, Faction.Enemy, 0f);
            resistances = go.AddComponent<DamageResistances>();
            return health;
        }

        [Test]
        public void Type_DefaultsFromKind_AndWithTypeKeepsTheRest()
        {
            Assert.AreEqual(DamageType.Physical, new DamageInfo(5, Vector2.right).Type);
            Assert.AreEqual(DamageType.Fire, new DamageInfo(5, Vector2.right, kind: DamageKind.Burn).Type);
            Assert.AreEqual(DamageType.Blood, new DamageInfo(5, Vector2.right, kind: DamageKind.Bleed).Type);
            var hit = new DamageInfo(7, Vector2.up, 2f, null, true).WithType(DamageType.Sound);
            Assert.AreEqual(DamageType.Sound, hit.Type);
            Assert.AreEqual(7, hit.Amount);
            Assert.IsTrue(hit.IsCritical);
            Assert.AreEqual(DamageType.Sound, hit.With(3, 0f).Type, "With tipi korur");
        }

        [Test]
        public void Apply_ResistWeakImmune()
        {
            Assert.AreEqual(75, DamageResistances.Apply(100, 0.25f));
            Assert.AreEqual(150, DamageResistances.Apply(100, -0.5f));
            Assert.AreEqual(0, DamageResistances.Apply(100, 1f));
            Assert.AreEqual(1, DamageResistances.Apply(2, 0.9f), "Dirençte en az 1");
            Assert.AreEqual(10, DamageResistances.Apply(100, 0.95f), "Bağışıklık dışı en fazla %90");
        }

        [Test]
        public void Health_ResistsByType_HitsAndOverTime()
        {
            var health = NewTarget(out var resistances, out var go);
            try
            {
                resistances.Set(DamageType.Fire, 0.5f);
                resistances.Set(DamageType.Water, -0.5f);
                resistances.Set(DamageType.Physical, 0.2f);

                Assert.AreEqual(20, health.TakeDamage(new DamageInfo(40, Vector2.right).WithType(DamageType.Fire)));
                Assert.AreEqual(60, health.TakeDamage(new DamageInfo(40, Vector2.right).WithType(DamageType.Water)));
                Assert.AreEqual(40, health.TakeDamage(new DamageInfo(50, Vector2.right)), "Fiziksel: zırh");
                Assert.AreEqual(50, health.TakeDamage(new DamageInfo(50, Vector2.right, ignoresArmor: true)),
                    "Zırhı yoksayan vuruş fiziksel direnci atlar");
                Assert.AreEqual(5, health.TakeDamageOverTime(10, null, DamageKind.Burn), "Yanma Ateş tipinde");
                Assert.AreEqual(10, health.TakeDamageOverTime(10, null, DamageKind.Poison), "Zehre direnç yok");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void NumberColor_ByType_CritStaysRed()
        {
            Assert.AreEqual(DamageNumberStyle.WaterColor, DamageNumberStyle.ColorFor(20, false, DamageType.Water));
            Assert.AreEqual(DamageNumberStyle.CritColor, DamageNumberStyle.ColorFor(20, true, DamageType.Water));
            Assert.AreEqual(DamageNumberStyle.ColorFor(20, false), DamageNumberStyle.ColorFor(20, false, DamageType.Physical));
        }
    
        [Test]
        public void Armor_GivesPhysicalResistance_WithDiminishingReturns()
        {
            Assert.AreEqual(0f, PlayerUpgrades.ArmorFraction(0f), 1e-5f);
            Assert.AreEqual(0.5f, PlayerUpgrades.ArmorFraction(100f), 1e-5f);
            Assert.AreEqual(20f / 120f, PlayerUpgrades.ArmorFraction(20f), 1e-5f);
            Assert.AreEqual(1f - 0.5f * 0.9f, PlayerUpgrades.PhysicalFraction(100f, 0.1f), 1e-5f, "Tablet direnciyle çarpılır");
            Assert.AreEqual(PlayerStat.FireResistance, PlayerUpgrades.ResistanceStat(DamageType.Fire));
            Assert.AreEqual(PlayerStat.BloodResistance, PlayerUpgrades.ResistanceStat(DamageType.Blood));
        }

        [Test]
        public void ArmorPieces_GiveArmorNotMaxHealth()
        {
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:EquipmentDefinition", new[] { "Assets/_Project/Data/Equipment" }))
            {
                var item = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (item == null || item.slot != EquipmentSlot.Armor)
                    continue;
                foreach (var tier in new[] { EquipmentTier.White, EquipmentTier.Orange })
                {
                    var mods = item.ModifiersFor(tier);
                    Assert.IsTrue(mods.Exists(m => m.stat == PlayerStat.Armor && m.value > 0f), item.id + " zırh verir");
                    Assert.IsFalse(mods.Exists(m => m.stat == PlayerStat.MaxHealth), item.id + " azami can vermez");
                }
            }
        }
    
        [Test]
        public void Swords_HitWithTheirSetType_ShieldsResistIt()
        {
            Assert.AreEqual(DamageType.Fire, EditorTools.EquipmentBuilder.WeaponTypeOf("magma"));
            Assert.AreEqual(DamageType.Water, EditorTools.EquipmentBuilder.WeaponTypeOf("sea"));
            Assert.AreEqual(DamageType.Sound, EditorTools.EquipmentBuilder.WeaponTypeOf("brass"));
            Assert.AreEqual(DamageType.Physical, EditorTools.EquipmentBuilder.WeaponTypeOf("iron"));
            var magma = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EditorTools.EquipmentBuilder.AssetPath("magma_sword"));
            Assert.AreEqual(DamageType.Fire, magma.damageType);
            var shield = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EditorTools.EquipmentBuilder.AssetPath("sea_shield"));
            Assert.IsTrue(shield.modifiers.Exists(m => m.stat == PlayerStat.WaterResistance && m.value > 0f));
            StringAssert.Contains(Core.Localization.Loc.Get("damage_type.fire"),
                UI.EquipmentPanel.Describe(magma, EquipmentTier.White));
        }
    
        [Test]
        public void WoodenSet_IsStarter_TooltipSaysCannotDrop()
        {
            foreach (var id in new[] { "wooden_sword", "wooden_shield" })
            {
                var item = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EditorTools.EquipmentBuilder.AssetPath(id));
                Assert.IsTrue(item.IsStarter, id);
                StringAssert.Contains(Core.Localization.Loc.Get("equipment.starter_locked"), UI.EquipmentPanel.Describe(item));
            }
            var iron = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EditorTools.EquipmentBuilder.AssetPath("iron_sword"));
            Assert.IsFalse(iron.IsStarter);
        }
    }
}
