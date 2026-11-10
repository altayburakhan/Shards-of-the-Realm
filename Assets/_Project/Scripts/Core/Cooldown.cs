using UnityEngine;

namespace ShardsOfTheRealm.Core
{
    /// <summary>
    /// Bekleme süresi sayacı. Zamanı dışarıdan alır, böylece testlerde saat ileri sarılabilir.
    /// </summary>
    public class Cooldown
    {
        private float readyAt = float.NegativeInfinity;

        public Cooldown(float duration)
        {
            Duration = Mathf.Max(0f, duration);
        }

        public float Duration { get; }

        public bool IsReady(float now) => now >= readyAt;

        public float Remaining(float now) => Mathf.Max(0f, readyAt - now);

        /// <summary>Hazırsa kullanır ve true döner; değilse hiçbir şey yapmaz.</summary>
        public bool TryUse(float now)
        {
            if (!IsReady(now))
                return false;

            readyAt = now + Duration;
            return true;
        }

        public void Reset() => readyAt = float.NegativeInfinity;

        /// <summary>Kalan bekleme süresini seconds kadar kısaltır.</summary>
        public void Shorten(float seconds) => readyAt -= Mathf.Max(0f, seconds);

        /// <summary>Kalan bekleme süresini seconds kadar uzatır (ör. büyücünün çok elementli büyüsü).</summary>
        public void Delay(float seconds) => readyAt += Mathf.Max(0f, seconds);

        /// <summary>Bekleme süresi değişirken kalan süreyi taşır (yeni süreden uzun olamaz).</summary>
        public void CarryRemaining(Cooldown previous, float now)
        {
            if (previous != null)
                readyAt = now + Mathf.Min(previous.Remaining(now), Duration);
        }
    }
}
