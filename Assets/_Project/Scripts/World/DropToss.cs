using System;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Düşmandan düşen ganimetin savrulması: ölüm yerinden yakındaki bir noktaya kavis çizerek uçar,
    /// yere değince küçük bir sekme yapar. Yere inene kadar (Landed) alınamaz.
    /// </summary>
    public class DropToss : MonoBehaviour
    {
        /// <summary>Sürenin bu kadarı ana kavis, kalanı sekme.</summary>
        public const float MainArcShare = 0.75f;
        /// <summary>Sekmenin yüksekliği, ana kavise oranla.</summary>
        public const float BounceShare = 0.25f;
        public const float DefaultDuration = 0.55f;
        public const float DefaultHeight = 0.8f;
        public const float DefaultDistance = 0.7f;

        private Vector3 from;
        private Vector3 to;
        private float duration;
        private float height;
        private float elapsed;

        /// <summary>Savrulma bitti (ya da hiç başlamadı).</summary>
        public bool Landed { get; private set; } = true;

        /// <summary>Kavisteki konum (t: 0 başlangıç, 1 iniş). Yatayda düz ilerler, dikeyde parabol + küçük sekme.</summary>
        public static Vector3 Position(Vector3 start, Vector3 end, float t, float arcHeight)
        {
            t = Mathf.Clamp01(t);
            float lift;
            float travel;
            if (t < MainArcShare)
            {
                var u = t / MainArcShare;
                lift = 4f * arcHeight * u * (1f - u);
                travel = u;
            }
            else
            {
                var u = (t - MainArcShare) / (1f - MainArcShare);
                lift = 4f * arcHeight * BounceShare * u * (1f - u);
                travel = 1f;
            }
            return Vector3.Lerp(start, end, travel) + new Vector3(0f, lift, 0f);
        }

        /// <summary>
        /// Ölüm yerinin çevresinde, yürünebilir (walkable) bir iniş noktası. Yön seed'den gelir (aynı düşman hep aynı yöne atar);
        /// o yön duvara düşerse sıradaki yönler denenir, hiçbiri olmazsa ölüm yerine düşer.
        /// </summary>
        public static Vector3 Landing(Vector3 origin, ulong seed, float distance, Func<Vector3, bool> walkable)
        {
            const int directions = 8;
            var first = new SeededRandom(seed).Range(0, directions);
            for (var i = 0; i < directions; i++)
            {
                var angle = (first + i) % directions * (360f / directions) * Mathf.Deg2Rad;
                var point = origin + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * distance;
                if (walkable == null || walkable(point))
                    return point;
            }
            return origin;
        }

        public void Begin(Vector3 start, Vector3 end, float seconds = DefaultDuration, float arcHeight = DefaultHeight)
        {
            from = start;
            to = end;
            duration = Mathf.Max(0.01f, seconds);
            height = arcHeight;
            elapsed = 0f;
            Landed = false;
            transform.position = start;
        }

        /// <summary>Savrulmayı ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Step(float deltaTime)
        {
            if (Landed)
                return;
            elapsed += deltaTime;
            var t = elapsed / duration;
            transform.position = Position(from, to, t, height);
            if (t >= 1f)
                Landed = true;
        }

        private void Update() => Step(Time.deltaTime);
    }
}
