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
    /// Oyun içi HUD'u kurar ("Kırık Hilal"). Yükseltmeler (bufflar) sol üstte; geri kalan her şey alt ortadaki tek gövdede:
    /// ortada can küresi, onu iki yandan saran Gerilim hilalleri, iki yana açılan gümüş kanatlar ve her kanatta üçgen dizili
    /// üç yuvarlak yetenek yuvası. Gövdeye kazınan glifler ve kristaller Gerilim'le parlar. Fare yuvanın üstüne gelince
    /// üstünde açıklama açılır. Parşömenler ve eldeki kılıç/kalkan HUD'da yok (ScrollCounter ve EquipmentPanel onlar için).
    /// Bölüm levhası sağ üstte. Çizimler Art/UI/Hud'da (Tools/ui_art/hud_shard_art.py), 1 piksel = 1 HUD birimi;
    /// yazılar piksel font (Press Start 2P) ile.
    /// </summary>
    public static class HudBuilder
    {
        public const string DodgeIconPath = "Assets/_Project/Art/Generated/icon_dodge.png";

        public const string HudArtFolder = "Assets/_Project/Art/UI/Hud/";
        public const string SlotSpritePath = HudArtFolder + "hud_slot.png";
        /// <summary>Can iksiri (PixelLab, 32 px): HUD kutusu ve yerdeki iksir.</summary>
        public const string PotionIconPath = HudArtFolder + "icon_potion.png";

        // "Kırık Hilal" çizimleri (Tools/ui_art/hud_shard_art.py).
        /// <summary>Kanatlı gövde ve üstündeki ışık katmanı (glifler, kristaller): aynı ölçüde, dilimsiz.</summary>
        public const string WingsSpritePath = HudArtFolder + "hud_wings.png";
        public const string GlyphsSpritePath = HudArtFolder + "hud_glyphs.png";
        public const string LargeSocketSpritePath = HudArtFolder + "hud_socket_l.png";
        public const string SmallSocketSpritePath = HudArtFolder + "hud_socket_s.png";
        public const string LargeSocketMaskPath = HudArtFolder + "hud_socket_l_mask.png";
        public const string SmallSocketMaskPath = HudArtFolder + "hud_socket_s_mask.png";
        public const string OrbBackSpritePath = HudArtFolder + "hud_orb_back.png";
        public const string OrbFillSpritePath = HudArtFolder + "hud_orb_fill.png";
        public const string OrbGlassSpritePath = HudArtFolder + "hud_orb_glass.png";
        public const string OrbFrameSpritePath = HudArtFolder + "hud_orb_frame.png";
        public const string GritFrameSpritePath = HudArtFolder + "hud_grit_frame.png";
        public const string GritFillSpritePath = HudArtFolder + "hud_grit_fill.png";
        /// <summary>Kalkan Darbesi hazır ışıkları: hilallerin dış halesi ve büyük yuvanın çevresindeki halka.</summary>
        public const string GritGlowSpritePath = HudArtFolder + "hud_grit_glow.png";
        public const string SocketGlowSpritePath = HudArtFolder + "hud_socket_glow_l.png";
        public const string PlateSpritePath = HudArtFolder + "hud_plate.png";
        public const string StatusRingSpritePath = HudArtFolder + "hud_status_ring.png";
        public const string MenuWingSpritePath = HudArtFolder + "hud_menu_wing.png";
        /// <summary>Bölüm ve altın levhası: iki ucu üçgen taşlı (9-dilim: sol/sağ 22, alt/üst 9).</summary>
        public const string CrestSpritePath = HudArtFolder + "hud_crest.png";
        public static readonly Vector4 CrestBorders = new Vector4(22f, 9f, 22f, 9f);
        /// <summary>Açıklama kutusu ve ganimet levhası: koyu cam (9-dilim 8).</summary>
        public const string TipSpritePath = HudArtFolder + "hud_tip.png";
        public static readonly Vector4 TipBorders = Vector4.one * 8f;

        public const string HudPanelName = "HudPanel";

        /// <summary>Gövdenin ölçüsü (hud_wings.png).</summary>
        public static readonly Vector2 PanelSize = new Vector2(520f, 112f);
        /// <summary>
        /// Kutunun dilim kenarları (sol, alt, sağ, üst): içteki 1 piksellik gölge sol ve üst kenarda olduğu için o kenarlar 5;
        /// böylece ortası düz kalır, büyük kutularda gölge uzayıp koyu şerit olmaz.
        /// </summary>
        public static readonly Vector4 SlotBorders = new Vector4(5f, 4f, 4f, 5f);

        private const float PanelBottom = 2f;
        /// <summary>
        /// Panel (açıklama kutusu dahil) bu oranda küçültülür: ekranı az kaplasın. Kullanıcı 2/3'ü (1080p'de çizim pikseli
        /// başına tam 2 ekran pikseli) büyük buldu; 0.6'da 8 px yazı 1080p'de ~14 piksel kalır, hâlâ okunur.
        /// </summary>
        public const float PanelScale = 0.6f;
        // Kürenin merkezi (panelin alt ortasından) ve parçalarının ölçüleri.
        private const float OrbCenterY = 58f;
        private const float OrbGlassSize = 62f;
        private const float OrbRadius = 39f;
        private static readonly Vector2 OrbFrameSize = new Vector2(92f, 100f);
        private static readonly Vector2 GritSize = new Vector2(112f, 100f);
        private static readonly Vector2 GritGlowSize = new Vector2(128f, 116f);
        // Fare bu iki şeridin (hilallerin) üstüne gelince Gerilim açıklaması açılır: kürenin kendisi değil.
        // Hilal ekranda ince: alan çerçevenin dış kenarını da kapsasın ki fare kolay tuttursun.
        private static readonly Vector2 GritHoverSize = new Vector2(24f, 80f);
        private const float GritHoverX = 45f;
        // "+ Sol Tık" taşı kalkan yuvasının tam üstünde (kürenin çerçevesine binmesin).
        private static readonly Vector2 BashCueOffset = new Vector2(0f, 36f);
        private static readonly Vector2 BashCueSize = new Vector2(25f, 13f);
        // Çerçeve ve hilal çizimlerinde kürenin merkezi alttan 42 pikselde, görselin ortası 50'de.
        private const float OrbArtRise = 8f;
        private static readonly Vector2 PlateSize = new Vector2(100f, 15f);
        // Kürenin tepesindeki taş panelin üstüne 4 birim taşar: durum şeridi onun üstünde.
        private const float StatusGap = 6f;
        // Bölüm plakasının ekranın sağ üst köşesine uzaklığı.
        private const float PlaqueMargin = 8f;
        // 8 px fontla satırda ~28 harf.
        private const float TooltipWidth = 240f;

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
        public static Sprite TipSprite() => HudSprite(TipSpritePath, TipBorders);

        /// <summary>Menü simgeleri (32x32, 16x16 çizimin iki katı; tek renk kemik tonu, koyu dış çizgi): karakter büstü (envanter, sol üstteki düğme), harita, yetenek ağacı, çark.</summary>
        public static readonly string[] MenuIconPaths =
        {
            HudArtFolder + "menu_character.png", HudArtFolder + "menu_map.png", HudArtFolder + "menu_skills.png",
            HudArtFolder + "menu_settings.png",
        };

        public static Sprite[] MenuIcons() => System.Array.ConvertAll(MenuIconPaths, path => HudSprite(path));

        /// <summary>Alt ortadaki panelin tamamı (parşömenler hariç; onları Dungeon sahnesi ekler).</summary>
        public static RectTransform BuildHud(GameObject canvas, Health health, Font font)
        {
            var panel = BuildPanel(canvas, font);
            BuildHealthBar(panel, health, font);
            BuildStatusBar(panel, health.gameObject, font);
            BuildBashCue(panel, BuildSkillBar(panel, health.GetComponent<PlayerCombat>(), health.GetComponent<PlayerDodge>(), font), font);
            BuildCurseLabel(canvas, health.GetComponent<PlayerCurse>(), font);
            BuildClassHints(canvas, health.GetComponent<PlayerCombat>(), font);
            BuildMobileControls(canvas, font);
            BuildEncounterScreen(canvas, font);
            BuildShardTablet(canvas, font);
            // Açıklama kutusu her şeyin üstünde çizilsin.
            Tooltip(panel).transform.SetAsLastSibling();
            Relayout(panel);
            return panel;
        }

        /// <summary>
        /// Açık sahnenin HUD'unu yeni çizimlerle değiştirir: yalnızca gövde, levha, ganimet levhası ve menü kanadı. Sahneyi
        /// baştan kurmaz; prefab'lara ve post-process'e dokunmadığı için Unity'den yapılan ayarlar korunur.
        /// </summary>
        public static void RefreshHud(GameObject canvas)
        {
            var health = Object.FindAnyObjectByType<PlayerCombat>(FindObjectsInactive.Include).GetComponent<Health>();
            var font = PixelFont();
            var old = canvas.transform.Find(HudPanelName);
            var index = old.GetSiblingIndex();
            Object.DestroyImmediate(old.gameObject);

            var panel = BuildPanel(canvas, font);
            BuildHealthBar(panel, health, font);
            BuildStatusBar(panel, health.gameObject, font);
            BuildBashCue(panel, BuildSkillBar(panel, health.GetComponent<PlayerCombat>(), health.GetComponent<PlayerDodge>(), font), font);
            Tooltip(panel).transform.SetAsLastSibling();
            panel.SetSiblingIndex(index);

            var plaque = canvas.transform.Find(RoomPlaqueName);
            if (plaque != null)
            {
                HudFactory.SetSliced(plaque.Find("Background").GetComponent<Image>(), HudSprite(CrestSpritePath, CrestBorders), false, PanelScale);
                plaque.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(18, 18, 7, 6);
            }
            var toast = canvas.transform.Find(LootToastName);
            if (toast != null)
                HudFactory.SetSliced(toast.Find("Background").GetComponent<Image>(), TipSprite());
            if (canvas.transform.Find(ClassHintsName) == null)
                BuildClassHints(canvas, health.GetComponent<PlayerCombat>(), font);
            var menu = canvas.GetComponentInChildren<GameMenu>(true);
            if (menu != null)
                menu.SetBarArt(HudSprite(MenuWingSpritePath), HudSprite(SmallSocketSpritePath), DungeonSceneBuilder.GameMenuBarOffset);
        }

        /// <summary>Boş gövde: kanatlar, üstünde ışık katmanı ve simgelerin ortak açıklama kutusu.</summary>
        public static RectTransform BuildPanel(GameObject canvas, Font font)
        {
            var panel = HudFactory.Rect(canvas.transform, HudPanelName, new Vector2(0.5f, 0f), new Vector2(0f, PanelBottom), PanelSize);
            panel.localScale = Vector3.one * PanelScale;
            HudFactory.Fill(panel, "HudWings", Color.white).sprite = HudSprite(WingsSpritePath);
            var glyphs = HudFactory.Fill(panel, "HudGlyphs", new Color(1f, 1f, 1f, PlayerHud.GlyphIdleAlpha));
            glyphs.sprite = HudSprite(GlyphsSpritePath);
            BuildTooltip(panel, font);
            return panel;
        }

        /// <summary>Panelin açıklama kutusu (fare simgelerin üstüne gelince açılır).</summary>
        public static HudTooltip Tooltip(RectTransform panel) => panel.GetComponentInChildren<HudTooltip>(true);

        private static void BuildTooltip(RectTransform panel, Font font)
        {
            // Gövdenin üstünde açılır: uzun açıklama can küresini ve yuvaları kapatmasın.
            var tip = HudFactory.Rect(panel, "Tooltip", new Vector2(0.5f, 1f), new Vector2(0f, StatusGap), new Vector2(TooltipWidth, 40f));
            tip.pivot = new Vector2(0.5f, 0f);
            Float(tip);
            HudFactory.Sliced(tip, "Frame", TipSprite());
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

        /// <summary>Levhanın dizilimine katılmayan parça (zemin, açıklama kutusu).</summary>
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

        /// <summary>Gövdenin ortası: Gerilim hilalleri, can küresi (arka cam, sıvı, parlama, çerçeve) ve altında can levhası.</summary>
        public static PlayerHud BuildHealthBar(RectTransform panel, Health health, Font font)
        {
            var root = HudFactory.Rect(panel, "HealthBar", new Vector2(0.5f, 0f), new Vector2(0f, OrbCenterY), Vector2.one * OrbGlassSize);
            root.pivot = new Vector2(0.5f, 0.5f);
            Float(root);

            // Hilaller kürenin arkasında: alttan yukarı dolar, renk PlayerHud'dan.
            var halo = HudFactory.Rect(root, "GritGlow", new Vector2(0.5f, 0.5f), new Vector2(0f, OrbArtRise), GritGlowSize);
            halo.pivot = new Vector2(0.5f, 0.5f);
            var gritGlow = HudFactory.Fill(halo, "Art", PlayerHud.GritReady);
            gritGlow.sprite = HudSprite(GritGlowSpritePath);
            gritGlow.enabled = false;
            var crescent = HudFactory.Rect(root, "GritCrescent", new Vector2(0.5f, 0.5f), new Vector2(0f, OrbArtRise), GritSize);
            crescent.pivot = new Vector2(0.5f, 0.5f);
            HudFactory.Fill(crescent, "Frame", Color.white).sprite = HudSprite(GritFrameSpritePath);
            var gritFill = HudFactory.ShapedFill(crescent, "Fill", HudSprite(GritFillSpritePath), PlayerHud.GritLow, true);

            HudFactory.Fill(root, "Back", Color.white).sprite = HudSprite(OrbBackSpritePath);
            var fill = HudFactory.ShapedFill(root, "Fill", HudSprite(OrbFillSpritePath), Color.white, true);
            fill.fillAmount = 1f;
            HudFactory.Fill(root, "Glass", Color.white).sprite = HudSprite(OrbGlassSpritePath);

            var frame = HudFactory.Rect(root, "Frame", new Vector2(0.5f, 0.5f), new Vector2(0f, OrbArtRise), OrbFrameSize);
            frame.pivot = new Vector2(0.5f, 0.5f);
            HudFactory.Fill(frame, "Art", Color.white).sprite = HudSprite(OrbFrameSpritePath);

            var plate = HudFactory.Rect(root, "Plate", new Vector2(0.5f, 0.5f), new Vector2(0f, 1f - OrbRadius), PlateSize);
            plate.pivot = new Vector2(0.5f, 0.5f);
            HudFactory.Sliced(plate, "Art", HudSprite(PlateSpritePath, new Vector4(10f, 0f, 10f, 0f)));
            var label = HudFactory.Label(plate, "Label", font, 8, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(label.rectTransform);

            var hud = panel.gameObject.AddComponent<PlayerHud>();
            // Önce hilal: Bind abone olurken bağlı değilse yedek ince şerit kurardı.
            hud.BindGrit(gritFill, panel.Find("HudGlyphs").GetComponent<Image>());
            hud.Bind(health, label, fill.rectTransform);
            hud.BindBashCue(gritGlow, null, null);
            foreach (var side in new[] { -1f, 1f })
            {
                var hover = HudFactory.Fill(root, side < 0f ? "GritHoverL" : "GritHoverR", Color.clear);
                Place(hover.rectTransform, new Vector2(side * GritHoverX, 0f), GritHoverSize);
                hover.raycastTarget = true;
                hover.gameObject.AddComponent<HudHoverTip>().Bind(Tooltip(panel), hud, 0);
            }
            return hud;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>
        /// Kalkan yuvasına Kalkan Darbesi hazır işaretleri: yuvanın arkasında halka ve tam üstünde "+ Sol Tık" taşı
        /// (yuvanın kendi tuşu Sağ Tık: ikisi birlikte darbe). PlayerHud yakar ve söndürür.
        /// </summary>
        public static void BuildBashCue(RectTransform panel, SkillBar bar, Font font)
        {
            var hud = panel.GetComponent<PlayerHud>();
            var slot = (RectTransform)bar.transform.Find("Slot_" + SkillBar.SlotIds[SkillBar.Shield]);
            if (hud == null || slot == null)
                return;
            var ring = HudFactory.Rect(slot, "BashGlow", new Vector2(0.5f, 0.5f), Vector2.zero,
                Vector2.one * (SkillBar.LargeSlotSize + 16f));
            ring.pivot = new Vector2(0.5f, 0.5f);
            ring.SetAsFirstSibling();
            var glow = HudFactory.Fill(ring, "Art", PlayerHud.GritReady);
            glow.sprite = HudSprite(SocketGlowSpritePath);
            glow.enabled = false;

            var cue = HudFactory.Rect(slot, "BashCue", new Vector2(0.5f, 0.5f), BashCueOffset, BashCueSize);
            cue.pivot = new Vector2(0.5f, 0.5f);
            var plus = HudFactory.Label(cue, "Plus", font, 8, TextAnchor.MiddleCenter, PlayerHud.GritReady);
            plus.text = "+";
            PixelTextEffect.Apply(plus).OutlineColor = new Color(0.04f, 0.03f, 0.07f, 1f);
            Place(plus.rectTransform, new Vector2(-BashCueSize.x / 2f + 4f, 0f), new Vector2(8f, BashCueSize.y));
            var cap = HudFactory.Fill(cue, "Cap", Color.white);
            cap.sprite = HudSprite(HudArtFolder + "hud_key_lmb.png");
            Place(cap.rectTransform, new Vector2(BashCueSize.x / 2f - 7.5f, 0f), new Vector2(15f, 13f));
            cue.gameObject.SetActive(false);

            hud.BindBashCue(panel.Find("HealthBar/GritGlow/Art").GetComponent<Image>(), glow, cue);
        }

        public const string ClassHintsName = "ClassHints";
        // İpucu kutusu HUD gövdesinin ve durum şeridinin üstünde, ortada; yazı HUD'dan iri (okunsun diye ölçeksiz).
        private const float HintBottom = 96f;
        private const float HintWidth = ClassHints.BoxWidth;

        /// <summary>Sınıf mekaniğini öğreten ipucu kutusu (ClassHints): koyu cam, ortalı yazı; saydam başlar.</summary>
        public static ClassHints BuildClassHints(GameObject canvas, PlayerCombat combat, Font font)
        {
            var root = HudFactory.Rect(canvas.transform, ClassHintsName, new Vector2(0.5f, 0f), new Vector2(0f, HintBottom),
                new Vector2(HintWidth, 0f));
            root.pivot = new Vector2(0.5f, 0f);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            Float(HudFactory.Sliced(root, "Frame", TipSprite()).rectTransform);
            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 7, 7);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            root.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var text = HudFactory.Label(root, "Text", font, 8, TextAnchor.MiddleCenter, Color.white);
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.lineSpacing = 1.3f;
            var hints = root.gameObject.AddComponent<ClassHints>();
            hints.Bind(combat, group, text);
            return hints;
        }

        /// <summary>Kürenin üstünde, kılıç/kalkan/yetenek yüklerinin simgeleri (yalnız etkin olanlar).</summary>
        public static StatusBar BuildStatusBar(RectTransform panel, GameObject player, Font font)
        {
            var root = HudFactory.Rect(panel, "StatusBar", new Vector2(0.5f, 1f),
                new Vector2(0f, StatusGap), new Vector2(0f, StatusBar.IconSize));
            root.pivot = new Vector2(0.5f, 0f);
            Float(root);
            var bar = root.gameObject.AddComponent<StatusBar>();
            bar.Bind(player, font, HudSprite(StatusRingSpritePath), Tooltip(panel));
            bar.SetHexIcon(UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(HexIconPath));
            return bar;
        }

        /// <summary>Lanetli Kılıç Yağmuru'nun süreli lanetinin simgesi (PixelLab, 32 px).</summary>
        public const string HexIconPath = "Assets/_Project/Art/UI/Status/status_hex.png";

        public static SkillBar BuildSkillBar(RectTransform panel, PlayerCombat combat, PlayerDodge dodge, Font font)
        {
            var root = HudFactory.Rect(panel, "SkillBar", new Vector2(0.5f, 0f), Vector2.zero, PanelSize);
            Float(root);
            var bar = root.gameObject.AddComponent<SkillBar>();
            var cap = HudSprite(HudArtFolder + "hud_key.png");
            var ward = HudSprite(HudArtFolder + "hud_glyph_r.png");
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
            }, new SkillBar.SlotArt
            {
                Large = HudSprite(LargeSocketSpritePath),
                Small = HudSprite(SmallSocketSpritePath),
                LargeMask = HudSprite(LargeSocketMaskPath),
                SmallMask = HudSprite(SmallSocketMaskPath),
                Glyphs = new[] { null, ward, null, HudSprite(HudArtFolder + "hud_glyph_z.png"), ward, null },
                KeyCaps = new[]
                {
                    HudSprite(HudArtFolder + "hud_key_lmb.png"), HudSprite(HudArtFolder + "hud_key_rmb.png"),
                    HudSprite(HudArtFolder + "hud_key_space.png"), cap, cap, cap,
                },
                KeyHasText = new[] { false, false, false, true, true, true },
            }, Tooltip(panel));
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
            Float(HudFactory.Sliced(plaque, "Background", HudSprite(CrestSpritePath, CrestBorders), false, PanelScale).rectTransform);
            var row = plaque.gameObject.AddComponent<HorizontalLayoutGroup>();
            // Levhanın uçlarındaki taşlara yazı değmesin.
            row.padding = new RectOffset(18, 18, 7, 6);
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
            Float(HudFactory.Sliced(panel, "Background", TipSprite()).rectTransform);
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
            BestiaryBuilder.Refresh();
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
            screen.ConfigureOthers(CrystalShardsBuilder.OtherTablets());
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
