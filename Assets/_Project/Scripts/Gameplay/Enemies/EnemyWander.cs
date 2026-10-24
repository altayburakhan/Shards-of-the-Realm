using System;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Oyuncuyu fark etmemiş düşmanın boş boş dolaşması: biraz bekler, evinin (durduğu yerin) çevresinde rastgele bir
    /// noktaya yürür, varınca (ya da takılıp süre dolunca) yine bekler. Yürünemeyen noktayı (duvar, çukur) seçmez.
    /// Unity'den bağımsız; zaman, konum ve "buraya yürünür mü" dışarıdan verilir.
    /// </summary>
    public class EnemyWander
    {
        /// <summary>Evinden en fazla bu kadar uzaklaşır.</summary>
        public const float Radius = 2.5f;
        /// <summary>Kovalama hızının bu kadarıyla yürür.</summary>
        public const float SpeedFraction = 0.4f;
        public const float MinPause = 1f;
        public const float MaxPause = 3f;
        /// <summary>Bir hedefe bundan uzun yürümez (takılırsa vazgeçer).</summary>
        public const float MaxWalkSeconds = 3f;
        /// <summary>Hedef bu kadar yakınsa yürümeye değmez.</summary>
        public const float MinStep = 0.8f;
        public const float ArriveDistance = 0.1f;
        private const int Tries = 6;

        private readonly System.Random random;
        private Vector2? target;
        private float until;

        public EnemyWander(Vector2 home, int seed, float now = 0f)
        {
            Home = home;
            random = new System.Random(seed);
            // Düşmanlar aynı anda yola çıkmasın.
            until = now + (float)random.NextDouble() * MaxPause;
        }

        public Vector2 Home { get; private set; }

        public bool IsWalking => target.HasValue;

        /// <summary>Bir adım düşünür; yürüme yönünü (birim vektör) ya da duracaksa sıfır döner.</summary>
        public Vector2 Tick(float now, Vector2 position, Func<Vector2, Vector2, bool> canWalk)
        {
            if (target.HasValue)
            {
                var toTarget = target.Value - position;
                if (toTarget.magnitude > ArriveDistance && now < until)
                    return toTarget.normalized;
                Pause(now);
                return Vector2.zero;
            }

            if (now < until)
                return Vector2.zero;

            for (var i = 0; i < Tries; i++)
            {
                var angle = (float)(random.NextDouble() * Math.PI * 2.0);
                var distance = Radius * Mathf.Sqrt((float)random.NextDouble());
                var point = Home + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                if ((point - position).magnitude < MinStep || (canWalk != null && !canWalk(position, point)))
                    continue;

                target = point;
                until = now + MaxWalkSeconds;
                return (point - position).normalized;
            }

            Pause(now);
            return Vector2.zero;
        }

        /// <summary>Yeni bir yerde dolaşmaya baştan başlar (ör. kovalamayı bırakınca bulunduğu yer yeni evi olur).</summary>
        public void Restart(Vector2 home, float now)
        {
            Home = home;
            Pause(now);
        }

        private void Pause(float now)
        {
            target = null;
            until = now + MinPause + (float)random.NextDouble() * (MaxPause - MinPause);
        }
    }
}
