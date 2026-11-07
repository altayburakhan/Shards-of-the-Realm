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
    /// <summary>Alt ortadaki "Kırık Hilal" gövdesi: kanatlar, can küresi, Gerilim hilalleri ve yuvarlak yetenek yuvaları.</summary>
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
        public void Panel_SitsBottomCenter_OnWingArt_PixelExact()
        {
            Assert.AreEqual(new Vector2(0.5f, 0f), panel.anchorMin);
            Assert.AreEqual(HudBuilder.PanelScale, panel.localScale.x, 1e-4f, "Ekranı az kaplasın diye küçültülmüş");
            Assert.Less(HudBuilder.PanelScale, 2f / 3f, "Kullanıcı 2/3'ü büyük buldu");
            Assert.AreEqual(HudBuilder.PanelScale, GameMenu.BarScale, 1e-4f, "Sağ alttaki menü kanadı alt HUD'la aynı ölçekte");
            var wings = panel.Find("HudWings").GetComponent<Image>();
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.WingsSpritePath), wings.sprite);
            Assert.AreEqual(wings.sprite.rect.size, HudBuilder.PanelSize, "1 piksel = 1 HUD birimi");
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
            Assert.Greater(panel.sizeDelta.x, SkillBar.Size.x, "Yuvalar gövdenin içinde");
            Assert.Greater(panel.sizeDelta.y, SkillBar.Size.y);
        }

        [Test]
        public void Wings_MirrorTheMouse_AndSlotsAreNotInARow()
        {
            Assert.Less(SkillBar.SlotCenters[SkillBar.Sword].x, 0f, "Sol tık solda");
            Assert.Greater(SkillBar.SlotCenters[SkillBar.Shield].x, 0f, "Sağ tık sağda");
            Assert.Greater(SkillBar.SizeOf(SkillBar.Sword), SkillBar.SizeOf(SkillBar.Special), "Ana yuvalar büyük");
            Assert.Greater(SkillBar.SlotCenters[SkillBar.Special].y, SkillBar.SlotCenters[SkillBar.Sword].y, "Üçgen dizilim");
            for (var i = 0; i < SkillBar.SlotCount; i++)
                for (var j = i + 1; j < SkillBar.SlotCount; j++)
                    Assert.GreaterOrEqual(Vector2.Distance(SkillBar.SlotCenters[i], SkillBar.SlotCenters[j]),
                        (SkillBar.SizeOf(i) + SkillBar.SizeOf(j)) / 2f, "Yuvalar birbirine binmez");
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
            StringAssert.Contains(war.Description, tip, "Dil dosyasından, değerleri doldurulmuş açıklama");
            Assert.IsNotNull(counter.transform.GetChild(0).GetComponent<HudHoverTip>(), "Parşömenin üstüne gelince açılır");
        }

        [Test]
        public void HealthOrb_FillsFromBelow_StartsFull()
        {
            var hud = panel.GetComponent<PlayerHud>();
            Assert.IsTrue(hud.HasBar);
            Assert.AreEqual(1f, hud.BarFraction);
            var fill = panel.Find("HealthBar/Fill").GetComponent<Image>();
            Assert.AreEqual(Image.Type.Filled, fill.type);
            Assert.AreEqual(Image.FillMethod.Vertical, fill.fillMethod);
            player.GetComponent<Health>().TakeDamageOverTime(player.GetComponent<Health>().Max / 2, null);
            Assert.AreEqual(0.5f, hud.BarFraction, 0.02f, "Can azalınca sıvı iner");
        }

        [Test]
        public void SkillSlots_AreRound_WithRadialCooldown_AndGlyphWhileEmpty()
        {
            var frame = panel.Find("SkillBar/Slot_Sword/Frame").GetComponent<Image>();
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.LargeSocketSpritePath), frame.sprite, "Büyük yuvarlak yuva");
            Assert.AreEqual(Color.white, frame.color, "Boşta renksiz");
            var cooldown = panel.Find("SkillBar/Slot_Shield/Cooldown").GetComponent<Image>();
            Assert.AreEqual(Image.FillMethod.Radial360, cooldown.fillMethod, "Bekleme saat gibi boşalır");
            HudFactory.SetFill(cooldown.rectTransform, 0.4f, true);
            Assert.AreEqual(0.4f, cooldown.fillAmount, 1e-4f);
            Assert.IsTrue(panel.Find("SkillBar/Slot_Special/Glyph").GetComponent<Image>().enabled, "Boş yuvada glif");
            Assert.AreEqual(Image.Type.Filled, panel.Find("HealthBar/GritCrescent/Fill").GetComponent<Image>().type, "Gerilim hilali alttan dolar");
        }

        [Test]
        public void Glyphs_BrightenWithGrit()
        {
            Assert.Greater(PlayerHud.GlyphAlpha(1f, 0f), PlayerHud.GlyphAlpha(0f, 0f) + 0.5f);
        }

        [Test]
        public void BashReady_NeedsShieldGritAndCooldown()
        {
            Assert.IsTrue(PlayerHud.BashReady(10f, 10f, true, 0f));
            Assert.IsFalse(PlayerHud.BashReady(9f, 10f, true, 0f), "Gerilim yetmiyor");
            Assert.IsFalse(PlayerHud.BashReady(10f, 10f, false, 0f), "Elde kalkan yok");
            Assert.IsFalse(PlayerHud.BashReady(10f, 10f, true, 0.5f), "Bekleme sürüyor");
            Assert.IsFalse(PlayerHud.BashReady(0f, 0f, true, 0f), "Boş Gerilim'le hazır sayılmaz");
        }

        [Test]
        public void BashCue_OnShieldSocket_HiddenUntilReady_AndGritHasHoverTip()
        {
            var cue = panel.Find("SkillBar/Slot_Shield/BashCue");
            Assert.IsNotNull(cue, "Kalkan yuvasında \"+ Sol Tık\" taşı");
            Assert.IsFalse(cue.gameObject.activeSelf, "Darbe hazır değilken gizli");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.SocketGlowSpritePath),
                panel.Find("SkillBar/Slot_Shield/BashGlow/Art").GetComponent<Image>().sprite);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Sprite>(HudBuilder.GritGlowSpritePath),
                panel.Find("HealthBar/GritGlow/Art").GetComponent<Image>().sprite);
            var hud = panel.GetComponent<PlayerHud>();
            Assert.IsFalse(hud.IsBashCueShown);
            foreach (var side in new[] { "GritHoverL", "GritHoverR" })
                Assert.IsNotNull(panel.Find("HealthBar/" + side).GetComponent<HudHoverTip>(), "Hilallerin üstüne gelince açıklama");
            StringAssert.Contains(Core.Localization.Loc.Get("hud.grit.name"), hud.TipFor(0));
            StringAssert.Contains(Core.Localization.Loc.Get("hud.grit.class"), hud.TipFor(0), "Sınıf özelliği olduğu yazar");
        }

        [Test]
        public void DodgeSlot_ShowsChargesOnlyWithMoreThanOne_SHA13()
        {
            Assert.AreEqual(string.Empty, SkillBar.ChargeText(1, 1), "Tek takla hakkında sayı yok");
            Assert.AreEqual("2", SkillBar.ChargeText(2, 3));
            var bar = panel.Find("SkillBar").GetComponent<SkillBar>();
            Assert.IsNotNull(panel.Find("SkillBar/Slot_Dodge/Count"), "Takla yuvasında sayı yeri");
            var dodge = player.GetComponent<PlayerDodge>();
            dodge.ExtraCharges = 2;
            bar.RefreshDodgeCharges(0f);
            Assert.AreEqual(dodge.MaxCharges.ToString(), bar.DodgeCountText, "Yükler dolu: hepsi yazar");
            Assert.AreEqual(bar.DodgeCountText, bar.CountOf(SkillBar.Dodge), "Telefon tuşu da aynı sayıyı gösterir");
            dodge.ExtraCharges = 0;
            bar.RefreshDodgeCharges(0f);
            Assert.AreEqual(string.Empty, bar.DodgeCountText);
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
