using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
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
    }
}
