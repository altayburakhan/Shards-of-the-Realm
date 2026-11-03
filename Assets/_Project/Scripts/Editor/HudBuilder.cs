using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Oyun içi HUD'u kurar. Yükseltmeler (bufflar) sol üstte; geri kalan her şey alt ortadaki tek panelde: gümüş
    /// kabartma çerçeveli koyu çivit taş bir şerit (köşelerde mor kristal), iki ucunda gümüş kaideli kristal kümeleri,
    /// üst kenarında can oluğu (alt kenarında ince mor Gerilim çubuğu), içinde
    /// yetenekler (Sol Tık, Sağ Tık, Boşluk, Z); fare simgelerin üstüne gelince üstte açıklaması açılır. Parşömenler ve eldeki
    /// kılıç/kalkan HUD'da yok (parşömen düğmesi ve envanter ekranı gelecek; ScrollCounter ve EquipmentPanel onlar için).
    /// Bölüm plakası sağ üstte. Çizimler Art/UI/Hud'da (Tools/ui_art/hud_crystal_art.py; kristal kümesi PixelLab,
    /// kaynağı Tools/ui_art/source/crystal_ornament_pixellab.png),
    /// 1 piksel = 1 HUD birimi; yazılar piksel font (Press Start 2P) ile.
    /// </summary>
    public static class HudBuilder
    {
        public const string DodgeIconPath = "Assets/_Project/Art/Generated/icon_dodge.png";

        public const string HudArtFolder = "Assets/_Project/Art/UI/Hud/";
        public const string BarSpritePath = HudArtFolder + "hud_bar.png";
        public const string SlotSpritePath = HudArtFolder + "hud_slot.png";
        /// <summary>Bölüm/altın levhası: şeritle aynı ahşap, farklı çerçeve (demir bant, altın köşebent).</summary>
        public const string PlaqueSpritePath = HudArtFolder + "hud_plaque.png";
        /// <summary>Can iksiri (PixelLab, 32 px): HUD kutusu ve yerdeki iksir.</summary>
        public const string PotionIconPath = HudArtFolder + "icon_potion.png";
        public const string HealthFillSpritePath = HudArtFolder + "hud_health_fill.png";
        /// <summary>Şeridin uçlarındaki süs: gümüş kaideli mor kristal kümesi (PixelLab, soldurulmuş); soldaki aynalanır.
        /// Dosya adı eski ejderha çiziminden kaldı.</summary>
        public const string DragonSpritePath = HudArtFolder + "hud_dragon.png";

        // Kristal Köprü biçimleri (Tools/ui_art/hud_crystal_art.py): dikdörtgen değil, sivri uçlu ve altıgen.
        /// <summary>Alt HUD ve menü şeridi: iki ucu sivri köprü (9-dilim: sol/sağ 20, alt/üst 12).</summary>
        public const string BridgeSpritePath = HudArtFolder + "hud_bridge.png";
        public static readonly Vector4 BridgeBorders = new Vector4(20f, 12f, 20f, 12f);
        /// <summary>Altıgen yetenek kutusu ve bekleme katmanının maskesi (38x38, dilimsiz).</summary>
        public const string HexSpritePath = HudArtFolder + "hud_hex.png";
        public const string HexMaskSpritePath = HudArtFolder + "hud_hex_mask.png";
        /// <summary>İki ucu sivri can oluğu (9-dilim: sol/sağ 12, alt/üst 6).</summary>
        public const string HealthFrameSpritePath = HudArtFolder + "hud_health_frame.png";
        public static readonly Vector4 HealthFrameBorders = new Vector4(12f, 6f, 12f, 6f);
        /// <summary>Gerilim kristali (dikey elmas) ve dolum maskesi.</summary>
        public const string GritGemSpritePath = HudArtFolder + "hud_grit_gem.png";
        public const string GritMaskSpritePath = HudArtFolder + "hud_grit_mask.png";
        /// <summary>İki ucu sivri sancak: bölüm ve altın levhası (9-dilim: sol/sağ 14, alt/üst 7).</summary>
        public const string BannerSpritePath = HudArtFolder + "hud_banner.png";
        public static readonly Vector4 BannerBorders = new Vector4(14f, 7f, 14f, 7f);

        public static Sprite BridgeSprite() => HudSprite(BridgeSpritePath, BridgeBorders);

        public const string HudPanelName = "HudPanel";

        // 9-dilim kenarları (piksel): şerit ve kutu.
        private const int BarBorder = 12;
        /// <summary>
        /// Kutunun dilim kenarları (sol, alt, sağ, üst): içteki 1 piksellik gölge sol ve üst kenarda olduğu için o kenarlar 5;
        /// böylece ortası düz kalır, büyük kutularda gölge uzayıp koyu şerit olmaz.
        /// </summary>
        public static readonly Vector4 SlotBorders = new Vector4(5f, 4f, 4f, 5f);

        private const float PanelBottom = 8f;
        /// <summary>
        /// Panel (açıklama kutusu dahil) bu oranda küçültülür: ekranı az kaplasın. 2/3: 1080p'de (canvas 3x) her çizim
        /// pikseli tam 2 ekran pikseli olur, çizim ve yazı keskin kalır.
        /// </summary>
        public const float PanelScale = 2f / 3f;
        // Bölümler arası mesafe (şerit yayvan dursun).
        private const float PanelSpacing = 16f;
        // Ejderhanın düz kesik ensesi şeridin dış çizgisine biner; ensenin gerisinde yalnızca boynuz ucu kalır
        // (çizimde kesik kenar soldan 4 piksel içeride), o da şeridin üstüne uzanır.
        private const float DragonOverlap = 5f;
        // Can oluğu: şeridin üst kenarına oturur, iki yandan içeride.
        // Can oyunun en önemli bilgisi: kalın ve geniş oluk.
        private const float HealthHeight = 18f;
        private const float HealthSideInset = 30f;
        private const float HealthRise = 2f;
        /// <summary>Can dolumunun sivri uçlardan içerisi (çerçeve dilimi 12; düz kısım 10'dan başlar).</summary>
        private const float HealthTipInset = 10f;
        /// <summary>Gerilim kristali: oluğun sol ucunun üstünde, biraz dışarı taşar.</summary>
        private static readonly Vector2 GritGemSize = new Vector2(36f, 50f);
        private const float GritGemOffset = -8f;
        // Oluk çerçevesinin kalınlığı (dolum bunun içinde).
        private const float FrameInset = 3f;
        // Bölüm plakasının ekranın sağ üst köşesine uzaklığı.
        private const float PlaqueMargin = 8f;
        // Açıklama kutusu: can oluğunun hemen üstünde açılır.
        // 8 px fontla satırda ~28 harf.
        private const float TooltipWidth = 240f;
        private const float TooltipGap = 3f;
        /// <summary>Durum şeridinin can barından yüksekliği.</summary>
        private const float StatusGap = 2f;

        public static Font PixelFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(DamageFontBuilder.UiFontPath);
            return font != null ? font : UiFactory.DefaultFont();
        }

        /// <summary>HUD çizimini yükler; 9-dilim kenarı (sol, alt, sağ, üst) farklıysa ayarlayıp yeniden import eder.</summary>
        public static Sprite HudSprite(string path, Vector4 border = default)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer != null && importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            return SandboxSceneBuilder.LoadSprite(path);
        }

        public static Sprite SlotSprite() => HudSprite(SlotSpritePath, SlotBorders);

        /// <summary>Alt HUD şeridinin dokusu (dilimli; ekstra menü şeridi de kullanır).</summary>
        public static Sprite BarSprite() => HudSprite(BarSpritePath, Vector4.one * BarBorder);
        public static Sprite PlaqueSprite() => HudSprite(PlaqueSpritePath, Vector4.one * BarBorder);

        /// <summary>Ekstra menü şeridinin simgeleri (32x32, 16x16 çizimin iki katı; tek renk kemik tonu, koyu dış çizgi): çanta, harita, yetenek ağacı, çark.</summary>
        public static readonly string[] MenuIconPaths =
        {
            HudArtFolder + "menu_bag.png", HudArtFolder + "menu_map.png", HudArtFolder + "menu_skills.png",
            HudArtFolder + "menu_settings.png",
        };

        public static Sprite[] MenuIcons() => System.Array.ConvertAll(MenuIconPaths, path => HudSprite(path));

        /// <summary>Alt ortadaki panelin tamamı (parşömenler hariç; onları Dungeon sahnesi ekler).</summary>
        public static RectTransform BuildHud(GameObject canvas, Health health, Font font)
        {
            var panel = BuildPanel(canvas, font);
            BuildHealthBar(panel, health, font);
            BuildStatusBar(panel, health.gameObject, font);
            BuildSkillBar(panel, health.GetComponent<PlayerCombat>(), health.GetComponent<PlayerDodge>(), font);
            BuildCurseLabel(canvas, health.GetComponent<PlayerCurse>(), font);
            BuildMobileControls(canvas, font);
            BuildEncounterScreen(canvas, font);
            BuildShardTablet(canvas, font);
            // Açıklama kutusu her şeyin üstünde çizilsin.
            Tooltip(panel).transform.SetAsLastSibling();
            Relayout(panel);
            return panel;
        }

        /// <summary>
        /// Boş şerit: içindekileri soldan sağa dizer ve onlara göre boyunu alır. Ejderhalar düzene katılmaz, uçlara oturur.
        /// Simgelerin ortak açıklama kutusu da burada kurulur.
        /// </summary>
        public static RectTransform BuildPanel(GameObject canvas, Font font)
        {
            var panel = HudFactory.Rect(canvas.transform, HudPanelName, new Vector2(0.5f, 0f), new Vector2(0f, PanelBottom), Vector2.zero);
            panel.localScale = Vector3.one * PanelScale;
            // Zemin ayrı bir çocukta: panelin kendi Image'ı olsa düzen boyunu sprite'tan alırdı.
            var background = HudFactory.Sliced(panel, "Background", BridgeSprite(), tiled: true);
            Float(background.rectTransform);

            var row = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            // Köprünün sivri uçları kutulara değmesin: yanlarda geniş pay.
            row.padding = new RectOffset(34, 34, 12, 11);
            row.spacing = PanelSpacing;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var dragon = HudSprite(DragonSpritePath);
            Dragon(panel, dragon, left: true);
            Dragon(panel, dragon, left: false);
            BuildTooltip(panel, font);
            return panel;
        }

        /// <summary>Panelin açıklama kutusu (fare simgelerin üstüne gelince açılır).</summary>
        public static HudTooltip Tooltip(RectTransform panel) => panel.GetComponentInChildren<HudTooltip>(true);

        private static void BuildTooltip(RectTransform panel, Font font)
        {
            var tip = HudFactory.Rect(panel, "Tooltip", new Vector2(0.5f, 1f),
                new Vector2(0f, HealthRise + HealthHeight / 2f + TooltipGap), new Vector2(TooltipWidth, 40f));
            tip.pivot = new Vector2(0.5f, 0f);
            Float(tip);
            HudFactory.Sliced(tip, "Frame", SlotSprite());
            var text = HudFactory.Label(tip, "Text", font, 8, TextAnchor.MiddleLeft, Color.white);
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.lineSpacing = 1.2f;
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(6f, 4f);
            textRect.offsetMax = new Vector2(-6f, -4f);
            tip.gameObject.AddComponent<HudTooltip>().Configure(text);
        }

        private static void Dragon(RectTransform panel, Sprite sprite, bool left)
        {
            var size = sprite.rect.size;
            var image = HudFactory.Icon(panel, left ? "DragonLeft" : "DragonRight", sprite, size);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(left ? 0f : 1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var x = DragonOverlap - size.x / 2f;
            rect.anchoredPosition = new Vector2(left ? x : -x, 0f);
            // Çizim sağa bakar; soldaki aynalanır: ikisi de dışa bakar, düz ensesi şeride yaslanır.
            if (left)
                rect.localScale = new Vector3(-1f, 1f, 1f);
            Float(rect);
        }

        /// <summary>Panelin dizilimine katılmayan parça (ejderha, can oluğu, açıklama kutusu).</summary>
        /// <summary>Plakanın içi koyu ve dolu: çerçevenin içinden duvarlar görünüp yazının üstüne binmesin.</summary>
        private static void Float(RectTransform rect) => rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        /// <summary>Panelin dizilimine kendi boyuyla katılır.</summary>
        private static void Fit(RectTransform rect)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = rect.sizeDelta.x;
            element.preferredHeight = rect.sizeDelta.y;
        }

        /// <summary>Panelin boyunu hemen hesaplar (sahne kaydedilmeden ve testlerde).</summary>
        public static void Relayout(RectTransform panel) => LayoutRebuilder.ForceRebuildLayoutImmediate(panel);

        /// <summary>Şeridin üst kenarındaki can oluğu: bronz çerçeve, içinde kırmızı dolum ve "Can 80/100".</summary>
        public static PlayerHud BuildHealthBar(RectTransform panel, Health health, Font font)
        {
            var root = HudFactory.Rect(panel, "HealthBar", new Vector2(0.5f, 1f), new Vector2(0f, HealthRise), Vector2.zero);
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(-2f * HealthSideInset, HealthHeight);
            Float(root);

            HudFactory.Sliced(root, "Frame", HudSprite(HealthFrameSpritePath, HealthFrameBorders));
            // Dolum oluğun düz kısmında: sivri uçlar çerçevenin kristal başlıkları.
            var fill = HudFactory.Fill(root, "Fill", Color.white);
            fill.sprite = HudSprite(HealthFillSpritePath);
            fill.rectTransform.offsetMin = new Vector2(HealthTipInset, FrameInset);
            fill.rectTransform.offsetMax = new Vector2(-HealthTipInset, -FrameInset);
            var label = HudFactory.Label(root, "Label", font, 8, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(label.rectTransform);

            // Gerilim kristali: oluğun sol ucuna oturan dikey elmas, aşağıdan yukarı mor dolar.
            var gem = HudFactory.Rect(root, "GritCrystal", new Vector2(0f, 0.5f), new Vector2(GritGemOffset, 0f), GritGemSize);
            gem.pivot = new Vector2(0.5f, 0.5f);
            var gemFrame = HudFactory.Fill(gem, "Frame", Color.white);
            gemFrame.sprite = HudSprite(GritGemSpritePath);
            var gritFill = HudFactory.ShapedFill(gem, "Fill", HudSprite(GritMaskSpritePath), PlayerHud.GritLow, true);

            var hud = panel.gameObject.AddComponent<PlayerHud>();
            // Önce kristal: Bind abone olurken kristal yoksa yedek ince şerit kurardı.
            hud.BindGrit(gritFill);
            hud.Bind(health, label, fill.rectTransform);
            return hud;
        }

        /// <summary>Can barının hemen üstünde, kılıç/kalkan/yetenek yüklerinin simgeleri (yalnız etkin olanlar).</summary>
        public static StatusBar BuildStatusBar(RectTransform panel, GameObject player, Font font)
        {
            var root = HudFactory.Rect(panel, "StatusBar", new Vector2(0.5f, 1f),
                new Vector2(0f, HealthRise + HealthHeight / 2f + StatusGap), new Vector2(0f, StatusBar.IconSize));
            root.pivot = new Vector2(0.5f, 0f);
            Float(root);
            var bar = root.gameObject.AddComponent<StatusBar>();
            bar.Bind(player, font, SlotSprite(), Tooltip(panel));
            bar.SetHexIcon(UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(HexIconPath));
            return bar;
        }

        /// <summary>Lanetli Kılıç Yağmuru'nun süreli lanetinin simgesi (PixelLab, 32 px).</summary>
        public const string HexIconPath = "Assets/_Project/Art/UI/Status/status_hex.png";

        public static SkillBar BuildSkillBar(RectTransform panel, PlayerCombat combat, PlayerDodge dodge, Font font)
        {
            var root = HudFactory.Rect(panel, "SkillBar", new Vector2(0.5f, 0.5f), Vector2.zero, SkillBar.Size);
            var bar = root.gameObject.AddComponent<SkillBar>();
            bar.Bind(combat, dodge, font, new[]
            {
                SandboxSceneBuilder.LoadSprite(SandboxSceneBuilder.SwordSpritePath),
                SandboxSceneBuilder.LoadSprite(SandboxSceneBuilder.ShieldSpritePath),
                SandboxSceneBuilder.LoadSprite(DodgeIconPath),
                // Özel yetenek: kılıç ve kalkanın yetenekleri gelince simgesi olacak.
                null,
                // Kalkan özel (R): simgesiz.
                null,
                // Can iksiri (Q).
                HudSprite(PotionIconPath),
            }, HudSprite(HexSpritePath), Tooltip(panel), HudSprite(HexMaskSpritePath));
            Fit(root);
            return bar;
        }

        /// <summary>Parşömen sayacı panelin en soluna eklenir.</summary>
        public static ScrollCounter BuildScrollCounter(GameObject canvas, DungeonRun run, IEnumerable<ScrollDefinition> types, Font font)
        {
            var panel = (RectTransform)canvas.transform.Find(HudPanelName);
            var root = HudFactory.Rect(panel, "ScrollCounter", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            // Zeminin hemen üstünde, dizilimin ilk elemanı.
            root.SetSiblingIndex(1);
            var counter = root.gameObject.AddComponent<ScrollCounter>();
            counter.Bind(run, types, font, SandboxSceneBuilder.LoadSprite(DungeonSceneBuilder.ScrollSpritePath), Tooltip(panel));
            Fit(root);
            Relayout(panel);
            return counter;
        }

        /// <summary>
        /// Bölüm ve altın levhası: sağ üstte, alt HUD şeridiyle (ve menü şeridiyle) aynı çivili ahşap dokuda, aynı ölçekte;
        /// yazıya göre sola doğru uzar. Önce bölüm yazısı, altın eklenince ince bir ayraçla yanına para simgesi ve sayı.
        /// </summary>
        public static Text BuildRoomPlaque(GameObject canvas, Font font)
        {
            var plaque = Plaque(canvas);
            var label = HudFactory.Label(plaque, "Label", font, 8, TextAnchor.MiddleCenter, HudFactory.KeyText);
            return label;
        }

        private const float GoldIconSize = 9f;

        /// <summary>Run'ın altını: bölüm levhasında, ayraçtan sonra para simgesi ve sayı (riskteki turuncu).</summary>
        public static Text BuildGoldPlaque(GameObject canvas, Font font, Sprite coin)
        {
            var plaque = (RectTransform)canvas.transform.Find(RoomPlaqueName);
            if (plaque == null)
                plaque = Plaque(canvas);
            else
            {
                var divider = HudFactory.Fill(plaque, "Divider", new Color(0.12f, 0.07f, 0.04f, 0.9f));
                var line = divider.gameObject.AddComponent<LayoutElement>();
                line.preferredWidth = 1f;
                line.preferredHeight = 10f;
            }

            var icon = HudFactory.Icon(plaque, "Coin", coin, Vector2.one * GoldIconSize);
            var size = icon.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = size.preferredHeight = GoldIconSize;
            var label = HudFactory.Label(plaque, "Gold", font, 8, TextAnchor.MiddleLeft, HudFactory.KeyText);
            label.supportRichText = true;
            label.text = "0";
            return label;
        }

        public const string RoomPlaqueName = "RoomPlaque";

        /// <summary>Boş levha: ahşap şerit dokusu (alt HUD'un ölçeğinde) ve içindekileri yan yana dizen satır.</summary>
        private static RectTransform Plaque(GameObject canvas)
        {
            var plaque = HudFactory.Rect(canvas.transform, RoomPlaqueName, Vector2.one, -Vector2.one * PlaqueMargin, Vector2.zero);
            // Doku ayrı çocukta (panelin zemini gibi), yoksa levha boyunu sprite'tan alırdı.
            Float(HudFactory.Sliced(plaque, "Background", HudSprite(BannerSpritePath, BannerBorders), false, PanelScale).rectTransform);
            var row = plaque.gameObject.AddComponent<HorizontalLayoutGroup>();
            // Sancağın sivri uçlarına yazı değmesin.
            row.padding = new RectOffset(16, 16, 7, 6);
            row.spacing = 6f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fitter = plaque.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return plaque;
        }

        public const string LootToastName = "LootToast";
        /// <summary>Parşömen levhasının sol alttaki yüksekliği (sol alttaki öğelerin üstünde).</summary>
        public const float LootToastY = 64f;
        private const float LootIconSize = 16f;

        /// <summary>
        /// Parşömen alınca sol alttan kayan küçük levha: açıklama kutusu gibi koyu, ince altın çerçeveli (ahşap şeritlerden
        /// ayrılsın), parşömenin simgesi ve "+ adı"; yazısıyla birlikte 2/3 boyda. Gizli başlar; LootToast kaydırır.
        /// </summary>
        public static LootToast BuildLootToast(GameObject canvas, DungeonRun run, Font font, Sprite scrollIcon)
        {
            var panel = HudFactory.Rect(canvas.transform, LootToastName, Vector2.zero, new Vector2(-400f, LootToastY), Vector2.zero);
            panel.localScale = Vector3.one * PanelScale;
            Float(HudFactory.Sliced(panel, "Background", SlotSprite()).rectTransform);
            var row = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(6, 8, 4, 4);
            row.spacing = 4f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var icon = HudFactory.Icon(panel, "Icon", scrollIcon, Vector2.one * LootIconSize);
            icon.raycastTarget = false;
            var size = icon.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = size.preferredHeight = LootIconSize;
            var label = HudFactory.Label(panel, "Label", font, 8, TextAnchor.MiddleLeft, HudFactory.KeyText);
            label.raycastTarget = false;

            var toast = canvas.AddComponent<LootToast>();
            toast.Bind(run, panel, icon, label, scrollIcon);
            return toast;
        }

        private const float EquipmentSlotSize = 22f;
        private const float EquipmentSlotGap = 4f;
        private const float EquipmentIconSize = 16f;

        /// <summary>
        /// Panelin sağında ekipman kutuları: solda kılıç, sağda kalkan. Kutunun üstüne gelince panelin açıklama kutusunda
        /// parçanın adı ve özellikleri yazar.
        /// </summary>
        public static EquipmentPanel BuildEquipmentPanel(RectTransform panel, PlayerEquipment equipment)
        {
            var size = new Vector2(EquipmentSlotSize * 2f + EquipmentSlotGap, EquipmentSlotSize);
            var root = HudFactory.Rect(panel, "EquipmentPanel", new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var frame = SlotSprite();

            Image Slot(int index, EquipmentSlot slot)
            {
                var box = HudFactory.Rect(root, slot + "Slot", Vector2.zero,
                    new Vector2(index * (EquipmentSlotSize + EquipmentSlotGap), 0f), Vector2.one * EquipmentSlotSize);
                var art = HudFactory.Sliced(box, "Frame", frame);
                // Kutunun tamamı fareyi yakalar (boşken de açıklama için).
                art.raycastTarget = true;
                box.gameObject.AddComponent<EquipmentSlotHover>();
                return HudFactory.Icon(box, "Icon", null, Vector2.one * EquipmentIconSize);
            }

            var weapon = Slot(0, EquipmentSlot.Weapon);
            var shield = Slot(1, EquipmentSlot.Shield);

            var equipmentPanel = root.gameObject.AddComponent<EquipmentPanel>();
            equipmentPanel.Configure(weapon, shield, Tooltip(panel));
            weapon.transform.parent.GetComponent<EquipmentSlotHover>().Bind(equipmentPanel, EquipmentSlot.Weapon);
            shield.transform.parent.GetComponent<EquipmentSlotHover>().Bind(equipmentPanel, EquipmentSlot.Shield);
            equipmentPanel.Bind(equipment);
            Fit(root);
            return equipmentPanel;
        }

        public const string EncounterWindowPath = "Assets/_Project/Art/UI/Encounter/encounter_window.png";

        /// <summary>
        /// Düşman tanıtımı (ilk karşılaşmada oyunu durduran ansiklopedi sayfası, PixelLab çizimi); tanıtım metinlerinin
        /// boş olanlarını da doldurur.
        /// </summary>
        public static EncounterScreen BuildEncounterScreen(GameObject canvas, Font font)
        {
            EncounterTexts.FillMissing();
            var root = HudFactory.Rect(canvas.transform, "EncounterScreen", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(root);
            var screen = root.gameObject.AddComponent<EncounterScreen>();
            screen.Configure(font, SandboxSceneBuilder.LoadSprite(EncounterWindowPath));
            return screen;
        }

        /// <summary>Kristal Parçası penceresi (boss yenilince parça tablete oturur); Dungeon ve Sandbox.</summary>
        public static ShardTabletScreen BuildShardTablet(GameObject canvas, Font font)
        {
            CrystalShardsBuilder.Apply();
            var root = HudFactory.Rect(canvas.transform, "ShardTabletScreen", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(root);
            var screen = root.gameObject.AddComponent<ShardTabletScreen>();
            var (empty, pieces, full) = CrystalShardsBuilder.LoadTablet(World.CrystalShards.DungeonTablet);
            screen.Configure(font, empty, pieces, full);
            return screen;
        }

        /// <summary>Telefonda dokunmatik kontroller (PC'de açılışta hiçbir şey kurmaz): tuvalin tamamını kaplayan katman.</summary>
        public static MobileControls BuildMobileControls(GameObject canvas, Font font)
        {
            var root = HudFactory.Rect(canvas.transform, "MobileControls", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(root);
            var controls = root.gameObject.AddComponent<MobileControls>();
            controls.Configure(font);
            return controls;
        }

        /// <summary>Lanet yazısı: sol üstte, yükseltme simgelerinin altında (lanet yokken gizli).</summary>
        /// <summary>Lanet ve bölüm kuralı yazıları (HUD'un normal 8 puntosundan küçük).</summary>
        public const int SmallHudFontSize = 6;

        public static CurseLabel BuildCurseLabel(GameObject canvas, PlayerCurse curse, Font font)
        {
            var root = HudFactory.Rect(canvas.transform, "CurseLabel", new Vector2(0f, 1f), new Vector2(8f, -34f), new Vector2(300f, 12f));
            root.pivot = new Vector2(0f, 1f);
            // Küçük yazı: lanet bilgisi ekranı kaplamasın.
            var text = HudFactory.Label(root, "Text", font, SmallHudFontSize, TextAnchor.UpperLeft, HudFactory.KeyText);
            text.supportRichText = true;
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = root.gameObject.AddComponent<CurseLabel>();
            label.Bind(curse, text);
            return label;
        }

        public static UpgradeIcons BuildUpgradeIcons(GameObject canvas, PlayerUpgrades upgrades, Font font)
        {
            var root = HudFactory.Rect(canvas.transform, "UpgradeIcons", new Vector2(0f, 1f), new Vector2(8f, -8f), new Vector2(240f, 16f));
            var icons = root.gameObject.AddComponent<UpgradeIcons>();
            icons.Bind(upgrades, font);
            return icons;
        }
    }
}
