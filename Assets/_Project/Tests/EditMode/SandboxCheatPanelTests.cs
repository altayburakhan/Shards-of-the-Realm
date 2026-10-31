using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Sandbox hile paneli: yükseltme, ekipman, düşman/tuzak ve sıfırlama.</summary>
    public class SandboxCheatPanelTests
    {
        private GameObject player;
        private PlayerUpgrades upgrades;
        private SandboxCheatPanel panel;

        private static UpgradeDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(WarriorUpgradesBuilder.PathOf(id));

        [SetUp]
        public void SetUp()
        {
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            player.transform.position = new Vector3(600f, 600f, 0f);
            upgrades = player.GetComponent<PlayerUpgrades>();
            // EditMode'da Awake çalışmaz: yükseltme bileşenleri elle uyandırılır.
            foreach (var component in new MonoBehaviour[] { upgrades, player.GetComponent<PlayerCombat>() })
                component.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(component, null);
            player.GetComponent<PlayerCombat>().SetAim(Vector2.right);

            var root = SandboxSceneBuilder.DefaultRoot;
            var enemies = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.EnemyPrefabPath(root, SandboxSceneBuilder.SkeletonId)),
                AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.EnemyPrefabPath(root, SandboxSceneBuilder.GoblinId)),
            };
            panel = SandboxSceneBuilder.BuildCheatPanel(root, player, enemies);
        }

        [TearDown]
        public void TearDown()
        {
            if (panel != null)
            {
                foreach (var item in panel.Spawned.ToArray())
                {
                    if (item != null)
                        Object.DestroyImmediate(item);
                }
                Object.DestroyImmediate(panel.gameObject);
            }
            Object.DestroyImmediate(player);
        }

        [Test]
        public void Panel_ListsEveryUpgradeAndItem_AndSandboxHasIt()
        {
            var so = new SerializedObject(panel);
            var upgradeCount = AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { DungeonSceneBuilder.UpgradeFolder }).Length;
            Assert.AreEqual(upgradeCount, so.FindProperty("upgrades").arraySize, "Bütün yükseltmeler");
            var equipmentCount = AssetDatabase.FindAssets("t:EquipmentDefinition", new[] { EquipmentBuilder.Folder }).Length;
            Assert.AreEqual(equipmentCount, so.FindProperty("equipment").arraySize, "Bütün kılıç ve kalkanlar (yeniler de)");
            Assert.IsNotNull(so.FindProperty("trapPrefab").objectReferenceValue, "Tuzak (Meteorit Kılıç için)");
            Assert.GreaterOrEqual(so.FindProperty("enemyPrefabs").arraySize, 3, "İskelet, Goblin ve boss");
            Assert.AreEqual(string.Empty, ((UpgradeDefinition)so.FindProperty("upgrades").GetArrayElementAtIndex(0).objectReferenceValue).subclass,
                "Önce genel yükseltmeler");
        }

        [Test]
        public void Upgrades_NextTier_LastTier_AndClearingResetsEverything()
        {
            var combat = player.GetComponent<PlayerCombat>();
            var baseDamage = combat.AttackDamage;
            Assert.IsTrue(panel.TakeNext(Load("heavy_blow")));
            Assert.AreEqual(1, upgrades.LevelOf(Load("heavy_blow")));
            panel.TakeAll(Load("heavy_blow"));
            Assert.AreEqual(3, upgrades.LevelOf(Load("heavy_blow")), "Son tier");
            Assert.IsFalse(panel.TakeNext(Load("heavy_blow")), "Son tier'dan sonra alınmaz");
            Assert.IsTrue(upgrades.HasMastery(MasteryVisual.RedSwingCore));

            panel.Equip(AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath("iron_sword")));
            panel.ClearUpgrades();
            Assert.AreEqual(0, upgrades.Owned.Count);
            Assert.IsFalse(upgrades.HasMastery(MasteryVisual.RedSwingCore));
            Assert.AreEqual(baseDamage + 3f, combat.AttackDamage, 0.001f, "Yükseltmeler gider, Demir Kılıç'ın +3'ü kalır");
            Assert.IsTrue(panel.TakeNext(Load("heavy_blow")), "Yeniden alınabilir");
            Assert.AreEqual(1, upgrades.LevelOf(Load("heavy_blow")));
        }

        [Test]
        public void Equipment_EnemiesAndTraps_PlacedInFrontOfThePlayer_ClearedTogether()
        {
            var meteorite = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath("meteorite_sword"));
            panel.Equip(meteorite);
            Assert.AreSame(meteorite, player.GetComponent<PlayerEquipment>().Weapon);

            var so = new SerializedObject(panel);
            var trap = panel.Spawn((GameObject)so.FindProperty("trapPrefab").objectReferenceValue);
            Assert.IsNotNull(trap.GetComponent<Trap>());
            Assert.AreEqual(player.transform.position + Vector3.right * 2f, trap.transform.position, "Nişan yönünde, önüne");
            var enemy = panel.Spawn((GameObject)so.FindProperty("enemyPrefabs").GetArrayElementAtIndex(0).objectReferenceValue);
            var health = enemy.GetComponent<Health>();
            Assert.AreEqual(Faction.Enemy, health.Faction);

            panel.ClearWorld();
            Assert.IsTrue(health.IsDead, "Düşmanlar ölür");
            Assert.IsTrue(trap == null, "Tuzak kalkar");
        }

        [Test]
        public void Equip_UsesTheSelectedTier_AndPropsCanBePlaced()
        {
            var frost = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath("frost_sword"));
            CollectionAssert.Contains(panel.Equipment, frost, "Yeni eşyalar menüde");
            panel.SelectedTier = EquipmentTier.Purple;
            panel.Equip(frost);
            var equipment = player.GetComponent<PlayerEquipment>();
            Assert.AreSame(frost, equipment.Weapon);
            Assert.AreEqual(EquipmentTier.Purple, equipment.WeaponTier);

            Assert.AreEqual(6, panel.PropPrefabs.Count, "Fıçılar, küp, testi, mimik ve lanetli sandık");
            Assert.IsNotNull(panel.PropPrefabs[4].GetComponent<ShardsOfTheRealm.World.MimicChest>());
            Assert.IsNotNull(panel.PropPrefabs[5].GetComponent<ShardsOfTheRealm.World.CursedChest>());
            var prop = panel.Spawn(panel.PropPrefabs[0]);
            Assert.IsNotNull(prop.GetComponent<ShardsOfTheRealm.World.BreakableProp>());
        }

        [Test]
        public void ClearingUpgrades_KeepsEquipmentGroup()
        {
            var stats = new PlayerStats();
            stats.SetBase(PlayerStat.AttackDamage, 10f);
            stats.SetGroup("equipment:Weapon", new[] { StatModifier.Add(PlayerStat.AttackDamage, 3f) });
            stats.SetGroup("upgrade:heavy_blow", new[] { StatModifier.Multiply(PlayerStat.AttackDamage, 2f) });
            stats.AddModifiers(new[] { StatModifier.Multiply(PlayerStat.AttackDamage, 1.2f) });
            stats.ClearUpgrades();
            Assert.AreEqual(13f, stats.Get(PlayerStat.AttackDamage), 0.001f);
        }
    }
}
