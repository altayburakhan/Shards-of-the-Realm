using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Yerde süren zehirli spor bulutu (Spor Mantarı ölünce, SHA-274): Seconds boyunca Radius içindeki oyuncu tarafını
    /// (oyuncu, yoldaşlar) her TickSeconds'ta zehirler; düşmanlara dokunmaz. Görünüşü yeşil, yavaşça dönen ve sönen bir
    /// halka ile içinde kabaran duman kareleri. Oyuncunun bulutu (Spor Patlaması, SHA-286; SpawnFriendly) tersine yalnız
    /// düşmanları zehirler ve altın-yeşildir (düşman bulutunun yeşili tehlike demek).
    /// </summary>
    public class SporeCloud : MonoBehaviour
    {
        public const float Radius = 1.3f;
        public const float Seconds = 3.5f;
        public const float TickSeconds = 0.5f;
        /// <summary>Bir dokunuşta zehrin süresi (bulutta kaldıkça tazelenir).</summary>
        public const float PoisonSeconds = 1.5f;
        private const float PuffFps = 8f;
        private static readonly Color CloudColor = new Color(0.45f, 0.85f, 0.35f, 0.32f);
        private static readonly Color PuffTint = new Color(0.6f, 1f, 0.5f, 0.85f);
        private static readonly Color FriendlyCloudColor = new Color(0.95f, 0.85f, 0.35f, 0.3f);
        private static readonly Color FriendlyPuffTint = new Color(1f, 0.92f, 0.5f, 0.8f);

        private bool friendly;

        /// <summary>Sahnedeki oyuncu bulutlarının sayısı (Spor Patlaması sınırı için).</summary>
        public static int LiveFriendly { get; private set; }
        private float radius = Radius;
        private Color cloudColor = CloudColor;
        private Color puffTint = PuffTint;
        private static readonly Collider2D[] Hits = new Collider2D[32];

        private int tickDamage;
        private GameObject source;
        private float startTime;
        private float nextTick;
        private SpriteRenderer ring;
        private SpriteRenderer puff;
        private Sprite[] puffFrames;

        /// <summary>Bulutu kurar (kendi nesnesi; kaynak ölse de sürer).</summary>
        public static SporeCloud Spawn(Vector3 position, int tickDamage, GameObject source, Sprite[] puffFrames, Material material) =>
            Spawn(position, tickDamage, source, puffFrames, material, false, Radius);

        /// <summary>Oyuncunun bulutu: düşmanları zehirler, altın-yeşil; radius yarıçap.</summary>
        public static SporeCloud SpawnFriendly(Vector3 position, int tickDamage, GameObject source, Sprite[] puffFrames,
            Material material, float radius) =>
            Spawn(position, tickDamage, source, puffFrames, material, true, radius);

        private static SporeCloud Spawn(Vector3 position, int tickDamage, GameObject source, Sprite[] puffFrames,
            Material material, bool friendly, float radius)
        {
            var go = new GameObject("SporeCloud");
            go.transform.position = position;
            var cloud = go.AddComponent<SporeCloud>();
            cloud.tickDamage = Mathf.Max(1, tickDamage);
            cloud.source = source;
            cloud.puffFrames = puffFrames ?? new Sprite[0];
            cloud.startTime = Time.time;
            cloud.nextTick = Time.time + 0.15f;
            cloud.friendly = friendly;
            if (friendly)
                LiveFriendly++;
            cloud.radius = Mathf.Max(0.3f, radius);
            cloud.cloudColor = friendly ? FriendlyCloudColor : CloudColor;
            cloud.puffTint = friendly ? FriendlyPuffTint : PuffTint;

            cloud.ring = new GameObject("Ring").AddComponent<SpriteRenderer>();
            cloud.ring.transform.SetParent(go.transform, false);
            cloud.ring.sprite = TelegraphShapes.Circle;
            cloud.ring.color = cloud.cloudColor;
            cloud.ring.sortingOrder = 2;
            cloud.ring.transform.localScale = Vector3.one * cloud.radius * 2f;

            if (cloud.puffFrames.Length > 0)
            {
                cloud.puff = new GameObject("Puff").AddComponent<SpriteRenderer>();
                cloud.puff.transform.SetParent(go.transform, false);
                cloud.puff.sprite = cloud.puffFrames[0];
                cloud.puff.color = cloud.puffTint;
                cloud.puff.sortingOrder = Equipment.EquipmentVfx.SortingOrder;
                if (material != null)
                    cloud.puff.sharedMaterial = material;
                var size = cloud.puffFrames[0].bounds.size;
                if (size.x > 0f)
                    cloud.puff.transform.localScale = Vector3.one * (cloud.radius * 2f / Mathf.Max(size.x, size.y));
            }
            return cloud;
        }

        private void OnDestroy()
        {
            if (friendly)
                LiveFriendly = Mathf.Max(0, LiveFriendly - 1);
        }

        private void Update()
        {
            var age = Time.time - startTime;
            if (age >= Seconds)
            {
                Destroy(gameObject);
                return;
            }
            // Son saniyede söner.
            var fade = Mathf.Clamp01((Seconds - age) / 1f);
            var color = cloudColor;
            color.a *= fade * (0.85f + 0.15f * Mathf.Sin(age * 6f));
            ring.color = color;
            ring.transform.localRotation = Quaternion.Euler(0f, 0f, age * 20f);
            if (puff != null)
            {
                puff.sprite = puffFrames[(int)(age * PuffFps) % puffFrames.Length];
                var tint = puffTint;
                tint.a *= fade;
                puff.color = tint;
            }

            if (Time.time < nextTick)
                return;
            nextTick = Time.time + TickSeconds;
            var count = Physics2D.OverlapCircleNonAlloc(transform.position, radius, Hits);
            for (var i = 0; i < count; i++)
            {
                var target = Hits[i] != null ? Hits[i].GetComponentInParent<Health>() : null;
                if (target == null || target.IsDead || (target.Faction == Faction.Enemy) != friendly)
                    continue;
                if (!target.TryGetComponent(out Poison poison))
                    poison = target.gameObject.AddComponent<Poison>();
                poison.Apply(PoisonSeconds, tickDamage, TickSeconds, source != null ? source : gameObject);
            }
        }
    }
}
