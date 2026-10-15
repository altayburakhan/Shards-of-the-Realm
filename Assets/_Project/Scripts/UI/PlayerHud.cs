using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sol üstte oyuncunun canını gösterir.
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private Health target;
        [SerializeField] private Text healthLabel;

        public string HealthText => healthLabel != null ? healthLabel.text : string.Empty;

        public static string FormatHealth(int current, int max) => $"HP {current}/{max}";

        public void Bind(Health health, Text label)
        {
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
        }
    }
}
