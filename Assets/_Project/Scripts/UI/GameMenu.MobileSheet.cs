using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonun eşya kartı (SHA-195): kutuya dokununca alttan kayan kart. Büyük simge, ad, özellikler (PC'deki ayrıntı
    /// kutusunun içeriği, büyütülmüş) ve büyük düğmeler: çantadaki parçada Tak + At, takılıda Çıkar + At. Kartın dışına
    /// dokununca ya da aynı kutuya yeniden dokununca kapanır. Seçili kutunun kenarı altın yanıp söner.
    /// </summary>
    public partial class GameMenu
    {
        private const float SheetPad = 36f;
        private const float SheetSlideSeconds = 0.16f;
        private const float SheetSlideDrop = 120f;

        private RectTransform sheetCard;
        private RectTransform sheetScaled;
        private RectTransform sheetButtons;
        private Button sheetPrimary;
        private Text sheetPrimaryLabel;
        private Button sheetDrop;
        private float sheetOpenedAt = -1f;
        private float sheetBottom;

        private void BuildMobileSheet()
        {
            var layout = ML;
            sheetBottom = MobileSafeInset(Screen.safeArea.yMin);
            tip = HudFactory.Rect(inner, "ItemSheet", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(tip);
            tipGroup = tip.gameObject.AddComponent<CanvasGroup>();

            // Kartın dışı: dokununca kapanır; arkası hafifçe kararır.
            var catcher = HudFactory.Fill(tip, "Catcher", new Color(0f, 0f, 0f, 0.45f));
            catcher.raycastTarget = true;
            var close = catcher.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(() => ShowTip(-1));

            sheetCard = HudFactory.Rect(tip, "Card", new Vector2(0.5f, 0f), new Vector2(0f, -16f), new Vector2(MobileWidth + 24f, 400f));
            sheetCard.pivot = new Vector2(0.5f, 0f);
            var face = ChunkyArt.Plate(sheetCard, "Body", MobileArtUnit);
            face.raycastTarget = true;
            UiFactory.Stretch(face.rectTransform);

            // İçerik PC ayrıntı kutusuyla aynı (TipHeader / DescribeItem), sheetTextScale kat büyük.
            // SHA-254: yazı ölçüsü sheetTextScale; içerik kartın genişliğini doldurur (ölçek küçülünce gövde genişler).
            var bodyWidth = SheetBodyWidth(layout);
            sheetScaled = HudFactory.Rect(sheetCard, "Scaled", new Vector2(0.5f, 1f), new Vector2(0f, -SheetPad), new Vector2(bodyWidth, 0f));
            sheetScaled.pivot = new Vector2(0.5f, 1f);
            sheetScaled.localScale = Vector3.one * SheetScale(layout);
            tipBody = HudFactory.Rect(sheetScaled, "Body", new Vector2(0f, 1f), Vector2.zero, new Vector2(bodyWidth, 0f));
            tipBody.pivot = new Vector2(0f, 1f);
            var vertical = tipBody.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(0, 0, 0, 0);
            vertical.spacing = 4f;
            vertical.childControlWidth = vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
            tipBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Düğmeler: solda geniş altın Tak / Çıkar, sağda mor At.
            sheetButtons = HudFactory.Rect(sheetCard, "Buttons", new Vector2(0.5f, 0f),
                new Vector2(0f, 16f + sheetBottom + SheetPad), new Vector2(MobileContentWidth, layout.sheetButtonHeight));
            sheetButtons.pivot = new Vector2(0.5f, 0f);
            var gap = 20f;
            var dropWidth = (MobileContentWidth - gap) * 0.36f;
            var primaryWidth = MobileContentWidth - gap - dropWidth;
            sheetPrimary = SheetButton(sheetButtons, "Primary", new Vector2(-MobileContentWidth * 0.5f + primaryWidth * 0.5f, 0f),
                new Vector2(primaryWidth, layout.sheetButtonHeight), ChunkyArt.Gold, layout.sheetButtonTextSize, out sheetPrimaryLabel);
            sheetPrimary.onClick.AddListener(OnSheetPrimary);
            sheetDrop = SheetButton(sheetButtons, "Drop", new Vector2(MobileContentWidth * 0.5f - dropWidth * 0.5f, 0f),
                new Vector2(dropWidth, layout.sheetButtonHeight), ChunkyArt.Violet, layout.sheetButtonTextSize, out var dropLabel);
            LocalizedText.Set(dropLabel, "gamemenu.action.drop");
            sheetDrop.onClick.AddListener(OnSheetDrop);

            tip.gameObject.SetActive(false);

            dragGhost = HudFactory.Icon(inner, "DragGhost", null, Vector2.one * MobileCellSize);
            dragGhost.rectTransform.anchorMin = dragGhost.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dragGhost.raycastTarget = false;
            dragGhost.enabled = false;
        }

        private static float SheetScale(InventoryLayout layout) => Mathf.Max(0.5f, layout.sheetTextScale);

        private static float SheetBodyWidth(InventoryLayout layout) => (MobileContentWidth - 8f) / SheetScale(layout);

        private Button SheetButton(RectTransform parent, string name, Vector2 position, Vector2 size, ChunkyArt.Palette palette,
            int textSize, out Text label)
        {
            var button = ChunkyArt.MakeButton(parent, name, new Vector2(0.5f, 0.5f), position, size, palette, false, MobileArtUnit,
                out var face);
            label = HudFactory.Label(face, "Label", font, textSize, TextAnchor.MiddleCenter, Color.white);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            UiFactory.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * MobileArtUnit);
            ChunkyArt.StyleText(PixelTextEffect.Apply(label), textSize, palette.Key == ChunkyArt.Gold.Key ? ChunkyArt.GoldInk : (Color?)null);
            return button;
        }

        /// <summary>Telefonda kart gösterilecek kutu mu: içinde parça olan çanta / karakter kutusu, parşömen, malzeme.</summary>
        private bool SheetShows(int id) =>
            IsBag(id) || IsDoll(id) ? ItemAt(id) != null : IsScroll(id) || IsMaterial(id);

        /// <summary>Kart içeriği dolduktan sonra: boyu, düğmeleri, seçili kutunun ışığı ve kayarak belirmesi.</summary>
        private void LayoutMobileSheet()
        {
            var layout = ML;
            var item = ItemAt(tipId);
            var bagItem = IsBag(tipId) && item != null;
            var worn = IsDoll(tipId) && item != null;
            var canUnequip = worn && SlotOf((DollSlot)tipId) is EquipmentSlot slot && EquipmentBag.CanUnequip(slot);
            var showPrimary = bagItem || canUnequip;
            var showDrop = (bagItem || canUnequip) && !item.IsStarter;
            sheetPrimary.gameObject.SetActive(showPrimary);
            sheetDrop.gameObject.SetActive(showDrop);
            if (showPrimary)
                LocalizedText.Set(sheetPrimaryLabel, bagItem ? "gamemenu.action.equip" : "gamemenu.action.unequip");
            // Tek düğme kaldıysa tam genişlik.
            var primary = (RectTransform)sheetPrimary.transform;
            var gap = 20f;
            var dropWidth = (MobileContentWidth - gap) * 0.36f;
            var primaryWidth = showDrop ? MobileContentWidth - gap - dropWidth : MobileContentWidth;
            SetButtonWidth(primary, primaryWidth, -MobileContentWidth * 0.5f + primaryWidth * 0.5f);
            if (!showPrimary && showDrop)
                SetButtonWidth((RectTransform)sheetDrop.transform, MobileContentWidth, 0f);
            else
                SetButtonWidth((RectTransform)sheetDrop.transform, dropWidth, MobileContentWidth * 0.5f - dropWidth * 0.5f);
            sheetButtons.gameObject.SetActive(showPrimary || showDrop);

            var scale = SheetScale(layout);
            sheetScaled.localScale = Vector3.one * scale;
            var content = Mathf.Ceil(tipBody.rect.height) * scale;
            var buttons = sheetButtons.gameObject.activeSelf ? layout.sheetButtonHeight + SheetPad : 0f;
            var height = SheetPad + content + SheetPad + buttons + sheetBottom + 16f;
            sheetCard.sizeDelta = new Vector2(MobileWidth + 24f, height);
            tip.SetAsLastSibling();
            dragGhost.transform.SetAsLastSibling();
            HighlightSelected();
        }

        private static void SetButtonWidth(RectTransform button, float width, float x)
        {
            button.sizeDelta = new Vector2(width, button.sizeDelta.y);
            button.anchoredPosition = new Vector2(x, button.anchoredPosition.y);
            var face = (RectTransform)button.Find("Face");
            if (face == null)
                return;
            face.sizeDelta = new Vector2(width, face.sizeDelta.y);
            var body = (RectTransform)face.Find("Body");
            if (body != null)
                body.sizeDelta = new Vector2(width, body.sizeDelta.y);
        }

        /// <summary>Kartı açık kutunun kenarı altın yanıp söner (sürükleme hedefi ışığıyla aynı).</summary>
        private void HighlightSelected()
        {
            foreach (var view in dollSlots)
            {
                if (view != null)
                    view.Highlighted = mobileShell && view.Id == tipId && IsSheetOpen;
            }
            foreach (var view in bagSlots)
            {
                if (view != null)
                    view.Highlighted = mobileShell && view.Id == tipId && IsSheetOpen;
            }
        }

        private bool IsSheetOpen => mobileShell && tip != null && tip.gameObject.activeSelf;

        /// <summary>Kart yeni açılınca alttan kayar (oyun durmuşken de: unscaled).</summary>
        private void AnimateMobileSheet()
        {
            if (sheetCard == null)
                return;
            if (sheetOpenedAt < 0f)
            {
                sheetCard.anchoredPosition = new Vector2(0f, -16f);
                return;
            }
            var t = Mathf.Clamp01((Time.unscaledTime - sheetOpenedAt) / SheetSlideSeconds);
            var ease = 1f - (1f - t) * (1f - t) * (1f - t);
            sheetCard.anchoredPosition = new Vector2(0f, -16f - SheetSlideDrop * (1f - ease));
            if (t >= 1f)
                sheetOpenedAt = -1f;
        }

        /// <summary>Tak (çantadaki parça yuvasına; eskisi o kutuya) ya da Çıkar (çantanın ilk boş kutusuna).</summary>
        private void OnSheetPrimary()
        {
            var id = tipId;
            if (id < 0)
                return;
            ShowTip(-1);
            if (!QuickMove(id))
                SfxPlayer.Play(SfxId.UiError);
        }

        private void OnSheetDrop()
        {
            var id = tipId;
            if (id < 0)
                return;
            ShowTip(-1);
            DropToGround(id);
        }

        /// <summary>Telefonda kutuya dokunuş: kartı açar; aynı kutuya yeniden dokunuş kapatır.</summary>
        private void MobileSlotTap(InventorySlot view)
        {
            if (!SheetShows(view.Id))
            {
                ShowTip(-1);
                return;
            }
            SfxPlayer.Play(SfxId.UiClick);
            ShowTip(tipId == view.Id && IsSheetOpen ? -1 : view.Id);
        }
    }
}
