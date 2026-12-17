using System.Collections;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kristal Parçası penceresi: parçası olan bir boss yenilince parça kalıcı kaydedilir (CrystalShards) ve kısa bir süre
    /// sonra oyun durur, ortada üçgen tablet açılır: yeni parça yukarıdan büyük ve saydam gelip yuvasına oturur (parlama,
    /// sarsıntı). Tablet tamamlanırsa ardından kristal parlar, arkasında ışık büyür ve açılan güç yazar. E / Boşluk / tık
    /// kapatır (animasyon sürerken basılırsa sona atlar). Dungeon ve Sandbox'ta HUD'la kurulur.
    /// </summary>
    public class ShardTabletScreen : MonoBehaviour
    {
        public const int SortingOrder = 96;
        /// <summary>Boss ölünce pencere açılmadan önceki bekleme (ölüm animasyonu görünsün).</summary>
        public const float OpenDelay = 1.6f;
        public const float AppearSeconds = 0.35f;
        public const float FlySeconds = 0.75f;
        public const float FlashSeconds = 0.45f;
        public const float CompleteSeconds = 1.4f;
        private const float TabletSize = 192f;
        private const float FlyHeight = 120f;
        private static readonly Color Veil = new Color(0.02f, 0.01f, 0.05f, 0.82f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
        private static readonly Color Body = new Color(0.9f, 0.86f, 0.8f);
        private static readonly Color Violet = new Color(0.78f, 0.55f, 1f);
        private static readonly Color Jade = new Color(0.5f, 1f, 0.7f);

        /// <summary>Bir tabletin çizimleri (oyuk, üç parça, tam hâl).</summary>
        [System.Serializable]
        public class TabletArt
        {
            public string id;
            public Sprite empty;
            public Sprite[] pieces = new Sprite[0];
            public Sprite full;
        }

        [SerializeField] private Font font;
        [SerializeField] private Sprite emptySprite;
        [SerializeField] private Sprite[] pieceSprites = new Sprite[0];
        [SerializeField] private Sprite fullSprite;
        [Tooltip("Zindan dışındaki tabletlerin çizimleri (CrystalShardsBuilder); zindanınki yukarıdaki alanlarda.")]
        [SerializeField] private TabletArt[] otherTablets = new TabletArt[0];

        private Image emptyImage;
        private string shownTablet = CrystalShards.DungeonTablet;
        /// <summary>Pencerede gösterilen tablet (testler).</summary>
        public string ShownTablet => shownTablet;

        private GameObject root;
        private CanvasGroup group;
        private RectTransform tablet;
        private Image[] pieces;
        private Image flash;
        private Image glow;
        private Image fullOverlay;
        private Text title;
        private Text subtitle;
        private Text body;
        private Text hint;
        private Coroutine playing;
        private bool skip;
        private bool finished;
        private float timeScaleBefore = 1f;
        private PlayerInputReader pausedInput;

        public bool IsShown => root != null && root.activeSelf;
        public string TitleText => title != null ? title.text : string.Empty;
        public string BodyText => body != null ? body.text : string.Empty;
        /// <summary>Tablette görünen parça sayısı (testler).</summary>
        public int ShownPieces
        {
            get
            {
                var count = 0;
                if (pieces != null)
                {
                    foreach (var piece in pieces)
                    {
                        if (piece != null && piece.enabled)
                            count++;
                    }
                }
                return count;
            }
        }

        public void Configure(Font labelFont, Sprite empty, Sprite[] pieceArt, Sprite full)
        {
            font = labelFont;
            emptySprite = empty;
            pieceSprites = pieceArt ?? new Sprite[0];
            fullSprite = full;
        }

        public void ConfigureOthers(TabletArt[] others) => otherTablets = others ?? new TabletArt[0];

        private (Sprite empty, Sprite[] pieces, Sprite full) ArtOf(string tablet)
        {
            foreach (var art in otherTablets)
            {
                if (art != null && art.id == tablet && art.empty != null)
                    return (art.empty, art.pieces, art.full);
            }
            return (emptySprite, pieceSprites, fullSprite);
        }

        private Color GlowColor => shownTablet == CrystalShards.TempleTablet ? Jade : Violet;

        private void OnEnable() => BossController.Defeated += OnBossDefeated;

        private void OnDisable()
        {
            BossController.Defeated -= OnBossDefeated;
            if (IsShown)
                Close();
        }

        private void OnBossDefeated(BossController boss)
        {
            var definition = boss != null ? boss.Definition : null;
            if (!CrystalShards.HasShard(definition))
                return;
            var result = CrystalShards.Collect(definition.shardTablet, definition.shardIndex);
            if (!result.IsNew)
                return;
            if (result.CompletedNow)
            {
                var run = FindFirstObjectByType<DungeonRun>();
                if (run != null)
                    run.RefreshUnlockedTablets();
            }
            if (isActiveAndEnabled)
                StartCoroutine(OpenLater(definition.shardTablet, definition.shardIndex, result.Count, result.CompletedNow));
        }

        /// <summary>
        /// Sandbox: sıradaki eksik parçayı verir (önce zindan, sonra tapınak tableti) ve pencereyi hemen açar; verilecek
        /// yoksa false.
        /// </summary>
        public bool GrantNext()
        {
            var data = ProgressStore.Load();
            foreach (var tablet in CrystalShards.Tablets)
            {
                for (var i = 0; i < CrystalShards.PiecesPerTablet; i++)
                {
                    if (data.HasShard(tablet, i))
                        continue;
                    var result = CrystalShards.Collect(tablet, i);
                    if (result.CompletedNow)
                        FindFirstObjectByType<DungeonRun>()?.RefreshUnlockedTablets();
                    Show(tablet, i, result.Count, result.CompletedNow);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Sandbox: toplanan bütün parçaları siler (kalıcı kayıttan).</summary>
        public static void ResetShards()
        {
            var data = ProgressStore.Load();
            data.shards?.Clear();
            ProgressStore.Save(data);
            FindFirstObjectByType<DungeonRun>()?.RefreshUnlockedTablets();
        }

        private IEnumerator OpenLater(string tablet, int index, int count, bool completed)
        {
            yield return new WaitForSecondsRealtime(OpenDelay);
            Show(tablet, index, count, completed);
        }

        /// <summary>Zindan tableti için (eski çağrılar).</summary>
        public void Show(int index, int count, bool completed) => Show(CrystalShards.DungeonTablet, index, count, completed);

        /// <summary>
        /// Pencereyi açar: tablet hangisi, index yeni parça, count tabletteki toplam (yeni dahil), completed tablet
        /// tamamlandı mı.
        /// </summary>
        public void Show(string tablet, int index, int count, bool completed)
        {
            shownTablet = string.IsNullOrEmpty(tablet) ? CrystalShards.DungeonTablet : tablet;
            EnsureBuilt();
            if (playing != null)
                StopCoroutine(playing);
            Pause();
            root.SetActive(true);
            transform.SetAsLastSibling();
            skip = false;
            finished = false;
            ApplyArt();
            var tabletName = Loc.Get(CrystalShards.NameKey(shownTablet));
            title.text = Loc.Get("shard.title");
            subtitle.text = Loc.Format("shard.progress", tabletName, count, CrystalShards.PiecesPerTablet);
            body.text = Loc.Get(CrystalShards.LoreKey(shownTablet));
            hint.text = Loc.Get("shard.continue");
            var data = ProgressStore.Load();
            for (var i = 0; i < pieces.Length; i++)
                pieces[i].enabled = i != index && data.HasShard(shownTablet, i);
            playing = StartCoroutine(Play(index, completed));
        }

        /// <summary>Gösterilen tabletin çizimlerini takar; alt yazı rengi tabletin kristal rengi.</summary>
        private void ApplyArt()
        {
            var (empty, art, full) = ArtOf(shownTablet);
            emptyImage.sprite = empty;
            for (var i = 0; i < pieces.Length; i++)
                pieces[i].sprite = art != null && i < art.Length ? art[i] : null;
            fullOverlay.sprite = full;
            subtitle.color = GlowColor;
        }

        private IEnumerator Play(int index, bool completed)
        {
            fullOverlay.enabled = false;
            glow.enabled = false;
            flash.enabled = false;
            var piece = index >= 0 && index < pieces.Length ? pieces[index] : null;

            // Pencere belirir, tablet hafifçe büyüyerek yerine oturur.
            for (var t = 0f; t < AppearSeconds && !skip; t += Time.unscaledDeltaTime)
            {
                var k = Ease(t / AppearSeconds);
                group.alpha = k;
                tablet.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k);
                yield return null;
            }
            group.alpha = 1f;
            tablet.localScale = Vector3.one;

            // Yeni parça yukarıdan, büyük ve saydam gelir; yuvasına oturur.
            if (piece != null)
            {
                piece.enabled = true;
                var rect = piece.rectTransform;
                for (var t = 0f; t < FlySeconds && !skip; t += Time.unscaledDeltaTime)
                {
                    var k = Ease(t / FlySeconds);
                    rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(FlyHeight, 0f, k));
                    rect.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, k);
                    rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-25f, 0f, k));
                    piece.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 1.6f));
                    yield return null;
                }
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
                piece.color = Color.white;
                SfxPlayer.Play(SfxId.AngelChime, Vector3.zero);

                // Oturma: parçanın üstünde beyaz parlama, tablet kısa sarsılır.
                flash.sprite = piece.sprite;
                flash.enabled = true;
                for (var t = 0f; t < FlashSeconds && !skip; t += Time.unscaledDeltaTime)
                {
                    var k = t / FlashSeconds;
                    flash.color = new Color(1f, 1f, 1f, (1f - k) * 0.9f);
                    tablet.anchoredPosition = TabletRest + Random.insideUnitCircle * (1f - k) * 4f;
                    yield return null;
                }
                flash.enabled = false;
                tablet.anchoredPosition = TabletRest;
            }

            if (completed)
            {
                SfxPlayer.Play(SfxId.Victory, Vector3.zero);
                title.text = Loc.Get("shard.complete");
                body.text = Loc.Format("shard.unlocked", Loc.Get(CrystalShards.RewardNameKey(shownTablet)));
                glow.enabled = true;
                fullOverlay.enabled = true;
                for (var t = 0f; t < CompleteSeconds && !skip; t += Time.unscaledDeltaTime)
                {
                    var k = t / CompleteSeconds;
                    glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.5f, Ease(k));
                    glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, Mathf.Sin(k * Mathf.PI) * 0.7f + 0.15f);
                    fullOverlay.color = new Color(1f, 1f, 1f, Mathf.Sin(k * Mathf.PI) * 0.6f);
                    yield return null;
                }
                glow.rectTransform.localScale = Vector3.one * 1.5f;
                glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, 0.15f);
                fullOverlay.enabled = false;
            }
            finished = true;
            playing = null;
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        private static readonly Vector2 TabletRest = new Vector2(0f, 30f);

        private void Update()
        {
            if (!IsShown)
                return;
            if (!DismissPressed())
                return;
            if (!finished)
                skip = true;
            else
                Close();
        }

        public void Close()
        {
            if (root != null)
                root.SetActive(false);
            Resume();
        }

        private void Pause()
        {
            if (pausedInput != null)
                return;
            timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            pausedInput = FindFirstObjectByType<PlayerInputReader>();
            if (pausedInput != null)
                pausedInput.enabled = false;
        }

        private void Resume()
        {
            if (pausedInput == null && Time.timeScale > 0f)
                return;
            Time.timeScale = timeScaleBefore;
            if (pausedInput != null)
                pausedInput.enabled = true;
            pausedInput = null;
        }

        private static bool DismissPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame ||
                                     Gameplay.Player.KeyBindings.WasPressed("interact") ||
                                     Gameplay.Player.KeyBindings.WasPressed("dodge") ||
                                     keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                return true;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                return true;
            var gamepad = Gamepad.current;
            return gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame);
        }

        // ---- Arayüz ----

        private void EnsureBuilt()
        {
            if (root != null)
                return;
            if (font == null)
                font = UiFactory.DefaultFont();
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                gameObject.AddComponent<GraphicRaycaster>();
            }
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;

            root = new GameObject("ShardTablet", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var rootRect = (RectTransform)root.transform;
            UiFactory.Stretch(rootRect);
            group = root.GetComponent<CanvasGroup>();
            var veil = HudFactory.Fill(rootRect, "Veil", Veil);
            veil.raycastTarget = true;

            title = Text(rootRect, "Title", 16, Gold, new Vector2(0f, 150f), new Vector2(400f, 22f));
            subtitle = Text(rootRect, "Subtitle", 8, Violet, new Vector2(0f, 130f), new Vector2(400f, 12f));

            tablet = HudFactory.Rect(rootRect, "Tablet", new Vector2(0.5f, 0.5f), TabletRest, Vector2.one * TabletSize);
            glow = HudFactory.Icon(tablet, "Glow", GlowSprite(), Vector2.one * TabletSize * 1.4f);
            glow.enabled = false;
            emptyImage = HudFactory.Icon(tablet, "Empty", emptySprite, Vector2.one * TabletSize);
            pieces = new Image[pieceSprites.Length];
            for (var i = 0; i < pieces.Length; i++)
            {
                pieces[i] = HudFactory.Icon(tablet, "Piece" + i, pieceSprites[i], Vector2.one * TabletSize);
                pieces[i].enabled = false;
            }
            flash = HudFactory.Icon(tablet, "Flash", null, Vector2.one * TabletSize);
            flash.material = WhiteFlashMaterial();
            flash.enabled = false;
            fullOverlay = HudFactory.Icon(tablet, "Shine", fullSprite, Vector2.one * TabletSize);
            fullOverlay.material = WhiteFlashMaterial();
            fullOverlay.enabled = false;

            body = Text(rootRect, "Body", 8, Body, new Vector2(0f, -100f), new Vector2(460f, 40f));
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.3f;
            hint = Text(rootRect, "Hint", 8, new Color(Body.r, Body.g, Body.b, 0.55f), new Vector2(0f, -150f),
                new Vector2(400f, 12f));
            root.SetActive(false);
        }

        private Text Text(RectTransform parent, string name, int size, Color color, Vector2 position, Vector2 dimensions)
        {
            var label = HudFactory.Label(parent, name, font, size, TextAnchor.MiddleCenter, color);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.supportRichText = true;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            PixelTextEffect.Apply(label).OutlineColor = new Color(0.05f, 0.02f, 0.08f, 1f);
            return label;
        }

        private static Material whiteFlash;

        /// <summary>Parlama malzemesi: görseli altındakinin üstüne eklenerek (Additive) çizer, o bölge parlar.</summary>
        private static Material WhiteFlashMaterial()
        {
            if (whiteFlash != null)
                return whiteFlash;
            var shader = Shader.Find("UI/Default");
            whiteFlash = new Material(shader) { name = "ShardFlash" };
            whiteFlash.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            whiteFlash.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            return whiteFlash;
        }

        private static Sprite glowSprite;

        /// <summary>Yumuşak yuvarlak ışık (ortası dolu, kenarı saydam).</summary>
        private static Sprite GlowSprite()
        {
            if (glowSprite != null)
                return glowSprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size / 2f) / (size / 2f);
                    var a = Mathf.Clamp01(1f - d);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            texture.Apply();
            glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f);
            return glowSprite;
        }
    }
}
