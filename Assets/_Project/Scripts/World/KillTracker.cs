using System;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Bölümde kalan düşman sayısı. Hepsi ölünce Cleared bir kez yayılır (çıkış bununla açılır).
    /// </summary>
    public class KillTracker
    {
        public int Remaining { get; private set; }
        public bool IsCleared => Remaining == 0;

        public event Action<int> RemainingChanged;
        public event Action Cleared;

        public void Reset(int count)
        {
            Remaining = Math.Max(0, count);
            RemainingChanged?.Invoke(Remaining);
        }

        public void Kill()
        {
            if (Remaining == 0)
                return;

            Remaining--;
            RemainingChanged?.Invoke(Remaining);
            if (Remaining == 0)
                Cleared?.Invoke();
        }
    }
}
