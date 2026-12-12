using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ana menünün jeneriği: menü manzarası koyu bir perdenin ardında kalır, yazılar aşağıdan yukarı yavaşça akar ve
    /// ekranın üst/alt kenarında yumuşakça belirip kaybolur. En sonda "Oynadığın için teşekkürler" ortada durur.
    /// Basılı tutunca (fare, boşluk, kolun A'sı) hızlanır, fare tekerleği geri sarar; Esc / kolun B'si / Geri kapatır.
    /// Atıf zorunlu (CC-BY) eserler burada yazılı olmalı: Audio/Music/CREDITS.txt, Audio/Sfx/CREDITS.txt.
    /// Açılışta kodla kurulur, kapanınca yok edilir (sahneye kaydedilmez); başlıklar seçili dilde.
    /// </summary>
    public class CreditsRoll : MonoBehaviour
    {
        public const string Developer = "Burakhan Altay";
        /// <summary>Akış hızı (1280x720 tuvalde birim/sn) ve basılı tutunca çarpanı.</summary>
        public const float ScrollSpeed = 44f;
        public const float FastMultiplier = 6f;
        public const float WheelStep = 0.6f;
        /// <summary>Üst ve alt kenarda yazının belirip kaybolduğu bant.</summary>
        public const float EdgeFade = 160f;
        public const float FadeInSeconds = 0.5f;
        private const float ColumnWidth = 820f;
        // Gövde yazısı (Pixelify Sans) puntoları ve satır yükseklikleri: isim, ayrıntı (eser, lisans), ipucu.
        private const int NameSize = 16;
        private const float NameHeight = 30f;
        private const int DetailSize = 12;
        private const float DetailHeight = 22f;
        private const int HintSize = 12;
        private const float ViewportTopInset = 76f;
        private const float ViewportBottomInset = 40f;

        private static readonly Color Veil = new Color(0.02f, 0.01f, 0.05f, 0.95f);
        private static readonly Color Cream = new Color(0.95f, 0.9f, 0.8f);
        private static readonly Color Lavender = new Color(0.76f, 0.66f, 0.92f);
        private static readonly Color Muted = new Color(0.6f, 0.56f, 0.66f);
        private static readonly Color Violet = new Color(0.78f, 0.55f, 1f);
        private static readonly Color HeaderOutline = new Color(0.12f, 0.05f, 0.02f, 1f);

        private struct Line
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public float Center;
        }

        private readonly List<Line> lines = new List<Line>();
        private readonly List<Image> sparkles = new List<Image>();
        private readonly List<Image> glows = new List<Image>();
        private RectTransform viewport;
        private RectTransform content;
        private CanvasGroup group;
        private Font body;
        private Font title;
        private float cursor;
        private float scroll;
        private float endLine;
        private float openedAt;
        private Action close;

        /// <summary>Düğmelerin (Geri) konacağı, akmayan üst katman.</summary>
        public RectTransform Chrome { get; private set; }

        private float StopScroll => endLine + viewport.rect.height * 0.5f;

        public bool IsFinished => scroll >= StopScroll - 0.01f;

        /// <summary>Jeneriği parent'ın üstüne tam ekran kurar; onClose: Esc / Geri (kapatmayı çağıran yapar).</summary>
        public static CreditsRoll Open(RectTransform parent, Sprite emblem, Action onClose)
        {
            var root = HudFactory.Rect(parent, "CreditsRoll", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(root);
            var roll = root.gameObject.AddComponent<CreditsRoll>();
            roll.close = onClose;
            roll.Build(emblem);
            return roll;
        }

        private void Build(Sprite emblem)
        {
            body = UiFonts.Body;
            title = UiFonts.Title;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            openedAt = Time.unscaledTime;

            // Perde tıklamaları da tutar: arkadaki menü düğmelerine basılmaz.
            var veil = HudFactory.Fill(transform, "Veil", Veil);
            veil.raycastTarget = true;
            viewport = HudFactory.Rect(transform, "Viewport", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(viewport);
            // Akan yazı üstteki Geri düğmesinin ve alttaki ipucunun bandına girmez, onların üstüne binmez.
            viewport.offsetMin = new Vector2(0f, ViewportBottomInset);
            viewport.offsetMax = new Vector2(0f, -ViewportTopInset);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = HudFactory.Rect(viewport, "Content", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(ColumnWidth, 0f));

            Chrome = HudFactory.Rect(transform, "Chrome", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(Chrome);
            var hint = HudFactory.Label(Chrome, "Hint", body, HintSize, TextAnchor.LowerRight, Muted);
            hint.text = Loc.Get("credits.hint");
            Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, 10f), new Vector2(600f, 22f));

            Fill(emblem);
            content.sizeDelta = new Vector2(ColumnWidth, cursor);
            Advance(0f);
        }

        // ---- İçerik ----

        private void Fill(Sprite emblem)
        {
            Space(40f);
            Emblem(emblem, 128f);
            Space(8f);
            GoldTitle(Loc.Get("game.title_1"), 96, 92f);
            var subtitle = Text(Loc.Get("game.title_2"), title, 40, Color.white, 44f);
            PixelTextEffect.ApplyGradient(subtitle, new Color(0.97f, 0.93f, 1f), new Color(0.74f, 0.64f, 0.9f));

            Space(110f);
            Text(Loc.Get("credits.a_game_by"), body, DetailSize, Lavender, DetailHeight);
            Space(6f);
            var name = GoldTitle(Developer, 64, 64f);
            Sparkles(name.rectTransform, 220f, 30f);

            Header("credits.design");
            Name(Developer);

            Header("credits.music");
            Work("Matthew Pablo", "\"Soliloquy\"  -  CC-BY 3.0  -  matthewpablo.com");
            Work("Matthew Pablo", "\"Colossal Boss Battle Theme\"  -  CC-BY 3.0");
            Work("Emma_MA", "\"Determined Pursuit\"  -  CC0");
            Work("Juhani Junkala", "\"Epic Boss Battle\"  -  CC0");
            Work("Tsorthan Grove", "\"Tension\"  -  CC-BY 4.0");
            Work("Paul Wortmann", "\"Dark Cavern Ambient\"  -  CC0");
            Work("isaiah658", "\"Heavenly Loop\"  -  CC0");

            Header("credits.sfx");
            Work("Little Robot Sound Factory", "\"Fantasy Sound Effects Library\"  -  CC-BY 3.0");
            Work("spookymodem", "\"Goblin Death\"  -  CC-BY 3.0");
            Space(14f);
            Columns(new[]
            {
                "Kenney", "artisticdude", "rubberduck", "JaggedStone", "LEGIT Audio", "Ogrebane", "AntumDeluge",
                "faxcorp", "Darsycho", "congusbongus", "Zane Little Music", "StarNinjas", "Fupi", "HaelDB", "IgnasD",
            });
            Text(Loc.Get("credits.cc0_note"), body, DetailSize, Muted, DetailHeight);

            Header("credits.art");
            Name(Developer);
            Text(Loc.Get("credits.art_line"), body, DetailSize, Muted, DetailHeight);
            Space(12f);
            Work("Kenney", "\"Tiny Dungeon\"  -  CC0  -  kenney.nl");

            Header("credits.fonts");
            Work("Stefie Justprince", "\"Pixelify Sans\"  -  SIL Open Font License 1.1");
            Work("Sarah Cadigan-Fried", "\"Jacquard 12\"  -  SIL Open Font License 1.1");
            Work("CodeMan38", "\"Press Start 2P\"  -  SIL Open Font License 1.1");

            Header("credits.tools");
            Columns(new[] { "Unity", "PixelLab" });

            Header("credits.thanks");
            Text(Loc.Get("credits.thanks_line"), body, NameSize + 2, Cream, NameHeight + 4f);
            Space(6f);
            Text(Loc.Get("credits.thanks_line_2"), body, DetailSize, Muted, DetailHeight);

            Space(260f);
            Emblem(emblem, 96f);
            Space(10f);
            var end = GoldTitle(Loc.Get("credits.end"), 48, 52f);
            Sparkles(end.rectTransform, 300f, 26f);
            // Son satır ekranın ortasında durur.
            endLine = lines[lines.Count - 1].Center;
            Space(400f);
        }

        /// <summary>Bölüm başlığı: iki yanında ince altın çizgi ve ucunda baklava taşı olan gotik altın yazı.</summary>
        private void Header(string key)
        {
            Space(76f);
            var label = GoldTitle(Loc.Get(key), 32, 36f);
            var half = Mathf.Min(ColumnWidth * 0.5f - 20f, label.preferredWidth * 0.5f + 22f);
            for (var side = -1; side <= 1; side += 2)
            {
                var rule = HudFactory.Fill(label.rectTransform, side < 0 ? "RuleL" : "RuleR", PixelTextEffect.GoldBottom);
                Place(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(side * (half + 40f), -2f), new Vector2(64f, 2f));
                var gem = HudFactory.Fill(label.rectTransform, side < 0 ? "GemL" : "GemR", PixelTextEffect.GoldTop);
                Place(gem.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(side * (half + 76f), -2f), new Vector2(6f, 6f));
                gem.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            Space(14f);
        }

        private void Name(string text) => Text(text, body, NameSize, Cream, NameHeight);

        /// <summary>Sanatçı ve altında küçük, soluk yazıyla eseri ve lisansı.</summary>
        private void Work(string artist, string detail)
        {
            Name(artist);
            Text(detail, body, DetailSize, Muted, DetailHeight);
            Space(18f);
        }

        /// <summary>Kısa isimler iki sütunda (uzun listeler jeneriği boğmasın).</summary>
        private void Columns(string[] names)
        {
            for (var i = 0; i < names.Length; i += 2)
            {
                var row = Row(NameHeight);
                for (var c = 0; c < 2 && i + c < names.Length; c++)
                {
                    var single = i + 1 >= names.Length;
                    var label = HudFactory.Label(row, names[i + c], body, NameSize, TextAnchor.MiddleCenter, Cream);
                    label.text = names[i + c];
                    Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(single ? 0f : (c == 0 ? -170f : 170f), 0f),
                        new Vector2(320f, NameHeight));
                }
            }
            Space(6f);
        }

        private Text GoldTitle(string text, int size, float height)
        {
            var label = Text(text, title, size, Color.white, height);
            PixelTextEffect.ApplyGold(label).OutlineColor = HeaderOutline;
            return label;
        }

        private Text Text(string text, Font font, int size, Color color, float height)
        {
            var row = Row(height);
            var label = HudFactory.Label(row, "Text", font, size, TextAnchor.MiddleCenter, color);
            label.text = text;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.Stretch(label.rectTransform);
            return label;
        }

        private void Emblem(Sprite emblem, float size)
        {
            var row = Row(size);
            var glow = HudFactory.Icon(row, "Glow", PixelSprites.Glow, Vector2.one * size * 1.8f);
            glow.preserveAspect = false;
            glow.color = new Color(Violet.r, Violet.g, Violet.b, 0.35f);
            glows.Add(glow);
            if (emblem != null)
                HudFactory.Icon(row, "Emblem", emblem, Vector2.one * size);
        }

        /// <summary>Yazının çevresinde sırayla pırıldayan yıldızcıklar (ana menü logosundakiler gibi).</summary>
        private void Sparkles(RectTransform around, float width, float height)
        {
            var spots = new[]
            {
                new Vector2(-1f, 0.7f), new Vector2(0.92f, 0.9f), new Vector2(-0.8f, -0.9f), new Vector2(1.05f, -0.5f),
                new Vector2(0.15f, 1.2f),
            };
            for (var i = 0; i < spots.Length; i++)
            {
                var sparkle = HudFactory.Fill(around, "Sparkle" + i, Color.clear);
                Place(sparkle.rectTransform, new Vector2(0.5f, 0.5f),
                    new Vector2(spots[i].x * width * 0.5f, spots[i].y * height * 0.5f), Vector2.one * (i % 2 == 0 ? 8f : 6f));
                sparkle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                sparkle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                sparkles.Add(sparkle);
            }
        }

        private void Space(float height) => cursor += height;

        /// <summary>Akışa bir satır ekler: kendi saydamlığı var (kenarlarda belirip kaybolsun diye).</summary>
        private RectTransform Row(float height)
        {
            var row = HudFactory.Rect(content, "Line" + lines.Count, new Vector2(0.5f, 1f), new Vector2(0f, -cursor),
                new Vector2(ColumnWidth, height));
            var rowGroup = row.gameObject.AddComponent<CanvasGroup>();
            rowGroup.blocksRaycasts = false;
            rowGroup.interactable = false;
            lines.Add(new Line { Rect = row, Group = rowGroup, Center = cursor + height * 0.5f });
            cursor += height;
            return row;
        }

        // ---- Akış ----

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            var time = Time.unscaledTime;
            group.alpha = Mathf.Clamp01((time - openedAt) / FadeInSeconds);

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (pad != null && pad.buttonEast.wasPressedThisFrame) ||
                (mouse != null && mouse.rightButton.wasPressedThisFrame))
            {
                close?.Invoke();
                return;
            }

            // Telefonda (SHA-225): basılı tutmak hızlandırır, akış bitince dokunmak geri döner; Android geri tuşu Esc'tir.
            var touch = Touchscreen.current;
            var touching = touch != null && touch.primaryTouch.press.isPressed;
            if (touch != null && IsFinished && touch.primaryTouch.press.wasPressedThisFrame)
            {
                close?.Invoke();
                return;
            }
            var fast = (keyboard != null && (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed)) ||
                       (mouse != null && mouse.leftButton.isPressed) || (pad != null && pad.buttonSouth.isPressed) || touching;
            var speed = ScrollSpeed * (fast ? FastMultiplier : 1f);
            if (mouse != null)
                scroll -= mouse.scroll.ReadValue().y * WheelStep;
            Advance(speed * dt);
            Animate(time);
        }

        /// <summary>Akışı ilerletir (geri sarma için eksi); başta aşağıdan girer, sonda son satır ortada durur.</summary>
        public void Advance(float amount)
        {
            // scroll: içeriğin üst kenarının ekranın altından ne kadar yukarı çıktığı. Son satırın ortası
            // (endLine) ekranın ortasına geldiğinde durur.
            var height = viewport.rect.height;
            scroll = Mathf.Clamp(scroll + amount, 0f, StopScroll);
            content.anchoredPosition = new Vector2(0f, scroll - height);

            foreach (var line in lines)
            {
                var depth = height - scroll + line.Center; // satırın ortasının ekranın üstünden uzaklığı
                var alpha = Mathf.Clamp01(depth / EdgeFade) * Mathf.Clamp01((height - depth) / EdgeFade);
                line.Group.alpha = alpha;
                var visible = depth > -line.Rect.rect.height && depth < height + line.Rect.rect.height;
                if (line.Rect.gameObject.activeSelf != visible)
                    line.Rect.gameObject.SetActive(visible);
            }
        }

        private void Animate(float time)
        {
            for (var i = 0; i < sparkles.Count; i++)
            {
                var phase = Mathf.Sin(time * (1.3f + i * 0.17f) + i * 2.1f);
                var twinkle = Mathf.Pow(Mathf.Max(0f, phase), 6f);
                sparkles[i].color = new Color(1f, 0.95f, 0.8f, twinkle);
                sparkles[i].rectTransform.localScale = Vector3.one * (0.5f + twinkle);
            }
            foreach (var glow in glows)
            {
                glow.color = new Color(Violet.r, Violet.g, Violet.b, 0.3f + 0.12f * Mathf.Sin(time * 1.6f));
                glow.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(time * 1.6f));
            }
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
