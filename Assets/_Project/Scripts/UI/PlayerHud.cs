using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyuncunun canını gösterir (HUD panelinin üst kenarındaki oluk): kırmızı dolum ve üstünde "Can 80/100".
    /// Geçici kalkan puanı varsa (Hiçlik takımı) yanında "+6" yazar.
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private Health target;
        [SerializeField] private Text healthLabel;
        [Tooltip("Can çubuğunun dolan kısmı (boşsa yalnızca yazı).")]
        [SerializeField] private RectTransform fill;
        private Gameplay.Equipment.EquipmentEffects effects;
        private int shownShield = -1;

        public string HealthText => healthLabel != null ? healthLabel.text : string.Empty;
        public bool HasBar => fill != null;
        /// <summary>Çubuğun dolu oranı (0..1).</summary>
        public float BarFraction => fill != null ? fill.anchorMax.x : 0f;

        public static string FormatHealth(int current, int max, int shield = 0) =>
            shield > 0
                ? Core.Localization.Loc.Format("hud.health_shield", current, max, shield)
                : Core.Localization.Loc.Format("hud.health", current, max);

        public void Bind(Health health, Text label, RectTransform barFill = null)
        {
            fill = barFill;
            if (isActiveAndEnabled && target != null)
                target.Changed -= OnChanged;

            target = health;
            healthLabel = label;

            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable()
        {
            if (target != null)
                target.Changed -= OnChanged;
        }

        private void Subscribe()
        {
            if (target == null)
                return;

            target.Changed += OnChanged;
            effects = target.GetComponent<Gameplay.Equipment.EquipmentEffects>();
            OnChanged(target.Current, target.Max);
        }

        private int Shield => effects != null ? effects.ShieldPoints : 0;

        // Geçici kalkan süreyle biter: değişince yazı yenilenir.
        private void Update()
        {
            if (target != null && Shield != shownShield)
                OnChanged(target.Current, target.Max);
        }

        private void OnChanged(int current, int max)
        {
            shownShield = Shield;
            if (healthLabel != null)
                healthLabel.text = FormatHealth(current, max, shownShield);
            if (fill != null)
                HudFactory.SetFill(fill, max > 0 ? (float)current / max : 0f, false);
        }
    }
}
