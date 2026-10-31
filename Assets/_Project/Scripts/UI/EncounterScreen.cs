using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Düşman tanıtımı: bir düşman türü (ya da boss, ya da bir elementin ilk eliti) ilk kez ekrana girince oyun durur ve canavar
    /// ansiklopedisi sayfası açılır (PixelLab çizimi): kurdelede adı, solda portresi, sağda ne yaptığı ve nasıl yenildiği.
    /// "Devam" (ya da E, Boşluk, Enter, Esc, gamepad A/B) kapatır. Her tanıtım bir kez çıkar; görülenler kalıcı kayıtta
    /// (ProgressData.seenEncounters). Aynı anda birkaç yeni düşman görünürse sırayla açılır. Başka bir ekran oyunu
    /// durdurmuşken (sandık seçimi, duraklatma) beklenir. Tanıtım metni boş olan tür (ör. küçük balçık) atlanır.
    /// Arayüzünü kendisi kurar.
    /// </summary>
    public class EncounterScreen : MonoBehaviour
    {
        /// <summary>Elit sayfalarının kimliği: "elite:" + element (Fire, Water, Air, Earth).</summary>
        public const string ElitePrefix = "elite:";
        public const string BossPrefix = "boss:";
        public const int SortingOrder = 95;
        public const float ScanSeconds = 0.2f;
        public const string ContinueLabel = "Devam";
        public const string KeyHint = "E / Boşluk";
        /// <summary>Ekran kenarına bu kadar (görüntü oranı) yakın düşman henüz "görülmüş" sayılmaz.</summary>
        public const float ViewportMargin = 0.06f;

        public static readonly Vector2 WindowSize = new Vector2(336f, 192f);
        // Çizimdeki bölgeler (sol üstten piksel; pencere tuvalde 1:1).
        private static readonly Rect TitleArea = new Rect(100f, 8f, 136f, 18f);
        private static readonly Rect PortraitArea = new Rect(47f, 43f, 70f, 120f);
        private static readonly Rect KindArea = new Rect(130f, 34f, 168f, 12f);
        private static readonly Rect BodyArea = new Rect(130f, 48f, 168f, 104f);
        private static readonly Rect ButtonArea = new Rect(242f, 155f, 53f, 22f);
        private static readonly Rect HintArea = new Rect(130f, 160f, 100f, 12f);
        /// <summary>Bundan uzun portre (boss kareleri) yarı boyda çizilir.</summary>
        private const float TallPortrait = 140f;

        private static readonly Color Ink = new Color(0.23f, 0.13f, 0.08f, 1f);
        private static readonly Color Heading = new Color(0.5f, 0.12f, 0.08f, 1f);
        private static readonly Color RibbonText = new Color(1f, 0.93f, 0.78f, 1f);
        private static readonly Color ButtonText = new Color(1f, 0.9f, 0.68f, 1f);
        private static readonly Color ButtonHover = new Color(1f, 0.84f, 0.45f, 1f);
        private static readonly Color Veil = new Color(0f, 0f, 0f, 0.6f);
        public const string TipColor = "#2f5a1e";
        /// <summary>Gövde, tür satırı ve tuş ipucu bu boyda (piksel yazı 8'in 2/3'ü); başlık ve Devam tam boy.</summary>
        public const float SmallTextScale = 2f / 3f;

        /// <summary>Bir tanıtım sayfası: kimliği, başlığı, türü (Yeni düşman / Boss / Elit), metni, ipucu, portresi.</summary>
        public readonly struct Encounter
        {
            public readonly string Id;
            public readonly string Title;
            public readonly string Kind;
            public readonly string Text;
            public readonly string Tip;
            public readonly Sprite Portrait;
            public readonly Color Tint;

            public Encounter(string id, string title, string kind, string text, string tip, Sprite portrait, Color tint)
            {
                Id = id;
                Title = title;
                Kind = kind;
                Text = text;
                Tip = tip;
                Portrait = portrait;
                Tint = tint;
            }
        }

        [SerializeField] private Font font;
        [SerializeField] private Sprite windowSprite;

        private GameObject root;
        private Text titleText;
        private Text kindText;
        private Text bodyText;
        private Text hintText;
        private Text buttonLabel;
        private Image portrait;
        private Button button;

        private readonly Queue<Encounter> queue = new Queue<Encounter>();
        private readonly HashSet<string> queued = new HashSet<string>();
        private HashSet<string> seen;
        private float nextScan;
        private float timeScaleBefore = 1f;
        private PlayerInputReader pausedInput;
        private bool resumeNextFrame;
        private Health player;

        public bool IsShown => root != null && root.activeSelf;
        public Encounter Current { get; private set; }
        public int QueuedCount => queue.Count;
        public string ShownTitle => titleText != null ? titleText.text : string.Empty;
        public string ShownBody => bodyText != null ? bodyText.text : string.Empty;
        public Sprite ShownPortrait => portrait != null ? portrait.sprite : null;

        public void Configure(Font labelFont, Sprite window)
        {
            font = labelFont;
            windowSprite = window;
        }

        private void Awake()
        {
            EnsureBuilt();
            root.SetActive(false);
        }

        // ---- Sayfa içerikleri ----

        /// <summary>Düşman türünün sayfası; tanıtım metni boşsa yok.</summary>
        public static bool TryCreate(EnemyDefinition definition, out Encounter encounter)
        {
            encounter = default;
            if (definition == null || string.IsNullOrWhiteSpace(definition.encounterText))
                return false;
            encounter = new Encounter(definition.id, definition.displayName, "Yeni düşman", definition.encounterText,
                definition.encounterTip, definition.sprite, definition.tint);
            return true;
        }

        /// <summary>Boss'un sayfası (kimliği "boss:" + tanım adı); portre boss'un o anki çizimi.</summary>
        public static bool TryCreate(BossDefinition definition, Sprite bossSprite, out Encounter encounter)
        {
            encounter = default;
            if (definition == null || string.IsNullOrWhiteSpace(definition.encounterText))
                return false;
            encounter = new Encounter(BossPrefix + definition.name, definition.displayName, "Boss", definition.encounterText,
                definition.encounterTip, bossSprite, Color.white);
            return true;
        }

        public static string EliteId(EliteElement element) => ElitePrefix + element;

        /// <summary>
        /// Bir elementin ilk elitinin sayfası: o elitin çizimi elementinin renginde; metindeki sayılar dengeden (EnemyBalance)
        /// okunur, değerler değişince sayfa da değişir.
        /// </summary>
        public static bool TryCreateElite(EliteElement element, Sprite eliteSprite, out Encounter encounter)
        {
            encounter = default;
            var text = EliteText(element, EnemyBalance.Current);
            if (text == null)
                return false;
            encounter = new Encounter(EliteId(element), EliteTitle(element), "Elit düşman", text, EliteTip(element),
                eliteSprite, EnemyElite.ColorOf(element));
            return true;
        }

        public static string EliteTitle(EliteElement element)
        {
            switch (element)
            {
                case EliteElement.Fire: return "Ateş Eliti";
                case EliteElement.Water: return "Su Eliti";
                case EliteElement.Air: return "Hava Eliti";
                case EliteElement.Earth: return "Toprak Eliti";
                default: return "Elit";
            }
        }

        private static string Number(float value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        private static string Percent(float fraction) => "%" + Number(Mathf.Round(fraction * 1000f) / 10f);

        private static readonly string[] DigitSuffixes = { "", "'ini", "'sini", "'ünü", "'ünü", "'ini", "'sını", "'sini", "'ini", "'unu" };
        private static readonly string[] TensSuffixes = { "'ünü", "'unu", "'sini", "'unu", "'ını", "'sini", "'ını", "'ini", "'ini", "'ını" };

        /// <summary>
        /// Sayının okunuşuna göre "-(s)ını" eki: %5'ini, %6'sını, %10'unu, %100'ünü (ondalıkta son basamak: %2.5'ini).
        /// </summary>
        public static string AccusativeSuffix(float value)
        {
            var text = Number(Mathf.Round(value * 10f) / 10f);
            var last = text[text.Length - 1] - '0';
            if (text.Contains(".") || last != 0)
                return DigitSuffixes[last];
            var whole = Mathf.RoundToInt(value);
            return whole % 100 == 0 ? TensSuffixes[0] : TensSuffixes[whole % 100 / 10];
        }

        /// <summary>Elementin ne yaptığı, dengedeki sayılarla (yoksa null).</summary>
        public static string EliteText(EliteElement element, EnemyBalance balance)
        {
            if (balance == null)
                return null;
            var common = $"Elitler daha iri ve {Number(balance.eliteHealthMultiplier)} kat canlıdır. ";
            switch (element)
            {
                case EliteElement.Fire:
                    return common + $"Ateş eliti: bloklanmayan her vuruşu (okları dahil) seni {Number(balance.burnSeconds)} sn " +
                           $"yakar; {Number(balance.burnTickSeconds)} sn'de bir {balance.burnDamage} hasar.";
                case EliteElement.Water:
                    return common + $"Su eliti: {Number(balance.regenTickSeconds)} sn'de bir azami canının " +
                           $"{Percent(balance.regenFraction)}{AccusativeSuffix(balance.regenFraction * 100f)} yeniler; vurulsa da durmaz.";
                case EliteElement.Air:
                    return common + $"Hava eliti: {Percent(balance.airSpeedMultiplier - 1f)} hızlı yürür, saldırıları " +
                           $"arasında {Percent(1f - balance.airAttackTimeMultiplier)} daha az bekler.";
                case EliteElement.Earth:
                    return $"Toprak eliti öteki elitlerden de iri ve {Number(balance.earthHealthMultiplier)} kat canlıdır; " +
                           $"vuruşlardan {Percent(1f - balance.earthDamageTaken)} az hasar alır.";
                default:
                    return null;
            }
        }

        public static string EliteTip(EliteElement element)
        {
            switch (element)
            {
                case EliteElement.Fire: return "Kalkanını kaldır: bloklanan vuruş yakmaz.";
                case EliteElement.Water: return "Yüklen ve hızlı bitir; ara verirsen canı dolar.";
                case EliteElement.Air: return "Ondan kaçamazsın; blokla ve karşılık ver.";
                case EliteElement.Earth: return "Zehir ve yanma azalmadan işler; süreli hasarla erit.";
                default: return null;
            }
        }

        /// <summary>Sayfanın gövdesi: metin, varsa altında yeşil "İpucu:" satırı.</summary>
        public static string BodyText(Encounter encounter) =>
            string.IsNullOrWhiteSpace(encounter.Tip)
                ? encounter.Text
                : $"{encounter.Text}\n\n<color={TipColor}>İpucu: {encounter.Tip}</color>";

        // ---- Görülenler ----

        private HashSet<string> Seen => seen ??= new HashSet<string>(ProgressStore.Load().seenEncounters ?? new List<string>());

        public bool HasSeen(string id) => Seen.Contains(id);

        /// <summary>Kalıcı kayda yazar (oyun kapansa da bir daha çıkmaz).</summary>
        private void MarkSeen(string id)
        {
            if (!Seen.Add(id))
                return;
            var data = ProgressStore.Load();
            if (data.MarkSeen(id))
                ProgressStore.Save(data);
        }

        /// <summary>Bütün tanıtımları yeniden açar (Sandbox hile paneli).</summary>
        public void ResetSeen()
        {
            var data = ProgressStore.Load();
            data.seenEncounters.Clear();
            ProgressStore.Save(data);
            seen = new HashSet<string>();
            queued.Clear();
        }

        /// <summary>Sayfayı sıraya koyar (görülmüşse ya da zaten sıradaysa koymaz).</summary>
        public bool Offer(Encounter encounter)
        {
            if (string.IsNullOrEmpty(encounter.Id) || HasSeen(encounter.Id) || !queued.Add(encounter.Id))
                return false;
            queue.Enqueue(encounter);
            return true;
        }

        // ---- Akış ----

        private void Update()
        {
            if (resumeNextFrame)
            {
                // Kapatan tuş (Boşluk, Esc) aynı karede takla atmasın, duraklatma menüsünü açmasın: oyun bir kare sonra sürer.
                resumeNextFrame = false;
                if (queue.Count == 0)
                    Resume();
                return;
            }
            if (IsShown)
            {
                if (DismissPressed())
                    Close();
                return;
            }
            if (Time.timeScale <= 0f || PlayerDead())
                return;
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + ScanSeconds;
                Scan(Camera.main);
            }
            if (queue.Count > 0)
                ShowNext();
        }

        private bool PlayerDead()
        {
            if (player == null)
            {
                var found = GameObject.FindWithTag("Player");
                player = found != null ? found.GetComponent<Health>() : null;
            }
            return player != null && player.IsDead;
        }

        /// <summary>Ekrandaki düşmanlara ve bosslara bakar; yeni olanları sıraya koyar.</summary>
        public void Scan(Camera view)
        {
            if (view == null)
                return;
            foreach (var enemy in FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude))
            {
                if (EnemyController.Allies.Contains(enemy) || !OnScreen(view, enemy.transform.position))
                    continue;
                if (enemy.TryGetComponent(out Health health) && health.IsDead)
                    continue;
                if (TryCreate(enemy.Definition, out var encounter))
                    Offer(encounter);
                if (enemy.TryGetComponent(out EnemyElite elite) && !HasSeen(EliteId(elite.Element)) &&
                    TryCreateElite(elite.Element, enemy.Definition != null ? enemy.Definition.sprite : null,
                        out var eliteEncounter))
                    Offer(eliteEncounter);
            }
            foreach (var boss in FindObjectsByType<BossController>(FindObjectsInactive.Exclude))
            {
                if (!OnScreen(view, boss.transform.position))
                    continue;
                var body = boss.GetComponentInChildren<SpriteRenderer>();
                if (TryCreate(boss.Definition, body != null ? body.sprite : null, out var encounter))
                    Offer(encounter);
            }
        }

        public static bool OnScreen(Camera view, Vector3 position)
        {
            var point = view.WorldToViewportPoint(position);
            return point.z > 0f && point.x >= ViewportMargin && point.x <= 1f - ViewportMargin &&
                   point.y >= ViewportMargin && point.y <= 1f - ViewportMargin;
        }

        /// <summary>Sıradaki sayfayı açar ve oyunu durdurur.</summary>
        public void ShowNext()
        {
            if (queue.Count == 0)
                return;
            EnsureBuilt();
            var encounter = queue.Dequeue();
            queued.Remove(encounter.Id);
            MarkSeen(encounter.Id);
            Current = encounter;
            Fill(encounter);

            if (!IsPausedByUs)
            {
                timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                pausedInput = FindFirstObjectByType<PlayerInputReader>();
                if (pausedInput != null)
                    pausedInput.enabled = false;
                IsPausedByUs = true;
            }
            resumeNextFrame = false;
            root.SetActive(true);
            transform.SetAsLastSibling();
        }

        private bool IsPausedByUs { get; set; }

        /// <summary>Sayfayı kapatır; sırada başka varsa o açılır, yoksa oyun bir kare sonra sürer.</summary>
        public void Close()
        {
            if (!IsShown)
                return;
            root.SetActive(false);
            if (queue.Count > 0)
                ShowNext();
            else
                resumeNextFrame = true;
        }

        private void Resume()
        {
            if (!IsPausedByUs)
                return;
            IsPausedByUs = false;
            Time.timeScale = timeScaleBefore;
            if (pausedInput != null)
                pausedInput.enabled = true;
            pausedInput = null;
        }

        private void OnDisable()
        {
            if (IsPausedByUs)
            {
                if (root != null)
                    root.SetActive(false);
                Resume();
            }
        }

        private static bool DismissPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame ||
                                     keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                                     keyboard.escapeKey.wasPressedThisFrame))
                return true;
            var gamepad = Gamepad.current;
            return gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame ||
                                       gamepad.startButton.wasPressedThisFrame);
        }

        // ---- Arayüz ----

        private void Fill(Encounter encounter)
        {
            titleText.text = encounter.Title;
            kindText.text = encounter.Kind;
            bodyText.text = BodyText(encounter);
            FitBody();
            portrait.sprite = encounter.Portrait;
            portrait.enabled = encounter.Portrait != null;
            portrait.color = encounter.Tint;
            if (encounter.Portrait != null)
            {
                var size = encounter.Portrait.rect.size;
                portrait.rectTransform.sizeDelta = size * (size.y > TallPortrait ? 0.5f : 1f);
            }
            hintText.enabled = !PlatformInfo.IsMobile;
        }

        /// <summary>Uzun metin alana sığsın diye satır aralığı daralır (en sığışığında da taşarsa öyle kalır).</summary>
        private void FitBody()
        {
            foreach (var spacing in LineSpacings)
            {
                bodyText.lineSpacing = spacing;
                if (bodyText.preferredHeight * SmallTextScale <= BodyArea.height)
                    return;
            }
        }

        private static readonly float[] LineSpacings = { 1.25f, 1.1f, 1f };

        /// <summary>Gövde yazısı alana sığıyor mu (testler).</summary>
        public bool BodyFits => bodyText != null && bodyText.preferredHeight * SmallTextScale <= BodyArea.height;

        private void EnsureBuilt()
        {
            if (root != null)
                return;
            var canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                gameObject.AddComponent<GraphicRaycaster>();
            }
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;

            root = new GameObject("Encounter", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var rootRect = (RectTransform)root.transform;
            UiFactory.Stretch(rootRect);
            var veil = root.AddComponent<Image>();
            veil.color = Veil;

            var window = HudFactory.Icon(rootRect, "Window", windowSprite, WindowSize);
            window.raycastTarget = true;
            var windowRect = window.rectTransform;
            windowRect.anchorMin = windowRect.anchorMax = windowRect.pivot = new Vector2(0.5f, 0.5f);
            windowRect.anchoredPosition = Vector2.zero;

            titleText = Label(windowRect, "Title", TitleArea, TextAnchor.MiddleCenter, RibbonText);

            // Portre penceresi: taşan kenarlar kırpılır, çizim ortada.
            var frame = Area(windowRect, "Portrait", PortraitArea);
            frame.gameObject.AddComponent<RectMask2D>();
            portrait = HudFactory.Icon(frame, "Sprite", null, Vector2.one * 64f);
            portrait.raycastTarget = false;
            var portraitRect = portrait.rectTransform;
            portraitRect.anchorMin = portraitRect.anchorMax = portraitRect.pivot = new Vector2(0.5f, 0.5f);
            portraitRect.anchoredPosition = Vector2.zero;

            kindText = Label(windowRect, "Kind", KindArea, TextAnchor.MiddleLeft, Heading, SmallTextScale);
            bodyText = Label(windowRect, "Body", BodyArea, TextAnchor.UpperLeft, Ink, SmallTextScale);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.lineSpacing = 1.25f;
            bodyText.supportRichText = true;
            hintText = Label(windowRect, "Hint", HintArea, TextAnchor.MiddleLeft, new Color(Ink.r, Ink.g, Ink.b, 0.55f),
                SmallTextScale);
            hintText.text = KeyHint;

            // Tuş çizimde var; üstüne görünmez bir düğme ve yazı.
            var buttonRect = Area(windowRect, "Continue", ButtonArea);
            var hit = buttonRect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(Close);
            buttonLabel = Label(buttonRect, "Label", new Rect(0f, 0f, ButtonArea.width, ButtonArea.height),
                TextAnchor.MiddleCenter, ButtonText);
            var hover = buttonRect.gameObject.AddComponent<HoverRelay>();
            hover.Entered = () => buttonLabel.color = ButtonHover;
            hover.Exited = () => buttonLabel.color = ButtonText;
            buttonLabel.text = ContinueLabel;
        }

        private static RectTransform Area(RectTransform parent, string name, Rect area)
        {
            var rect = HudFactory.Rect(parent, name, new Vector2(0f, 1f), new Vector2(area.x, -area.y), area.size);
            return rect;
        }

        /// <summary>Alanı dolduran gölgesiz yazı; scale &lt; 1 ise yazı o boyda çizilir (alan aynı kalır, satır daha çok sığar).</summary>
        private Text Label(RectTransform parent, string name, Rect area, TextAnchor alignment, Color color, float scale = 1f)
        {
            var rect = Area(parent, name, area);
            var label = HudFactory.Label(rect, "Text", font, 8, alignment, color);
            label.raycastTarget = false;
            // Parşömende yazı düz mürekkep: HUD yazılarının koyu gölgesi yok.
            foreach (var shadow in label.GetComponents<Shadow>())
                DestroyImmediate(shadow);
            var textRect = label.rectTransform;
            textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0f, 1f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = area.size / scale;
            textRect.localScale = Vector3.one * scale;
            return label;
        }
    }
}
