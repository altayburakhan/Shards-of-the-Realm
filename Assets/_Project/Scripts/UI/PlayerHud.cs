using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyuncunun canını gösterir (HUD panelinin üst kenarındaki oluk): kırmızı dolum ve üstünde "HP 80/100".
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private Health target;
        [SerializeField] private Text healthLabel;
        [Tooltip("Can çubuğunun dolan kısmı (boşsa yalnızca yazı).")]
        [SerializeField] private RectTransform fill;

        public string HealthText => healthLabel != null ? healthLabel.text : string.Empty;
        public bool HasBar => fill != null;
        /// <summary>Çubuğun dolu oranı (0..1).</summary>
        public float BarFraction => fill != null ? fill.anchorMax.x : 0f;

        public static string FormatHealth(int current, int max) => $"HP {current}/{max}";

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
            OnChanged(target.Current, target.Max);
        }

        private void OnChanged(int current, int max)
        {
            if (healthLabel != null)
                healthLabel.text = FormatHealth(current, max);
            if (fill != null)
                HudFactory.SetFill(fill, max > 0 ? (float)current / max : 0f, false);
        }
    }
}
