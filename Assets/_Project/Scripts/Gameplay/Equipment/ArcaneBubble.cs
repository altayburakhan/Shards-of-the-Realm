using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Büyü Kalkanı (her yönden blok, EquipmentEffect.ArcaneBlockAll): blok tutulurken karakterin çevresinde mor, yarı saydam
    /// bir balon belirir; her yönden korunduğu görünsün. Açılırken hafif taşarak büyür, tutuldukça nefes alır, vuruş
    /// bloklanınca parlar, bırakınca söner. Balon kodla çizilen piksel dokudur (kenarı parlak, içi soluk, üstte parıltı).
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class ArcaneBubble : MonoBehaviour
    {
        public const float Diameter = 1.9f;
        public const float OpenSeconds = 0.14f;
        public const float CloseSeconds = 0.18f;
        public const float FlashSeconds = 0.25f;
        public const int SortingOrder = 9;
        private const int TexturePixels = 40;
        private static readonly Color Fill = new Color(0.62f, 0.34f, 1f, 0.11f);
        private static readonly Color Rim = new Color(0.82f, 0.6f, 1f, 0.85f);
        private static readonly Color Shine = new Color(1f, 0.92f, 1f, 0.9f);

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Material material;

        private PlayerCombat combat;
        private PlayerEquipment equipment;
        private SpriteRenderer bubble;
        private float open;
        private float flashUntil = float.NegativeInfinity;

        public bool IsShown => bubble != null && bubble.enabled;
        public float Openness => open;

        public void Configure(SpriteRenderer bodyRenderer, Material unlitMaterial)
        {
            body = bodyRenderer;
            material = unlitMaterial;
        }

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            equipment = GetComponent<PlayerEquipment>();
        }

        private void OnEnable()
        {
            if (combat != null)
                combat.Blocked += OnBlocked;
        }

        private void OnDisable()
        {
            if (combat != null)
                combat.Blocked -= OnBlocked;
            if (bubble != null)
                bubble.enabled = false;
            open = 0f;
        }

        /// <summary>Balon görünmeli mi: Büyü Kalkanı takılı ve blok tutuluyor.</summary>
        public bool ShouldShow =>
            combat != null && combat.IsBlocking && equipment != null &&
            equipment.Effect(EquipmentEffect.ArcaneBlockAll) > 0f;

        private void OnBlocked(DamageInfo hit)
        {
            if (ShouldShow)
                flashUntil = Time.time + FlashSeconds;
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>Balonu bir adım ilerletir (testler de çağırır).</summary>
        public void Tick(float deltaTime)
        {
            var target = ShouldShow ? 1f : 0f;
            var speed = target > open ? 1f / OpenSeconds : 1f / CloseSeconds;
            open = Mathf.MoveTowards(open, target, deltaTime * speed);
            if (open <= 0f)
            {
                if (bubble != null)
                    bubble.enabled = false;
                return;
            }
            EnsureBubble();
            bubble.enabled = true;

            // Açılırken hafif taşar (1.1), sonra nefes alır.
            var pop = open < 1f ? Mathf.Sin(open * Mathf.PI * 0.5f) * (1f + 0.1f * Mathf.Sin(open * Mathf.PI)) : 1f;
            var breathe = 1f + 0.03f * Mathf.Sin(Time.time * 5f);
            bubble.transform.localScale = Vector3.one * (pop * breathe);
            var flash = Mathf.Clamp01((flashUntil - Time.time) / FlashSeconds);
            var alpha = Mathf.Lerp(0.75f, 1f, flash) * open;
            bubble.color = new Color(1f + flash * 0.4f, 1f + flash * 0.3f, 1f, alpha);
            if (body != null)
                bubble.transform.position = body.bounds.center;
        }

        private void EnsureBubble()
        {
            if (bubble != null)
                return;
            var go = new GameObject("ArcaneBubble");
            go.transform.SetParent(transform, false);
            bubble = go.AddComponent<SpriteRenderer>();
            bubble.sprite = BubbleSprite();
            bubble.sortingOrder = SortingOrder;
            if (body != null)
                bubble.sortingLayerID = body.sortingLayerID;
            if (material != null)
                bubble.sharedMaterial = material;
        }

        private static Sprite bubbleSprite;

        /// <summary>Piksel balon: soluk mor iç, iki piksellik parlak kenar, sol üstte parıltı yayı.</summary>
        public static Sprite BubbleSprite()
        {
            if (bubbleSprite != null)
                return bubbleSprite;
            const int size = TexturePixels;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "ArcaneBubble",
            };
            var center = (size - 1) / 2f;
            var radius = size / 2f - 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x - center;
                    var dy = y - center;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var color = Color.clear;
                    if (distance <= radius)
                    {
                        // İç: kenara doğru biraz koyulaşan soluk mor.
                        color = Fill;
                        color.a *= Mathf.Lerp(0.6f, 1.6f, distance / radius);
                        if (distance > radius - 2f)
                            color = Rim;
                        else if (distance > radius - 3f)
                            color = new Color(Rim.r, Rim.g, Rim.b, 0.35f);
                        // Parıltı: sol üstte (y yukarı) kenara yakın kısa bir yay.
                        var angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                        if (distance > radius - 5f && distance < radius - 3f && angle > 115f && angle < 155f)
                            color = Shine;
                    }
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();
            bubbleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / Diameter);
            bubbleSprite.name = "ArcaneBubble";
            return bubbleSprite;
        }
    }
}
