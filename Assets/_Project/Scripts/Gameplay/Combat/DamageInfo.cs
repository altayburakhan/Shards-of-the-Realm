using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    public enum Faction
    {
        Player,
        Enemy,
    }

    /// <summary>
    /// Bir vuruşun bilgisi. Direction: saldırandan hedefe doğru (hedefin savrulacağı yön).
    /// </summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly Vector2 Direction;
        public readonly float Knockback;
        public readonly GameObject Source;
        /// <summary>Kritik vuruş (hasar yazısı kırmızı ve büyük çıkar).</summary>
        public readonly bool IsCritical;

        public DamageInfo(int amount, Vector2 direction, float knockback = 0f, GameObject source = null, bool critical = false)
        {
            IsCritical = critical;
            Amount = Mathf.Max(0, amount);
            Direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.zero;
            Knockback = Mathf.Max(0f, knockback);
            Source = source;
        }

        public DamageInfo With(int amount, float knockback) => new DamageInfo(amount, Direction, knockback, Source, IsCritical);
    }
}
