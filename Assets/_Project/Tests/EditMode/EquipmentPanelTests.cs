using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>HUD panelindeki ekipman kutuları: takılı parçalar, adları ve üstüne gelince açıklama.</summary>
    public class EquipmentPanelTests
    {
        private GameObject player;
        private GameObject canvas;
        private EquipmentPanel panel;
        private PlayerEquipment equipment;

        private static EquipmentDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath(id));

        [SetUp]
        public void SetUp()
        {
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            player.transform.position = new Vector3(700f, 700f, 0f);
            equipment = player.GetComponent<PlayerEquipment>();
            canvas = new GameObject("Canvas", typeof(Canvas));
            panel = HudBuilder.BuildEquipmentPanel(HudBuilder.BuildPanel(canvas, HudBuilder.PixelFont()), equipment);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvas);
            Object.DestroyImmediate(player);
            foreach (var wall in Object.FindObjectsByType<ShieldWall>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(wall.gameObject);
        }

        [Test]
        public void TwoBronzeBoxes_NoBackground_InsideTheHudPanel()
        {
            var box = AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.SlotSpritePath);
            Assert.IsNotNull(box);
            foreach (var slot in new[] { "WeaponSlot", "ShieldSlot" })
                Assert.AreSame(box, panel.transform.Find($"{slot}/Frame").GetComponent<UnityEngine.UI.Image>().sprite);
            Assert.IsNull(panel.GetComponent<UnityEngine.UI.Image>(), "Zemin yok (panelin ahşabı)");
            Assert.AreEqual(HudBuilder.HudPanelName, panel.transform.parent.name);
            Assert.LessOrEqual(((RectTransform)panel.transform).sizeDelta.y, SkillBar.SlotSize + 4f, "Küçük");
        }

        [Test]
        public void Slots_ShowTheEquippedItems_AndUpdateWhenTheyChange()
        {
            equipment.Equip(Load("iron_sword"));
            equipment.Equip(Load("gold_shield"));
            Assert.AreSame(Load("iron_sword").weaponSprite, panel.WeaponIcon);
            Assert.AreSame(EquipmentPickup.IconOf(Load("gold_shield")), panel.ShieldIcon);

            equipment.Equip(Load("meteorite_sword"));
            Assert.AreSame(Load("meteorite_sword").weaponSprite, panel.WeaponIcon, "Parça değişince güncellenir");
        }

        [Test]
        public void ShieldPlacedAsWall_LeavesTheShieldSlotEmpty()
        {
            equipment.Equip(Load("meteorite_shield"));
            player.GetComponent<PlayerCombat>().SetAim(Vector2.right);
            Physics2D.SyncTransforms();
            Assert.IsTrue(player.GetComponent<ShieldWallPlacer>().TryPlace());
            Assert.IsNull(panel.ShieldIcon, "Kalkan kutusu boş");
        }

        [Test]
        public void Hover_ShowsNameAndTraits()
        {
            equipment.Equip(Load("meteorite_sword"));
            panel.ShowTooltip(EquipmentSlot.Weapon);
            Assert.IsTrue(panel.IsTooltipShown);
            StringAssert.Contains("Meteorit Kılıç", panel.TooltipText);
            StringAssert.Contains("tuzak", panel.TooltipText);
            var tip = (RectTransform)HudBuilder.Tooltip((RectTransform)panel.transform.parent).transform;
            var text = tip.GetComponentInChildren<UnityEngine.UI.Text>();
            Assert.GreaterOrEqual(tip.sizeDelta.y, text.preferredHeight, "Kutu metne göre uzar, taşmaz");
            panel.HideTooltip();
            Assert.IsFalse(panel.IsTooltipShown);
        }

        [Test]
        public void Describe_ListsValuesAbilityAndChestBonus()
        {
            var iron = EquipmentPanel.Describe(Load("iron_sword"));
            StringAssert.Contains("Hasar +3", iron);
            StringAssert.Contains("Menzil +0.2 birim", iron);
            StringAssert.Contains("Blok +%5", EquipmentPanel.Describe(Load("iron_shield")));
            StringAssert.Contains("Kalkan vuruşu", EquipmentPanel.Describe(Load("iron_shield")));
            StringAssert.Contains("İkinci sandık şansı +%5", EquipmentPanel.Describe(Load("gold_sword")));
            StringAssert.Contains("duvar", EquipmentPanel.Describe(Load("meteorite_shield")));
            StringAssert.Contains("Ek özelliği yok", EquipmentPanel.Describe(Load("wooden_sword")));
        }
    }
}
