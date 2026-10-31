using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda ekrandaki dokunmatik kontroller (PC'de hiçbir şey kurmaz): solda yürüme çubuğu, sağda nişan ve saldırı
    /// çubuğu (ikiz çubuk: itili kaldıkça o yöne saldırır), sağ çubuğun çevresinde Takla, Blok, Z, R; solda İksir ve
    /// etkileşim (E); sağ üstte duraklatma. Çubuklar ve tuşlar sanal bir gamepad'e basar (Input System on-screen
    /// kontrolleri), oyuncu girişi (PlayerInputReader) onları gamepad gibi okur. Arayüzü açılışta kendisi kurar.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        /// <summary>Kontrollerin HUD tuvalindeki (640x360) ölçüleri.</summary>
        public const float StickRadius = 42f;
        public const float StickRange = 34f;
        public const float KnobRadius = 18f;
        public const float ButtonRadius = 22f;
        public const float SmallButtonRadius = 16f;
        public static readonly Vector2 StickInset = new Vector2(78f, 78f);
        private static readonly Color BaseColor = new Color(1f, 1f, 1f, 0.16f);
        private static readonly Color KnobColor = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color ButtonColor = new Color(0.08f, 0.06f, 0.1f, 0.55f);
        private static readonly Color RimColor = new Color(1f, 0.85f, 0.45f, 0.7f);

        /// <summary>Bir tuş: adı, yazısı, bastığı gamepad kontrolü, köşeye göre yeri (sağ alt / sol alt / sağ üst), yarıçapı.</summary>
        public readonly struct ButtonSpec
        {
            public readonly string Name;
            public readonly string Label;
            public readonly string ControlPath;
            public readonly Vector2 Anchor;
            public readonly Vector2 Position;
            public readonly float Radius;

            public ButtonSpec(string name, string label, string controlPath, Vector2 anchor, Vector2 position, float radius)
            {
                Name = name;
                Label = label;
                ControlPath = controlPath;
                Anchor = anchor;
                Position = position;
                Radius = radius;
            }
        }

        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 BottomLeft = Vector2.zero;

        /// <summary>Tuşlar; gamepad kontrolleri PlayerInputReader'ın bağlantılarıyla aynı.</summary>
        public static readonly ButtonSpec[] Buttons =
        {
            new ButtonSpec("Dodge", "Takla", "<Gamepad>/buttonSouth", BottomRight, new Vector2(-170f, 40f), ButtonRadius),
            new ButtonSpec("Block", "Blok", "<Gamepad>/leftTrigger", BottomRight, new Vector2(-166f, 100f), ButtonRadius),
            new ButtonSpec("Special", "Z", "<Gamepad>/rightShoulder", BottomRight, new Vector2(-124f, 150f), ButtonRadius),
            new ButtonSpec("ShieldSpecial", "R", "<Gamepad>/leftShoulder", BottomRight, new Vector2(-66f, 162f), ButtonRadius),
            new ButtonSpec("Potion", "İksir", "<Gamepad>/dpad/up", BottomLeft, new Vector2(166f, 40f), ButtonRadius),
            new ButtonSpec("Interact", "E", "<Gamepad>/buttonNorth", BottomLeft, new Vector2(156f, 100f), ButtonRadius),
        };

        [SerializeField] private Font font;

        private static Sprite circleSprite;
        private readonly List<GameObject> built = new List<GameObject>();

        public bool IsBuilt => built.Count > 0;
        public int ButtonCount { get; private set; }

        public void Configure(Font labelFont) => font = labelFont;

        private void Start() => BuildIfMobile();

        /// <summary>Telefondaysa (ya da editörde mobil önizleme açıksa) kurar; PC'de hiçbir şey yapmaz.</summary>
        public bool BuildIfMobile()
        {
            if (!PlatformInfo.IsMobile)
                return false;
            Build();
            return true;
        }

        /// <summary>Kontrolleri kurar ve oyuncu girişini ikiz çubuğa geçirir (telefonda Start; testlerde elle).</summary>
        public void Build()
        {
            if (IsBuilt)
                return;
            var root = (RectTransform)transform;
            Stick(root, "MoveStick", "<Gamepad>/leftStick", BottomLeft, StickInset);
            Stick(root, "AimStick", "<Gamepad>/rightStick", BottomRight, new Vector2(-StickInset.x, StickInset.y));
            foreach (var spec in Buttons)
                Button(root, spec);
            PauseButton(root);
            ApplyLayout();

            var reader = FindFirstObjectByType<PlayerInputReader>();
            if (reader != null)
                reader.AttackWithAimStick = true;
        }

        private void Stick(RectTransform root, string name, string controlPath, Vector2 anchor, Vector2 position)
        {
            var area = HudFactory.Rect(root, name, anchor, position, Vector2.one * StickRadius * 2f);
            area.pivot = new Vector2(0.5f, 0.5f);
            built.Add(area.gameObject);
            Circle(area, "Base", StickRadius, BaseColor);
            Circle(area, "Rim", StickRadius, new Color(1f, 1f, 1f, 0.25f), ring: true);

            // Topuz: sürüklenince çubuk kontrolüne yazar, bırakınca ortaya döner.
            var knob = Circle(area, "Knob", KnobRadius, KnobColor);
            knob.raycastTarget = true;
            var go = knob.gameObject;
            go.SetActive(false);
            var stick = go.AddComponent<OnScreenStick>();
            stick.controlPath = controlPath;
            stick.movementRange = StickRange;
            go.SetActive(true);
        }

        private void Button(RectTransform root, ButtonSpec spec)
        {
            var rect = HudFactory.Rect(root, spec.Name, spec.Anchor, spec.Position, Vector2.one * spec.Radius * 2f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            built.Add(rect.gameObject);
            var fill = Circle(rect, "Fill", spec.Radius, ButtonColor);
            fill.raycastTarget = true;
            Circle(rect, "Rim", spec.Radius, RimColor, ring: true);
            var label = HudFactory.Label(rect, "Label", font, 8, TextAnchor.MiddleCenter, Color.white);
            label.text = spec.Label;
            UiFactory.Stretch(label.rectTransform);

            var go = fill.gameObject;
            go.SetActive(false);
            go.AddComponent<OnScreenButton>().controlPath = spec.ControlPath;
            go.SetActive(true);
            ButtonCount++;
        }

        private void PauseButton(RectTransform root)
        {
            var rect = HudFactory.Rect(root, "Pause", new Vector2(0f, 1f), PausePosition, Vector2.one * SmallButtonRadius * 2f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            built.Add(rect.gameObject);
            var fill = Circle(rect, "Fill", SmallButtonRadius, ButtonColor);
            fill.raycastTarget = true;
            Circle(rect, "Rim", SmallButtonRadius, RimColor, ring: true);
            var label = HudFactory.Label(rect, "Label", font, 8, TextAnchor.MiddleCenter, Color.white);
            label.text = "II";
            UiFactory.Stretch(label.rectTransform);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.onClick.AddListener(() =>
            {
                var pause = FindFirstObjectByType<PauseMenu>();
                if (pause != null && !pause.IsOpen)
                    pause.Open();
            });
        }

        public static readonly Vector2 PausePosition = new Vector2(22f, -22f);
        /// <summary>Telefonda can çubuğu ve yetenek şeridi üstte (can çubuğu şeridin üstünde durur, ona yer kalır).</summary>
        public const float TopPanelY = -32f;
        public const float MenuBarTopY = -40f;
        public const float RulesBannerY = -96f;
        /// <summary>Sol üstteki duraklatma tuşuna yer açmak için yükseltme simgeleri ve lanet yazısı bu kadar sağa kayar.</summary>
        public const float TopLeftShift = 40f;

        /// <summary>
        /// Telefon yerleşimi: dokunmatik kontroller altta olduğu için HUD şeridi (can, yetenekler) üste, menü şeridi sağ üste
        /// (bölüm levhasının altına), kural yazısı aşağı; yetenek kutularının tuş yazıları (Sol Tık, Boşluk...) gizlenir.
        /// </summary>
        public void ApplyLayout()
        {
            var canvas = transform.parent;
            if (canvas == null)
                return;
            foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                switch (rect.name)
                {
                    case "HudPanel":
                        MoveTo(rect, new Vector2(0.5f, 1f), new Vector2(0f, TopPanelY));
                        break;
                    case "MenuBar":
                        MoveTo(rect, Vector2.one, new Vector2(-8f, MenuBarTopY));
                        break;
                    case "RoomRules":
                        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, RulesBannerY);
                        break;
                    case "UpgradeIcons":
                    case "CurseLabel":
                        rect.anchoredPosition += new Vector2(TopLeftShift, 0f);
                        break;
                    case "Key":
                        rect.gameObject.SetActive(false);
                        break;
                }
            }
        }

        private static void MoveTo(RectTransform rect, Vector2 anchor, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(rect.pivot.x, anchor.y);
            rect.anchoredPosition = position;
        }

        private static Image Circle(RectTransform parent, string name, float radius, Color color, bool ring = false)
        {
            var image = HudFactory.Icon(parent, name, ring ? RingSprite() : CircleSprite(), Vector2.one * radius * 2f);
            image.color = color;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            return image;
        }

        private const int CircleTexture = 64;
        private static Sprite ringSprite;

        /// <summary>Dolu yuvarlak (kenarı yumuşak).</summary>
        public static Sprite CircleSprite() => circleSprite != null ? circleSprite : circleSprite = MakeCircle(false);

        /// <summary>İnce halka (çubuğun ve tuşların kenarı).</summary>
        public static Sprite RingSprite() => ringSprite != null ? ringSprite : ringSprite = MakeCircle(true);

        private static Sprite MakeCircle(bool ring)
        {
            var texture = new Texture2D(CircleTexture, CircleTexture, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            var center = (CircleTexture - 1) / 2f;
            var outer = CircleTexture / 2f;
            for (var y = 0; y < CircleTexture; y++)
            {
                for (var x = 0; x < CircleTexture; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    var alpha = Mathf.Clamp01(outer - distance);
                    if (ring)
                        alpha *= Mathf.Clamp01(distance - (outer - 3f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, CircleTexture, CircleTexture), new Vector2(0.5f, 0.5f));
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
