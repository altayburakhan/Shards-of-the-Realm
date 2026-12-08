using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda ekrandaki dokunmatik kontroller (PC'de hiçbir şey kurmaz). Yürüme çubuğu: alttaki geniş bölgenin
    /// neresine dokunulursa orada açılır. Saldırı tuşu yok: karakter yürürken de menzildeki en yakın düşmana kendiliğinden
    /// saldırır, kalkan kendiliğinden kalkar (SHA-139, TouchCombatAssist). Takla tuşu; bağlamsal tuşlar (SHA-134): Z / R
    /// yalnızca yetenek varken, Kullan yalnızca yakında bir şey varken görünür; iksir can küresine dokununca içilir.
    /// Büyücüde üç tuş: büyük Büyü (çubuk kendiliğinden dolar), Takla, küçük Kombo (SHA-146). Sol üstte menü. Tuşlar SkillBar'dan simge ve bekleme kopyalar; hepsi sanal gamepad'e basar.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        /// <summary>Kontrollerin HUD tuvalindeki (640 genişlik) ölçüleri.</summary>
        public const float StickRadius = 40f;
        public const float StickRange = 34f;
        public const float KnobRadius = 17f;
        public const float AttackRadius = 34f;
        public const float BlockRadius = 26f;
        public const float ButtonRadius = 21f;
        public const float SmallButtonRadius = 16f;
        /// <summary>
        /// Dövüş tuşları ve yürüme çubuğu bu oranda küçük çizilir (yerleri de aynı köşeye doğru yaklaşır): telefonda
        /// ekranın daha azını kaplasınlar. Sol üstteki menü tuşu ölçeksizdir.
        /// </summary>
        public const float ControlScale = 0.75f;
        /// <summary>Saldırı / Blok tuşundan bu kadar sürükleyince nişan tam o yöne döner.</summary>
        public const float AimDragRange = 30f;
        public static readonly Vector2 StickRest = new Vector2(84f, 80f);
        /// <summary>Yürüme çubuğunun dokunma bölgesi: sol alttan bu genişlik ve yükseklik (ekranın ~%40'ı).</summary>
        public static readonly Vector2 MoveZoneSize = new Vector2(260f, 210f);

        private static readonly Color FillColor = new Color(0.08f, 0.06f, 0.1f, 0.55f);
        private static readonly Color RimColor = new Color(1f, 0.85f, 0.45f, 0.75f);
        private static readonly Color DimRimColor = new Color(1f, 0.85f, 0.45f, 0.3f);
        private static readonly Color KnobColor = new Color(1f, 0.85f, 0.45f, 0.65f);
        private static readonly Color PressedColor = new Color(1f, 0.85f, 0.45f, 0.35f);
        private static readonly Color CooldownColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color UnavailableIcon = new Color(1f, 1f, 1f, 0.35f);

        /// <summary>
        /// Bir tuş: adı, yazısı (simge yoksa görünür), bastığı gamepad kontrolü, köşesi, yeri, yarıçapı, durumunu
        /// kopyaladığı SkillBar kutusu (-1 yok) ve sürükleyince nişan verip vermediği.
        /// </summary>
        public readonly struct ButtonSpec
        {
            public readonly string Name;
            /// <summary>Yazının tr.txt anahtarı (simgesi yoksa düğmede görünür).</summary>
            public readonly string Label;
            public readonly string ControlPath;
            public readonly Vector2 Anchor;
            public readonly Vector2 Position;
            public readonly float Radius;
            public readonly int Slot;
            public readonly bool Aims;

            public ButtonSpec(string name, string label, string controlPath, Vector2 anchor, Vector2 position, float radius,
                int slot = -1, bool aims = false)
            {
                Name = name;
                Label = label;
                ControlPath = controlPath;
                Anchor = anchor;
                Position = position;
                Radius = radius;
                Slot = slot;
                Aims = aims;
            }
        }

        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 BottomLeft = Vector2.zero;

        /// <summary>Tuşlar; gamepad kontrolleri PlayerInputReader'ın bağlantılarıyla aynı.</summary>
        public static readonly ButtonSpec[] Buttons =
        {
            new ButtonSpec("Dodge", Core.Localization.Loc.Key("mobile.dodge"), "<Gamepad>/buttonSouth", BottomRight, new Vector2(-166f, 48f), DodgeRadius,
                SkillBar.Dodge),
            new ButtonSpec("Special", Core.Localization.Loc.Key("skillbar.key.special"), "<Gamepad>/rightShoulder", BottomRight, new Vector2(-152f, 126f), ButtonRadius,
                SkillBar.Special),
            new ButtonSpec("ShieldSpecial", Core.Localization.Loc.Key("skillbar.key.shield_special"), "<Gamepad>/leftShoulder", BottomRight, new Vector2(-96f, 162f), ButtonRadius,
                SkillBar.ShieldSpecial),
            new ButtonSpec(InteractName, Core.Localization.Loc.Key("mobile.interact"), "<Gamepad>/buttonNorth", BottomRight, new Vector2(-36f, 152f), InteractRadius),
        };

        public const string InteractName = "Interact";
        public const float DodgeRadius = 24f;
        public const float InteractRadius = 23f;

        /// <summary>
        /// İksir (SHA-134): ayrı tuş yerine can küresine dokununca içilir; kürenin sağ üstünde iksir simgesi, kalan sayı ve
        /// bekleme gösteren küçük rozet. Küre "HealthBar" nesnesidir (HudBuilder).
        /// </summary>
        public static readonly ButtonSpec PotionButton =
            new ButtonSpec("Potion", Core.Localization.Loc.Key("mobile.potion"), "<Gamepad>/dpad/up", new Vector2(0.5f, 0.5f), Vector2.zero, PotionBadgeRadius,
                SkillBar.Potion);
        public const float PotionBadgeRadius = 18f;
        public const string OrbName = "HealthBar";
        public const string OrbTapName = "PotionTap";

        /// <summary>Büyücüde (yatay) tuş yerleri: büyük Büyü tuşu köşede, Takla solunda, küçük Kombo üstünde (SHA-146).</summary>
        public static readonly (string name, Vector2 position)[] MagePositions =
        {
            ("Special", new Vector2(-84f, 74f)),
            ("Dodge", new Vector2(-186f, 44f)),
            ("ShieldSpecial", new Vector2(-150f, 140f)),
        };

        /// <summary>Telefonda büyücünün Büyü tuşu (Special) diğerlerinden bu kat büyük (SHA-146).</summary>
        public const float MageCastScale = 1.4f;
        /// <summary>Kombo tuşu (ShieldSpecial) bu kat küçük.</summary>
        public const float MageComboScale = 0.85f;

        /// <summary>Büyü tuşu basılı tutulup çevre atışı hazır olunca kenarının rengi.</summary>
        private static readonly Color AroundReadyColor = new Color(0.45f, 0.95f, 1f, 0.95f);

        [SerializeField] private Font font;

        private static Sprite circleSprite;
        private static Sprite ringSprite;
        private readonly List<GameObject> built = new List<GameObject>();
        private readonly List<ButtonView> views = new List<ButtonView>();
        private SkillBar skillBar;

        /// <summary>Bir tuşun görüntüsü: SkillBar kutusundan simge, bekleme, süre ve parlama kopyalanır.</summary>
        private sealed class ButtonView
        {
            public ButtonSpec Spec;
            public Image Fill;
            public Image Rim;
            public Image Icon;
            public Image Cooldown;
            public Text Label;
            public Text Timer;
            public Text Count;
            public TouchStick Aim;
            public GameObject AimKnob;
        }

        public bool IsBuilt => built.Count > 0;
        public int ButtonCount => views.Count;

        /// <summary>Yürüme çubuğu (testler ve önizleme için).</summary>
        public TouchStick MoveStick { get; private set; }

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

        /// <summary>Kontrolleri kurar ve oyuncu girişini dokunmatiğe geçirir (telefonda Start; testlerde elle).</summary>
        public void Build()
        {
            if (IsBuilt)
                return;
            var root = (RectTransform)transform;
            MoveStick = BuildMoveStick(root);
            foreach (var spec in Buttons)
                views.Add(BuildButton(root, spec));
            if (IsMage)
                BuildMageButtons(root);
            MenuButton(root);
            ApplyLayout();
            AttachPotionToOrb(root);
            if (PlatformInfo.IsPortrait)
                ApplyPortraitLayout(IsMage);
            if (IsMage)
                SizeMageButtons();

            var reader = FindFirstObjectByType<PlayerInputReader>();
            if (reader != null)
                reader.TouchControls = true;
        }

        private void Update()
        {
            if (views.Count == 0)
                return;
            if (skillBar == null && (skillBar = FindFirstObjectByType<SkillBar>(FindObjectsInactive.Include)) == null)
                return;
            if (interactor == null)
                interactor = FindFirstObjectByType<PlayerInteractor>();
            var mage = SkillBarIsMage;
            foreach (var view in views)
            {
                SetShown(view, ShouldShow(view, mage));
                Mirror(view);
            }
        }

        private PlayerInteractor interactor;
        private MageCasting caster;

        private MageCasting Caster => caster != null ? caster : caster = FindFirstObjectByType<MageCasting>();

        private bool SkillBarIsMage => skillBar != null && skillBar.MageMode;

        /// <summary>
        /// Bağlamsal tuşlar (SHA-134): Kullan yalnızca yakında kullanılacak bir şey varken; Z / R savaşçıda yalnızca takılı
        /// kılıcın / kalkanın yeteneği varken görünür (büyücüde Büyü ve Kombo hep görünür).
        /// </summary>
        private bool ShouldShow(ButtonView view, bool mage)
        {
            switch (view.Spec.Name)
            {
                case InteractName:
                    return interactor != null && interactor.Focused != null;
                case "Special":
                case "ShieldSpecial":
                    return mage || skillBar.IsAvailable(view.Spec.Slot);
                default:
                    return true;
            }
        }

        private static void SetShown(ButtonView view, bool shown)
        {
            var go = view.Fill.transform.parent.gameObject;
            if (go.activeSelf != shown)
                go.SetActive(shown);
        }

        /// <summary>
        /// İksir rozetini can küresinin sağ altına kurar; kürenin kendisi de dokununca iksir içirir (rozetle aynı gamepad
        /// kontrolü). Küre yoksa rozet sol altta kalır.
        /// </summary>
        private void AttachPotionToOrb(RectTransform root)
        {
            var view = BuildButton(root, PotionButton);
            views.Add(view);
            var canvas = transform.parent;
            RectTransform orb = null;
            if (canvas != null)
                foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
                    if (rect.name == OrbName)
                    {
                        orb = rect;
                        break;
                    }
            var badge = (RectTransform)view.Fill.transform.parent;
            if (orb == null)
            {
                badge.anchorMin = badge.anchorMax = BottomLeft;
                badge.anchoredPosition = new Vector2(176f, 36f) * ControlScale;
                return;
            }
            built.Remove(badge.gameObject);
            badge.SetParent(orb, false);
            // Sağ üst: alttaki can yazısının ve sağdaki hilallerin üstüne binmesin.
            badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
            badge.anchoredPosition = new Vector2(-4f, -4f);
            built.Add(badge.gameObject);

            var tap = HudFactory.Rect(orb, OrbTapName, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(tap);
            tap.SetAsLastSibling();
            badge.SetAsLastSibling();
            built.Add(tap.gameObject);
            var hit = tap.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            tap.gameObject.SetActive(false);
            tap.gameObject.AddComponent<OnScreenButton>().controlPath = PotionButton.ControlPath;
            tap.gameObject.AddComponent<TouchButtonBridge>().Configure(PotionButton.ControlPath);
            tap.gameObject.SetActive(true);
            // Telefona uygun can küresi (SHA-147): büyük yazı, büyük rozet, düşük canda uyarı.
            if (orb.GetComponent<MobileHealthOrb>() == null)
                orb.gameObject.AddComponent<MobileHealthOrb>().Bind(badge, canvas as RectTransform);
        }

        /// <summary>Oyuncu büyücü mü (büyü bileşeni açık)?</summary>
        private static bool IsMage
        {
            get
            {
                var caster = FindFirstObjectByType<Gameplay.Player.MageCasting>();
                return caster != null && caster.enabled;
            }
        }

        /// <summary>
        /// Büyücü düzeni (yatay): Büyü, Takla ve Kombo tuşlarının yerleri; temel ok kendiliğinden atılır (SHA-139), ok
        /// kombonun sıradaki elementini çubuğa ekler (SHA-145).
        /// </summary>
        private void BuildMageButtons(RectTransform root)
        {
            foreach (var (name, position) in MagePositions)
                foreach (var view in views)
                    if (view.Spec.Name == name)
                        ((RectTransform)view.Fill.transform.parent).anchoredPosition = position * ControlScale;
        }

        /// <summary>Büyücüde Büyü tuşu büyük, Kombo tuşu küçük (yatay ve dik düzenin üstüne).</summary>
        private void SizeMageButtons()
        {
            foreach (var view in views)
            {
                var rect = view.Fill.transform.parent;
                if (view.Spec.Slot == SkillBar.Special)
                    rect.localScale *= MageCastScale;
                else if (view.Spec.Slot == SkillBar.ShieldSpecial)
                    rect.localScale *= MageComboScale;
            }
        }

        /// <summary>
        /// Telefonda büyücü (SHA-146): Büyü tuşu çubuğun dolumunu gösterir (koyu örtü doldukça çekilir, sayı, dolunca
        /// kenar parlar; simge çubuktaki ilk büyü). Kombo tuşu seçili kombonun sonucunu gösterir.
        /// </summary>
        private bool MirrorMage(ButtonView view)
        {
            var caster = Caster;
            if (caster == null || !skillBar.MageMode)
                return false;
            var slot = view.Spec.Slot;
            if (slot == SkillBar.Special)
            {
                var queue = caster.Queue;
                var icon = !queue.IsEmpty ? Gameplay.Player.MageCasting.ElementIcon(queue[0])
                    : Gameplay.Player.MageCasting.ElementIcon(caster.ComboResult);
                SetIcon(view, icon);
                var charge = queue.Capacity > 0 ? (float)queue.Count / queue.Capacity : 0f;
                view.Icon.color = queue.IsEmpty ? UnavailableIcon : Color.white;
                view.Cooldown.fillAmount = 1f - charge;
                view.Timer.text = string.Empty;
                view.Rim.color = queue.IsFull ? AroundReadyColor : queue.IsEmpty ? DimRimColor : RimColor;
                view.Fill.color = queue.IsFull ? PressedColor : FillColor;
                return true;
            }
            if (slot == SkillBar.ShieldSpecial)
            {
                SetIcon(view, Gameplay.Player.MageCasting.ElementIcon(caster.ComboResult));
                view.Icon.color = Color.white;
                view.Cooldown.fillAmount = 0f;
                view.Timer.text = string.Empty;
                view.Rim.color = RimColor;
                view.Fill.color = FillColor;
                return true;
            }
            return false;
        }

        private static void SetIcon(ButtonView view, Sprite icon)
        {
            if (view.Icon.sprite != icon)
                view.Icon.sprite = icon;
            view.Icon.enabled = icon != null;
            view.Label.enabled = icon == null;
        }

        /// <summary>Dik ekranda yürüme bölgesi: ekranın alt bu oranı (genişliğin tamamı).</summary>
        public const float PortraitMoveZoneHeight = 0.55f;
        /// <summary>Dik ekranda yürüme çubuğunun dinlenme yeri (sol alttan, tuval birimi).</summary>
        public static readonly Vector2 PortraitStickRest = new Vector2(84f, 120f);

        /// <summary>Dik ekranda tuşların yerleri (sağ alttan, tuval birimi; ölçeksiz): tek başparmak sağ altta.</summary>
        public static readonly (string name, Vector2 position)[] PortraitPositions =
        {
            ("Dodge", new Vector2(-60f, 80f)),
            ("Special", new Vector2(-140f, 66f)),
            ("ShieldSpecial", new Vector2(-56f, 170f)),
            (InteractName, new Vector2(-136f, 150f)),
        };

        /// <summary>Dik ekranda tuşlar bu kat büyük (uzun ekranda başparmağa daha kolay).</summary>
        public const float PortraitButtonScale = 1.4f;
        /// <summary>Dik ekranda can küresi şeridi bu kat büyük (üstte yer bol).</summary>
        public const float PortraitHudScale = 1.35f;

        /// <summary>Dik ekranda büyücü: büyük Büyü köşede, Takla solunda, Kombo üstünde, Kullan Taklanın üstünde.</summary>
        public static readonly (string name, Vector2 position)[] PortraitMagePositions =
        {
            ("Special", new Vector2(-78f, 104f)),
            ("Dodge", new Vector2(-184f, 62f)),
            ("ShieldSpecial", new Vector2(-62f, 214f)),
            (InteractName, new Vector2(-180f, 168f)),
        };


        /// <summary>
        /// Dik ekran düzeni (SHA-141): yürüme çubuğu ekranın alt yarısında her yerde açılır; tuşlar sağ altta tek başparmağın
        /// erişeceği yayda. Yatay düzen (ControlScale'li yerler) yalnızca yatayda.
        /// </summary>
        private void ApplyPortraitLayout(bool mage)
        {
            if (MoveStick != null)
            {
                var zone = (RectTransform)MoveStick.transform;
                zone.anchorMin = Vector2.zero;
                zone.anchorMax = new Vector2(1f, PortraitMoveZoneHeight);
                zone.offsetMin = zone.offsetMax = Vector2.zero;
                var visual = zone.Find("Stick") as RectTransform;
                if (visual != null)
                    visual.anchoredPosition = PortraitStickRest;
                MoveStick.SnapRestToCurrent();
            }
            foreach (var view in views)
                if (view.Spec.Slot != SkillBar.Potion)
                    view.Fill.transform.parent.localScale = Vector3.one * PortraitButtonScale;
            foreach (var (name, position) in mage ? PortraitMagePositions : PortraitPositions)
                foreach (var view in views)
                    if (view.Spec.Name == name)
                        ((RectTransform)view.Fill.transform.parent).anchoredPosition = position;
        }

        /// <summary>Tuşa SkillBar kutusunun durumunu yazar: simge, bekleme dolgusu, süre, iksir sayısı, basılıyken parlama.</summary>
        private void Mirror(ButtonView view)
        {
            var slot = view.Spec.Slot;
            if (slot < 0 || MirrorMage(view))
                return;
            var icon = skillBar.IconOf(slot);
            if (view.Icon.sprite != icon)
                view.Icon.sprite = icon;
            view.Icon.enabled = icon != null;
            view.Label.enabled = icon == null;
            var available = skillBar.IsAvailable(slot);
            // Büyücü: tarif tuşu kayıt yokken soluk (basılı tutunca çubuktaki dizilimi kaydeder).
            var mage = skillBar.MageMode && Caster != null;
            if (mage && (slot == SkillBar.Special || slot == SkillBar.ShieldSpecial))
                {
                var recipe = Caster.Recipe(slot == SkillBar.Special ? 0 : 1);
                available &= recipe != null && recipe.Count > 0;
            }
            view.Icon.color = available ? Color.white : UnavailableIcon;
            view.Rim.color = available ? RimColor : DimRimColor;
            view.Cooldown.fillAmount = skillBar.FillOf(slot);
            view.Timer.text = skillBar.TimerOf(slot);
            var held = view.Aim != null && view.Aim.IsHeld;
            // Nişan topuzu yalnızca parmak tuşu tutarken görünür (yoksa yazının üstüne biner).
            if (view.AimKnob != null && view.AimKnob.activeSelf != held)
                view.AimKnob.SetActive(held);
            view.Fill.color = held || skillBar.IsActive(slot) ? PressedColor : FillColor;
            if (view.Count != null)
                view.Count.text = skillBar.CountOf(slot);
        }

        /// <summary>Yürüme çubuğu: görünmez geniş bölge; dokunulan yerde çubuk açılır, bırakınca dinlenme yerine döner.</summary>
        private TouchStick BuildMoveStick(RectTransform root)
        {
            var zone = HudFactory.Rect(root, "MoveZone", BottomLeft, Vector2.zero, MoveZoneSize);
            zone.pivot = Vector2.zero;
            built.Add(zone.gameObject);
            var hit = zone.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            var visual = HudFactory.Rect(zone, "Stick", BottomLeft, StickRest * ControlScale, Vector2.one * StickRadius * 2f * ControlScale);
            visual.pivot = new Vector2(0.5f, 0.5f);
            Circle(visual, "Base", StickRadius * ControlScale, FillColor);
            Circle(visual, "Rim", StickRadius * ControlScale, RimColor, ring: true);
            var knob = Circle(visual, "Knob", KnobRadius * ControlScale, KnobColor).rectTransform;

            var go = zone.gameObject;
            go.SetActive(false);
            var stick = go.AddComponent<TouchStick>();
            stick.Configure("<Gamepad>/leftStick", visual, knob, StickRange * ControlScale, isFloating: true);
            go.SetActive(true);
            return stick;
        }

        private ButtonView BuildButton(RectTransform root, ButtonSpec spec)
        {
            var radius = spec.Radius * ControlScale;
            var rect = HudFactory.Rect(root, spec.Name, spec.Anchor, spec.Position * ControlScale, Vector2.one * radius * 2f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            built.Add(rect.gameObject);
            var view = new ButtonView { Spec = spec };
            view.Fill = Circle(rect, "Fill", radius, FillColor);
            view.Fill.raycastTarget = true;

            // Simge 16 px'lik pikseller tam kat büyüsün: tuşun yarıçapına göre 16 ya da 32.
            var iconSize = spec.Radius >= 30f ? 32f : 16f;
            view.Icon = HudFactory.Icon(rect, "Icon", null, Vector2.one * iconSize);
            view.Icon.raycastTarget = false;
            view.Icon.enabled = false;
            Center(view.Icon.rectTransform);

            view.Cooldown = Circle(rect, "Cooldown", radius, CooldownColor);
            view.Cooldown.type = Image.Type.Filled;
            view.Cooldown.fillMethod = Image.FillMethod.Radial360;
            view.Cooldown.fillOrigin = (int)Image.Origin360.Top;
            view.Cooldown.fillClockwise = false;
            view.Cooldown.fillAmount = 0f;
            view.Rim = Circle(rect, "Rim", radius, RimColor, ring: true);

            view.Label = HudFactory.Label(rect, "Label", font, 8, TextAnchor.MiddleCenter, Color.white);
            LocalizedText.Set(view.Label, spec.Label);
            UiFactory.Stretch(view.Label.rectTransform);
            view.Timer = HudFactory.Label(rect, "Timer", font, 8, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(view.Timer.rectTransform);
            if (spec.Slot == SkillBar.Potion || spec.Slot == SkillBar.Dodge)
            {
                view.Count = HudFactory.Label(rect, "Count", font, 8, TextAnchor.LowerRight, HudFactory.KeyText);
                UiFactory.Stretch(view.Count.rectTransform);
            }
            // Yazılar da tuşla birlikte küçülür (yoksa "Kullan" gibi uzun adlar küçük tuştan taşar).
            foreach (var text in rect.GetComponentsInChildren<Text>(true))
                Shrink(text.rectTransform);

            var go = view.Fill.gameObject;
            go.SetActive(false);
            go.AddComponent<OnScreenButton>().controlPath = spec.ControlPath;
            // Oyuncu basışı aynı karede okusun (sanal gamepad bir kare geç işler).
            go.AddComponent<TouchButtonBridge>().Configure(spec.ControlPath);
            if (spec.Aims)
            {
                // Tuşun içindeki küçük topuz parmağın çektiği yönü gösterir.
                var knob = Circle(rect, "AimKnob", 6f, KnobColor).rectTransform;
                view.AimKnob = knob.gameObject;
                view.AimKnob.SetActive(false);
                view.Aim = go.AddComponent<TouchStick>();
                view.Aim.Configure("<Gamepad>/rightStick", null, knob, AimDragRange, isFloating: false);
            }
            go.SetActive(true);
            return view;
        }

        /// <summary>Sol üstteki menü tuşunun altında açılan düğmeler: envanter, harita, yetenek ağacı, ayarlar, duraklat.</summary>
        public const string MenuItemsName = "MenuItems";
        private const float MenuItemGap = 4f;
        private RectTransform menuItems;

        /// <summary>Menü açık mı (sol üstteki tuşa basınca açılır, bir düğmeye basınca ya da tuşa yeniden basınca kapanır)?</summary>
        public bool IsMenuOpen => menuItems != null && menuItems.gameObject.activeSelf;

        public void ToggleMenu() => SetMenuOpen(!IsMenuOpen);

        public void SetMenuOpen(bool open)
        {
            if (menuItems != null)
                menuItems.gameObject.SetActive(open);
        }

        /// <summary>
        /// Sol üstte menü tuşu (üç çizgi). Basınca altında bir sütun açılır: GameMenu'nün sekmeleri (envanter, harita,
        /// yetenek ağacı, ayarlar; simgeleri menü kanadınınki) ve duraklatma. Telefonda sağ üstteki menü kanadının yerini alır.
        /// </summary>
        private void MenuButton(RectTransform root)
        {
            var rect = SmallButton(root, "Menu", PausePosition, out var fill);
            for (var i = -1; i <= 1; i++)
            {
                var line = HudFactory.Fill(rect, "Line" + (i + 2), Color.white);
                Center(line.rectTransform);
                line.rectTransform.sizeDelta = new Vector2(12f, 2f);
                line.rectTransform.anchoredPosition = new Vector2(0f, 4f * i);
            }
            rect.gameObject.AddComponent<Button>().targetGraphic = fill;
            rect.GetComponent<Button>().onClick.AddListener(ToggleMenu);

            menuItems = HudFactory.Rect(root, MenuItemsName, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            built.Add(menuItems.gameObject);
            var gameMenu = FindFirstObjectByType<GameMenu>(FindObjectsInactive.Include);
            var count = System.Enum.GetValues(typeof(GameMenu.Tab)).Length;
            for (var i = 0; i <= count; i++)
            {
                var position = PausePosition + Vector2.down * (i + 1) * (SmallButtonRadius * 2f + MenuItemGap);
                var isPause = i == count;
                var item = SmallButton(menuItems, isPause ? "Pause" : "Tab" + (GameMenu.Tab)i, position, out var itemFill);
                var icon = isPause || gameMenu == null ? null : gameMenu.BarIcon(i);
                if (icon != null)
                {
                    var image = HudFactory.Icon(item, "Icon", icon, Vector2.one * 16f);
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                    Center(image.rectTransform);
                }
                else
                {
                    var label = HudFactory.Label(item, "Label", font, 8, TextAnchor.MiddleCenter, Color.white);
                    label.text = isPause ? "II" : Core.Localization.Loc.Get(GameMenu.BarTips[i]).Substring(0, 1);
                    UiFactory.Stretch(label.rectTransform);
                }
                var button = item.gameObject.AddComponent<Button>();
                button.targetGraphic = itemFill;
                var tab = (GameMenu.Tab)i;
                button.onClick.AddListener(() =>
                {
                    SetMenuOpen(false);
                    if (isPause)
                    {
                        var pause = FindFirstObjectByType<PauseMenu>();
                        if (pause != null && !pause.IsOpen)
                            pause.Open();
                    }
                    else if (gameMenu != null)
                        gameMenu.Toggle(tab);
                });
            }
            menuItems.gameObject.SetActive(false);
        }

        /// <summary>Sol üstteki küçük yuvarlak tuş (ölçeksiz): dolgu ve kenar.</summary>
        private RectTransform SmallButton(RectTransform parent, string name, Vector2 position, out Image fill)
        {
            var rect = HudFactory.Rect(parent, name, new Vector2(0f, 1f), position, Vector2.one * SmallButtonRadius * 2f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            if (parent == transform)
                built.Add(rect.gameObject);
            fill = Circle(rect, "Fill", SmallButtonRadius, FillColor);
            fill.raycastTarget = true;
            Circle(rect, "Rim", SmallButtonRadius, RimColor, ring: true);
            return rect;
        }

        public static readonly Vector2 PausePosition = new Vector2(22f, -22f);
        /// <summary>Telefonda HUD şeridi sol üstte, duraklatma tuşunun sağında.</summary>
        public static readonly Vector2 TopPanelPosition = new Vector2(44f, -14f);
        /// <summary>Şerit (ölçeksiz birimde) en az bu kadar geniş ve yüksek: içinde yalnızca can çubuğu olsa da okunsun.</summary>
        /// <summary>Telefonda kanatlar gizli: panel yalnızca küreyi ve hilalleri çevreler.</summary>
        public static readonly Vector2 PanelSize = new Vector2(116f, 116f);
        public const float RulesBannerY = -96f;
        private const float BelowPanelGap = 4f;
        private const float CurseBelowIcons = 18f;

        /// <summary>
        /// Telefon yerleşimi: dokunmatik kontroller altta olduğu için HUD şeridi sol üste (can çubuğu, parşömenler,
        /// ekipman); yetenek şeridi gizlenir (simgeleri ve bekleme süreleri tuşlarda), ejderhalar kalkar. Menü şeridi sağ
        /// üstte bölüm levhasının altında, yükseltme simgeleri ve lanet yazısı şeridin altında.
        /// </summary>
        private bool hudScaled;

        public void ApplyLayout()
        {
            var canvas = transform.parent;
            if (canvas == null)
                return;
            RectTransform panel = null;
            foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                switch (rect.name)
                {
                    case "HudPanel":
                        panel = rect;
                        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                        rect.anchoredPosition = TopPanelPosition;
                        rect.sizeDelta = PanelSize;
                        if (PlatformInfo.IsPortrait && !hudScaled)
                        {
                            rect.localScale *= PortraitHudScale;
                            hudScaled = true;
                        }
                        break;
                    case "SkillBar":
                        // Kapatılmaz: tuşlar durumunu ondan okuyor; görünmez ve düzende yer kaplamaz.
                        var group = Ensure<CanvasGroup>(rect);
                        group.alpha = 0f;
                        group.blocksRaycasts = false;
                        var element = Ensure<LayoutElement>(rect);
                        element.ignoreLayout = true;
                        rect.localScale = Vector3.zero;
                        break;
                    case "HudWings":
                    case "HudGlyphs":
                        rect.gameObject.SetActive(false);
                        break;
                    case "MenuBar":
                        // Telefonda envanter / harita / yetenek / ayarlar sol üstteki menü tuşunun altında açılır.
                        rect.gameObject.SetActive(false);
                        break;
                    case "RoomRules":
                        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, RulesBannerY);
                        break;
                }
            }
            if (panel == null)
                return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            var below = TopPanelPosition.y - panel.rect.height * panel.localScale.y - BelowPanelGap;
            foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == "UpgradeIcons")
                    rect.anchoredPosition = new Vector2(8f, below);
                else if (rect.name == "CurseLabel")
                    rect.anchoredPosition = new Vector2(8f, below - CurseBelowIcons);
            }
        }

        private static T Ensure<T>(Component owner) where T : Component
        {
            var existing = owner.GetComponent<T>();
            return existing != null ? existing : owner.gameObject.AddComponent<T>();
        }

        private static void MoveTo(RectTransform rect, Vector2 anchor, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(rect.pivot.x, anchor.y);
            rect.anchoredPosition = position;
        }

        /// <summary>Ebeveynini dolduran yazıyı ControlScale oranında küçültür (yine ebeveynini doldurur).</summary>
        private static void Shrink(RectTransform rect)
        {
            rect.localScale = Vector3.one * ControlScale;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = ((RectTransform)rect.parent).sizeDelta / ControlScale;
        }

        private static void Center(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static Image Circle(RectTransform parent, string name, float radius, Color color, bool ring = false)
        {
            var image = HudFactory.Icon(parent, name, ring ? RingSprite() : CircleSprite(), Vector2.one * radius * 2f);
            image.color = color;
            image.raycastTarget = false;
            Center(image.rectTransform);
            return image;
        }

        private const int CircleTexture = 64;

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
