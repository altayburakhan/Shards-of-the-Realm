using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda oyuncunun canı (SHA-148): arayüzde küre yerine karakterin tepesinde küçük piksel çubuk. Koyu çerçeve,
    /// kırmızı dolgu, azalan canın arkasında kısa süre duran açık iz; altında ince ikinci şerit (savaşçıda Gerilim altın,
    /// büyücüde Yankı camgöbeği, dolunca parlar). Dünyada çizilir, ışıktan etkilenmez, piksel ızgarasına oturur.
    /// MobileControls kurar; PC'de yoktur.
    /// </summary>
    public class PlayerOverheadBar : MonoBehaviour
    {
        /// <summary>Çubuğun iç genişliği ve satırları (sanat pikseli; SHA-197: 22x2+1 çok küçüktü).</summary>
        public const int InnerWidth = 30;
        public const int HealthRows = 4;
        public const int StripRows = 2;
        /// <summary>Kafanın üstünde bırakılan boşluk (sanat pikseli).</summary>
        public const int HeadGap = 3;
        /// <summary>Can azalınca iz bu kadar bekler, sonra bu hızla (oran/sn) iner.</summary>
        public const float TrailDelay = 0.35f;
        public const float TrailSpeed = 1.2f;
        public const int SortingOrder = 60;

        private static readonly Color FrameColor = new Color(0.07f, 0.04f, 0.06f, 0.95f);
        private static readonly Color EmptyColor = new Color(0.22f, 0.08f, 0.09f, 0.95f);
        private static readonly Color HealthColor = new Color(0.86f, 0.16f, 0.16f, 1f);
        private static readonly Color HealthLowColor = new Color(1f, 0.38f, 0.3f, 1f);
        private static readonly Color TrailColor = new Color(1f, 0.86f, 0.62f, 1f);
        private static readonly Color StripEmpty = new Color(0.12f, 0.1f, 0.12f, 0.95f);
        private static readonly Color GritColor = new Color(0.98f, 0.76f, 0.24f, 1f);
        private static readonly Color EchoColor = new Color(0.4f, 0.9f, 1f, 1f);

        private static Sprite pixel;

        private Transform player;
        private Health health;
        private PlayerGrit grit;
        private MageEcho echo;
        private SpriteRenderer body;
        private float unit;
        private float headHeight;
        private SpriteRenderer healthFill, trailFill, stripFill;
        private float trail = 1f;
        private float lastFraction = 1f;
        private float trailHoldUntil;

        /// <summary>Oyuncunun tepesine çubuğu kurar (zaten varsa bir daha kurmaz).</summary>
        public static PlayerOverheadBar Attach(GameObject playerObject)
        {
            if (playerObject == null)
                return null;
            foreach (var existing in FindObjectsByType<PlayerOverheadBar>(FindObjectsSortMode.None))
                if (existing.player == playerObject.transform)
                    return existing;
            var go = new GameObject(nameof(PlayerOverheadBar));
            var bar = go.AddComponent<PlayerOverheadBar>();
            bar.Build(playerObject);
            return bar;
        }

        private static Sprite Pixel()
        {
            if (pixel != null)
                return pixel;
            var texture = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return pixel = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0f, 0f), 1f);
        }

        private void Build(GameObject playerObject)
        {
            player = playerObject.transform;
            health = playerObject.GetComponent<Health>();
            grit = playerObject.GetComponent<PlayerGrit>();
            echo = playerObject.GetComponent<MageEcho>();
            body = playerObject.GetComponentInChildren<SpriteRenderer>();
            var ppu = body != null && body.sprite != null ? body.sprite.pixelsPerUnit : 32f;
            unit = 1f / ppu;
            // Kafa yüksekliği bir kez okunur: kareler değişince çubuk zıplamasın.
            headHeight = body != null && body.sprite != null
                ? body.sprite.bounds.max.y * Mathf.Abs(body.transform.lossyScale.y) + (body.transform.position.y - player.position.y)
                : 1f;

            var caster = playerObject.GetComponent<MageCasting>();
            var material = caster != null && caster.GlowMaterial != null ? caster.GlowMaterial : UnlitMaterial();
            var height = HealthRows + StripRows;
            Block("Frame", -1, -1, InnerWidth + 2, height + 2, FrameColor, 0, material);
            Block("Empty", 0, StripRows, InnerWidth, HealthRows, EmptyColor, 1, material);
            trailFill = Block("Trail", 0, StripRows, InnerWidth, HealthRows, TrailColor, 2, material);
            healthFill = Block("Health", 0, StripRows, InnerWidth, HealthRows, HealthColor, 3, material);
            Block("StripEmpty", 0, 0, InnerWidth, StripRows, StripEmpty, 1, material);
            stripFill = Block("Strip", 0, 0, InnerWidth, StripRows, GritColor, 2, material);
            LateUpdate();
        }

        private static Material UnlitMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            return shader != null ? new Material(shader) : null;
        }

        /// <summary>Sol alt köşesi (x, y) piksel olan w x h piksellik dikdörtgen; çubuğun ortası 0.</summary>
        private SpriteRenderer Block(string name, int x, int y, int w, int h, Color color, int order, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3((x - InnerWidth * 0.5f) * unit, y * unit, 0f);
            go.transform.localScale = new Vector3(w * unit, h * unit, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Pixel();
            renderer.color = color;
            if (material != null)
                renderer.sharedMaterial = material;
            if (body != null)
                renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = SortingOrder + order;
            return renderer;
        }

        private void LateUpdate()
        {
            if (player == null)
            {
                Destroy(gameObject);
                return;
            }
            // Piksel ızgarasına oturt: kamera piksel kamera, yarım piksel titremesin.
            var target = (Vector2)player.position + new Vector2(0f, headHeight + HeadGap * unit);
            target.x = Mathf.Round(target.x / unit) * unit;
            target.y = Mathf.Round(target.y / unit) * unit;
            transform.position = new Vector3(target.x, target.y, 0f);

            var visible = health != null && !health.IsDead && player.gameObject.activeInHierarchy;
            SetVisible(visible);
            if (!visible)
                return;

            var fraction = health.Max > 0 ? Mathf.Clamp01((float)health.Current / health.Max) : 0f;
            if (fraction < lastFraction)
                trailHoldUntil = Time.time + TrailDelay;
            lastFraction = fraction;
            if (fraction >= trail)
                trail = fraction;
            else if (Time.time >= trailHoldUntil)
                trail = Mathf.Max(fraction, trail - TrailSpeed * Time.deltaTime);
            SetWidth(healthFill, fraction);
            SetWidth(trailFill, trail);
            healthFill.color = fraction <= LowHealthEdges.LowFraction
                ? Color.Lerp(HealthColor, HealthLowColor, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * LowHealthEdges.PulseSpeed))
                : HealthColor;

            // İkinci şerit: büyücüde Yankı, savaşçıda Gerilim; ikisi de yoksa boş kalır.
            var mage = echo != null && echo.isActiveAndEnabled;
            var strip = mage ? echo.Fraction : grit != null && grit.isActiveAndEnabled ? grit.Fraction : 0f;
            var full = strip >= 0.999f;
            var color = mage ? EchoColor : GritColor;
            if (full)
                color = Color.Lerp(color, Color.white, 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f));
            stripFill.color = color;
            SetWidth(stripFill, strip);
        }

        private bool shown = true;

        private void SetVisible(bool visible)
        {
            if (shown == visible)
                return;
            shown = visible;
            foreach (Transform child in transform)
                child.gameObject.SetActive(visible);
        }

        /// <summary>Dolguyu orana göre tam piksel genişliğe ayarlar (soldan dolar).</summary>
        private void SetWidth(SpriteRenderer fill, float fraction)
        {
            var pixels = Mathf.Clamp(Mathf.CeilToInt(fraction * InnerWidth - 0.001f), 0, InnerWidth);
            var scale = fill.transform.localScale;
            scale.x = pixels * unit;
            fill.transform.localScale = scale;
            fill.enabled = pixels > 0;
        }
    }
}
