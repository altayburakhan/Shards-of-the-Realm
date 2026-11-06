using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>M haritası (keşif) ve ekstra menü (envanter, harita, yetenekler, ayarlar).</summary>
    public class GameMenuTests
    {
        [Test]
        public void ShortcutKeys_OpenTheirTabs()
        {
            Assert.AreEqual(GameMenu.Tab.Inventory, GameMenu.TabFor(UnityEngine.InputSystem.Key.I));
            Assert.AreEqual(GameMenu.Tab.Map, GameMenu.TabFor(UnityEngine.InputSystem.Key.M));
            Assert.AreEqual(GameMenu.Tab.Skills, GameMenu.TabFor(UnityEngine.InputSystem.Key.T));
            Assert.IsNull(GameMenu.TabFor(UnityEngine.InputSystem.Key.E), "etkileşim tuşu menü açmaz");
            StringAssert.Contains("(I)", ShardsOfTheRealm.Core.Localization.Loc.Get(GameMenu.BarTips[0]));
            StringAssert.Contains("(T)", ShardsOfTheRealm.Core.Localization.Loc.Get(GameMenu.BarTips[2]));
        }

        private readonly List<Object> created = new List<Object>();
        private Tilemap floor;
        private Tilemap walls;
        private Transform player;

        [TearDown]
        public void Cleanup()
        {
            foreach (var obj in created)
                if (obj != null)
                    Object.DestroyImmediate(obj);
            created.Clear();
            Time.timeScale = 1f;
        }

        /// <summary>20x10 oda; x = 10'da baştan sona bir duvar, ortasında (y = 5) kapı.</summary>
        private MapExploration Room(bool door = false)
        {
            var grid = new GameObject("Grid", typeof(Grid));
            created.Add(grid);
            floor = new GameObject("Floor", typeof(Tilemap)).GetComponent<Tilemap>();
            floor.transform.SetParent(grid.transform, false);
            walls = new GameObject("Walls", typeof(Tilemap)).GetComponent<Tilemap>();
            walls.transform.SetParent(grid.transform, false);
            var tile = ScriptableObject.CreateInstance<Tile>();
            created.Add(tile);
            for (var x = 0; x < 20; x++)
            for (var y = 0; y < 10; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (x == 0 || y == 0 || x == 19 || y == 9 || (x == 10 && !(door && y == 5)))
                    walls.SetTile(cell, tile);
                else
                    floor.SetTile(cell, tile);
            }
            player = new GameObject("Player").transform;
            created.Add(player.gameObject);
            player.position = floor.GetCellCenterWorld(new Vector3Int(5, 5, 0));
            var exploration = new GameObject("Exploration").AddComponent<MapExploration>();
            created.Add(exploration.gameObject);
            exploration.Bind(floor, walls, null, player);
            return exploration;
        }

        [Test]
        public void Exploration_RevealsWhatThePlayerSees_NotBehindWalls()
        {
            var map = Room();
            Assert.AreEqual(20, map.Bounds.size.x);
            Assert.IsTrue(map.IsExplored(new Vector2Int(5, 5)));
            Assert.IsTrue(map.IsExplored(new Vector2Int(8, 5)), "Yakın zemin açık");
            Assert.AreEqual(MapExploration.MapCell.Wall, map.VisibleTypeOf(new Vector2Int(10, 5)), "Duvarın kendisi görünür");
            Assert.IsFalse(map.IsExplored(new Vector2Int(11, 5)), "Duvarın arkası görünmez");
            Assert.AreEqual(MapExploration.MapCell.Unknown, map.VisibleTypeOf(new Vector2Int(11, 5)));
        }

        [Test]
        public void Exploration_SeesThroughADoor_AndKeepsWhatWasSeen()
        {
            var map = Room(true);
            map.ResetMap();
            Assert.IsTrue(map.IsExplored(new Vector2Int(12, 5)), "Kapıdan görülür");
            var version = map.Version;
            player.position = floor.GetCellCenterWorld(new Vector3Int(15, 5, 0));
            Assert.Greater(map.RevealAround(player.position), 0);
            Assert.Greater(map.Version, version);
            Assert.IsTrue(map.IsExplored(new Vector2Int(5, 5)), "Görülen yer açık kalır");
        }

        private GameMenu Menu(MapExploration map, PlayerEquipment equipment = null)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas));
            created.Add(canvas);
            var go = new GameObject("GameMenu", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var menu = go.AddComponent<GameMenu>();
            menu.Bind(null, null, equipment, null, map, null, null, null, null, null, new Vector2(-8f, 8f));
            return menu;
        }

        [Test]
        public void MapTab_DrawsExploredCells()
        {
            var map = Room();
            var menu = Menu(map);
            Assert.IsTrue(menu.Open(GameMenu.Tab.Map));
            Assert.IsTrue(GameMenu.IsAnyOpen);
            var texture = menu.MapTexture;
            Assert.AreEqual(20, texture.width);
            Assert.AreEqual(10, texture.height);
            Assert.AreEqual(GameMenu.FloorColor.r, texture.GetPixel(5, 5).r, 0.01f, "Keşfedilen zemin");
            Assert.AreEqual(0f, texture.GetPixel(15, 5).a, "Keşfedilmeyen boş");
            menu.Toggle(GameMenu.Tab.Map);
            Assert.IsFalse(menu.IsOpen, "M yeniden basınca kapanır");
            Assert.IsFalse(GameMenu.IsAnyOpen);
        }

        [Test]
        public void InventoryAndSkills_DescribeWhatYouHave()
        {
            var map = Room();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                EditorTools.SandboxSceneBuilder.PrefabPath(EditorTools.SandboxSceneBuilder.DefaultRoot));
            var hero = Object.Instantiate(prefab);
            created.Add(hero);
            var equipment = hero.GetComponent<PlayerEquipment>();
            equipment.Equip(AssetDatabase.LoadAssetAtPath<EquipmentDefinition>("Assets/_Project/Data/Equipment/frost_sword.asset"),
                EquipmentTier.Blue);
            var menu = Menu(map, equipment);
            menu.Open(GameMenu.Tab.Inventory);
            StringAssert.Contains(equipment.Weapon.displayName, menu.InventoryText(0));
            menu.ShowTab(GameMenu.Tab.Skills);
            StringAssert.Contains("henüz yükseltme", menu.SkillsText);
            menu.Close();
        }

        [Test]
        public void Inventory_DragBetweenBagAndCharacter_AndDropToGround()
        {
            var map = Room();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                EditorTools.SandboxSceneBuilder.PrefabPath(EditorTools.SandboxSceneBuilder.DefaultRoot));
            var hero = Object.Instantiate(prefab);
            created.Add(hero);
            var equipment = hero.GetComponent<PlayerEquipment>();
            var bag = hero.GetComponent<EquipmentBag>();
            System.Func<string, EquipmentDefinition> load = id =>
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>($"Assets/_Project/Data/Equipment/{id}.asset");
            equipment.Equip(load("wooden_sword"));
            equipment.Equip(load("iron_shield"));
            bag.TryAdd(load("frost_sword"), EquipmentTier.Blue);

            var canvas = new GameObject("Canvas", typeof(Canvas));
            created.Add(canvas);
            var go = new GameObject("GameMenu", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var menu = go.AddComponent<GameMenu>();
            var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                EditorTools.DungeonSceneBuilder.EquipmentPickupPrefabPath(EditorTools.SandboxSceneBuilder.DefaultRoot));
            menu.Bind(null, null, equipment, null, map, null, null, null, null, null, Vector2.zero, equipmentPickup: pickupPrefab);
            menu.Open(GameMenu.Tab.Inventory);

            var weapon = (int)GameMenu.DollSlot.Weapon;
            Assert.IsFalse(menu.MoveItem(GameMenu.BagId(0), (int)GameMenu.DollSlot.Shield), "Kılıç kalkan yuvasına girmez");
            Assert.IsTrue(menu.MoveItem(GameMenu.BagId(0), weapon), "Çantadaki kılıç takılır");
            Assert.AreSame(load("frost_sword"), equipment.Weapon);
            Assert.AreEqual(EquipmentTier.Blue, equipment.WeaponTier);
            Assert.AreSame(load("wooden_sword"), bag[0].item, "Eski kılıç onun hücresine geçer");
            Assert.IsFalse(menu.MoveItem(weapon, GameMenu.BagId(5)), "Kılıç elden boşa çıkarılamaz");

            Assert.IsTrue(menu.MoveItem((int)GameMenu.DollSlot.Shield, GameMenu.BagId(5)), "Kalkan çantaya çıkarılır");
            Assert.IsNull(equipment.Shield);
            Assert.IsTrue(menu.MoveItem(GameMenu.BagId(5), GameMenu.BagId(1)), "Çantada yer değiştirir");
            Assert.AreSame(load("iron_shield"), bag[1].item);

            Assert.IsTrue(menu.DropToGround(GameMenu.BagId(1)), "Pencerenin dışına bırakılan yere düşer");
            Assert.IsTrue(bag[1].IsEmpty);
            var dropped = Object.FindObjectsByType<EquipmentPickup>(FindObjectsSortMode.None);
            Assert.AreEqual(1, dropped.Length);
            created.Add(dropped[0].gameObject);
            Assert.AreSame(load("iron_shield"), dropped[0].Item);
            Assert.IsFalse(menu.DropToGround(weapon), "Kılıç yere atılamaz");
            menu.Close();
        }

        [Test]
        public void Inventory_DoubleClick_EquipsFromBag_AndUnequipsToFirstFreeCell()
        {
            var map = Room();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                EditorTools.SandboxSceneBuilder.PrefabPath(EditorTools.SandboxSceneBuilder.DefaultRoot));
            var hero = Object.Instantiate(prefab);
            created.Add(hero);
            var equipment = hero.GetComponent<PlayerEquipment>();
            var bag = hero.GetComponent<EquipmentBag>();
            System.Func<string, EquipmentDefinition> load = id =>
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>($"Assets/_Project/Data/Equipment/{id}.asset");
            equipment.Equip(load("wooden_sword"));
            equipment.Equip(load("iron_shield"));
            bag.TryAdd(load("frost_sword"));
            bag.TryAdd(load("iron_shield"));
            bag.Take(0);

            var canvas = new GameObject("Canvas", typeof(Canvas));
            created.Add(canvas);
            var go = new GameObject("GameMenu", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var menu = go.AddComponent<GameMenu>();
            menu.Bind(null, null, equipment, null, map, null, null, null, null, null, Vector2.zero);
            menu.Open(GameMenu.Tab.Inventory);

            Assert.IsTrue(menu.QuickMove((int)GameMenu.DollSlot.Shield), "Takılı kalkan çantaya çıkar");
            Assert.IsNull(equipment.Shield);
            Assert.AreSame(load("iron_shield"), bag[0].item, "İlk boş hücreye");
            Assert.IsTrue(menu.QuickMove(GameMenu.BagId(1)), "Çantadaki kalkan kendi yuvasına takılır");
            Assert.AreSame(load("iron_shield"), equipment.Shield);
            Assert.IsFalse(menu.QuickMove((int)GameMenu.DollSlot.Weapon), "Kılıç çıkarılamaz");
            Assert.IsFalse(menu.QuickMove(GameMenu.BagId(5)), "Boş hücre bir şey yapmaz");

            menu.ShowTip(GameMenu.BagId(0));
            Assert.AreEqual(load("iron_shield").Name, menu.TipTitle, "Üstüne gelinen parçanın ayrıntısı açılır");
            Assert.IsTrue(menu.QuickMove(GameMenu.BagId(0)), "Takılınca eskisiyle yer değiştirir");
            Assert.AreEqual(load("iron_shield").Name, menu.TipTitle, "Kutunun yeni içeriğini yazar");
            menu.ShowTip(GameMenu.BagId(5));
            Assert.IsFalse(menu.IsTipShown, "Boş çanta hücresinde kutu yok");
            menu.ShowTip((int)GameMenu.DollSlot.Boots);
            Assert.AreEqual(Loc.Get("slot.boots"), menu.TipTitle, "Boş yuva adını yazar");
            menu.ShowTip(-1);
            Assert.AreEqual(string.Empty, menu.TipTitle, "Fare ayrılınca kapanır");
            menu.Close();
        }

        [Test]
        public void Skills_ListedWithLevels_AndItemSectionsSplitKeyAbilities()
        {
            var map = Room();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                EditorTools.SandboxSceneBuilder.PrefabPath(EditorTools.SandboxSceneBuilder.DefaultRoot));
            var hero = Object.Instantiate(prefab);
            created.Add(hero);
            var upgrades = hero.GetComponent<PlayerUpgrades>();
            // EditMode'da Awake çalışmaz: yükseltme bileşeni elle uyandırılır.
            typeof(PlayerUpgrades).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(upgrades, null);
            var upgrade = UpgradeDefinition.Create("test_power", "Güç", StatModifier.Multiply(PlayerStat.AttackDamage, 1.2f));
            upgrade.maxStacks = 3;
            Assert.IsTrue(upgrades.Apply(upgrade));
            Assert.IsTrue(upgrades.Apply(upgrade));

            var canvas = new GameObject("Canvas", typeof(Canvas));
            created.Add(canvas);
            var go = new GameObject("GameMenu", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var menu = go.AddComponent<GameMenu>();
            menu.Bind(null, null, hero.GetComponent<PlayerEquipment>(), upgrades, map, null, null, null, null, null, Vector2.zero);
            menu.Open(GameMenu.Tab.Skills);
            Assert.AreEqual(1, menu.ShownSkills.Count, "Aynı yükseltme bir kez listelenir");
            StringAssert.Contains("Güç 2/3", menu.SkillsText);
            menu.Close();
            Object.DestroyImmediate(upgrade);

            var frost = EquipmentPanel.Sections(
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>("Assets/_Project/Data/Equipment/frost_sword.asset"), EquipmentTier.Orange);
            Assert.IsTrue(frost.Abilities.Exists(line => line.StartsWith("Z:")), "Z yeteneği Yetenekler bölümünde");
            Assert.IsFalse(frost.Stats.Exists(EquipmentPanel.IsKeyLine));
            Assert.IsNotEmpty(frost.SetBonus);
        }
    }
}
