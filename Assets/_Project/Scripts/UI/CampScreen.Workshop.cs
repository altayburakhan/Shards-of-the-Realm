using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kamptaki Atölye (crafting 4. adım, SHA-98): seçili sınıfın iki alt sınıfı yan yana, her birinin üç parçası
    /// (silah, kalkan / odak, zırh / cübbe). Kartta seviye, şu anki değerler, sonraki seviye ve özellik, maliyet (altın ve
    /// malzeme; eksik olan kırmızı) ve [Üret] / [Yükselt]. Her sütunun başında o takımı başlangıç takımı yapan düğme.
    /// </summary>
    public partial class CampScreen
    {
        private const string CantAffordHexWorkshop = "#FF6B5C";
        private GameObject workshopWindow;
        private readonly List<(CraftedGear.Piece piece, Text title, Text body, Button button, Text buttonLabel)> workshopCards =
            new List<(CraftedGear.Piece, Text, Text, Button, Text)>();
        private readonly List<(string subclass, Button button, Text label)> kitButtons = new List<(string, Button, Text)>();

        public bool IsWorkshopOpen => workshopWindow != null && workshopWindow.activeSelf;

        private void BuildWorkshop(RectTransform root)
        {
            var veil = HudFactory.Rect(root, "WorkshopWindow", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(veil);
            workshopWindow = veil.gameObject;
            HudFactory.Fill(veil, "Veil", new Color(0f, 0f, 0f, 0.88f)).raycastTarget = true;
            var window = HudFactory.Rect(veil, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 660f));
            HudFactory.Fill(window, "Dim", new Color(0.04f, 0.03f, 0.06f, 0.96f), 2f);
            if (frame != null)
                HudFactory.Sliced(window, "Frame", frame, false, PixelScale);
            var title = HudFactory.Label(window, "Title", font, 24, TextAnchor.MiddleCenter, GoldText);
            title.text = Loc.Get("camp.workshop_title");
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(800f, 30f));
            BuildSmithyTabs(window, title, SmithyTab.Workshop, -20f);
            var hint = HudFactory.Label(window, "Hint", font, DetailFontSize, TextAnchor.MiddleCenter, new Color(0.8f, 0.78f, 0.74f));
            hint.text = Loc.Format("camp.workshop_hint", CraftedGear.LevelsPerTier);
            Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1100f, 20f));

            var classId = ClassCatalog.SelectedClassId;
            var subclasses = CraftedGear.SubclassesOf(classId);
            for (var c = 0; c < subclasses.Length; c++)
            {
                var subclass = subclasses[c];
                var x = c == 0 ? -292f : 292f;
                var header = HudFactory.Label(window, "Header" + subclass, font, 18, TextAnchor.MiddleLeft, GoldText);
                header.text = Loc.Get("subclass." + subclass.ToLowerInvariant() + ".name");
                Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(x - 110f, -82f), new Vector2(340f, 26f));
                var kit = MenuWidgets.FramedButton(window, "Kit" + subclass, Loc.Get("camp.kit_choose"), font, 12, frame, null, PixelScale,
                    new Vector2(0.5f, 1f), new Vector2(x + 170f, -82f), new Vector2(220f, 30f));
                var kitLabel = kit.GetComponentInChildren<Text>();
                kit.onClick.AddListener(() => ChooseKit(classId, subclass));
                kitButtons.Add((subclass, kit, kitLabel));

                var row = 0;
                foreach (var piece in CraftedGear.PiecesOf(subclass))
                {
                    BuildWorkshopCard(window, piece, new Vector2(x, -112f - row * 162f));
                    row++;
                }
            }

            var close = MenuWidgets.FramedButton(window, "Close", Loc.Get("common.back"), font, 16, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(200f, 40f));
            close.onClick.AddListener(CloseSmithy);
            workshopWindow.SetActive(false);
        }

        private void BuildWorkshopCard(RectTransform window, CraftedGear.Piece piece, Vector2 position)
        {
            var card = HudFactory.Rect(window, "Card_" + piece.Id, new Vector2(0.5f, 1f), position, new Vector2(570f, 154f));
            card.pivot = new Vector2(0.5f, 1f);
            HudFactory.Fill(card, "Back", new Color(1f, 1f, 1f, 0.04f));
            // Parçanın kendi (alt sınıf rengine boyanmış) görseli.
            var preview = CraftedGear.CreateItem(piece, 1);
            var icon = HudFactory.Icon(card, "Icon", preview != null ? EquipmentPickup.IconOf(preview) : null, new Vector2(48f, 48f));
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0f, 1f), new Vector2(38f, -44f), new Vector2(48f, 48f));

            var title = HudFactory.Label(card, "Title", font, 14, TextAnchor.UpperLeft, Color.white);
            title.supportRichText = true;
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(86f, -8f), new Vector2(340f, 22f));
            title.rectTransform.pivot = new Vector2(0f, 1f);
            var body = HudFactory.Label(card, "Body", font, 10, TextAnchor.UpperLeft, new Color(0.88f, 0.86f, 0.82f));
            body.supportRichText = true;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.lineSpacing = 1.1f;
            Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(86f, -30f), new Vector2(360f, 122f));
            body.rectTransform.pivot = new Vector2(0f, 1f);

            var button = MenuWidgets.FramedButton(card, "Upgrade", Loc.Get("camp.craft"), font, 14, frame, null, PixelScale,
                new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(108f, 40f));
            var label = button.GetComponentInChildren<Text>();
            button.onClick.AddListener(() => UpgradePiece(piece));
            workshopCards.Add((piece, title, body, button, label));
        }

        public void OpenWorkshop()
        {
            data ??= ProgressStore.LoadSettled();
            RefreshWorkshop();
            workshopWindow.SetActive(true);
        }

        private void RefreshWorkshop()
        {
            var classId = ClassCatalog.SelectedClassId;
            var active = CraftedGear.ActiveKit(data, classId);
            foreach (var (subclass, button, label) in kitButtons)
            {
                var chosen = subclass == active;
                label.text = Loc.Get(chosen ? "camp.kit_active" : "camp.kit_choose");
                button.interactable = !chosen;
            }
            foreach (var (piece, title, body, button, label) in workshopCards)
            {
                var progress = CraftedGear.LevelOf(data, piece);
                var tier = CraftedGear.TierOf(progress);
                title.text = EquipmentTiers.Colored(piece.Name, tier) + "  " + Loc.Format("camp.craft_level",
                    EquipmentTiers.Colored(EquipmentTiers.NameOf(tier), tier), CraftedGear.LevelInTier(progress),
                    CraftedGear.LevelsPerTier);
                body.text = CardBody(data, piece, progress);
                var maxed = progress >= CraftedGear.MaxProgress;
                label.text = Loc.Get(maxed ? "camp.craft_max" : progress == 0 ? "camp.craft"
                    : CraftedGear.IsAscension(progress + 1) ? "camp.craft_ascend" : "camp.craft_upgrade");
                button.interactable = !maxed && CraftedGear.CanAfford(data, piece, progress + 1);
            }
        }

        /// <summary>
        /// Kartın gövdesi: şu anki değerler, bu tierin 40. seviyesinde varılacak değerler, sıradaki aşama, sıradaki özellik
        /// (tier atlayınca ya da Turuncu 40'ta), bir sonraki adımın bedeli.
        /// </summary>
        public static string CardBody(ProgressData progress, CraftedGear.Piece piece, int level)
        {
            var text = new StringBuilder();
            var stats = new List<StatModifier>();
            foreach (var stage in piece.Stages)
            {
                var amount = stage.AmountAt(level);
                // Yazıda sıfıra yuvarlanacak kadar küçük olan (ör. aşamanın ilk seviyesinde %0,03) gösterilmez.
                if (Mathf.Abs(amount) >= 0.0005f)
                    stats.Add(stage.ToModifier(amount));
            }
            text.Append(Loc.Format("camp.craft_now", stats.Count > 0 ? StatsText(stats) : "-"));
            var opened = CraftedGear.FeatureCount(level);
            if (opened > 0)
            {
                var features = new List<StatModifier>();
                for (var i = 0; i < opened && i < piece.Features.Length; i++)
                    features.AddRange(piece.Features[i]);
                text.Append('\n').Append(Loc.Format("camp.craft_features", opened, piece.Features.Length, StatsText(features)));
            }
            if (level >= CraftedGear.MaxProgress)
                return text.ToString();
            var tierIndex = CraftedGear.TierIndex(Mathf.Max(1, level));
            var inTier = CraftedGear.LevelInTier(level);
            var tierEnd = tierIndex * CraftedGear.LevelsPerTier + CraftedGear.LevelsPerTier;
            foreach (var stage in piece.Stages)
            {
                if (stage.From <= Mathf.Max(1, inTier))
                    continue;
                var gain = stage.AmountAt(tierEnd) - stage.AmountAt(tierEnd - CraftedGear.LevelsPerTier);
                text.Append('\n').Append(Loc.Format("camp.craft_stage", stage.From, StatText(stage.ToModifier(gain))));
                break;
            }
            var feature = CraftedGear.FeatureCount(Mathf.Max(1, level));
            if (feature < piece.Features.Length)
            {
                var featureText = StatsText(piece.Features[feature]);
                text.Append('\n').Append(tierIndex < CraftedGear.TierCount - 1
                    ? Loc.Format("camp.craft_ascend_feature", TierName(tierIndex + 1), featureText)
                    : Loc.Format("camp.craft_final_feature", TierName(tierIndex), CraftedGear.LevelsPerTier, featureText));
            }
            var next = level + 1;
            var cost = new StringBuilder();
            var gold = CraftedGear.GoldFor(next);
            cost.Append(Shade(Loc.Format("common.gold_amount", gold), progress != null && progress.bank >= gold));
            foreach (var need in CraftedGear.MaterialsFor(piece, next))
            {
                var have = progress != null ? CraftedGear.Have(progress, need.Material, need.MinTier) : 0;
                cost.Append(", ").Append(Shade($"{need.Count} {CraftedMaterialName(need)} ({have})", have >= need.Count));
            }
            text.Append('\n').Append(Loc.Format(CraftedGear.IsAscension(next) ? "camp.craft_ascend_cost" : "camp.craft_cost", cost));
            return text.ToString();
        }

        private static string TierName(int tier) =>
            EquipmentTiers.Colored(EquipmentTiers.NameOf((EquipmentTier)tier), (EquipmentTier)tier);

        private static string CraftedMaterialName(CraftedGear.Need need) =>
            need.MinTier > EquipmentTier.White
                ? CraftMaterials.ColoredName(need.Material, need.MinTier) + "+"
                : CraftMaterials.Name(need.Material);

        private static string Shade(string text, bool ok) => ok ? text : $"<color={CantAffordHexWorkshop}>{text}</color>";

        public static string StatsText(IEnumerable<StatModifier> modifiers)
        {
            var parts = new List<string>();
            foreach (var modifier in modifiers)
                parts.Add(StatText(modifier));
            return string.Join(", ", parts);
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
            RefreshWorkshop();
        }

        public bool UpgradePiece(CraftedGear.Piece piece)
        {
            data ??= ProgressStore.LoadSettled();
            if (!CraftedGear.TryUpgrade(data, piece))
                return false;
            ProgressStore.Save(data);
            PlayBuy();
            Refresh();
            RefreshWorkshop();
            return true;
        }
    }
}
