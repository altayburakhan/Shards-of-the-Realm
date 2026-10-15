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

        /// <summary>
        /// Azami canı değiştirir. Artışta aradaki fark kadar iyileştirir (yükseltme hissedilsin);
        /// azalışta mevcut can yeni sınıra iner. Ölü kalır.
        /// </summary>
        public void SetMax(int newMax)
        {
            newMax = Mathf.Max(1, newMax);
            var increase = newMax - Max;
            Max = newMax;
            if (IsDead)
                return;
            if (increase > 0)
                Current += increase;
            Current = Mathf.Min(Current, Max);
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
