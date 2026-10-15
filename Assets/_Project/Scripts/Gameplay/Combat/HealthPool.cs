using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Can hesabı. Unity'den bağımsız; Health bileşeni bunu kullanır.
    /// </summary>
    public class HealthPool
    {
        public HealthPool(int max)
        {
            Max = Mathf.Max(1, max);
            Current = Max;
        }

        public int Max { get; private set; }
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;

        /// <summary>Gerçekte düşülen hasarı döner (canın altına inmez).</summary>
        public int TakeDamage(int amount)
        {
            if (IsDead || amount <= 0)
                return 0;

            var dealt = Mathf.Min(amount, Current);
            Current -= dealt;
            return dealt;
        }

        /// <summary>Gerçekte iyileşen miktarı döner (maksimumu aşmaz, ölüyü diriltmez).</summary>
        public int Heal(int amount)
        {
            if (IsDead || amount <= 0)
                return 0;

            var healed = Mathf.Min(amount, Max - Current);
            Current += healed;
            return healed;
        }
    }
}
