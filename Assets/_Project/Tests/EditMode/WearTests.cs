using System.IO;
using System.Reflection;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Ayakkabı ve eldiven yuvaları; envanterde fareyle açılan ayrıntı kutusu.</summary>
    public class WearTests
    {
        private GameObject hero;
        private GameObject canvas;
        private PlayerEquipment equipment;
        private EquipmentBag bag;
        private GameMenu menu;

        private const string DungeonScenePath = "Assets/_Project/Scenes/Dungeon.unity";

        private static EquipmentDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));

        [SetUp]
        public void SetUp()
        {
            hero = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            // EditMode'da Awake çalışmaz: değerler elle kurulur.
            var upgrades = hero.GetComponent<PlayerUpgrades>();
            typeof(PlayerUpgrades).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(upgrades, null);
            equipment = hero.GetComponent<PlayerEquipment>();
            bag = hero.GetComponent<EquipmentBag>();
            equipment.Equip(Load("wooden_sword"));
            canvas = new GameObject("Canvas", typeof(Canvas));
            var go = new GameObject("GameMenu", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            menu = go.AddComponent<GameMenu>();
            menu.Bind(null, null, equipment, null, null, null, null, null, null, null, Vector2.zero);
            menu.Open(GameMenu.Tab.Inventory);
        }

        [TearDown]
        public void TearDown()
        {
            menu.Close();
            Object.DestroyImmediate(canvas);
            Object.DestroyImmediate(hero);
        }

        [TestCase("linen_shoes", EquipmentSlot.Boots)]
        [TestCase("leather_boots", EquipmentSlot.Boots)]
        [TestCase("chain_boots", EquipmentSlot.Boots)]
        [TestCase("linen_gloves", EquipmentSlot.Gloves)]
        [TestCase("leather_gloves", EquipmentSlot.Gloves)]
        [TestCase("chain_gloves", EquipmentSlot.Gloves)]
        [TestCase("studded_boots", EquipmentSlot.Boots)]
        [TestCase("ring_mail_boots", EquipmentSlot.Boots)]
        [TestCase("scale_boots", EquipmentSlot.Boots)]
        [TestCase("brigandine_boots", EquipmentSlot.Boots)]
        [TestCase("iron_boots", EquipmentSlot.Boots)]
        [TestCase("plate_boots", EquipmentSlot.Boots)]
        [TestCase("knight_boots", EquipmentSlot.Boots)]
        [TestCase("shadow_boots", EquipmentSlot.Boots)]
        [TestCase("dragonscale_boots", EquipmentSlot.Boots)]
        [TestCase("crystal_boots", EquipmentSlot.Boots)]
        [TestCase("studded_gloves", EquipmentSlot.Gloves)]
        [TestCase("ring_mail_gloves", EquipmentSlot.Gloves)]
        [TestCase("scale_gauntlets", EquipmentSlot.Gloves)]
        [TestCase("brigandine_gloves", EquipmentSlot.Gloves)]
        [TestCase("iron_gauntlets", EquipmentSlot.Gloves)]
        [TestCase("plate_gauntlets", EquipmentSlot.Gloves)]
        [TestCase("knight_gauntlets", EquipmentSlot.Gloves)]
        [TestCase("shadow_gloves", EquipmentSlot.Gloves)]
        [TestCase("dragonscale_gauntlets", EquipmentSlot.Gloves)]
        [TestCase("crystal_gauntlets", EquipmentSlot.Gloves)]
        public void Wear_IsValid_HasIcon_AndStats(string id, EquipmentSlot slot)
        {
            var item = Load(id);
            Assert.IsNotNull(item, id);
            Assert.AreEqual(slot, item.slot);
            Assert.IsTrue(item.IsValid);
            Assert.IsNotNull(EquipmentPickup.IconOf(item), "Menüde ve yerde görünen resmi");
            Assert.IsNotEmpty(item.modifiers);
        }

        [Test]
        public void BootsAndGloves_AsManyAsArmors()
        {
            var wears = EquipmentBuilder.Wears();
            var armors = EquipmentBuilder.Armors().Length;
            Assert.AreEqual(armors, System.Array.FindAll(wears, w => w.slot == EquipmentSlot.Boots).Length, "Zırhlarla aynı sayıda ayakkabı");
            Assert.AreEqual(armors, System.Array.FindAll(wears, w => w.slot == EquipmentSlot.Gloves).Length, "Zırhlarla aynı sayıda eldiven");
        }

        [TestCase("chain_boots", GameMenu.DollSlot.Boots, GameMenu.DollSlot.Gloves, PlayerStat.MoveSpeed)]
        [TestCase("chain_gloves", GameMenu.DollSlot.Gloves, GameMenu.DollSlot.Boots, PlayerStat.AttackSpeed)]
        public void Wear_GoesOnlyInItsSlot_AndItsStatsComeAndGo(string id, GameMenu.DollSlot doll, GameMenu.DollSlot wrong, PlayerStat stat)
        {
            var item = Load(id);
            var stats = hero.GetComponent<PlayerUpgrades>().Stats;
            var before = stats.Get(stat);
            bag.TryAdd(item, EquipmentTier.Blue);
            menu.RefreshInventory();

            Assert.IsFalse(menu.MoveItem(GameMenu.BagId(0), (int)wrong), "Başka yuvaya girmez");
            Assert.IsTrue(menu.QuickMove(GameMenu.BagId(0)), "Çift tıkla kendi yuvasına");
            Assert.AreSame(item, equipment.ItemIn(item.slot));
            Assert.AreEqual(EquipmentTier.Blue, equipment.TierOf(item.slot));
            Assert.Greater(stats.Get(stat), before);

            Assert.IsTrue(menu.QuickMove((int)doll), "Çantaya çıkar");
            Assert.IsNull(equipment.ItemIn(item.slot));
            Assert.AreEqual(before, stats.Get(stat), 1e-4f);
            Assert.AreSame(item, bag[0].item);
        }

        [TestCase("gambeson")]
        [TestCase("leather_cuirass")]
        [TestCase("chainmail")]
        [TestCase("linen_shoes")]
        [TestCase("leather_boots")]
        [TestCase("chain_boots")]
        [TestCase("linen_gloves")]
        [TestCase("leather_gloves")]
        [TestCase("chain_gloves")]
        public void Clothes_DropLikeSwordsAndShields_AndGrowWithTier(string id)
        {
            var item = Load(id);
            var guid = AssetDatabase.AssetPathToGUID(EquipmentBuilder.AssetPath(id));
            StringAssert.Contains(guid, File.ReadAllText(DungeonScenePath), "Zindandaki düşme havuzunda");
            Assert.IsTrue(item.tierGlow, "Yerde tier rengi görünür");
            Assert.IsNotEmpty(item.modifiers, "Değeri var");
            Assert.Greater(item.ModifiersFor(EquipmentTier.Orange).Count, item.ModifiersFor(EquipmentTier.White).Count, "Tier ekler");
        }

        [Test]
        public void Tip_FitsTheWindow_ForEveryItem()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:EquipmentDefinition", new[] { EquipmentBuilder.Folder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                bag.Take(0);
                bag.TryAdd(item, EquipmentTier.Orange);
                menu.RefreshInventory();
                menu.ShowTip(GameMenu.BagId(0));
                Assert.AreEqual(item.Name, menu.TipTitle);
                Assert.Greater(menu.TipSize.y, 60f, item.id + " kutusu içeriğe göre uzar");
                Assert.LessOrEqual(menu.TipSize.y, GameMenu.TipMaxHeight, item.id + " pencereye sığar");
            }
        }

        [Test]
        public void TipPosition_OpensBesideTheSlot_AndStaysInTheWindow()
        {
            var area = new Rect(-560f, -320f, 1120f, 640f);
            var size = new Vector2(GameMenu.TipWidth, 200f);
            var left = GameMenu.TipPosition(new Rect(-400f, 0f, 64f, 64f), area, size);
            Assert.Greater(left.x, -336f, "Yer varsa sağında");
            var right = GameMenu.TipPosition(new Rect(400f, 0f, 72f, 72f), area, size);
            Assert.LessOrEqual(right.x + size.x, 400f, "Sağa sığmazsa solunda");
            var low = GameMenu.TipPosition(new Rect(0f, -310f, 72f, 72f), area, size);
            Assert.GreaterOrEqual(low.y - size.y, area.yMin, "Alttan taşmaz");
        }
    }
}
