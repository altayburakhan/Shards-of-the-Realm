using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Uçan nesnenin arkasında hayalet kopyalar (SHA-260, Kalkan Fırlatma 3. seviye): kısa aralıklarla o anki görüntüsünün
    /// renkli bir kopyası bırakılır, kopya küçülerek söner. Nesne yok olunca kopyalar kendi sönüşlerini bitirir.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AfterimageTrail : MonoBehaviour
    {
        public const float IntervalSeconds = 0.035f;
        public const float LifeSeconds = 0.22f;
        public static readonly Color DefaultColor = new Color(1f, 0.84f, 0.38f, 0.5f);

        public Color Color { get; set; } = DefaultColor;
        /// <summary>Kopyaların malzemesi: siluet malzemesi verilirse kopya düz renkli parlar (yoksa görüntünün kendisi).</summary>
        public Material Material { get; set; }

        private SpriteRenderer source;
        private float nextAt;

        private void Awake() => source = GetComponent<SpriteRenderer>();

        private void LateUpdate()
        {
            if (source == null || source.sprite == null || Time.time < nextAt)
                return;
            nextAt = Time.time + IntervalSeconds;
            var go = new GameObject("Afterimage");
            go.transform.SetPositionAndRotation(transform.position, transform.rotation);
            go.transform.localScale = transform.lossyScale;
            var copy = go.AddComponent<SpriteRenderer>();
            copy.sprite = source.sprite;
            copy.sharedMaterial = Material != null ? Material : source.sharedMaterial;
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = source.sortingOrder - 1;
            copy.color = Color;
            go.AddComponent<Fade>().Life = LifeSeconds;
        }

        /// <summary>Kopyanın sönüşü: saydamlaşır ve biraz küçülür, sonra yok olur.</summary>
        private class Fade : MonoBehaviour
        {
            public float Life;
            private SpriteRenderer image;
            private Color start;
            private Vector3 scale;
            private float age;

            private void Awake()
            {
                image = GetComponent<SpriteRenderer>();
            }

            private void Start()
            {
                start = image.color;
                scale = transform.localScale;
            }

            private void Update()
            {
                age += Time.deltaTime;
                var k = 1f - age / Mathf.Max(0.01f, Life);
                if (k <= 0f)
                {
                    Destroy(gameObject);
                    return;
                }
                var c = start;
                c.a *= k;
                image.color = c;
                transform.localScale = scale * (0.75f + 0.25f * k);
            }
        }
    }
}
