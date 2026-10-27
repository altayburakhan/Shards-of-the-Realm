using System.Globalization;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// HUD panelinin ortasında yetenek çubuğu: Kılıç, Kalkan, Yuvarlanma, Özel (kılıcın Z yeteneği, ör. Buz Kılıcı'nın buz
    /// dalgası; yoksa boş) ve Kalkan Özel (kalkanın R yeteneği, ör. Meteorit Kalkan'ın duvarı; duvar dikiliyken kutu
    /// parlar). Her kutu bronz çerçeveli, ikonu içinde,
    /// tuşu altında; bekleme süresinde koyu katman yukarıdan aşağı boşalır ve kalan saniye yazar. Kullanılırken kutu parlar.
    /// Fare kutunun üstüne gelince yeteneğin ne yaptığı ve güncel değerleri (hasar, blok, bekleme) yazar.
    /// </summary>
    public class SkillBar : MonoBehaviour, IHudTipSource
    {
        public const int SlotCount = 5;
        public const int Sword = 0, Shield = 1, Dodge = 2, Special = 3, ShieldSpecial = 4;
        public static readonly string[] Keys = { "LMB", "RMB", "SPC", "Z", "R" };
        public static readonly string[] Names = { "Kılıç", "Kalkan", "Yuvarlanma", "Özel", "Kalkan Özel" };

        // Şerit eski genişliğinde (parşömenler ve ekipman varkenki gibi) dursun diye kutular büyük; 16 px simgeler
        // tam 2 kat (32) çizilir, pikseller keskin kalır.
        public const float SlotSize = 38f;
        private const float Gap = 26f;
        private const float IconSize = 32f;
        private const float KeyHeight = 10f;
        // Bekleme katmanı çerçevenin içinde kalsın.
        private const float FrameInset = 3f;
        /// <summary>Bundan kısa beklemelerde saniye yazılmaz (kılıcın 0.35 sn'si yanıp sönmesin).</summary>
        private const float MinCooldownForText = 1f;

        private static readonly Color ActiveBorder = new Color(1f, 0.85f, 0.4f);

        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerDodge dodge;
        [SerializeField] private PlayerInputReader input;
        private Gameplay.Equipment.EquipmentEffects effects;
        private ShieldWallPlacer wallPlacer;
        [SerializeField] private RectTransform[] overlays = new RectTransform[0];
        [SerializeField] private Text[] timers = new Text[0];
        [SerializeField] private Image[] borders = new Image[0];

        public int BuiltSlots => overlays.Length;

        /// <summary>Çubuğun kapladığı alan: kutular ve altlarındaki tuş yazıları.</summary>
        public static Vector2 Size => new Vector2(SlotCount * SlotSize + (SlotCount - 1) * Gap, SlotSize + KeyHeight);

        /// <summary>Koyu katmanın oranı: 1 = yeni kullanıldı, 0 = hazır.</summary>
        public static float CooldownFill(float remaining, float total) =>
            total <= 0f ? 0f : Mathf.Clamp01(remaining / total);

        /// <summary>"2.4" (10 sn üstü "12"); neredeyse hazırsa boş.</summary>
        public static string FormatCooldown(float remaining)
        {
            if (remaining < 0.05f)
                return string.Empty;
            return remaining >= 10f
                ? Mathf.CeilToInt(remaining).ToString(CultureInfo.InvariantCulture)
                : remaining.ToString("0.0", CultureInfo.InvariantCulture);
        }

        public void Bind(PlayerCombat playerCombat, PlayerDodge playerDodge, Font font, Sprite[] icons, Sprite frame,
            HudTooltip tooltip = null)
        {
            combat = playerCombat;
            dodge = playerDodge;
            input = playerCombat != null ? playerCombat.GetComponent<PlayerInputReader>() : null;
            Build(font, icons, frame, tooltip);
        }

        /// <summary>Yeteneğin açıklaması: tuşu, ne yaptığı ve güncel değerleri.</summary>
        public string TipFor(int index)
        {
            switch (index)
            {
                case Sword:
                    return HudTooltip.Format(Names[Sword], "Sol tık: nişana savurur" + (combat == null ? string.Empty :
                        $"\nHasar {Number(combat.AttackDamage)}\nBekleme {Number(combat.AttackCooldownSeconds)} sn"));
                case Shield:
                    return HudTooltip.Format(Names[Shield], "Sağ tık basılı:\nönden gelen vuruşu bloklar" + (combat == null ? string.Empty :
                        $"\nBloklanan hasar -%{Mathf.RoundToInt(combat.BlockReduction * 100f)}"));
                case Dodge:
                    return HudTooltip.Format(Names[Dodge], "Boşluk: hareket yönüne takla\nkısa bir an hasar almaz" + (dodge == null ? string.Empty :
                        $"\nBekleme {Number(dodge.CooldownSeconds)} sn"));
                case Special:
                    var special = Effects != null ? Effects.SpecialDescription : null;
                    return HudTooltip.Format(Names[Special], special != null
                        ? "Z: " + special
                        : "Z: kılıcın özel yeteneği\n(takılı eşyada yok)");
                case ShieldSpecial:
                    return HudTooltip.Format(Names[ShieldSpecial], ShieldSpecialText());
                default:
                    return string.Empty;
            }
        }

        private string ShieldSpecialText()
        {
            if (WallPlacer != null && WallPlacer.Wall != null)
                return "R: dikili duvarı geri alır\n(kalkan ele döner)";
            if (WallPlacer != null && WallPlacer.CanPlace)
                return $"R: kalkanı önüne duvar olarak diker\nGenişlik {Number(WallPlacer.DesiredWidth)} birim";
            return "R: kalkanın özel yeteneği\n(takılı eşyada yok)";
        }

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private void Build(Font font, Sprite[] icons, Sprite frame, HudTooltip tooltip)
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            overlays = new RectTransform[SlotCount];
            timers = new Text[SlotCount];
            borders = new Image[SlotCount];
            var width = Size.x;
            ((RectTransform)transform).sizeDelta = Size;

            for (var i = 0; i < SlotCount; i++)
            {
                var x = -width / 2f + SlotSize / 2f + i * (SlotSize + Gap);
                var slot = HudFactory.Rect(transform, "Slot_" + Names[i], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SlotSize, SlotSize));
                // Kutular üstte, tuş yazıları altta.
                slot.anchoredPosition = new Vector2(x, KeyHeight / 2f);

                borders[i] = HudFactory.Sliced(slot, "Frame", frame);
                // Kutunun tamamı fareyi yakalar.
                borders[i].raycastTarget = true;
                slot.gameObject.AddComponent<HudHoverTip>().Bind(tooltip, this, i);
                var sprite = icons != null && i < icons.Length ? icons[i] : null;
                // Simgesi olmayan kutu (Özel, yetenek yokken) boş görünür; beyaz kare çizilmez.
                HudFactory.Icon(slot, "Icon", sprite, new Vector2(IconSize, IconSize)).enabled = sprite != null;

                var overlay = HudFactory.Fill(slot, "Cooldown", HudFactory.Dim, FrameInset);
                overlays[i] = overlay.rectTransform;
                HudFactory.SetFill(overlays[i], 0f, true);

                timers[i] = HudFactory.Label(slot, "Timer", font, 8, TextAnchor.MiddleCenter, Color.white);
                Stretch(timers[i].rectTransform);

                var key = HudFactory.Label(slot, "Key", font, 8, TextAnchor.UpperCenter, HudFactory.KeyText);
                var keyRect = key.rectTransform;
                keyRect.anchorMin = keyRect.anchorMax = new Vector2(0.5f, 0f);
                keyRect.pivot = new Vector2(0.5f, 1f);
                keyRect.anchoredPosition = new Vector2(0f, -1f);
                keyRect.sizeDelta = new Vector2(SlotSize + Gap, 10f);
                key.text = Keys[i];
            }
        }

        private void Update()
        {
            if (combat != null)
            {
                Show(Sword, combat.AttackCooldownRemaining, combat.AttackCooldownSeconds);
                SetActive(Shield, combat.IsBlocking);
                SetActive(Sword, combat.IsSwinging);
            }
            if (dodge != null)
            {
                Show(Dodge, dodge.CooldownRemaining, dodge.CooldownSeconds);
                SetActive(Dodge, dodge.IsDodging);
            }
            if (input != null)
                SetActive(Special, input.IsSpecialPressed);
            if (Effects != null)
                Show(Special, Effects.SpecialCooldownRemaining, Effects.SpecialCooldownSeconds);
            if (WallPlacer != null)
                SetActive(ShieldSpecial, WallPlacer.Wall != null);
        }

        private ShieldWallPlacer WallPlacer =>
            wallPlacer != null || combat == null ? wallPlacer : wallPlacer = combat.GetComponent<ShieldWallPlacer>();

        private Gameplay.Equipment.EquipmentEffects Effects =>
            effects != null || combat == null ? effects : effects = combat.GetComponent<Gameplay.Equipment.EquipmentEffects>();

        private void Show(int slot, float remaining, float total)
        {
            if (slot >= overlays.Length || overlays[slot] == null)
                return;
            HudFactory.SetFill(overlays[slot], CooldownFill(remaining, total), true);
            timers[slot].text = total >= MinCooldownForText ? FormatCooldown(remaining) : string.Empty;
        }

        private void SetActive(int slot, bool active)
        {
            if (slot < borders.Length && borders[slot] != null)
                borders[slot].color = active ? ActiveBorder : Color.white;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
