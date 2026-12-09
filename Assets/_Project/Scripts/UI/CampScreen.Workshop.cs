using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Demirci'nin Örs istasyonu (Atölye, SHA-98/104/103). Solda askı: seçili sınıfın iki alt sınıfı, her birinin üç parçası
    /// ve başlangıç takımı düğmesi. Ortada seçili parça örsün üstünde tier renginde parlar; üstünde adı, tieri ve bu tierin
    /// 40 çentikli izi (aşamaların başladığı çentikler işaretli, sonda tier atlatma kristali) ve beş tier taşı. Sağda şu
    /// anki değerler, beş özellik (açılanlar parlak, kapalılar açılacağı tierin renginde) ve bedel (simgeli, sahip/gerek).
    /// [Döv] örsün altında: vurunca kıvılcım, sarsıntı, çınlama; tier atlayınca yeni tierin renginde büyük patlama.
    /// </summary>
    public partial class CampScreen
    {
        private const string CantAffordHexWorkshop = "#FF6B5C";
        private const string AffordHexWorkshop = "#9CF08A";
        private const float RackWidth = 336f;
        private const float InfoWidth = 404f;
        private const float RackRowHeight = 70f;
        private const float ShowcaseIcon = 128f;
        private const float TrackCell = 8f;
        private const float TrackGap = 2f;
        private const float PunchTime = 0.3f;
        private const float FloatTextSeconds = 1.6f;
        private const int CostRows = 5;

        private GameObject workshopPanel;
        private RectTransform showcase;
        private Image showcaseIcon;
        private Image showcaseGlow;
        private Text showcaseName;
        private Text showcaseTier;
        private Text showcaseNext;
        private readonly List<Image> trackCells = new List<Image>();
        private readonly List<Image> tierGems = new List<Image>();
        private Image trackCrystal;
        private Button forgeButton;
        private Text forgeLabel;
        private Text infoNow;
        private Text infoFeaturesTitle;
        private Text infoFeatures;
        private Text infoCostTitle;
        private readonly List<(Image icon, Text label)> costRows = new List<(Image, Text)>();
        private CraftedGear.Piece selectedPiece;
        private float punchedAt = -10f;
        private Text floatText;
        private float floatTextAt = -10f;
        private CanvasGroup floatFade;
        private float bobPhase;
        private const float LevelUpSeconds = 0.9f;
        private const float BeamHeight = 340f;
        private float levelUpAt = -10f;
        private int levelUpCell = -1;
        private Color levelUpColor = Color.white;
        private Image levelBeam;
        private Image levelRingA;
        private Image levelRingB;
        private readonly List<Color> trackBase = new List<Color>();

        private readonly List<RackRow> rackRows = new List<RackRow>();
        private readonly List<(string subclass, Button button, Text label)> kitButtons = new List<(string, Button, Text)>();

        private class RackRow
        {
            public CraftedGear.Piece Piece;
            public Image Highlight;
            public Image Icon;
            public Text Name;
            public Text Level;
        }

        public CraftedGear.Piece SelectedPiece => selectedPiece;

        private static float WorkshopColumnX => (RackWidth - InfoWidth) * 0.5f;

        private void BuildWorkshop(RectTransform parent)
        {
            var area = HudFactory.Rect(parent, "Anvil", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(area);
            workshopPanel = area.gameObject;

            BuildRack(area);
            BuildInfo(area);
            BuildShowcase(area);

            // Asıl iş: örsün altında büyük, pirinç kenarlı levha.
            forgeButton = ForgedButton(area, "Forge", Loc.Get("smithy.forge"), PrimaryButtonFontSize, new Vector2(0.5f, 0f),
                new Vector2(WorkshopColumnX, PanelBottom + 26f), new Vector2(240f, 50f));
            SetForgedActive(forgeButton, true);
            forgeLabel = forgeButton.GetComponentInChildren<Text>();
            forgeButton.onClick.AddListener(() =>
            {
                if (selectedPiece != null)
                    UpgradePiece(selectedPiece);
            });

            floatText = HudFactory.Label(parent, "FloatText", font, 24, TextAnchor.MiddleCenter, GoldText);
            Place(floatText.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 40f));
            floatText.enabled = false;
            floatFade = floatText.gameObject.AddComponent<CanvasGroup>();
            floatFade.blocksRaycasts = false;
            workshopPanel.SetActive(false);
        }

        /// <summary>
        /// Askı: üstte iki alt sınıf sekmesi (seçili olan pirinç kenarlı), altında o alt sınıfın başlangıç takımı düğmesi
        /// ve beş parçası (silah, kalkan/odak, zırh, ayakkabı, eldiven). Diğer alt sınıfın parçaları sekmesine basınca görünür.
        /// </summary>
        private void BuildRack(RectTransform area)
        {
            var rack = SmithyPanel(area, "Rack", new Vector2(0f, 0.5f), new Vector2(24f, PanelCenterOffset.y),
                new Vector2(RackWidth, 532f));
            var classId = ClassCatalog.SelectedClassId;
            var subclasses = CraftedGear.SubclassesOf(classId);
            const float pad = 30f;
            var tabWidth = (RackWidth - pad * 2f - 8f) / subclasses.Length;
            for (var i = 0; i < subclasses.Length; i++)
            {
                var subclass = subclasses[i];
                var tab = ForgedButton(rack, "Tab" + subclass, Loc.Get("subclass." + subclass.ToLowerInvariant() + ".name"), 12,
                    new Vector2(0f, 1f), new Vector2(pad + i * (tabWidth + 8f), -30f), new Vector2(tabWidth, 38f), null, false);
                tab.onClick.AddListener(() => ShowSubclass(subclass));
                subclassTabs.Add((subclass, tab));

                var group = HudFactory.Rect(rack, "Group" + subclass, new Vector2(0f, 1f), Vector2.zero, new Vector2(RackWidth, 0f));
                group.pivot = new Vector2(0f, 1f);
                subclassGroups[subclass] = group.gameObject;
                var kit = ForgedButton(group, "Kit" + subclass, Loc.Get("camp.kit_choose"), 12, new Vector2(0f, 1f),
                    new Vector2(pad, -78f), new Vector2(RackWidth - pad * 2f, 32f), null, false);
                var kitLabel = kit.GetComponentInChildren<Text>();
                kit.onClick.AddListener(() => ChooseKit(classId, subclass));
                kitButtons.Add((subclass, kit, kitLabel));
                var y = -122f;
                foreach (var piece in CraftedGear.PiecesOf(subclass))
                {
                    rackRows.Add(BuildRackRow(group, piece, y));
                    y -= RackRowHeight;
                }
            }
        }

        private readonly List<(string subclass, Button button)> subclassTabs = new List<(string, Button)>();
        private readonly Dictionary<string, GameObject> subclassGroups = new Dictionary<string, GameObject>();
        private string shownSubclass;

        /// <summary>Sekmeye basınca o alt sınıfın parçaları görünür; seçili parça başka alt sınıftaysa ilk parçası seçilir.</summary>
        public void ShowSubclass(string subclass)
        {
            shownSubclass = subclass;
            if (selectedPiece == null || selectedPiece.Subclass != subclass)
            {
                foreach (var piece in CraftedGear.PiecesOf(subclass))
                {
                    SelectPiece(piece);
                    return;
                }
            }
            RefreshWorkshop();
        }

        private RackRow BuildRackRow(RectTransform rack, CraftedGear.Piece piece, float y)
        {
            var rect = HudFactory.Rect(rack, "Row_" + piece.Id, new Vector2(0f, 1f), new Vector2(28f, y), new Vector2(280f, RackRowHeight - 4f));
            rect.pivot = new Vector2(0f, 1f);
            var row = new RackRow { Piece = piece };
            row.Highlight = HudFactory.Fill(rect, "Highlight", new Color(1f, 1f, 1f, 0f));
            row.Highlight.raycastTarget = true;
            // Seçili satır: köz ışığı vuran dövme levha (düz turuncu kutu değil).
            if (buttonHover != null)
                HudFactory.SetSliced(row.Highlight, buttonHover, false, ButtonPixelScale);
            var slot = HudFactory.Rect(rect, "Slot", new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(48f, 48f));
            HudFactory.Fill(slot, "Back", new Color(0f, 0f, 0f, 0.55f));
            if (frame != null)
                HudFactory.Sliced(slot, "Frame", frame, false, PixelScale);
            var preview = CraftedGear.CreateItem(piece, 1);
            row.Icon = HudFactory.Icon(slot, "Icon", preview != null ? EquipmentPickup.IconOf(preview) : null, new Vector2(36f, 36f));
            row.Name = HudFactory.Label(rect, "Name", font, 16, TextAnchor.LowerLeft, SmithyInk);
            row.Name.supportRichText = true;
            Place(row.Name.rectTransform, new Vector2(0f, 0.5f), new Vector2(62f, 10f), new Vector2(214f, 20f));
            row.Name.rectTransform.pivot = new Vector2(0f, 0.5f);
            row.Level = HudFactory.Label(rect, "Level", font, 12, TextAnchor.UpperLeft, SmithyMuted);
            row.Level.supportRichText = true;
            Place(row.Level.rectTransform, new Vector2(0f, 0.5f), new Vector2(62f, -10f), new Vector2(214f, 18f));
            row.Level.rectTransform.pivot = new Vector2(0f, 0.5f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = row.Highlight;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => SelectPiece(piece));
            return row;
        }

        private void BuildInfo(RectTransform area)
        {
            var info = SmithyPanel(area, "Info", new Vector2(1f, 0.5f), new Vector2(-24f, PanelCenterOffset.y),
                new Vector2(InfoWidth, 532f));
            const float pad = 36f;
            var width = InfoWidth - pad * 2f;
            var nowTitle = SectionTitle(info, "NowTitle", Loc.Get("smithy.now"), new Vector2(pad, -34f), width);
            nowTitle.name = "NowTitle";
            infoNow = HudFactory.Label(info, "Now", font, 12, TextAnchor.UpperLeft, SmithyInk);
            infoNow.supportRichText = true;
            infoNow.horizontalOverflow = HorizontalWrapMode.Wrap;
            infoNow.lineSpacing = 1.25f;
            Place(infoNow.rectTransform, new Vector2(0f, 1f), new Vector2(pad, -58f), new Vector2(width, 72f));
            infoNow.rectTransform.pivot = new Vector2(0f, 1f);

            infoFeaturesTitle = SectionTitle(info, "FeaturesTitle", string.Empty, new Vector2(pad, -138f), width);
            infoFeatures = HudFactory.Label(info, "Features", font, 12, TextAnchor.UpperLeft, SmithyInk);
            infoFeatures.supportRichText = true;
            infoFeatures.horizontalOverflow = HorizontalWrapMode.Wrap;
            infoFeatures.lineSpacing = 1.2f;
            Place(infoFeatures.rectTransform, new Vector2(0f, 1f), new Vector2(pad, -162f), new Vector2(width, 150f));
            infoFeatures.rectTransform.pivot = new Vector2(0f, 1f);

            infoCostTitle = SectionTitle(info, "CostTitle", string.Empty, new Vector2(pad, -322f), width);
            for (var i = 0; i < CostRows; i++)
            {
                var label = CostRow(info, "Cost" + i, new Vector2(pad, -346f - i * 30f), out var icon);
                costRows.Add((icon, label));
            }
        }

        private Text SectionTitle(RectTransform parent, string name, string text, Vector2 position, float width)
        {
            var title = HudFactory.Label(parent, name, font, 16, TextAnchor.MiddleLeft, GoldText);
            title.text = text;
            Place(title.rectTransform, new Vector2(0f, 1f), position, new Vector2(width, 20f));
            title.rectTransform.pivot = new Vector2(0f, 1f);
            var rule = HudFactory.Fill(parent, name + "Rule", new Color(0.85f, 0.55f, 0.25f, 0.35f));
            Place(rule.rectTransform, new Vector2(0f, 1f), position + new Vector2(0f, -21f), new Vector2(width, 2f));
            rule.rectTransform.pivot = new Vector2(0f, 1f);
            return title;
        }

        private void BuildShowcase(RectTransform area)
        {
            var column = new Vector2(WorkshopColumnX, 0f);
            showcaseName = HudFactory.Label(area, "PieceName", font, 24, TextAnchor.MiddleCenter, Color.white);
            showcaseName.supportRichText = true;
            Place(showcaseName.rectTransform, new Vector2(0.5f, 1f), column + new Vector2(0f, -100f), new Vector2(500f, 30f));
            PixelTextEffect.Apply(showcaseName);
            showcaseTier = HudFactory.Label(area, "PieceTier", font, 16, TextAnchor.MiddleCenter, SmithyInk);
            showcaseTier.supportRichText = true;
            Place(showcaseTier.rectTransform, new Vector2(0.5f, 1f), column + new Vector2(0f, -138f), new Vector2(500f, 20f));
            PixelTextEffect.Apply(showcaseTier);

            // 40 çentik: aşama başlangıçları uzun ve altın kenarlı, sonda tier atlatma kristali.
            var track = HudFactory.Rect(area, "Track", new Vector2(0.5f, 1f), column + new Vector2(-10f, -166f),
                new Vector2(CraftedGear.LevelsPerTier * (TrackCell + TrackGap), 24f));
            for (var i = 0; i < CraftedGear.LevelsPerTier; i++)
            {
                var cell = HudFactory.Fill(track, "Cell" + (i + 1), Color.gray);
                var x = -track.sizeDelta.x * 0.5f + i * (TrackCell + TrackGap) + TrackCell * 0.5f;
                cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                cell.rectTransform.anchoredPosition = new Vector2(x, 0f);
                cell.rectTransform.sizeDelta = new Vector2(TrackCell, 10f);
                trackCells.Add(cell);
            }
            trackCrystal = HudFactory.Icon(track, "Crystal", CraftMaterials.Icon(CraftMaterial.CrystalShard), new Vector2(22f, 22f));
            trackCrystal.rectTransform.anchorMin = trackCrystal.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            trackCrystal.rectTransform.anchoredPosition = new Vector2(16f, 0f);

            for (var t = 0; t < CraftedGear.TierCount; t++)
            {
                var gem = HudFactory.Fill(area, "TierGem" + t, Color.gray);
                Place(gem.rectTransform, new Vector2(0.5f, 1f), column + new Vector2((t - 2) * 22f, -206f), new Vector2(12f, 12f));
                gem.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                tierGems.Add(gem);
            }

            showcaseNext = HudFactory.Label(area, "NextStage", font, 12, TextAnchor.MiddleCenter, SmithyInk);
            showcaseNext.supportRichText = true;
            showcaseNext.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(showcaseNext.rectTransform, new Vector2(0.5f, 1f), column + new Vector2(0f, -226f), new Vector2(470f, 20f));

            // Örsün üstündeki parça: yeri her karede arka planın kaymasına göre (UpdateWorkshopShowcase).
            showcase = HudFactory.Rect(area, "Showcase", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * ShowcaseIcon);
            // Seviye atlayınca örsten yükselen ışık sütunu (parçanın arkasında) ve dışa açılan iki halka (önünde).
            levelBeam = HudFactory.Fill(showcase, "Beam", Color.clear);
            levelBeam.rectTransform.anchorMin = levelBeam.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            levelBeam.rectTransform.pivot = new Vector2(0.5f, 0f);
            levelBeam.rectTransform.anchoredPosition = new Vector2(0f, -ShowcaseIcon * 0.5f);
            levelBeam.rectTransform.sizeDelta = Vector2.zero;
            showcaseGlow = HudFactory.Icon(showcase, "Glow", glowSprite, Vector2.one * ShowcaseIcon * 2.4f);
            showcaseIcon = HudFactory.Icon(showcase, "Icon", null, Vector2.one * ShowcaseIcon);
            var ring = PixelSprites.Ring;
            levelRingA = HudFactory.Icon(showcase, "RingA", ring, Vector2.one * ShowcaseIcon);
            levelRingB = HudFactory.Icon(showcase, "RingB", ring, Vector2.one * ShowcaseIcon);
            levelRingA.color = levelRingB.color = Color.clear;
            // Yazıların ve izin arkasında: ışık sütunu onların altından geçsin.
            showcase.SetAsFirstSibling();
        }

        public void OpenWorkshop()
        {
            data ??= ProgressStore.LoadSettled();
            if (selectedPiece == null)
            {
                var active = CraftedGear.ActiveKit(data, ClassCatalog.SelectedClassId);
                foreach (var row in portrait ? PortraitPieceRows() : rackRows)
                {
                    if (selectedPiece == null || row.Piece.Subclass == active && selectedPiece.Subclass != active)
                        selectedPiece = row.Piece;
                }
            }
            RefreshWorkshop();
        }

        public void SelectPiece(CraftedGear.Piece piece)
        {
            selectedPiece = piece;
            punchedAt = Time.unscaledTime - PunchTime * 0.5f;
            SfxPlayer.Play(SfxId.UiClick);
            RefreshWorkshop();
        }

        private void RefreshWorkshop()
        {
            if (portrait)
            {
                RefreshSmithyPortrait();
                return;
            }
            var classId = ClassCatalog.SelectedClassId;
            var active = CraftedGear.ActiveKit(data, classId);
            shownSubclass = selectedPiece != null ? selectedPiece.Subclass : shownSubclass ?? active;
            foreach (var pair in subclassGroups)
                pair.Value.SetActive(pair.Key == shownSubclass);
            foreach (var (subclass, tab) in subclassTabs)
            {
                var shown = subclass == shownSubclass;
                SetForgedActive(tab, shown);
                if (tab.TryGetComponent(out MenuButton tabHover))
                    tabHover.SetColors(shown ? GoldText : PlaqueIdle, shown ? GoldText : new Color(1f, 0.85f, 0.4f));
            }
            foreach (var (subclass, button, label) in kitButtons)
            {
                var chosen = subclass == active;
                label.text = Loc.Get(chosen ? "camp.kit_active" : "camp.kit_choose");
                label.color = chosen ? GoldText : MenuWidgets.ButtonText;
                if (button.TryGetComponent(out MenuButton hover))
                    hover.SetColors(chosen ? GoldText : MenuWidgets.ButtonText, chosen ? GoldText : new Color(1f, 0.85f, 0.4f));
                button.interactable = !chosen;
                SetForgedActive(button, chosen);
            }
            foreach (var row in rackRows)
            {
                var progress = CraftedGear.LevelOf(data, row.Piece);
                var tier = CraftedGear.TierOf(progress);
                var selected = row.Piece == selectedPiece;
                row.Highlight.color = selected
                    ? (buttonHover != null ? Color.white : new Color(1f, 0.62f, 0.25f, 0.22f))
                    : new Color(1f, 1f, 1f, 0f);
                row.Name.text = progress > 0 ? EquipmentTiers.Colored(row.Piece.Name, tier) : row.Piece.Name;
                row.Name.color = progress > 0 ? Color.white : SmithyMuted;
                row.Level.text = progress > 0
                    ? Loc.Format("camp.craft_level", EquipmentTiers.Colored(EquipmentTiers.NameOf(tier), tier),
                        CraftedGear.LevelInTier(progress), CraftedGear.LevelsPerTier)
                    : Loc.Get("smithy.not_crafted");
                row.Icon.color = progress > 0 ? Color.white : new Color(0.45f, 0.42f, 0.4f, 0.8f);
            }
            // Raf satırlarının adları hep aynı boyda: hepsi 16'ya sığmıyorsa hepsi 12.
            var nameSize = 16;
            foreach (var row in rackRows)
            {
                row.Name.fontSize = 16;
                if (row.Name.preferredWidth > row.Name.rectTransform.rect.width)
                    nameSize = 12;
            }
            foreach (var row in rackRows)
                row.Name.fontSize = nameSize;
            if (selectedPiece != null)
                RefreshSelectedPiece();
            RefreshSmithyBank();
        }

        private void RefreshSelectedPiece()
        {
            var piece = selectedPiece;
            var progress = CraftedGear.LevelOf(data, piece);
            var tier = CraftedGear.TierOf(progress);
            var crafted = progress > 0;
            var inTier = CraftedGear.LevelInTier(progress);
            var tierIndex = (int)tier;
            var color = TierColor(tier);

            var item = CraftedGear.CreateItem(piece, Mathf.Max(1, progress));
            showcaseIcon.sprite = item != null ? EquipmentPickup.IconOf(item) : null;
            showcaseIcon.color = crafted ? Color.white : new Color(0.35f, 0.33f, 0.32f, 0.85f);
            showcaseGlow.color = crafted ? new Color(color.r, color.g, color.b, 0.75f) : new Color(1f, 0.55f, 0.2f, 0.25f);
            showcaseName.text = crafted ? EquipmentTiers.Colored(piece.Name, tier) : piece.Name;
            showcaseTier.text = crafted
                ? Loc.Format("camp.craft_level", EquipmentTiers.Colored(EquipmentTiers.NameOf(tier), tier), inTier,
                    CraftedGear.LevelsPerTier)
                : Loc.Get("smithy.not_crafted");

            trackBase.Clear();
            for (var i = 0; i < trackCells.Count; i++)
            {
                var level = i + 1;
                var filled = crafted && level <= inTier;
                var gate = System.Array.Exists(piece.Stages, s => s.From == level);
                trackCells[i].color = filled ? color : gate ? new Color(0.85f, 0.65f, 0.3f, 0.9f) : new Color(0.16f, 0.13f, 0.13f, 0.9f);
                trackCells[i].rectTransform.sizeDelta = new Vector2(TrackCell, gate ? 18f : 10f);
                trackBase.Add(trackCells[i].color);
            }
            var nextTier = Mathf.Min(tierIndex + 1, CraftedGear.TierCount - 1);
            var finalTier = tierIndex == CraftedGear.TierCount - 1;
            trackCrystal.color = finalTier ? new Color(1f, 0.85f, 0.4f, 0.9f) : TierColor((EquipmentTier)nextTier);
            for (var t = 0; t < tierGems.Count; t++)
            {
                var c = TierColor((EquipmentTier)t);
                var reached = crafted && t <= tierIndex;
                tierGems[t].color = reached ? c : new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, 0.75f);
                tierGems[t].rectTransform.sizeDelta = Vector2.one * (crafted && t == tierIndex ? 16f : 11f);
            }
            showcaseNext.text = NextStageText(piece, progress);

            infoNow.text = NowText(piece, progress);
            var opened = CraftedGear.FeatureCount(progress);
            infoFeaturesTitle.text = Loc.Format("smithy.features", opened, piece.Features.Length);
            infoFeatures.text = FeaturesText(piece, opened);

            var maxed = progress >= CraftedGear.MaxProgress;
            var next = progress + 1;
            var ascend = crafted && !maxed && CraftedGear.IsAscension(next);
            infoCostTitle.text = maxed ? Loc.Get("camp.craft_max")
                : Loc.Get(ascend ? "smithy.ascend_cost" : crafted ? "smithy.cost" : "smithy.craft_cost");
            FillCostRows(piece, maxed ? -1 : next);

            forgeLabel.text = Loc.Get(maxed ? "camp.craft_max" : !crafted ? "camp.craft" : ascend ? "camp.craft_ascend" : "smithy.forge");
            forgeLabel.color = ascend ? TierColor((EquipmentTier)nextTier) : MenuWidgets.ButtonText;
            if (forgeButton.TryGetComponent(out MenuButton forgeHover))
                forgeHover.SetColors(forgeLabel.color, ascend ? Color.white : new Color(1f, 0.85f, 0.4f));
            forgeButton.interactable = !maxed && CraftedGear.CanAfford(data, piece, next);
        }

        private void FillCostRows(CraftedGear.Piece piece, int next)
        {
            var row = 0;
            if (next > 0)
            {
                var gold = CraftedGear.GoldFor(next);
                var (goldIcon, goldLabel) = costRows[row++];
                goldIcon.sprite = coin;
                goldIcon.enabled = true;
                goldLabel.text = $"<color={(data.bank >= gold ? AffordHexWorkshop : CantAffordHexWorkshop)}>{Loc.Format("common.gold_amount", gold)}</color>";
                foreach (var need in CraftedGear.MaterialsFor(piece, next))
                {
                    if (row >= costRows.Count)
                        break;
                    var (icon, label) = costRows[row++];
                    icon.sprite = CraftMaterials.Icon(need.Material);
                    icon.enabled = true;
                    var have = CraftedGear.Have(data, need.Material, need.MinTier);
                    label.text = HaveNeed(CraftedMaterialName(need), have, need.Count);
                }
            }
            for (; row < costRows.Count; row++)
            {
                costRows[row].icon.enabled = false;
                costRows[row].label.text = string.Empty;
            }
        }

        private static string HaveNeed(string name, int have, int need) =>
            name + "  " + $"<color={(have >= need ? AffordHexWorkshop : CantAffordHexWorkshop)}>{Mathf.Min(have, 9999)}/{need}</color>";

        /// <summary>Şu anki değerler (aşamaların toplamı); hiç yoksa "-".</summary>
        public static string NowText(CraftedGear.Piece piece, int level)
        {
            var stats = new List<StatModifier>();
            foreach (var stage in piece.Stages)
            {
                var amount = stage.AmountAt(level);
                // Yazıda sıfıra yuvarlanacak kadar küçük olan (ör. aşamanın ilk seviyesinde %0,03) gösterilmez.
                if (Mathf.Abs(amount) >= 0.0005f)
                    stats.Add(stage.ToModifier(amount));
            }
            return stats.Count > 0 ? string.Join("\n", StatLines(stats)) : Loc.Get("smithy.nothing_yet");
        }

        /// <summary>
        /// Yalnızca açılmış özellikler (açıldığı tierin renginde işaretli). Kapalılar hiç yazılmaz: oyuncu tier atlatınca
        /// görür, sürpriz kalır.
        /// </summary>
        public static string FeaturesText(CraftedGear.Piece piece, int opened)
        {
            var text = new StringBuilder();
            for (var i = 0; i < opened && i < piece.Features.Length; i++)
            {
                if (text.Length > 0)
                    text.Append('\n');
                var unlockTier = (EquipmentTier)Mathf.Min(i + 1, CraftedGear.TierCount - 1);
                text.Append(EquipmentTiers.Colored("■", unlockTier)).Append(' ').Append(StatsText(piece.Features[i]));
            }
            return text.ToString();
        }

        /// <summary>İzin altındaki satır: sıradaki aşama ya da tier atlatma.</summary>
        public static string NextStageText(CraftedGear.Piece piece, int level)
        {
            if (level <= 0)
                return Loc.Get("smithy.craft_first");
            if (level >= CraftedGear.MaxProgress)
                return Loc.Get("smithy.complete");
            var tierIndex = CraftedGear.TierIndex(level);
            var inTier = CraftedGear.LevelInTier(level);
            if (inTier >= CraftedGear.LevelsPerTier)
                return Loc.Format("smithy.ready_ascend", TierName(tierIndex + 1));
            var tierEnd = tierIndex * CraftedGear.LevelsPerTier + CraftedGear.LevelsPerTier;
            foreach (var stage in piece.Stages)
            {
                if (stage.From <= inTier)
                    continue;
                var gain = stage.AmountAt(tierEnd) - stage.AmountAt(tierEnd - CraftedGear.LevelsPerTier);
                return Loc.Format("camp.craft_stage", stage.From, StatText(stage.ToModifier(gain)));
            }
            return Loc.Format("smithy.toward_ascend", CraftedGear.LevelsPerTier,
                tierIndex < CraftedGear.TierCount - 1 ? TierName(tierIndex + 1) : TierName(tierIndex));
        }

        private static string TierName(int tier) =>
            EquipmentTiers.Colored(EquipmentTiers.NameOf((EquipmentTier)tier), (EquipmentTier)tier);

        private static string CraftedMaterialName(CraftedGear.Need need) =>
            need.MinTier > EquipmentTier.White
                ? CraftMaterials.ColoredName(need.Material, need.MinTier) + "+"
                : CraftMaterials.Name(need.Material);

        public static string StatsText(IEnumerable<StatModifier> modifiers) => string.Join(", ", StatLines(modifiers));

        private static List<string> StatLines(IEnumerable<StatModifier> modifiers)
        {
            var parts = new List<string>();
            foreach (var modifier in modifiers)
                parts.Add(StatText(modifier));
            return parts;
        }

        /// <summary>Tek değerin yazısı: envanterin biçimi, yoksa atölyenin kendi metni (craftstat.&lt;Stat&gt;).</summary>
        public static string StatText(StatModifier modifier)
        {
            var known = EquipmentPanel.DescribeModifier(modifier);
            if (!string.IsNullOrEmpty(known))
                return known;
            var value = modifier.operation == StatOperation.Multiply ? modifier.value - 1f : modifier.value;
            // Yüzde mi: çarpanlar ve metni yüzde işaretli olanlar (değerin büyüklüğüne bakılmaz; 0,27 kanama hasarı yüzde değil).
            var template = Loc.Get("craftstat." + modifier.stat);
            var percent = modifier.operation == StatOperation.Multiply || template.Contains("%{0}") || template.Contains("{0}%");
            var shown = percent ? Loc.Percent(Mathf.Abs(value)) : Loc.Number(Mathf.Abs(value));
            return Loc.Format("craftstat." + modifier.stat, shown);
        }

        private void ChooseKit(string classId, string subclass)
        {
            data ??= ProgressStore.LoadSettled();
            data.SetKit(classId, subclass);
            ProgressStore.Save(data);
            SfxPlayer.Play(SfxId.UiConfirm);
            RefreshWorkshop();
        }

        public bool UpgradePiece(CraftedGear.Piece piece)
        {
            data ??= ProgressStore.LoadSettled();
            var before = CraftedGear.LevelOf(data, piece);
            if (!CraftedGear.TryUpgrade(data, piece))
            {
                SfxPlayer.Play(SfxId.UiError);
                return false;
            }
            ProgressStore.Save(data);
            var after = CraftedGear.LevelOf(data, piece);
            Refresh();
            RefreshWorkshop();
            if (IsSmithyOpen && piece == selectedPiece && portrait)
                CelebrateForgePortrait(before, after);
            else if (IsSmithyOpen && piece == selectedPiece)
                CelebrateForge(before, after);
            else
                PlayBuy();
            return true;
        }

        /// <summary>Vuruş: kıvılcım, sarsıntı, çınlama. Üretim ve tier atlatma büyük patlama ve yükselen yazıyla.</summary>
        private void CelebrateForge(int before, int after)
        {
            var at = showcase.anchoredPosition;
            var tier = CraftedGear.TierOf(after);
            punchedAt = Time.unscaledTime;
            Shake();
            SfxPlayer.Play(SfxId.Block);
            var inTier = CraftedGear.LevelInTier(after);
            StartLevelUp(inTier - 1, TierColor(tier));
            var level = EquipmentTiers.Colored(Loc.Format("smithy.level_up", inTier), tier);
            if (before == 0 || CraftedGear.IsAscension(after))
            {
                Burst(at, TierColor(tier), 70, 520f);
                Burst(at, EmberColor, 30, 380f);
                SfxPlayer.Play(before == 0 ? SfxId.UpgradeChosen : SfxId.AngelChime);
                ShowFloatText(before == 0
                    ? Loc.Format("smithy.crafted", EquipmentTiers.Colored(selectedPiece.Name, tier))
                    : Loc.Format("smithy.ascended", TierName((int)tier)));
                return;
            }
            Burst(at, EmberColor, 26);
            SfxPlayer.Play(SfxId.Purchase, 0.6f);
            if (System.Array.Exists(selectedPiece.Stages, s => s.From == inTier))
            {
                Burst(at, new Color(1f, 0.85f, 0.4f), 20, 420f);
                ShowFloatText(level + "\n" + Loc.Get("smithy.stage_opened"));
                return;
            }
            ShowFloatText(level);
        }

        private void StartLevelUp(int cell, Color color)
        {
            levelUpAt = Time.unscaledTime;
            levelUpCell = cell;
            levelUpColor = color;
        }

        /// <summary>
        /// Seviye atlama: örsten parçanın içinden tier renginde ışık sütunu yükselir, iki halka dışa açılır, izdeki yeni
        /// çentik beyaz parlayıp büyük doğar ve yerine oturur, dolu çentiklerin üstünden bir parıltı geçer.
        /// </summary>
        private void UpdateLevelUp()
        {
            var lt = (Time.unscaledTime - levelUpAt) / LevelUpSeconds;
            var active = lt >= 0f && lt < 1f;
            if (!active)
            {
                levelBeam.color = levelRingA.color = levelRingB.color = Color.clear;
                for (var i = 0; i < trackCells.Count && i < trackBase.Count; i++)
                {
                    trackCells[i].color = trackBase[i];
                    trackCells[i].rectTransform.localScale = Vector3.one;
                }
                return;
            }
            var c = levelUpColor;
            var rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(lt * 2.5f), 3f);
            levelBeam.rectTransform.sizeDelta = new Vector2(10f + 36f * (1f - lt), BeamHeight * rise);
            levelBeam.color = new Color(Mathf.Lerp(1f, c.r, lt), Mathf.Lerp(1f, c.g, lt), Mathf.Lerp(1f, c.b, lt), 0.55f * (1f - lt));
            Ring(levelRingA, lt / 0.6f, c);
            Ring(levelRingB, (lt - 0.18f) / 0.6f, Color.white);

            var sweep = lt * 1.4f * Mathf.Max(1, levelUpCell + 1);
            for (var i = 0; i < trackCells.Count && i < trackBase.Count; i++)
            {
                var cell = trackCells[i];
                if (i == levelUpCell)
                {
                    var k = Mathf.Clamp01(lt / 0.55f);
                    cell.color = Color.Lerp(Color.white, trackBase[i], k);
                    cell.rectTransform.localScale = new Vector3(1f + 1.2f * (1f - k), 1f + 1.6f * (1f - k), 1f);
                    continue;
                }
                cell.rectTransform.localScale = Vector3.one;
                var near = i < levelUpCell ? Mathf.Clamp01(1.5f - Mathf.Abs(i - sweep)) : 0f;
                cell.color = Color.Lerp(trackBase[i], Color.white, near * 0.7f);
            }
        }

        private static void Ring(Image ring, float s, Color color)
        {
            if (s < 0f || s >= 1f)
            {
                ring.color = Color.clear;
                return;
            }
            ring.rectTransform.localScale = Vector3.one * (0.5f + 2.3f * (1f - (1f - s) * (1f - s)));
            ring.color = new Color(color.r, color.g, color.b, 1f - s);
        }

        private void ShowFloatText(string text)
        {
            floatText.text = text;
            floatText.enabled = true;
            floatText.supportRichText = true;
            floatTextAt = Time.unscaledTime;
        }

        /// <summary>Parça örsün üstünde hafifçe süzülür; vurulunca büyüyüp oturur. Parıltı nabız gibi atar.</summary>
        private void UpdateWorkshopShowcase()
        {
            if (showcase == null || !workshopPanel.activeSelf)
            {
                if (floatText != null)
                    floatText.enabled = false;
                return;
            }
            bobPhase += Time.unscaledDeltaTime;
            // Panel kayarken de parça örste kalsın: alanın kaymasını geri al.
            var anvil = BackdropPoint(AnvilSpot) - ((RectTransform)workshopPanel.transform).anchoredPosition;
            var t = (Time.unscaledTime - punchedAt) / PunchTime;
            var punch = t >= 0f && t < 1f ? Mathf.Sin(t * Mathf.PI) : 0f;
            showcase.anchoredPosition = anvil + new Vector2(0f, ShowcaseIcon * 0.5f + 6f + Mathf.Sin(bobPhase * 2f) * 3f - punch * 8f);
            showcaseIcon.rectTransform.localScale = Vector3.one * (1f + 0.22f * punch);
            var glow = 1f + 0.06f * Mathf.Sin(bobPhase * 3f) + 0.35f * punch;
            showcaseGlow.rectTransform.localScale = Vector3.one * glow;
            UpdateLevelUp();

            if (floatText.enabled)
            {
                var f = (Time.unscaledTime - floatTextAt) / FloatTextSeconds;
                if (f >= 1f)
                {
                    floatText.enabled = false;
                    return;
                }
                floatText.rectTransform.anchoredPosition = showcase.anchoredPosition + new Vector2(0f, ShowcaseIcon * 0.75f + f * 50f);
                // Yazı büyük doğar ve yerine oturur.
                floatText.rectTransform.localScale = Vector3.one * (1f + 0.6f * (1f - Mathf.Clamp01(f * 6f)));
                // Renkli (zengin metin) yazıda Text.color'ın saydamlığı işlemez; CanvasGroup söndürür.
                floatFade.alpha = f < 0.7f ? 1f : (1f - f) / 0.3f;
            }
        }
    }
}
