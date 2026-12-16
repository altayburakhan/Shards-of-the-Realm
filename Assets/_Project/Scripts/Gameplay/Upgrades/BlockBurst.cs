using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Kusursuz Blok 3. seviye patlaması (SHA-260): merkezde kısa, parlak sekiz kollu ışık; ondan şok dalgasının
    /// yarıçapına doğru genişleyip incelen altın halka. Kodla çizilir, kendini yok eder.
    /// </summary>
    public class BlockBurst : MonoBehaviour
    {
        public const float Seconds = 0.38f;
        public const float PixelsPerUnit = 52f;
        public static readonly Color RingColor = new Color(1f, 0.86f, 0.4f);
        public static readonly Color StarColor = new Color(1f, 0.97f, 0.8f);

        private SpriteRenderer ring;
        private SpriteRenderer star;
        private float radius;
        private float age;

        public static BlockBurst Spawn(Vector2 center, float radius, Material material)
        {
            var go = new GameObject(nameof(BlockBurst));
            go.transform.position = center;
            var burst = go.AddComponent<BlockBurst>();
            burst.radius = radius;
            burst.ring = MasteryArt.CreateRenderer("Ring", go.transform, Vector3.zero, MasteryArt.Ring(PixelsPerUnit), material);
            burst.star = MasteryArt.CreateRenderer("Star", go.transform, Vector3.zero, MasteryArt.Star(PixelsPerUnit), material);
            burst.ring.sortingOrder = 40;
            burst.star.sortingOrder = 41;
            burst.Tick(0f);
            return burst;
        }

        private void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            age += deltaTime;
            var t = Mathf.Clamp01(age / Seconds);
            if (age >= Seconds)
            {
                Destroy(gameObject);
                return;
            }
            // Halka: hızlı açılır (ease-out), sonuna doğru söner. Çizimin yarıçapı MasteryArt.RingRadius piksel.
            var ease = 1f - (1f - t) * (1f - t);
            var ringScale = Mathf.Lerp(0.25f, 1f, ease) * radius * PixelsPerUnit / MasteryArt.RingRadius;
            ring.transform.localScale = new Vector3(ringScale, ringScale, 1f);
            ring.color = new Color(RingColor.r, RingColor.g, RingColor.b, 0.85f * (1f - t));
            // Yıldız: ilk üçte birde parlar, büyür ve döner, sonra söner.
            var flash = t < 0.3f ? 1f : 1f - (t - 0.3f) / 0.7f;
            var starScale = 1.4f + 0.8f * ease;
            star.transform.localScale = new Vector3(starScale, starScale, 1f);
            star.transform.localRotation = Quaternion.Euler(0f, 0f, 25f * t);
            star.color = new Color(StarColor.r, StarColor.g, StarColor.b, 0.9f * Mathf.Clamp01(flash));
        }
    }

    public static partial class MasteryArt
    {
        /// <summary>Halkanın çizimdeki yarıçapı (piksel).</summary>
        public const int RingRadius = 30;

        private static Sprite ring;
        private static Sprite star;

        /// <summary>İnce halka (2-3 piksel kalınlık, dış kenar parlak).</summary>
        public static Sprite Ring(float ppu) => ring != null ? ring : ring = Draw(RingRadius * 2 + 4, ppu, (x, y) =>
        {
            var d = Mathf.Sqrt(x * x + y * y) - RingRadius;
            return d > 1f || d < -2.2f ? 0f : d > -0.6f ? 1f : 0.5f;
        });

        /// <summary>Sekiz kollu ışık: dört uzun (artı) ve dört kısa (çapraz) ışın, ortası dolu.</summary>
        public static Sprite Star(float ppu) => star != null ? star : star = Draw(29, ppu, (x, y) =>
        {
            var ax = Mathf.Abs(x);
            var ay = Mathf.Abs(y);
            var r = Mathf.Sqrt(x * x + y * y);
            if (r <= 2.5f)
                return 1f;
            if ((ax <= 0.8f && ay <= 13.5f) || (ay <= 0.8f && ax <= 13.5f))
                return r < 7f ? 1f : 0.6f;
            if (Mathf.Abs(ax - ay) <= 0.9f && r <= 7.5f)
                return r < 4.5f ? 0.9f : 0.5f;
            return 0f;
        });
    }
}
