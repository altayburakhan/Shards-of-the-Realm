using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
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
        public static string ContinueLabel => Loc.Get("encounter.continue");
        public static string KeyHint => Loc.Get("encounter.key_hint");
        /// <summary>Ekran kenarına bu kadar (görüntü oranı) yakın düşman henüz "görülmüş" sayılmaz.</summary>
        public const float ViewportMargin = 0.06f;

        public static readonly Vector2 WindowSize = new Vector2(336f, 192f);
        // Çizimdeki bölgeler (sol üstten piksel; pencere tuvalde 1:1).
        internal static readonly Rect TitleArea = new Rect(100f, 8f, 136f, 18f);
        internal static readonly Rect PortraitArea = new Rect(47f, 43f, 70f, 120f);
        internal static readonly Rect KindArea = new Rect(130f, 34f, 168f, 12f);
        internal static readonly Rect BodyArea = new Rect(130f, 48f, 168f, 104f);
        internal static readonly Rect ButtonArea = new Rect(242f, 155f, 53f, 22f);
        internal static readonly Rect HintArea = new Rect(130f, 160f, 100f, 12f);
        /// <summary>Bundan uzun portre (boss kareleri) yarı boyda çizilir.</summary>
        internal const float TallPortrait = 140f;

        internal static readonly Color Ink = new Color(0.23f, 0.13f, 0.08f, 1f);
        internal static readonly Color Heading = new Color(0.5f, 0.12f, 0.08f, 1f);
        internal static readonly Color RibbonText = new Color(1f, 0.93f, 0.78f, 1f);
        internal static readonly Color ButtonText = new Color(1f, 0.9f, 0.68f, 1f);
        internal static readonly Color ButtonHover = new Color(1f, 0.84f, 0.45f, 1f);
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
            /// <summary>Portre bu tam katla büyür (küçük simgeler için; 0 ya da 1: olduğu gibi).</summary>
            public readonly int PortraitScale;

            public Encounter(string id, string title, string kind, string text, string tip, Sprite portrait, Color tint,
                int portraitScale = 1)
            {
                PortraitScale = portraitScale;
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
            if (definition == null || string.IsNullOrWhiteSpace(definition.EncounterText))
                return false;
            encounter = new Encounter(definition.id, definition.Name, Loc.Get("encounter.kind.new_enemy"),
                definition.EncounterText, definition.EncounterTip, definition.sprite, definition.tint);
            return true;
        }

        /// <summary>Boss'un sayfası (kimliği "boss:" + tanım adı); portre boss'un o anki çizimi.</summary>
        public static bool TryCreate(BossDefinition definition, Sprite bossSprite, out Encounter encounter)
        {
            encounter = default;
            if (definition == null || string.IsNullOrWhiteSpace(definition.EncounterText))
                return false;
            encounter = new Encounter(BossPrefix + definition.name, definition.Name, Loc.Get("encounter.kind.boss"),
                definition.EncounterText, definition.EncounterTip, bossSprite, Color.white);
            return true;
        }

        /// <summary>Sayfanın hasar tablosundaki adı: boss'ta "boss:" öneki atılır (elitlerin girdisi yok).</summary>
        public static string TableId(string pageId) =>
            pageId != null && pageId.StartsWith(BossPrefix) ? pageId.Substring(BossPrefix.Length) : pageId;

        // ---- Hasar tipi simgeleri (SHA-232) ----

        internal const float TypeIconSize = 16f;
        private const float TypeIconGap = 1f;
        private const float TypeLabelGap = 2f;
        private const float TypeGroupGap = 8f;
        private const float TypeRowGap = 3f;

        /// <summary>
        /// Gövdenin altına simge satırı: "Saldırısı: [simge]  Zayıf: [simgeler]  Dirençli: [simgeler]"; sığmayan grup alt
        /// satıra iner. Satırı kurar (ilk seferde), yerleştirir ve gövde yazısına kalan yüksekliği döner. Tabloda olmayan
        /// sayfada (elit) ya da show false ise satır gizlenir, gövde tam boy.
        /// </summary>
        internal static float PlaceTypeIcons(RectTransform window, ref RectTransform row, Font font, string tableId, bool show)
        {
            if (row == null)
            {
                row = HudFactory.Rect(window, "DamageTypes", new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
                row.pivot = new Vector2(0f, 1f);
            }
            for (var i = row.childCount - 1; i >= 0; i--)
            {
                var child = row.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
            var entry = show ? EnemyDamageTable.Current?.Find(tableId) : null;
            row.gameObject.SetActive(entry != null);
            if (entry == null)
                return BodyArea.height;

            var weak = new List<DamageType>();
            var strong = new List<DamageType>();
            for (var i = 0; i < DamageTypes.Count; i++)
            {
                var type = (DamageType)i;
                var value = entry.Resistance(type);
                if (value < 0f)
                    weak.Add(type);
                else if (value > 0f)
                    strong.Add(type);
            }
            var groups = new List<(string label, List<DamageType> types)>
            {
                (Loc.Format("encounter.attack_type", string.Empty).Trim(), new List<DamageType> { entry.attackType }),
            };
            if (weak.Count > 0)
                groups.Add((Loc.Format("encounter.weak_to", string.Empty).Trim(), weak));
            if (strong.Count > 0)
                groups.Add((Loc.Format("encounter.resists", string.Empty).Trim(), strong));

            var width = BodyArea.width;
            var x = 0f;
            var y = 0f;
            foreach (var (label, types) in groups)
            {
                var text = HudFactory.Label(row, "Label", font, 8, TextAnchor.MiddleLeft, Heading);
                text.raycastTarget = false;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                foreach (var shadow in text.GetComponents<Shadow>())
                    DestroyImmediate(shadow);
                var effect = text.GetComponent<PixelTextEffect>();
                if (effect != null)
                    DestroyImmediate(effect);
                text.text = label;
                var labelWidth = Mathf.Ceil(text.preferredWidth * SmallTextScale);
                var groupWidth = labelWidth + TypeLabelGap + types.Count * (TypeIconSize + TypeIconGap);
                if (x > 0f && x + groupWidth > width)
                {
                    x = 0f;
                    y += TypeIconSize + 1f;
                }
                var textRect = text.rectTransform;
                textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0f, 1f);
                textRect.anchoredPosition = new Vector2(x, -y);
                textRect.sizeDelta = new Vector2(labelWidth, TypeIconSize) / SmallTextScale;
                textRect.localScale = Vector3.one * SmallTextScale;
                x += labelWidth + TypeLabelGap;
                foreach (var type in types)
                {
                    var icon = HudFactory.Icon(row, type.ToString(), DamageTypeIcons.Icon(type), Vector2.one * TypeIconSize);
                    var iconRect = icon.rectTransform;
                    iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 1f);
                    iconRect.anchoredPosition = new Vector2(x, -y);
                    x += TypeIconSize + TypeIconGap;
                }
                x += TypeGroupGap;
            }
            var height = y + TypeIconSize;
            row.anchoredPosition = new Vector2(BodyArea.x, -(BodyArea.yMax - height));
            row.sizeDelta = new Vector2(width, height);
            return BodyArea.height - height - TypeRowGap;
        }

        /// <summary>
        /// Türün hasar tipleri satırı: "Saldırısı: Zehir · Zayıf: Ateş · Dirençli: Fiziksel, Su" (tip adları kendi
        /// renginde). Tabloda yoksa null.
        /// </summary>
        public static string DamageTypeLine(string tableId)
        {
            var entry = EnemyDamageTable.Current?.Find(tableId);
            if (entry == null)
                return null;
            var weak = new List<string>();
            var strong = new List<string>();
            for (var i = 0; i < DamageTypes.Count; i++)
            {
                var type = (DamageType)i;
                var value = entry.Resistance(type);
                if (value < 0f)
                    weak.Add(TypeName(type));
                else if (value > 0f)
                    strong.Add(TypeName(type));
            }
            var parts = new List<string> { Loc.Format("encounter.attack_type", TypeName(entry.attackType)) };
            if (weak.Count > 0)
                parts.Add(Loc.Format("encounter.weak_to", string.Join(", ", weak)));
            if (strong.Count > 0)
                parts.Add(Loc.Format("encounter.resists", string.Join(", ", strong)));
            return string.Join("  ·  ", parts);
        }

        /// <summary>Fiziksel tipin parşömen üstündeki rengi (koyu demir grisi).</summary>
        private static readonly Color PhysicalInk = new Color(0.32f, 0.33f, 0.38f);
        /// <summary>Tip renkleri karanlık zemin için açık; parşömende okunsun diye mürekkebe doğru bu kadar koyulaşır.</summary>
        public const float TypeInkBlend = 0.45f;

        /// <summary>Hasar tipinin adı, parşömen üstünde okunacak koyulukta kendi renginde.</summary>
        private static string TypeName(DamageType type)
        {
            var typeColor = DamageNumberStyle.TypeColor(type);
            var color = typeColor.HasValue ? Color.Lerp(typeColor.Value, Ink, TypeInkBlend) : PhysicalInk;
            return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{Loc.Get(DamageTypes.Key(type))}</color>";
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
            encounter = new Encounter(EliteId(element), EliteTitle(element), Loc.Get("encounter.kind.elite"), text, EliteTip(element),
                eliteSprite, EnemyElite.ColorOf(element));
            return true;
        }

        public static string EliteTitle(EliteElement element)
        {
            switch (element)
            {
                case EliteElement.Fire: return Loc.Get("elite.fire.title");
                case EliteElement.Water: return Loc.Get("elite.water.title");
                case EliteElement.Air: return Loc.Get("elite.air.title");
                case EliteElement.Earth: return Loc.Get("elite.earth.title");
                default: return Loc.Get("elite.title");
            }
        }

        private static string Number(float value) => Loc.Number(value);
        private static string Percent(float fraction) => Loc.Percent(fraction);

        /// <summary>Elementin ne yaptığı, dengedeki sayılarla (yoksa null).</summary>
        public static string EliteText(EliteElement element, EnemyBalance balance)
        {
            if (balance == null)
                return null;
            var common = Loc.Format("elite.common", Number(balance.eliteHealthMultiplier)) + " ";
            switch (element)
            {
                case EliteElement.Fire:
                    return common + Loc.Format("elite.fire.text", Number(balance.burnSeconds), Number(balance.burnTickSeconds),
                        balance.burnDamage);
                case EliteElement.Water:
                    return common + Loc.Format("elite.water.text", Number(balance.regenTickSeconds), Percent(balance.regenFraction));
                case EliteElement.Air:
                    return common + Loc.Format("elite.air.text", Percent(balance.airSpeedMultiplier - 1f),
                        Percent(1f - balance.airAttackTimeMultiplier));
                case EliteElement.Earth:
                    return Loc.Format("elite.earth.text", Number(balance.earthHealthMultiplier), Percent(1f - balance.earthDamageTaken));
                default:
                    return null;
            }
        }

        public static string EliteTip(EliteElement element)
        {
            switch (element)
            {
                case EliteElement.Fire: return Loc.Get("elite.fire.tip");
                case EliteElement.Water: return Loc.Get("elite.water.tip");
                case EliteElement.Air: return Loc.Get("elite.air.tip");
                case EliteElement.Earth: return Loc.Get("elite.earth.tip");
                default: return null;
            }
        }

        /// <summary>Sayfanın gövdesi: metin, varsa altında yeşil "İpucu:" satırı.</summary>
        public static string BodyText(Encounter encounter) =>
            string.IsNullOrWhiteSpace(encounter.Tip)
                ? encounter.Text
                : $"{encounter.Text}\n\n<color={TipColor}>{Loc.Format("encounter.tip", encounter.Tip)}</color>";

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
            // Etkin düşman ve boss listeleri (sahneyi baştan aramak yerine; her tarama dizi üretiyordu).
            for (var i = 0; i < EnemyController.Active.Count; i++)
            {
                var enemy = EnemyController.Active[i];
                if (enemy == null)
                    continue;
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
            for (var i = 0; i < BossController.Active.Count; i++)
            {
                var boss = BossController.Active[i];
                if (boss == null || !OnScreen(view, boss.transform.position))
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
                                     Gameplay.Player.KeyBindings.WasPressed("interact") ||
                                     Gameplay.Player.KeyBindings.WasPressed("dodge") ||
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
            bodyHeight = PlaceTypeIcons((RectTransform)bodyText.transform.parent.parent, ref typeRow, font, TableId(encounter.Id), true);
            FitBody();
            portrait.sprite = encounter.Portrait;
            portrait.enabled = encounter.Portrait != null;
            portrait.color = encounter.Tint;
            if (encounter.Portrait != null)
            {
                var size = encounter.Portrait.rect.size;
                portrait.rectTransform.sizeDelta = size * (size.y > TallPortrait ? 0.5f : Mathf.Max(1, encounter.PortraitScale));
            }
            hintText.enabled = !PlatformInfo.IsMobile;
        }

        /// <summary>
        /// Uzun metin alana sığsın diye önce satır aralığı daralır, yine taşarsa yazı küçülür (İngilizce ipuçları tip
        /// simgelerinin satırına biniyordu). En küçüğünde de taşarsa öyle kalır.
        /// </summary>
        private void FitBody()
        {
            foreach (var shrink in BodyShrinks)
            {
                var scale = SmallTextScale * shrink;
                var rect = bodyText.rectTransform;
                rect.localScale = Vector3.one * scale;
                rect.sizeDelta = BodyArea.size / scale;
                foreach (var spacing in LineSpacings)
                {
                    bodyText.lineSpacing = spacing;
                    if (bodyText.preferredHeight * scale <= bodyHeight)
                        return;
                }
            }
        }

        internal static readonly float[] BodyShrinks = { 1f, 0.9f, 0.8f };

        private RectTransform typeRow;
        private float bodyHeight = BodyArea.height;

        internal static readonly float[] LineSpacings = { 1.25f, 1.1f, 1f };

        /// <summary>Gövde yazısı alana sığıyor mu (testler).</summary>
        public bool BodyFits => bodyText != null && bodyText.preferredHeight * bodyText.rectTransform.localScale.y <= bodyHeight;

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
            LocalizedText.Set(hintText, "encounter.key_hint");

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
            LocalizedText.Set(buttonLabel, "encounter.continue");
            // Uzun dillerde ("Continue") yazı tuşa sığsın diye küçülür; dil değişince sahne yeniden kurulur.
            var fit = (ButtonArea.width - 4f) / Mathf.Max(1f, buttonLabel.preferredWidth);
            if (fit < 1f)
            {
                var labelRect = buttonLabel.rectTransform;
                labelRect.localScale = Vector3.one * fit;
                labelRect.sizeDelta = ButtonArea.size / fit;
            }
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
    }
}
