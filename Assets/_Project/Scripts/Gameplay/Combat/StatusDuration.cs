using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>Durum etkisinin türü (süre kısaltmaları için).</summary>
    public enum StatusKind
    {
        /// <summary>Süreli hasar: yanma, zehir, kanama, çürüme, hastalık.</summary>
        OverTime,
        /// <summary>Yavaşlatma (Chill).</summary>
        Slow,
        /// <summary>Sabitlenme (Root).</summary>
        Root,
        /// <summary>Sersemleme (Stagger).</summary>
        Stun,
    }

    /// <summary>Canlının üstündeki durum etkilerinin süresini değiştiren bileşen (ör. Pul takımı kısaltır).</summary>
    public interface IStatusDurationFilter
    {
        /// <summary>Sürenin çarpanı (1 = değişmez).</summary>
        float DurationScale(StatusKind kind);
    }

    public static class StatusDuration
    {
        /// <summary>Hedefin bu tür etkisinin süre çarpanı (süzgeçlerin çarpımı; yoksa 1).</summary>
        public static float Scale(Component target, StatusKind kind)
        {
            if (target == null)
                return 1f;
            var scale = 1f;
            foreach (var filter in target.GetComponents<IStatusDurationFilter>())
                scale *= Mathf.Max(0f, filter.DurationScale(kind));
            return scale;
        }
    }
}
