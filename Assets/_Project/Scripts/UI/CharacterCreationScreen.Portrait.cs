using ShardsOfTheRealm.Gameplay.Appearance;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Karakter yaratmanın telefon düzeni (SHA-188; PC düzeni aynı kalır). Ana ekran ve Kamp'ın çizim takımıyla:
    /// - Kamp'ın mor metal kartı başlığın altından Başla'ya kadar ekranı doldurur. Üst kısmında karakter (ayak gölgesi,
    ///   arkasında nefes alan mor ışık, iki yanında döndürme okları), çizginin altında saç stili ve saç / göz / ten rengi
    ///   yuvarlak piksel taşlar (seçilenin çevresinde altın halka).
    /// - Ölçüler CreationLayout asset'inde (Data/UI/CreationLayout); Play modunda değiştirilince ekran yeniden kurulur.
    /// - En altta Başla (Kamp'ın Al düğmesi çizimi) ve solunda yazısız zar (Rastgele). Sol üstte geri oku.
    /// Sahnenin tuvali dikte 400 birim: düzen 800 birimlik iki kat büyük bir kapta kurulur (öteki telefon ekranlarıyla aynı
    /// piksel ölçüsü).
    /// </summary>
    public partial class CharacterCreationScreen
    {
        private const string CampArt = "CampMobile/";
        private const string HomeArt = "MainMenu/Home/";
        private const float KitScale = 2f;
        private const float CardScale = 3.5f;
        /// <summary>Karakterin ayaklarından tepesine (topuz dahil) sprite pikseli.</summary>
        private const float CharacterPixels = 74f;
        /// <summary>Kart çiziminin kenarları (Kamp ile aynı) ve döşenen desen boyu.</summary>
        private static readonly Vector4 CardBorder = new Vector4(14f, 20f, 14f, 22f);
        private const float BuyOverlap = 30f;
        /// <summary>Renk taşı 11 piksel, 4 katı; aralarında boşluk.</summary>
        private const int SwatchPixels = 11;
        /// <summary>Sahnede ayakların yüksekliği (gölge burada).</summary>
        private const float FeetY = 40f;

        // Ayarlar CreationLayout asset'inden (Inspector'da değiştirilebilir); asset yoksa varsayılanlar.
        [Tooltip("Telefon düzeninin ayarları (Data/UI/CreationLayout).")]
        [SerializeField] private CreationLayout layout;
        private CreationLayout defaultLayout;
        private CreationLayout L => layout != null ? layout : defaultLayout != null ? defaultLayout
            : defaultLayout = ScriptableObject.CreateInstance<CreationLayout>();
        private float BuyScale => L.startScale;
        /// <summary>Önizleme kabının büyütmesi: sprite pikseli başına characterZoom birim (gövde zaten PreviewScale katı).</summary>
        private float PreviewZoom => L.characterZoom / PreviewScale;
        private float TopReserve => L.topSpace;
        private float CardWidth => L.cardWidth;
        private float CardBottomPad => L.cardBottomPad;
        private float CardTopPad => L.cardTopPad;
        private float BottomMargin => L.bottomSpace;
        private float SwatchUnit => L.swatchScale;
        private float SwatchGap => L.swatchGap;
        private int SwatchesPerRow => L.swatchesPerRow;
        private float SwatchRowStep => L.swatchRowStep;
        private float LabelToSwatch => L.labelToSwatch;
        private float RowAfterSwatch => L.rowSpacing;
        private float RotateArrowX => L.rotateArrowX;

        /// <summary>Sahne kurulurken: telefon düzeni ayarları.</summary>
        public void SetLayout(CreationLayout creationLayout) => layout = creationLayout;

        private static readonly Color CardText = new Color(0.9f, 0.88f, 0.96f);
        private static readonly Color RowLabel = new Color(0.7f, 0.64f, 0.82f);
        private static readonly Color StageGlow = new Color(0.62f, 0.42f, 1f);
        private static readonly Color Outline = new Color(0.07f, 0.04f, 0.11f, 1f);

        private Image stageGlow;
        private RectTransform portraitArea;
        private RectTransform portraitStage;
        private float stageBase;
        private float stageNeed;
        private RectTransform portraitCard;
        private float rowsHeight;
        private float cardBottom;
        private GameObject landscapePanel;
        private int builtVersion;

        /// <summary>Telefon düzenini kurar: sahnedeki yatay paneli gizler, önizleme ve seçimler yeni öğelere bağlanır.</summary>
        private void BuildPortrait()
        {
            if (transform.Find("PortraitPanel") != null)
                return;
            if (landscapePanel == null)
                landscapePanel = panel;
            builtVersion = CreationLayout.Version;
            panel.SetActive(false);
            var holder = HudFactory.Rect(transform, "PortraitPanel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(holder);
            holder.gameObject.AddComponent<PortraitLayoutIgnore>();
            var area = HudFactory.Rect(holder, "Area", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 1280f));
            area.localScale = Vector3.one * 0.5f;
            area.gameObject.AddComponent<DoubleSizeArea>().Fit();

            BuildPortraitBackdrop(area);
            var buyTop = BuildPortraitButtons(area);
            var card = BuildPortraitCard(area, buyTop - BuyOverlap);
            BuildPortraitStage(area, card);
            BuildPortraitTopBar(area);

            // Kart düğmelerin arkasında.
            area.Find("Card").SetSiblingIndex(area.Find("Start").GetSiblingIndex());
            fade = UiFactory.CreateFadeOverlay(holder);
            fade.alpha = 0f;
            fade.blocksRaycasts = false;
            panel = holder.gameObject;
        }

        private void BuildPortraitBackdrop(RectTransform area)
        {
            var backdrop = HudFactory.Fill(area, "Backdrop", new Color(0.04f, 0.035f, 0.055f, 1f));
            UiFactory.Stretch(backdrop.rectTransform);
            if (backgroundSprite != null)
            {
                // Oda ekranı kaplar; yatayda sağa kayık (soldaki kaidesi görünmez, meşaleli duvar ortada).
                var room = HudFactory.Icon(area, "Room", backgroundSprite, Vector2.zero);
                room.preserveAspect = false;
                room.raycastTarget = false;
                UiFactory.Stretch(room.rectTransform);
                var fitter = room.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = backgroundSprite.rect.width / backgroundSprite.rect.height;
                room.rectTransform.pivot = new Vector2(0.62f, 0.5f);
                room.color = new Color(0.75f, 0.72f, 0.82f, 1f);
            }
            var vignette = HudFactory.Icon(area, "Vignette", MainMenuScreen.VignetteSprite, Vector2.zero);
            vignette.preserveAspect = false;
            vignette.raycastTarget = false;
            vignette.color = new Color(0.03f, 0.01f, 0.06f, 0.85f);
            UiFactory.Stretch(vignette.rectTransform);
        }

        private void BuildPortraitTopBar(RectTransform area)
        {
            var arrow = Resources.Load<Sprite>(HomeArt + "home_arrow_left");
            var size = arrow != null ? arrow.rect.size * KitScale : new Vector2(90f, 86f);
            var back = HudFactory.Rect(area, "Back", new Vector2(0f, 1f), new Vector2(20f, -20f - SafeTop()), size);
            back.pivot = new Vector2(0f, 1f);
            var art = HudFactory.Icon(back, "Art", arrow, size);
            art.raycastTarget = true;
            backButton = back.gameObject.AddComponent<Button>();
            backButton.targetGraphic = art;

            var title = HudFactory.Label(area, "Title", UiFonts.Title, 40, TextAnchor.MiddleCenter, Color.white);
            PixelTextEffect.ApplyGold(title);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.raycastTarget = false;
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(20f, -62f - SafeTop()), new Vector2(480f, 56f));
            LocalizedText.Set(title, "creation.title");
        }

        /// <summary>Kaide kartın üstünde; karakter kaidenin üstünde, iki yanında döndürme okları.</summary>
        /// <summary>Karakter kartın üst kısmında, seçimlerin üstünde kalan yerde.</summary>
        private void BuildPortraitStage(RectTransform area, RectTransform card)
        {
            var stage = HudFactory.Rect(card, "Stage", new Vector2(0.5f, 0f), new Vector2(0f, rowsHeight), Vector2.zero);
            var unit = PreviewScale * PreviewZoom;

            stageGlow = HudFactory.Icon(stage, "Glow", MainMenuScreen.SoftGlow, new Vector2(760f, 760f));
            stageGlow.preserveAspect = false;
            stageGlow.raycastTarget = false;
            stageGlow.rectTransform.anchoredPosition = new Vector2(0f, FeetY + CharacterPixels * unit * 0.5f);
            stageGlow.color = WithAlpha(StageGlow, 0.3f);

            // Kaide yok: ayakların altında yumuşak gölge.
            var shadow = HudFactory.Icon(stage, "Shadow", MainMenuScreen.SoftGlow, new Vector2(34f * unit, 7f * unit));
            shadow.preserveAspect = false;
            shadow.raycastTarget = false;
            shadow.color = new Color(0f, 0f, 0f, 0.6f);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, FeetY);

            // Önizleme: gövde ve saç PreviewCenter'a göre yerleşir (ShowFrame); kap ayakları FeetY'ye taşır.
            var preview = HudFactory.Rect(stage, "Preview", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            preview.localScale = Vector3.one * PreviewZoom;
            var feet = new Vector2(0f, FeetY + BodyPixels * unit * 0.5f - 8f * unit);
            preview.anchoredPosition = feet - PreviewCenter * PreviewZoom;
            body = HudFactory.Icon(preview, "Body", null, Vector2.one * BodyPixels * PreviewScale);
            body.rectTransform.anchoredPosition = PreviewCenter;
            body.preserveAspect = false;
            body.raycastTarget = false;
            hair = HudFactory.Icon(preview, "Hair", null, Vector2.one * HairPixels * PreviewScale);
            hair.preserveAspect = false;
            hair.raycastTarget = false;
            hair.enabled = false;
            // Swatch / gölgelendirici malzemesi yeni görüntülere bağlansın.
            bodyMaterial = null;
            hairMaterial = null;

            portraitArea = area;
            portraitStage = stage;
            stageBase = rowsHeight;
            stageNeed = FeetY + CharacterPixels * unit + 20f;
            // Oklar karakterin gövdesi hizasında.
            var arrowY = FeetY + 22f * unit;
            rotateArrows = new[]
            {
                KitArrow(stage, "RotateLeft", "home_arrow_left", new Vector2(-RotateArrowX, arrowY), L.rotateArrowScale),
                KitArrow(stage, "RotateRight", "home_arrow_right", new Vector2(RotateArrowX, arrowY), L.rotateArrowScale),
            };
            FitStage();
        }

        /// <summary>
        /// Seçim kartı (alt kenarı below'da): ekranın ana parçası, neredeyse tam genişlik, boyu içeriğe göre. Üst kenarının
        /// yüksekliğini döner.
        /// </summary>
        private RectTransform BuildPortraitCard(RectTransform area, float below)
        {
            var art = Resources.Load<Sprite>(CampArt + "camp_card");
            var card = HudFactory.Rect(area, "Card", new Vector2(0.5f, 0f), new Vector2(0f, below), new Vector2(CardWidth, 100f));
            card.pivot = new Vector2(0.5f, 0f);
            if (art != null)
            {
                var tiled = Sprite.Create(art.texture, art.textureRect, new Vector2(0.5f, 0.5f), art.pixelsPerUnit, 0,
                    SpriteMeshType.FullRect, CardBorder);
                tiled.name = art.name + "_tiled";
                HudFactory.Sliced(card, "Face", tiled, true, CardScale);
            }

            // Seçimler kartın altında sabit boylu kapta; üstte kalan yer karakterin (sahne kartın içinde).
            var rows = HudFactory.Rect(card, "Rows", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(CardWidth, 100f));
            rows.pivot = new Vector2(0.5f, 0f);
            var divider = HudFactory.Rect(rows, "Divider", new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(CardWidth - 160f, 4f));
            HudFactory.Fill(divider, "Line", WithAlpha(RowLabel, 0.25f));
            var y = -64f;
            RowTitle(rows, "StyleLabel", "creation.hair", y);
            y -= 76f;
            styleName = HudFactory.Label(rows, "StyleName", font, L.styleNameSize, TextAnchor.MiddleCenter, CardText);
            styleName.horizontalOverflow = HorizontalWrapMode.Overflow;
            styleName.raycastTarget = false;
            Anchor(styleName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(420f, 64f));
            PixelTextEffect.Apply(styleName);
            styleArrows = new[]
            {
                KitArrow(rows, "StylePrev", "home_arrow_left", new Vector2(-L.styleArrowX, y), L.styleArrowScale, new Vector2(0.5f, 1f)),
                KitArrow(rows, "StyleNext", "home_arrow_right", new Vector2(L.styleArrowX, y), L.styleArrowScale, new Vector2(0.5f, 1f)),
            };

            y -= 110f;
            var hairRow = HudFactory.Rect(rows, "HairColorRow", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(hairRow);
            hairColorRow = hairRow.gameObject.AddComponent<CanvasGroup>();
            RowTitle(hairRow, "HairColorLabel", "creation.hair_color", y);
            hairSwatches = PortraitSwatches(hairRow, "Hair", AppearancePalette.HairColors, ref y);

            RowTitle(rows, "EyeColorLabel", "creation.eye_color", y);
            eyeSwatches = PortraitSwatches(rows, "Eye", AppearancePalette.EyeColors, ref y);

            RowTitle(rows, "SkinColorLabel", "creation.skin_color", y);
            skinSwatches = PortraitSwatches(rows, "Skin", AppearancePalette.SkinTones, ref y);

            rowsHeight = -y - RowAfterSwatch + CardBottomPad;
            rows.sizeDelta = new Vector2(CardWidth, rowsHeight);
            card.sizeDelta = new Vector2(CardWidth, rowsHeight + 400f);
            portraitCard = card;
            cardBottom = below;
            return card;
        }

        /// <summary>Başla (ortada) ve zar (solunda); Başla'nın üst kenarının yüksekliğini döner.</summary>
        private float BuildPortraitButtons(RectTransform area)
        {
            var bottom = BottomMargin + SafeBottom();
            var art = Resources.Load<Sprite>(CampArt + "camp_buy");
            var size = art != null ? art.rect.size * BuyScale : new Vector2(250f, 103f);
            var start = HudFactory.Rect(area, "Start", new Vector2(0.5f, 0f), new Vector2(0f, bottom + size.y * 0.5f), size);
            start.pivot = new Vector2(0.5f, 0.5f);
            var face = HudFactory.Icon(start, "Face", art, size);
            face.raycastTarget = true;
            startButton = start.gameObject.AddComponent<Button>();
            startButton.targetGraphic = face;
            var colors = startButton.colors;
            colors.pressedColor = new Color(0.78f, 0.72f, 0.9f, 1f);
            startButton.colors = colors;
            var label = HudFactory.Label(start, "Label", font, L.startTextSize, TextAnchor.MiddleCenter, Color.white);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            UiFactory.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(0f, 4f);
            PixelTextEffect.Apply(label).OutlineColor = new Color(0.08f, 0.03f, 0.14f, 1f);
            LocalizedText.Set(label, "creation.start");

            // Rastgele: yuvada zar (yazısız).
            var socketArt = Resources.Load<Sprite>(CampArt + "camp_socket");
            var socketSize = socketArt != null ? socketArt.rect.size * L.diceScale : new Vector2(75f, 81f);
            var dice = HudFactory.Rect(area, "Random", new Vector2(0.5f, 0f),
                new Vector2(-size.x * 0.5f - 80f, bottom + size.y * 0.5f), socketSize);
            dice.pivot = new Vector2(0.5f, 0.5f);
            var socket = HudFactory.Icon(dice, "Socket", socketArt, socketSize);
            socket.raycastTarget = true;
            var icon = HudFactory.Icon(dice, "Dice", DiceSprite, new Vector2(DicePattern[0].Length, DicePattern.Length) * 5f);
            icon.raycastTarget = false;
            icon.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            randomButton = dice.gameObject.AddComponent<Button>();
            randomButton.targetGraphic = socket;
            return bottom + size.y;
        }

        private void RowTitle(RectTransform parent, string name, string key, float y)
        {
            var text = HudFactory.Label(parent, name, font, L.labelSize, TextAnchor.MiddleCenter, RowLabel);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            Anchor(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(600f, 44f));
            PixelTextEffect.Apply(text);
            LocalizedText.Set(text, key);
        }

        /// <summary>Yuvarlak piksel renk taşları; seçilenin çevresinde altın halka ("Selected", MarkSwatches açar).</summary>
        /// <summary>
        /// Taşlar başlığın altında, satırda en çok SwatchesPerRow (fazlası eşit satırlara bölünür: 8 saç rengi 4 + 4).
        /// y: başlığın yüksekliği; dönüşte bir sonraki başlığın yüksekliği.
        /// </summary>
        private Button[] PortraitSwatches(RectTransform parent, string name, ColorOption[] options, ref float y)
        {
            var buttons = new Button[options.Length];
            var size = SwatchPixels * SwatchUnit;
            var step = size + SwatchGap;
            var rows = Mathf.CeilToInt(options.Length / (float)SwatchesPerRow);
            var perRow = Mathf.CeilToInt(options.Length / (float)rows);
            var top = y - LabelToSwatch;
            for (var i = 0; i < options.Length; i++)
            {
                var row = i / perRow;
                var inRow = Mathf.Min(perRow, options.Length - row * perRow);
                var column = i - row * perRow;
                var rect = HudFactory.Rect(parent, name + i, new Vector2(0.5f, 1f),
                    new Vector2((column - (inRow - 1) * 0.5f) * step, top - row * SwatchRowStep), Vector2.one * size);
                rect.pivot = new Vector2(0.5f, 0.5f);
                var ring = HudFactory.Icon(rect, "Selected", RingSprite, Vector2.one * (SwatchPixels + 4) * SwatchUnit);
                ring.raycastTarget = false;
                ring.gameObject.SetActive(false);
                var gem = HudFactory.Icon(rect, "Gem", GemSprite(options[i].Swatch), Vector2.one * size);
                gem.raycastTarget = true;
                // Parmak için iri dokunma alanı.
                var hit = HudFactory.Fill(rect, "Hit", Color.clear);
                hit.raycastTarget = true;
                UiFactory.Stretch(hit.rectTransform);
                hit.rectTransform.offsetMin = new Vector2(-SwatchGap * 0.5f, -10f);
                hit.rectTransform.offsetMax = new Vector2(SwatchGap * 0.5f, 10f);
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = gem;
                button.transition = Selectable.Transition.None;
                buttons[i] = button;
            }
            y = top - (rows - 1) * SwatchRowStep - RowAfterSwatch;
            return buttons;
        }

        private static Button KitArrow(RectTransform parent, string name, string sprite, Vector2 position, float scale,
            Vector2? anchor = null)
        {
            var art = Resources.Load<Sprite>(HomeArt + sprite);
            var size = art != null ? art.rect.size * scale : Vector2.one * 45f * scale;
            var rect = HudFactory.Rect(parent, name, anchor ?? new Vector2(0.5f, 0f), position, size);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var image = HudFactory.Icon(rect, "Face", art, size);
            image.raycastTarget = true;
            var hit = HudFactory.Fill(rect, "Hit", Color.clear);
            hit.raycastTarget = true;
            UiFactory.Stretch(hit.rectTransform);
            hit.rectTransform.offsetMin = new Vector2(-24f, -24f);
            hit.rectTransform.offsetMax = new Vector2(24f, 24f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.pressedColor = new Color(0.75f, 0.7f, 0.85f, 1f);
            button.colors = colors;
            return button;
        }

        /// <summary>Karakterin arkasındaki ışık yavaşça nefes alır.</summary>
        private void UpdatePortrait(float time)
        {
            if (Application.isPlaying && landscapePanel != null && builtVersion != CreationLayout.Version)
                RebuildPortrait();
            if (stageGlow == null)
                return;
            FitStage();
            var breath = 0.5f + 0.5f * Mathf.Sin(time * 1.2f);
            stageGlow.color = WithAlpha(StageGlow, 0.22f + 0.12f * breath);
            stageGlow.rectTransform.localScale = Vector3.one * (0.95f + 0.07f * breath);
        }

        /// <summary>Ayar asset'i değişti (Play modunda): telefon düzenini baştan kurar, seçimler korunur.</summary>
        private void RebuildPortrait()
        {
            var old = transform.Find("PortraitPanel");
            if (old != null)
            {
                old.name = "PortraitPanel (old)";
                Destroy(old.gameObject);
            }
            if (bodyMaterial != null)
                Destroy(bodyMaterial);
            if (hairMaterial != null)
                Destroy(hairMaterial);
            panel = landscapePanel;
            BuildPortrait();
            Wire();
            Refresh();
        }

        /// <summary>
        /// Kart başlığın altından düğmelere kadar uzanır; sahne (karakter, oklar) seçimlerin üstündeki yeri doldurur:
        /// sığmazsa küçülür, boşluk fazlaysa ortalanır. Ekran oranı her telefonda farklı (9:16 ... 9:21), her karede bakılır.
        /// </summary>
        private void FitStage()
        {
            if (portraitStage == null || portraitArea == null)
                return;
            // Kart başlığın altından düğmelere kadar ekranı doldurur; karakter seçimlerin üstündeki yerde.
            var cardHeight = Mathf.Max(rowsHeight + 100f, portraitArea.rect.height - TopReserve - SafeTop() - cardBottom);
            if (portraitCard != null && Mathf.Abs(portraitCard.sizeDelta.y - cardHeight) > 0.5f)
                portraitCard.sizeDelta = new Vector2(CardWidth, cardHeight);
            var free = cardHeight - stageBase - CardTopPad;
            if (free <= 1f)
                return;
            var scale = Mathf.Min(1f, free / stageNeed);
            portraitStage.localScale = Vector3.one * scale;
            // Oklar sahneyle küçülmez, ekran kenarında kalır.
            for (var i = 0; i < rotateArrows.Length; i++)
            {
                if (rotateArrows[i] == null)
                    continue;
                var arrow = (RectTransform)rotateArrows[i].transform;
                arrow.localScale = Vector3.one / scale;
                arrow.anchoredPosition = new Vector2((i == 0 ? -1f : 1f) * RotateArrowX / scale, arrow.anchoredPosition.y);
            }
            portraitStage.anchoredPosition = new Vector2(0f, stageBase + (free - stageNeed * scale) * 0.5f);
        }

        private float SafeTop() => SafeInset(Screen.height - Screen.safeArea.yMax);
        private float SafeBottom() => SafeInset(Screen.safeArea.yMin);

        /// <summary>Ekran pikselini 800 birimlik düzene çevirir (tuval ölçeği × kabın yarım ölçeği).</summary>
        private float SafeInset(float pixels)
        {
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            return pixels / scale * 2f;
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        // ---- Piksel çizimleri: renk taşı, seçim halkası, zar ----

        private static Sprite ringSprite;
        private static Sprite diceSprite;

        // O: kontur, W: fildişi yüz, S: gölgeli kenar, K: kırmızı nokta.
        private static readonly string[] DicePattern =
        {
            ".OOOOOOOOO.",
            "OWWWWWWWWSO",
            "OWKWWWWWWSO",
            "OWWWWWWWWSO",
            "OWWWWWWWWSO",
            "OWWWWKWWWSO",
            "OWWWWWWWWSO",
            "OWWWWWWWWSO",
            "OWWWWWWWKSO",
            "OSSSSSSSSSO",
            ".OOOOOOOOO.",
        };

        private static Sprite DiceSprite
        {
            get
            {
                if (diceSprite != null)
                    return diceSprite;
                var h = DicePattern.Length;
                var w = DicePattern[0].Length;
                var texture = NewTexture(w, h, "creation_dice");
                for (var row = 0; row < h; row++)
                {
                    for (var x = 0; x < w; x++)
                    {
                        var c = DicePattern[row][x];
                        var color = c == 'O' ? Outline : c == 'W' ? new Color(0.96f, 0.92f, 0.84f) :
                            c == 'S' ? new Color(0.7f, 0.63f, 0.58f) : c == 'K' ? new Color(0.62f, 0.1f, 0.14f) : Color.clear;
                        texture.SetPixel(x, h - 1 - row, color);
                    }
                }
                texture.Apply();
                return diceSprite = ToSprite(texture);
            }
        }

        /// <summary>Yuvarlak renk taşı: koyu kontur, sol üstte parlak, sağ altta gölgeli.</summary>
        private static Sprite GemSprite(Color color)
        {
            var texture = NewTexture(SwatchPixels, SwatchPixels, "creation_gem");
            var center = (SwatchPixels - 1) * 0.5f;
            var light = Color.Lerp(color, Color.white, 0.45f);
            var dark = Color.Lerp(color, Color.black, 0.35f);
            for (var y = 0; y < SwatchPixels; y++)
            {
                for (var x = 0; x < SwatchPixels; x++)
                {
                    var dx = x - center;
                    var dy = y - center;
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color pixel;
                    if (d > 5.5f)
                        pixel = Color.clear;
                    else if (d > 4.5f)
                        pixel = Outline;
                    else if (dx + -dy < -4f && d > 2f)
                        pixel = light;
                    else if (dx - dy > 4f)
                        pixel = dark;
                    else
                        pixel = color;
                    texture.SetPixel(x, y, pixel);
                }
            }
            // Parıltı: sol üstte tek beyaz piksel.
            texture.SetPixel(3, SwatchPixels - 4, Color.white);
            texture.Apply();
            return ToSprite(texture);
        }

        /// <summary>Seçim halkası: taşın çevresinde altın halka (iç kenarı koyu, üstü parlak).</summary>
        private static Sprite RingSprite
        {
            get
            {
                if (ringSprite != null)
                    return ringSprite;
                var size = SwatchPixels + 4;
                var texture = NewTexture(size, size, "creation_ring");
                var center = (size - 1) * 0.5f;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var dx = x - center;
                        var dy = y - center;
                        var d = Mathf.Sqrt(dx * dx + dy * dy);
                        var pixel = Color.clear;
                        if (d <= 7.5f && d > 6.5f)
                            pixel = Outline;
                        else if (d <= 6.5f && d > 5.3f)
                            pixel = dy > 0f ? new Color(1f, 0.92f, 0.6f) : new Color(0.95f, 0.68f, 0.22f);
                        texture.SetPixel(x, y, pixel);
                    }
                }
                texture.Apply();
                return ringSprite = ToSprite(texture);
            }
        }

        private static Texture2D NewTexture(int width, int height, string name) =>
            new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };

        private static Sprite ToSprite(Texture2D texture) =>
            Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 16f, 0,
                SpriteMeshType.FullRect);
    }
}
