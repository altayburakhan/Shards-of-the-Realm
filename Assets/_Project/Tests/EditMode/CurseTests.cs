using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class CurseTests
    {
        [Test]
        public void Curse_LastsByCurse_OneAtATime_FrailtyAndHordeApply()
        {
            var go = new GameObject("Player");
            try
            {
                var curse = go.AddComponent<PlayerCurse>();
                Assert.IsFalse(curse.IsCursed);
                Assert.AreEqual(10, curse.Filter(new DamageInfo(10, Vector2.right)).Amount, "Lanetsizken hasar aynı");

                Assert.IsTrue(curse.Apply(CurseId.Frailty));
                Assert.IsFalse(curse.Apply(CurseId.Horde), "Aynı anda tek lanet");
                Assert.AreEqual(13, curse.Filter(new DamageInfo(10, Vector2.right)).Amount, "Kırılganlık: +%30");
                Assert.AreEqual(1f, curse.EnemyDensityMultiplier);

                Assert.AreEqual(2, curse.RoomsLeft, "Kırılganlık 2 bölüm");
                curse.AdvanceRoom();
                Assert.IsTrue(curse.IsCursed, "Alındığı bölüm ve sonraki bölüm");
                curse.AdvanceRoom();
                Assert.IsFalse(curse.IsCursed);
                Assert.AreEqual(1, PlayerCurse.DurationOf(CurseId.Sluggish), "ağır lanet kısa");
                Assert.AreEqual(3, PlayerCurse.DurationOf(CurseId.Horde), "hafif lanet uzun");
                Assert.AreEqual(10, curse.Filter(new DamageInfo(10, Vector2.right)).Amount);

                Assert.IsTrue(curse.Apply(CurseId.Horde));
                Assert.AreEqual(PlayerCurse.HordeDensity, curse.EnemyDensityMultiplier);
                curse.Clear();
                Assert.AreEqual(1f, curse.EnemyDensityMultiplier);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Pool_HasFiveCurses_EachNamedAndStatCursesChangeStats()
        {
            Assert.AreEqual(5, PlayerCurse.Pool.Length);
            var names = new HashSet<string>();
            foreach (var id in PlayerCurse.Pool)
            {
                Assert.IsTrue(names.Add(PlayerCurse.NameOf(id)), "Adlar farklı");
                Assert.IsNotEmpty(PlayerCurse.DescriptionOf(id));
            }
            Assert.AreEqual(PlayerStat.AttackDamage, PlayerCurse.ModifiersFor(CurseId.Weakness)[0].stat);
            Assert.AreEqual(PlayerStat.MoveSpeed, PlayerCurse.ModifiersFor(CurseId.Sluggish)[0].stat);
            Assert.AreEqual(PlayerStat.MaxHealth, PlayerCurse.ModifiersFor(CurseId.Withering)[0].stat);
            Assert.IsEmpty(PlayerCurse.ModifiersFor(CurseId.Frailty));

            var seen = new HashSet<CurseId>();
            for (ulong seed = 1; seed < 200; seed++)
                seen.Add(CursedChest.PickCurse(seed));
            Assert.AreEqual(5, seen.Count, "Her lanet çıkabilir");
            Assert.AreEqual(CursedChest.PickCurse(42), CursedChest.PickCurse(42), "Aynı seed aynı lanet");
        }

        [Test]
        public void CursedTier_IsAtLeastBlue_LateRoomsCanBeOrange()
        {
            var orange = false;
            for (ulong seed = 1; seed < 300; seed++)
            {
                Assert.GreaterOrEqual((int)EquipmentTierOdds.RollCursed(2, seed), (int)EquipmentTier.Blue);
                orange |= EquipmentTierOdds.RollCursed(12, seed) == EquipmentTier.Orange;
            }
            Assert.IsTrue(orange);
        }

        [Test]
        public void Open_CursesPlayer_DropsWeapon_RefusesWhenAlreadyCursed()
        {
            var sword = ScriptableObject.CreateInstance<EquipmentDefinition>();
            sword.slot = EquipmentSlot.Weapon;
            var shield = ScriptableObject.CreateInstance<EquipmentDefinition>();
            shield.slot = EquipmentSlot.Shield;
            var player = new GameObject("Player");
            var first = new GameObject("Cursed", typeof(CircleCollider2D));
            var second = new GameObject("Cursed2", typeof(CircleCollider2D));
            try
            {
                Assert.AreSame(sword, CursedChest.PickWeapon(new[] { shield, sword, shield }, 7), "Yalnızca silah");

                var curse = player.AddComponent<PlayerCurse>();
                var chest = first.AddComponent<CursedChest>();
                chest.Configure(null, null, null, null, new[] { shield, sword }, null);
                chest.Setup(99, 12);
                EquipmentDefinition dropped = null;
                var droppedTier = EquipmentTier.White;
                chest.DropReward = (weapon, tier, at) =>
                {
                    dropped = weapon;
                    droppedTier = tier;
                    return null;
                };

                chest.Interact(player);
                Assert.IsTrue(chest.IsOpened);
                Assert.IsTrue(curse.IsCursed);
                Assert.AreEqual(chest.Curse, curse.Current);
                Assert.AreSame(sword, dropped);
                Assert.GreaterOrEqual((int)droppedTier, (int)EquipmentTier.Blue);
                Assert.IsFalse(chest.CanInteract, "Bir kez açılır");

                var other = second.AddComponent<CursedChest>();
                other.Configure(null, null, null, null, new[] { sword }, null);
                other.Setup(5, 4);
                other.Interact(player);
                Assert.IsFalse(other.IsOpened, "Lanetliyken açılmaz");
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(sword);
                Object.DestroyImmediate(shield);
            }
        }

        [Test]
        public void Prefab_IsBuilt_WithWeaponsAndPickup()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.CursedChestPrefabPath(SandboxSceneBuilder.DefaultRoot));
            Assert.IsNotNull(prefab, "Lanetli sandık prefab'ı kurulu");
            var chest = prefab.GetComponent<CursedChest>();
            Assert.IsNotNull(chest);
            var weapons = new SerializedObject(chest).FindProperty("weapons");
            Assert.Greater(weapons.arraySize, 0);
            Assert.IsNotNull(new SerializedObject(chest).FindProperty("pickupPrefab").objectReferenceValue);
        }
    }
}
