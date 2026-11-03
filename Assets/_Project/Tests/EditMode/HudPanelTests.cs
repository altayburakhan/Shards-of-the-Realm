using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Alt ortadaki tek HUD paneli: ahşap şerit, iki ejderha, can oluğu, yetenekler ve ekipman.</summary>
    public class HudPanelTests
    {
        private GameObject player;
        private GameObject canvas;
        private RectTransform panel;

        [SetUp]
        public void SetUp()
        {
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot)));
            player.transform.position = new Vector3(700f, 700f, 0f);
            canvas = new GameObject("Canvas", typeof(Canvas));
            panel = HudBuilder.BuildHud(canvas, player.GetComponent<Health>(), HudBuilder.PixelFont());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvas);
            Object.DestroyImmediate(player);
        }

        [Test]
        public void Panel_SitsBottomCenter_OnTiledCrystalBridge()
        {
            Assert.AreEqual(new Vector2(0.5f, 0f), panel.anchorMin);
            Assert.AreEqual(HudBuilder.PanelScale, panel.localScale.x, 1e-4f, "Ekranı az kaplasın diye küçültülmüş");
            Assert.Less(HudBuilder.PanelScale, 1f);
            var bar = panel.Find("Background").GetComponent<Image>();
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.BridgeSpritePath), bar.sprite, "İki ucu sivri kristal köprü");
            Assert.AreEqual(Image.Type.Tiled, bar.type);
            Assert.AreNotEqual(Vector4.zero, bar.sprite.border, "9-dilim kenarı ayarlı");
            Assert.AreEqual(1f, bar.pixelsPerUnit * bar.pixelsPerUnitMultiplier, 1e-4f, "1 piksel = 1 HUD birimi");
        }

        [Test]
        public void OnlySkills_NoEquipmentOrScrolls_NoDividers_AndPanelFitsThem()
        {
            var skills = panel.Find("SkillBar");
            Assert.IsNull(panel.Find("EquipmentPanel"), "Eldeki kılıç/kalkan HUD'da yok (envanter ekranında olacak)");
            Assert.IsNull(panel.Find("ScrollCounter"), "Parşömenler HUD'da yok");
            Assert.IsNull(panel.Find("Divider"), "Ayraç yok");
            Assert.AreEqual(SkillBar.SlotCount, skills.GetComponent<SkillBar>().BuiltSlots);
            Assert.IsNotNull(panel.Find("SkillBar/Slot_Special"), "Özel yetenek kutusu");
            Assert.IsNotNull(panel.Find("SkillBar/Slot_ShieldSpecial"), "Kalkan özel (R) kutusu");
            Assert.IsFalse(panel.Find("SkillBar/Slot_Special/Icon").GetComponent<Image>().enabled, "Yetenek yokken boş (beyaz kare yok)");
            Assert.Greater(panel.sizeDelta.x, SkillBar.Size.x, "Boyu içindekilere göre");
            Assert.Greater(panel.sizeDelta.y, SkillBar.Size.y);
        }

        [Test]
        public void Panel_IsWideAndLow()
        {
            Assert.Greater(panel.sizeDelta.x, 3f * panel.sizeDelta.y, "Yayvan (yalnızca yeteneklerle de)");
            Assert.LessOrEqual(panel.sizeDelta.y - SkillBar.Size.y, 24f, "Üstten basık (köprünün sivri uçlarına pay)");
        }

        [Test]
        public void HoveringASkill_ShowsItsTipAboveThatSlot()
        {
            var tooltip = HudBuilder.Tooltip(panel);
            Assert.IsFalse(tooltip.IsShown);
            Assert.AreEqual(panel.childCount - 1, tooltip.transform.GetSiblingIndex(), "En üstte çizilir");

            var slot = panel.Find("SkillBar/Slot_Shield");
            Assert.IsTrue(slot.Find("Frame").GetComponent<Image>().raycastTarget, "Kutu fareyi yakalar");
            slot.GetComponent<HudHoverTip>().Show();
            Assert.IsTrue(tooltip.IsShown);
            StringAssert.Contains("Kalkan", tooltip.Text);
            StringAssert.Contains("Sağ tık", tooltip.Text);
            var tipX = ((RectTransform)tooltip.transform).anchoredPosition.x;
            var slotX = panel.InverseTransformPoint(slot.position).x;
            Assert.AreEqual(slotX, tipX, 1f, "Simgenin hizasında");

            tooltip.Hide();
            Assert.IsFalse(tooltip.IsShown);
        }

        [Test]
        public void SwordAndShieldSlots_ShowHeldItems_TipNamesItInTierColor()
        {
            var bar = panel.Find("SkillBar").GetComponent<SkillBar>();
            var equipment = player.GetComponent<PlayerEquipment>();
            var iron = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentBuilder.AssetPath("iron_sword"));
            equipment.Equip(iron, EquipmentTier.Orange);
            bar.RefreshItems();

            var swordIcon = panel.Find("SkillBar/Slot_Sword/Icon").GetComponent<Image>();
            Assert.AreSame(World.EquipmentPickup.IconOf(iron), swordIcon.sprite, "Eldeki kılıcın simgesi");
            Assert.AreSame(World.EquipmentPickup.IconOf(equipment.Shield),
                panel.Find("SkillBar/Slot_Shield/Icon").GetComponent<Image>().sprite, "Eldeki kalkanın simgesi");

            var tip = bar.TipFor(SkillBar.Sword);
            var orange = ColorUtility.ToHtmlStringRGB(EquipmentTiers.ColorOf(EquipmentTier.Orange));
            StringAssert.StartsWith($"<color=#{orange}>{iron.displayName}</color>", tip, "Adı tier renginde");
            StringAssert.Contains(EquipmentPanel.DescribeEffect(EquipmentEffect.SetFlatDamageReduction,
                iron.EffectValue(EquipmentEffect.SetFlatDamageReduction, EquipmentTier.Orange)), tip, "Altında özellikleri");
            StringAssert.Contains("Sol tık", tip, "Yeteneği de");

            equipment.UnequipShield();
            bar.RefreshItems();
            Assert.IsFalse(panel.Find("SkillBar/Slot_Shield/Icon").GetComponent<Image>().enabled, "Kalkan yokken boş");
        }

        [Test]
        public void SkillTips_ShowCurrentValues()
        {
            var bar = panel.Find("SkillBar").GetComponent<SkillBar>();
            var combat = player.GetComponent<PlayerCombat>();
            StringAssert.Contains($"Hasar {combat.AttackDamage:0.##}", bar.TipFor(SkillBar.Sword));
            StringAssert.Contains($"-%{Mathf.RoundToInt(combat.BlockReduction * 100f)}", bar.TipFor(SkillBar.Shield));
            StringAssert.Contains("Bekleme", bar.TipFor(SkillBar.Dodge));
            StringAssert.Contains("\nR: ", bar.TipFor(SkillBar.ShieldSpecial));
            Assert.AreEqual(string.Empty, bar.TipFor(99));
        }

        [Test]
        public void ScrollTips_NameAndEffect()
        {
            var war = AssetDatabase.LoadAssetAtPath<ShardsOfTheRealm.Generation.ScrollDefinition>(DungeonSceneBuilder.ScrollFolder + "/war.asset");
            var counter = HudBuilder.BuildScrollCounter(canvas, null, new[] { war }, HudBuilder.PixelFont());
            var tip = counter.TipFor(0);
            StringAssert.Contains(war.displayName, tip);
            StringAssert.Contains(war.description, tip);
            Assert.IsNotNull(counter.transform.GetChild(0).GetComponent<HudHoverTip>(), "Parşömenin üstüne gelince açılır");
        }

        [Test]
        public void TwoDragons_AtTheEnds_FacingOutward()
        {
            var left = (RectTransform)panel.Find("DragonLeft");
            var right = (RectTransform)panel.Find("DragonRight");
            var dragon = AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.DragonSpritePath);
            Assert.AreSame(dragon, left.GetComponent<Image>().sprite);
            Assert.AreSame(dragon, right.GetComponent<Image>().sprite);
            Assert.AreEqual(0f, left.anchorMin.x);
            Assert.AreEqual(1f, right.anchorMin.x);
            Assert.AreEqual(-1f, left.localScale.x, "Aynalı: sola (dışa) bakar");
            Assert.AreEqual(1f, right.localScale.x, "Sağa (dışa) bakar");
            Assert.IsTrue(left.GetComponent<LayoutElement>().ignoreLayout, "Dizilime katılmaz");
        }

        [Test]
        public void HealthBar_OnTheTopEdge_StartsFull()
        {
            var hud = panel.GetComponent<PlayerHud>();
            Assert.IsTrue(hud.HasBar);
            Assert.AreEqual(1f, hud.BarFraction);
            var bar = (RectTransform)panel.Find("HealthBar");
            Assert.AreEqual(1f, bar.anchorMin.y, "Üst kenarda");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.HealthFillSpritePath),
                bar.Find("Fill").GetComponent<Image>().sprite);
        }

        [Test]
        public void SkillSlots_AreHexagons_WithShapedCooldown_AndGlowWhileUsed()
        {
            var frame = panel.Find("SkillBar/Slot_Shield/Frame").GetComponent<Image>();
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.HexSpritePath), frame.sprite, "Altıgen kutu");
            Assert.AreEqual(Color.white, frame.color, "Boşta renksiz");
            var cooldown = panel.Find("SkillBar/Slot_Shield/Cooldown").GetComponent<Image>();
            Assert.AreEqual(Image.Type.Filled, cooldown.type, "Bekleme katmanı altıgenin içini doldurur");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.HexMaskSpritePath), cooldown.sprite);
            HudFactory.SetFill(cooldown.rectTransform, 0.4f, true);
            Assert.AreEqual(0.4f, cooldown.fillAmount, 1e-4f);
            var grit = panel.Find("HealthBar/GritCrystal/Fill").GetComponent<Image>();
            Assert.AreEqual(Image.Type.Filled, grit.type, "Gerilim kristali alttan yukarı dolar");
        }

        [Test]
        public void RoomPlaque_InTheTopRight()
        {
            var label = HudBuilder.BuildRoomPlaque(canvas, HudBuilder.PixelFont());
            var plaque = (RectTransform)label.transform.parent;
            Assert.AreSame(canvas.transform, plaque.parent, "Panelin dışında");
            Assert.AreEqual(Vector2.one, plaque.anchorMin, "Sağ üst köşe");
            Assert.AreEqual(Vector2.one, plaque.pivot, "Sola doğru uzar");
            Assert.IsNotNull(plaque.GetComponent<ContentSizeFitter>(), "Yazıya göre uzar");
        }
    }
}
