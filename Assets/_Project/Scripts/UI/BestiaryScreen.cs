using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Canavar Ansiklopedisi (SHA-212). Karşılaşılan her canavar (ilk görüşte tanıtım penceresi çıkan düşman ve boss;
    /// ProgressData.seenEncounters) buraya işlenir. Solda (dikte altta) kutular: görülen canavarın portresi, görülmeyenin
    /// karanlık silueti; bosslar kızıl kenarlı. Seçilen canavar tanıtım penceresiyle aynı parşömen sayfada: adı, türleri
    /// (Ölümsüz, Uçan...), ne yaptığı, saldırı tipi, zayıf ve dirençli olduğu hasar tipleri, nasıl yenildiği. Ana menüden
    /// ve oyun menüsünden açılır. Kendi tuvalinde, piksel çizimler tam sayı katıyla büyür; Esc / B / sayfadaki düğme kapatır.
    /// Açıkken ve kapandığı karede arkadaki menüler Esc / B okumaz (BlocksBack).
    /// </summary>
    public class BestiaryScreen : MonoBehaviour
    {
        public const int SortingOrder = 30500;
        /// <summary>Mantıksal tuval (pikseller tam sayı katıyla büyür): yatay ve dik.</summary>
        public static readonly Vector2 LandscapeCanvas = new Vector2(640f, 360f);
        public static readonly Vector2 PortraitCanvas = new Vector2(360f, 640f);
        public const float TileSize = 48f;
        public const float TileGap = 4f;
        /// <summary>
        /// Kutudaki portre bu boyu geçmeyecek tam sayı bölüyle küçülür; çizimlerin kenarı boş olduğundan kutudan büyük,
        /// taşan kenar kırpılır.
        /// </summary>
        public const float TilePortrait = 96f;
        public const int LandscapeColumns = 5;
        public const int PortraitColumns = 6;
        private const float PanelPad = 14f;
        private const float TitleHeight = 26f;
        private const float Gap = 8f;

        private static readonly Color Dim = new Color(0.02f, 0.01f, 0.03f, 0.88f);
        private static readonly Color TileBack = new Color(0.1f, 0.07f, 0.06f, 1f);
        private static readonly Color RimSeen = new Color(0.78f, 0.6f, 0.34f, 1f);
        private static readonly Color RimBoss = new Color(0.72f, 0.16f, 0.16f, 1f);
        private static readonly Color RimLocked = new Color(0.3f, 0.27f, 0.28f, 1f);
        private static readonly Color RimSelected = new Color(1f, 0.88f, 0.45f, 1f);
        private static readonly Color Silhouette = new Color(0.03f, 0.02f, 0.04f, 1f);
        private static readonly Color TileBackLocked = new Color(0.34f, 0.3f, 0.3f, 1f);
        /// <summary>Panonun üstünde sayaç ("2 / 14") şeridi.</summary>
        private const float CountStrip = 14f;
        private static readonly Color CountColor = new Color(0.85f, 0.78f, 0.62f, 1f);

        /// <summary>Ansiklopedideki bir canavar: tanıtım sayfası, türleri, görüldü mü, boss mu.</summary>
        public readonly struct Entry
        {
            public readonly EncounterScreen.Encounter Page;
            public readonly string Kinds;
            public readonly bool Seen;
            public readonly bool Boss;

            public Entry(EncounterScreen.Encounter page, string kinds, bool seen, bool boss)
            {
                Page = page;
                Kinds = kinds;
                Seen = seen;
                Boss = boss;
            }
        }

        private static BestiaryScreen open;
        private static int closedFrame = -1;

        public static bool IsOpen => open != null;

        /// <summary>Ekran açık ya da bu karede kapandı: aynı Esc / B arkadaki menüyü de kapatmasın.</summary>
        public static bool BlocksBack => open != null || Time.frameCount == closedFrame;

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<Image> rims = new List<Image>();
        private Font font;
        private int selected = -1;
        private Text titleText;
        private Text kindText;
        private Text bodyText;
        private Image portrait;
        private Text buttonLabel;
        private RectTransform windowRect;
        private RectTransform typeRow;
        private float bodyHeight = EncounterScreen.BodyArea.height;

        public IReadOnlyList<Entry> Entries => entries;
        public int Selected => selected;
        public string ShownTitle => titleText != null ? titleText.text : string.Empty;
        public string ShownBody => bodyText != null ? bodyText.text : string.Empty;

        public static BestiaryScreen Open()
        {
            if (open != null)
                return open;
            var go = new GameObject("BestiaryScreen", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            go.AddComponent<GraphicRaycaster>();
            open = go.AddComponent<BestiaryScreen>();
            open.Build(scaler);
            SfxPlayer.Play(SfxId.UiConfirm);
            return open;
        }

        public void Close()
        {
            closedFrame = Time.frameCount;
            if (open == this)
                open = null;
            SfxPlayer.Play(SfxId.UiBack);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (open == this)
                open = null;
        }

        private void Update()
        {
            if (UiInput.BackPressed && Time.frameCount != openedFrame)
                Close();
        }

        private int openedFrame;

        // ---- İçerik ----

        /// <summary>Dizindeki canavarlar (düşmanlar ilk çıktıkları bölüme göre, sonra bosslar) ve görülüp görülmedikleri.</summary>
        public static List<Entry> Collect(BestiaryIndex index, ICollection<string> seen)
        {
            var list = new List<Entry>();
            if (index == null)
                return list;
            foreach (var enemy in index.enemies)
            {
                if (!EncounterScreen.TryCreate(enemy, out var page))
                    continue;
                list.Add(new Entry(page, KindsOf(enemy), seen.Contains(page.Id), false));
            }
            foreach (var boss in index.bosses)
            {
                if (boss == null || !EncounterScreen.TryCreate(boss.boss, boss.portrait, out var page))
                    continue;
                list.Add(new Entry(page, Loc.Get("encounter.kind.boss"), seen.Contains(page.Id), true));
            }
            return list;
        }

        /// <summary>Türleri: "Ölümsüz · Menzilli" (türü yoksa "Canavar").</summary>
        public static string KindsOf(EnemyDefinition enemy)
        {
            var names = new List<string>();
            foreach (var (tag, key) in TagKeys)
                if (enemy.Has(tag))
                    names.Add(Loc.Get(key));
            return names.Count > 0 ? string.Join(" · ", names) : Loc.Get("bestiary.kind.monster");
        }

        private static readonly (EnemyTags tag, string key)[] TagKeys =
        {
            (EnemyTags.Living, Loc.Key("bestiary.tag.living")), (EnemyTags.Goblin, Loc.Key("bestiary.tag.goblin")),
            (EnemyTags.Undead, Loc.Key("bestiary.tag.undead")), (EnemyTags.Animal, Loc.Key("bestiary.tag.animal")),
            (EnemyTags.Flying, Loc.Key("bestiary.tag.flying")), (EnemyTags.Ranged, Loc.Key("bestiary.tag.ranged")),
        };

        /// <summary>Dizindeki bütün canavarları görülmüş sayar (Sandbox).</summary>
        public static void MarkAllSeen()
        {
            var data = ProgressStore.Load();
            var changed = false;
            foreach (var entry in Collect(BestiaryIndex.Current, new List<string>()))
                changed |= data.MarkSeen(entry.Page.Id);
            if (changed)
                ProgressStore.Save(data);
        }

        // ---- Arayüz ----

        private static bool Portrait => PlatformInfo.IsPortrait;

        private void Build(CanvasScaler scaler)
        {
            openedFrame = Time.frameCount;
            font = UiFonts.Body;
            var logical = Portrait ? PortraitCanvas : LandscapeCanvas;
            // Tam sayı kat: piksel çizimler keskin kalır.
            scaler.scaleFactor = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(Screen.width / logical.x, Screen.height / logical.y)));

            var data = ProgressStore.Load();
            entries.AddRange(Collect(BestiaryIndex.Current, new HashSet<string>(data.seenEncounters ?? new List<string>())));

            var root = (RectTransform)transform;
            HudFactory.Fill(root, "Dim", Dim).raycastTarget = true;
            var pageSize = EncounterScreen.WindowSize;
            var columns = Portrait ? PortraitColumns : LandscapeColumns;
            var gridWidth = columns * TileSize + (columns - 1) * TileGap + 2f * PanelPad;
            var rows = Mathf.CeilToInt(entries.Count / (float)columns);
            // Panonun çerçevesi kenardan pay yer: içerik sığsın diye fazladan.
            var fit = rows * (TileSize + TileGap) - TileGap + 2f * PanelPad + CountStrip + 16f;
            var frameSize = logical - Vector2.one * 12f;
            if (Portrait)
                frameSize.y = Mathf.Min(frameSize.y, TitleHeight + Gap + pageSize.y + Gap + fit);
            // Dikte grup ekranın ortasında.
            var frame = HudFactory.Rect(root, "Frame", new Vector2(0.5f, 0.5f), Vector2.zero, frameSize);
            RectTransform page;
            RectTransform board;
            if (Portrait)
            {
                page = HudFactory.Rect(frame, "Page", new Vector2(0.5f, 1f), new Vector2(0f, -TitleHeight - Gap), pageSize);
                page.pivot = new Vector2(0.5f, 1f);
                var boardTop = TitleHeight + Gap + pageSize.y + Gap;
                board = HudFactory.Rect(frame, "Board", new Vector2(0.5f, 1f), new Vector2(0f, -boardTop),
                    new Vector2(gridWidth, Mathf.Min(fit, frame.rect.height - boardTop)));
                board.pivot = new Vector2(0.5f, 1f);
            }
            else
            {
                var total = gridWidth + Gap + pageSize.x;
                var height = frame.rect.height - TitleHeight - Gap;
                board = HudFactory.Rect(frame, "Board", new Vector2(0.5f, 1f),
                    new Vector2(-total / 2f + gridWidth / 2f, -TitleHeight - Gap), new Vector2(gridWidth, height));
                board.pivot = new Vector2(0.5f, 1f);
                page = HudFactory.Rect(frame, "Page", new Vector2(0.5f, 1f),
                    new Vector2(total / 2f - pageSize.x / 2f, -TitleHeight - Gap - (height - pageSize.y) / 2f), pageSize);
                page.pivot = new Vector2(0.5f, 1f);
            }

            BuildTitle(frame);
            BuildBoard(board, columns);
            BuildCount(board);
            BuildPage(page);
            Select(FirstSeen());
        }

        private int FirstSeen()
        {
            for (var i = 0; i < entries.Count; i++)
                if (entries[i].Seen)
                    return i;
            return entries.Count > 0 ? 0 : -1;
        }

        private void BuildTitle(RectTransform frame)
        {
            var title = HudFactory.Label(frame, "Title", UiFonts.Title, 24, TextAnchor.MiddleCenter, Color.white);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.raycastTarget = false;
            Place(title.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(300f, TitleHeight));
            LocalizedText.Set(title, "bestiary.title");
            PixelTextEffect.ApplyGold(title).OutlineColor = new Color(0.12f, 0.05f, 0.02f, 1f);
        }

        /// <summary>Panonun sağ üstünde görülen / toplam.</summary>
        private void BuildCount(RectTransform board)
        {
            var seen = 0;
            foreach (var entry in entries)
                if (entry.Seen)
                    seen++;
            var count = HudFactory.Label(board, "Count", font, 8, TextAnchor.MiddleRight, CountColor);
            count.raycastTarget = false;
            count.text = Loc.Format("bestiary.count", Loc.Number(seen), Loc.Number(entries.Count));
            Place(count.rectTransform, new Vector2(1f, 1f), new Vector2(-PanelPad, -PanelPad + 2f), new Vector2(100f, CountStrip));
            count.transform.SetAsLastSibling();
        }

        private void BuildBoard(RectTransform board, int columns)
        {
            var panel = Resources.Load<Sprite>(CampScreen.SmithyResources + "smithy_panel");
            HudFactory.Fill(board, "Back", new Color(0.07f, 0.05f, 0.06f, 1f), 3f);
            if (panel != null)
                HudFactory.Sliced(board, "Frame", panel, false, 0.5f);

            // Kutular kaydırılabilir alanda (canavar sayısı arttıkça).
            var view = HudFactory.Rect(board, "View", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(view);
            view.offsetMin = view.offsetMax = Vector2.zero;
            view.offsetMin = new Vector2(PanelPad, PanelPad);
            view.offsetMax = new Vector2(-PanelPad, -PanelPad - CountStrip);
            view.gameObject.AddComponent<RectMask2D>();
            var content = HudFactory.Rect(view, "Content", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            var rows = Mathf.CeilToInt(entries.Count / (float)columns);
            content.sizeDelta = new Vector2(columns * TileSize + (columns - 1) * TileGap, rows * (TileSize + TileGap));
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = TileSize;
            var catcher = view.gameObject.AddComponent<Image>();
            catcher.color = Color.clear;

            for (var i = 0; i < entries.Count; i++)
            {
                var x = (i % columns) * (TileSize + TileGap) - content.sizeDelta.x / 2f + TileSize / 2f;
                var y = -(i / columns) * (TileSize + TileGap) - TileSize / 2f;
                BuildTile(content, i, new Vector2(x, y));
            }
        }

        private void BuildTile(RectTransform content, int index, Vector2 position)
        {
            var entry = entries[index];
            var tile = HudFactory.Rect(content, "Tile_" + index, new Vector2(0.5f, 1f), position, Vector2.one * TileSize);
            var back = HudFactory.Icon(tile, "Back", ChunkyArt.SlotMask(false), Vector2.one * TileSize);
            HudFactory.SetSliced(back, back.sprite, false, 0.5f);
            back.color = entry.Seen ? TileBack : TileBackLocked;
            // Dokunuşu kutunun arkası alır (HudFactory.Icon kapalı kurar; SHA-232).
            back.raycastTarget = true;
            tile.gameObject.AddComponent<RectMask2D>();
            var sprite = entry.Page.Portrait;
            if (sprite != null)
            {
                var largest = Mathf.Max(sprite.rect.width, sprite.rect.height);
                var scale = 1f / Mathf.Max(1, Mathf.CeilToInt(largest / TilePortrait));
                var icon = HudFactory.Icon(tile, "Portrait", sprite, sprite.rect.size * scale);
                icon.raycastTarget = false;
                icon.color = entry.Seen ? entry.Page.Tint : Silhouette;
            }
            var rim = HudFactory.Icon(tile, "Rim", ChunkyArt.SlotRim(false), Vector2.one * TileSize);
            HudFactory.SetSliced(rim, rim.sprite, false, 0.5f);
            rim.raycastTarget = false;
            rims.Add(rim);
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                SfxPlayer.Play(SfxId.UiClick);
                Select(index);
            });
            ColorRim(index);
        }

        private void ColorRim(int index)
        {
            var entry = entries[index];
            rims[index].color = index == selected ? RimSelected : !entry.Seen ? RimLocked : entry.Boss ? RimBoss : RimSeen;
        }

        private void BuildPage(RectTransform page)
        {
            var window = HudFactory.Icon(page, "Window", BestiaryIndex.Current != null ? BestiaryIndex.Current.page : null,
                EncounterScreen.WindowSize);
            window.raycastTarget = true;
            windowRect = window.rectTransform;
            windowRect.anchorMin = windowRect.anchorMax = windowRect.pivot = new Vector2(0.5f, 0.5f);
            windowRect.anchoredPosition = Vector2.zero;

            titleText = Label(windowRect, "Title", EncounterScreen.TitleArea, TextAnchor.MiddleCenter, EncounterScreen.RibbonText);
            var frame = Area(windowRect, "Portrait", EncounterScreen.PortraitArea);
            frame.gameObject.AddComponent<RectMask2D>();
            portrait = HudFactory.Icon(frame, "Sprite", null, Vector2.one * 64f);
            portrait.raycastTarget = false;
            var portraitRect = portrait.rectTransform;
            portraitRect.anchorMin = portraitRect.anchorMax = portraitRect.pivot = new Vector2(0.5f, 0.5f);
            portraitRect.anchoredPosition = Vector2.zero;
            kindText = Label(windowRect, "Kind", EncounterScreen.KindArea, TextAnchor.MiddleLeft, EncounterScreen.Heading,
                EncounterScreen.SmallTextScale);
            bodyText = Label(windowRect, "Body", EncounterScreen.BodyArea, TextAnchor.UpperLeft, EncounterScreen.Ink,
                EncounterScreen.SmallTextScale);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.supportRichText = true;

            // Sayfadaki çizili düğme ansiklopediyi kapatır.
            var buttonRect = Area(windowRect, "Close", EncounterScreen.ButtonArea);
            var hit = buttonRect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(Close);
            buttonLabel = Label(buttonRect, "Label", new Rect(0f, 0f, EncounterScreen.ButtonArea.width, EncounterScreen.ButtonArea.height),
                TextAnchor.MiddleCenter, EncounterScreen.ButtonText);
            var hover = buttonRect.gameObject.AddComponent<HoverRelay>();
            hover.Entered = () => buttonLabel.color = EncounterScreen.ButtonHover;
            hover.Exited = () => buttonLabel.color = EncounterScreen.ButtonText;
            LocalizedText.Set(buttonLabel, "bestiary.close");
        }

        /// <summary>Canavarı sayfada gösterir; görülmediyse adı, metni yok, portresi karanlık siluet.</summary>
        public void Select(int index)
        {
            if (index < 0 || index >= entries.Count)
            {
                titleText.text = kindText.text = bodyText.text = string.Empty;
                portrait.enabled = false;
                if (typeRow != null)
                    typeRow.gameObject.SetActive(false);
                return;
            }
            var previous = selected;
            selected = index;
            if (previous >= 0 && previous < rims.Count)
                ColorRim(previous);
            ColorRim(index);

            var entry = entries[index];
            var page = entry.Page;
            titleText.text = entry.Seen ? page.Title : Loc.Get("bestiary.unknown");
            kindText.text = entry.Seen ? entry.Kinds : Loc.Get("bestiary.locked");
            bodyText.text = entry.Seen ? EncounterScreen.BodyText(page) : string.Empty;
            bodyHeight = EncounterScreen.PlaceTypeIcons(windowRect, ref typeRow, font, EncounterScreen.TableId(page.Id), entry.Seen);
            FitBody();
            portrait.sprite = page.Portrait;
            portrait.enabled = page.Portrait != null;
            portrait.color = entry.Seen ? page.Tint : Silhouette;
            if (page.Portrait != null)
            {
                var size = page.Portrait.rect.size;
                portrait.rectTransform.sizeDelta =
                    size * (size.y > EncounterScreen.TallPortrait ? 0.5f : Mathf.Max(1, page.PortraitScale));
            }
        }

        private void FitBody()
        {
            foreach (var spacing in EncounterScreen.LineSpacings)
            {
                bodyText.lineSpacing = spacing;
                if (bodyText.preferredHeight * EncounterScreen.SmallTextScale <= bodyHeight)
                    return;
            }
        }

        private static RectTransform Area(RectTransform parent, string name, Rect area) =>
            HudFactory.Rect(parent, name, new Vector2(0f, 1f), new Vector2(area.x, -area.y), area.size);

        /// <summary>Parşömende gölgesiz düz mürekkep yazı (tanıtım penceresindekiyle aynı).</summary>
        private Text Label(RectTransform parent, string name, Rect area, TextAnchor alignment, Color color, float scale = 1f)
        {
            var rect = Area(parent, name, area);
            var label = HudFactory.Label(rect, "Text", font, 8, alignment, color);
            label.raycastTarget = false;
            foreach (var shadow in label.GetComponents<Shadow>())
                DestroyImmediate(shadow);
            var effect = label.GetComponent<PixelTextEffect>();
            if (effect != null)
                DestroyImmediate(effect);
            var textRect = label.rectTransform;
            textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0f, 1f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = area.size / scale;
            textRect.localScale = Vector3.one * scale;
            return label;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
