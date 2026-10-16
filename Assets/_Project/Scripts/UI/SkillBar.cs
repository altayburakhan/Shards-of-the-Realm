using System.Globalization;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Alt ortada yetenek çubuğu: Kılıç, Kalkan, Kalkan Darbesi, Yuvarlanma. Her kutuda ikon ve tuşu var;
    /// bekleme süresinde koyu katman yukarıdan aşağı boşalır ve kalan saniye yazar. Kalkan tutulurken kutu parlar.
    /// </summary>
    public class SkillBar : MonoBehaviour
    {
        public const int SlotCount = 4;
        public const int Sword = 0, Shield = 1, Bash = 2, Dodge = 3;
        public static readonly string[] Keys = { "LMB", "RMB", "+LMB", "SPC" };
        public static readonly string[] Names = { "Kılıç", "Kalkan", "Kalkan Darbesi", "Yuvarlanma" };

        private const float SlotSize = 26f;
        private const float Gap = 8f;
        /// <summary>Bundan kısa beklemelerde saniye yazılmaz (kılıcın 0.35 sn'si yanıp sönmesin).</summary>
        private const float MinCooldownForText = 1f;

        private static readonly Color ActiveBorder = new Color(1f, 0.85f, 0.4f);
        /// <summary>Kalkan tutulmuyorken Kalkan Darbesi ikonu soluk durur (kullanılamaz).</summary>
        private static readonly Color UnavailableIcon = new Color(1f, 1f, 1f, 0.35f);

        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerDodge dodge;
        [SerializeField] private RectTransform[] overlays = new RectTransform[0];
        [SerializeField] private Text[] timers = new Text[0];
        [SerializeField] private Image[] borders = new Image[0];
        [SerializeField] private Image[] iconImages = new Image[0];

        public int BuiltSlots => overlays.Length;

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

        public void Bind(PlayerCombat playerCombat, PlayerDodge playerDodge, Font font, Sprite[] icons)
        {
            combat = playerCombat;
            dodge = playerDodge;
            Build(font, icons);
        }

        private void Build(Font font, Sprite[] icons)
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            overlays = new RectTransform[SlotCount];
            timers = new Text[SlotCount];
            borders = new Image[SlotCount];
            iconImages = new Image[SlotCount];
            var width = SlotCount * SlotSize + (SlotCount - 1) * Gap;

            for (var i = 0; i < SlotCount; i++)
            {
                var x = -width / 2f + SlotSize / 2f + i * (SlotSize + Gap);
                var slot = HudFactory.Rect(transform, "Slot_" + Names[i], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SlotSize, SlotSize));
                slot.anchoredPosition = new Vector2(x, 0f);

                borders[i] = HudFactory.Fill(slot, "Border", HudFactory.Border);
                HudFactory.Fill(slot, "Background", HudFactory.Panel, 1f);
                var sprite = icons != null && i < icons.Length ? icons[i] : null;
                iconImages[i] = HudFactory.Icon(slot, "Icon", sprite, new Vector2(16f, 16f));

                var overlay = HudFactory.Fill(slot, "Cooldown", HudFactory.Dim, 1f);
                overlays[i] = overlay.rectTransform;
                HudFactory.SetFill(overlays[i], 0f, true);

                timers[i] = HudFactory.Label(slot, "Timer", font, 8, TextAnchor.MiddleCenter, Color.white);
                Stretch(timers[i].rectTransform);

                var key = HudFactory.Label(slot, "Key", font, 8, TextAnchor.UpperCenter, HudFactory.KeyText);
                var keyRect = key.rectTransform;
                keyRect.anchorMin = keyRect.anchorMax = new Vector2(0.5f, 0f);
                keyRect.pivot = new Vector2(0.5f, 1f);
                keyRect.anchoredPosition = new Vector2(0f, -2f);
                keyRect.sizeDelta = new Vector2(SlotSize + Gap, 10f);
                key.text = Keys[i];
            }
        }

        private void Update()
        {
            if (combat != null)
            {
                Show(Sword, combat.AttackCooldownRemaining, combat.AttackCooldownSeconds);
                Show(Bash, combat.BashCooldownRemaining, combat.BashCooldownSeconds);
                SetActive(Shield, combat.IsBlocking);
                SetActive(Sword, combat.IsSwinging);
                if (Bash < iconImages.Length && iconImages[Bash] != null)
                    iconImages[Bash].color = combat.IsBlocking ? Color.white : UnavailableIcon;
            }
            if (dodge != null)
            {
                Show(Dodge, dodge.CooldownRemaining, dodge.CooldownSeconds);
                SetActive(Dodge, dodge.IsDodging);
            }
        }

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
                borders[slot].color = active ? ActiveBorder : HudFactory.Border;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
