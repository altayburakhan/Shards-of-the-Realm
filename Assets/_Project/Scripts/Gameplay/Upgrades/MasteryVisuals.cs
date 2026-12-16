using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Tier'lı yükseltmelerin son tier'ı alınınca karakterde görünen efektler (UpgradeDefinition.masteryVisual):
    /// Ağır Darbe savurma izinin içi kırmızı; Usta Savaşçı sağ eli (kılıç eli) ufak, soluk sarı bir ışık sarar;
    /// Kan Tutkusu karakteri siluetiyle saran, nefes alır gibi genişleyip daralan soluk kırmızı aura; Geniş Yelpaze etrafta
    /// dönen rüzgâr. Görseller kodla çizilir (MasteryArt), gerekince oluşturulur.
    /// </summary>
    [RequireComponent(typeof(PlayerUpgrades))]
    public partial class MasteryVisuals : MonoBehaviour
    {
        public const int WindStreakCount = 3;
        /// <summary>Aura: gövdenin 8 yöne kaydırılmış silueti, iç ve dış halka.</summary>
        public const int AuraCopyCount = 16;

        [Tooltip("Efektlerin malzemesi (ışıktan etkilenmesin diye unlit).")]
        [SerializeField] private Material glowMaterial;
        [Tooltip("Auranın malzemesi: gövdenin yalnızca siluetini renkle çizer (Shards/SpriteSilhouette).")]
        [SerializeField] private Material silhouetteMaterial;
        [SerializeField] private SpriteRenderer body;
        [Tooltip("Kılıç: parlama onun eline (pivotuna) oturur.")]
        [SerializeField] private SpriteRenderer weapon;
        [Tooltip("Eli saran küçük sarı nokta ışık (kılıç pivotunda, kapalı durur).")]
        [SerializeField] private GameObject handLight;
        [SerializeField] private float pixelsPerUnit = 52f;
        [Tooltip("Rüzgârın merkezi (gövdeye göre, birim).")]
        [SerializeField] private Vector2 center = new Vector2(0f, -0.05f);
        [Tooltip("Eldeki parlamanın nabız hızı (rad/sn).")]
        [SerializeField] private float pulseSpeed = 4f;
        [Tooltip("Auranın bir nefes süresi (sn): genişleyip daralır.")]
        [SerializeField] private float breathSeconds = 2.4f;
        [Tooltip("Auranın gövdeden taşma kalınlığı (piksel): nefes verirken en az, alırken en çok.")]
        [SerializeField] private Vector2 auraReach = new Vector2(1f, 2f);
        [Tooltip("Aura kopyalarının her birinin saydamlığı (nefes verirken, alırken); kenarda birkaç kopya üst üste biner.")]
        [SerializeField] private Vector2 auraAlpha = new Vector2(0.04f, 0.09f);
        [Tooltip("Eldeki parıltının saydamlığı (nabızla bu ikisi arasında).")]
        [SerializeField] private Vector2 glowAlpha = new Vector2(0.2f, 0.4f);
        [Tooltip("Rüzgârın dönüş hızı (tur/sn).")]
        [SerializeField] private float windTurns = 1.2f;
        [Tooltip("Rüzgâr halkasının basıklığı (yukarıdan bakış).")]
        [SerializeField] private float windFlatten = 0.45f;

        private static readonly Color GlowColor = new Color(1f, 0.92f, 0.45f);
        private static readonly Color AuraColor = new Color(0.95f, 0.12f, 0.15f);
        private static readonly Vector2[] AuraDirections =
        {
            new Vector2(1f, 0f), new Vector2(0.7f, 0.7f), new Vector2(0f, 1f), new Vector2(-0.7f, 0.7f),
            new Vector2(-1f, 0f), new Vector2(-0.7f, -0.7f), new Vector2(0f, -1f), new Vector2(0.7f, -0.7f),
        };

        private readonly SpriteRenderer[] wind = new SpriteRenderer[WindStreakCount];
        private readonly SpriteRenderer[] aura = new SpriteRenderer[AuraCopyCount];
        private PlayerUpgrades upgrades;
        private SwingTrail trail;
        private SpriteRenderer handGlow;
        private Transform auraRoot;
        private Transform windRoot;
        private float time;

        public SpriteRenderer HandGlow => handGlow;
        /// <summary>Kurulum değerleri: büyücü görselleri (MageMasteryVisuals) bunları kopyalar.</summary>
        public Material GlowMaterial => glowMaterial;
        public SpriteRenderer Body => body;
        public SpriteRenderer Weapon => weapon;
        public float PixelsPerUnit => pixelsPerUnit;
        /// <summary>Siluet malzemesi (görüntüyü tek renk çizer): başka efektler de kullanır (kalkan izi).</summary>
        public Material SilhouetteMaterial => silhouetteMaterial;
        public GameObject HandLight => handLight;
        public IReadOnlyList<SpriteRenderer> Aura => aura;
        public bool AuraActive => auraRoot != null && auraRoot.gameObject.activeSelf;
        public IReadOnlyList<SpriteRenderer> Wind => wind;
        public bool WindActive => windRoot != null && windRoot.gameObject.activeSelf;

        private PlayerUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<PlayerUpgrades>();

        public void Configure(Material material, Material silhouette, SpriteRenderer bodyRenderer, SpriteRenderer weaponRenderer,
            GameObject light, float ppu)
        {
            glowMaterial = material;
            silhouetteMaterial = silhouette;
            body = bodyRenderer;
            weapon = weaponRenderer;
            handLight = light;
            if (handLight != null)
                handLight.SetActive(false);
            pixelsPerUnit = ppu;
        }

        public bool Has(MasteryVisual visual) => Upgrades != null && Upgrades.HasMastery(visual);

        /// <summary>Alınmış son tier'lara göre efektleri açar/kapatır (yükseltme alınınca; testlerde elle).</summary>
        public void Refresh()
        {
            if (trail == null)
                trail = GetComponent<SwingTrail>();
            if (trail != null)
                trail.RedCore = Has(MasteryVisual.RedSwingCore);

            var glow = Has(MasteryVisual.HandGlow);
            if (glow && handGlow == null)
                CreateHandGlow();
            if (handGlow != null)
                handGlow.gameObject.SetActive(glow);
            if (handLight != null)
                handLight.SetActive(glow);

            var bleeding = Has(MasteryVisual.BloodAura);
            if (bleeding && auraRoot == null && body != null)
                CreateAura();
            if (auraRoot != null)
                auraRoot.gameObject.SetActive(bleeding);

            var windy = Has(MasteryVisual.WindSwirl);
            if (windy && windRoot == null)
                CreateWind();
            if (windRoot != null)
                windRoot.gameObject.SetActive(windy);

            RefreshFighter();
            Tick(0f);
        }

        /// <summary>Nabız, nefes ve rüzgârın dönüşü (Update'ten; testlerde elle).</summary>
        public void Tick(float deltaTime)
        {
            time += deltaTime;
            var order = body != null ? body.sortingOrder : 5;

            if (handGlow != null && handGlow.gameObject.activeSelf)
            {
                // El görünmüyorsa (gövdenin arkasında gizli kare) parlama da görünmez; kılıçla aynı katmanda.
                var pulse = 0.5f + 0.5f * Mathf.Sin(time * pulseSpeed);
                var visible = weapon == null || weapon.enabled;
                var handOrder = weapon != null ? weapon.sortingOrder : order + 1;
                handGlow.enabled = visible;
                handGlow.sortingOrder = handOrder;
                handGlow.color = WithAlpha(GlowColor, Mathf.Lerp(glowAlpha.x, glowAlpha.y, pulse));
                if (handLight != null)
                    handLight.SetActive(visible);
            }

            if (AuraActive)
                UpdateAura(Breath(time, breathSeconds), order);

            if (WindActive)
            {
                for (var i = 0; i < WindStreakCount; i++)
                {
                    var angle = time * windTurns * 360f + i * 360f / WindStreakCount;
                    wind[i].transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                    // Halkanın üst yarısı gövdenin arkasında, alt yarısı önünde.
                    wind[i].sortingOrder = WindInFront(angle) ? order + 3 : order - 1;
                }
            }

            TickFighter(order, deltaTime);
        }

        /// <summary>Nefes: 0 (nefes verilmiş, aura dar ve soluk) ile 1 (nefes alınmış, geniş ve parlak) arası, yumuşak.</summary>
        public static float Breath(float time, float seconds) =>
            0.5f - 0.5f * Mathf.Cos(time / Mathf.Max(0.01f, seconds) * 2f * Mathf.PI);

        /// <summary>Auranın gövdeden taşma kalınlığı (tam piksel, kenar keskin kalsın).</summary>
        public float AuraReach(float breath) => Mathf.Round(Mathf.Lerp(auraReach.x, auraReach.y, breath));

        /// <summary>Rüzgâr çizgisinin ortası halkanın alt yarısındaysa (kameraya yakın) gövdenin önünde çizilir.</summary>
        public static bool WindInFront(float angle) => Mathf.Sin(angle * Mathf.Deg2Rad) < 0f;

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        // Gövdenin o anki karesi 8 yöne kaydırılıp siluet olarak arkasına çizilir: iç halka yoğun, dış halka soluk.
        private void UpdateAura(float breath, int order)
        {
            var reach = AuraReach(breath);
            var alpha = Mathf.Lerp(auraAlpha.x, auraAlpha.y, breath);
            for (var i = 0; i < AuraCopyCount; i++)
            {
                var outer = i >= AuraDirections.Length;
                var direction = AuraDirections[i % AuraDirections.Length];
                var copy = aura[i];
                copy.sprite = body.sprite;
                copy.flipX = body.flipX;
                copy.sortingOrder = order - 2;
                copy.color = WithAlpha(AuraColor, outer ? alpha * 0.4f : alpha);
                var pixels = outer ? reach + 1f : reach;
                copy.transform.localPosition = new Vector3(Mathf.Round(direction.x * pixels), Mathf.Round(direction.y * pixels), 0f) / pixelsPerUnit;
            }
        }

        private Vector3 Center => (body != null ? body.transform.localPosition : Vector3.zero) + (Vector3)center;

        private void CreateHandGlow()
        {
            var parent = weapon != null && weapon.transform.parent != null ? weapon.transform.parent : transform;
            handGlow = CreateRenderer("MasteryHandGlow", parent, Vector3.zero, MasteryArt.Glow(pixelsPerUnit), glowMaterial);
        }

        private void CreateAura()
        {
            // Gövdenin çocuğu: gövdeyle birlikte aynalanır, döner ve takla atar.
            auraRoot = new GameObject("MasteryAura").transform;
            auraRoot.SetParent(body.transform, false);
            for (var i = 0; i < AuraCopyCount; i++)
                aura[i] = CreateRenderer("Silhouette" + i, auraRoot, Vector3.zero, body.sprite, silhouetteMaterial);
        }

        private void CreateWind()
        {
            windRoot = new GameObject("MasteryWind").transform;
            windRoot.SetParent(transform, false);
            windRoot.localPosition = Center;
            windRoot.localScale = new Vector3(1f, windFlatten, 1f);
            for (var i = 0; i < WindStreakCount; i++)
                wind[i] = CreateRenderer("Streak" + i, windRoot, Vector3.zero, MasteryArt.WindStreak(pixelsPerUnit), glowMaterial);
        }

        private static SpriteRenderer CreateRenderer(string name, Transform parent, Vector3 position, Sprite sprite, Material material) =>
            MasteryArt.CreateRenderer(name, parent, position, sprite, material);

        private void OnUpgradeApplied(UpgradeDefinition upgrade) => Refresh();

        private void OnEnable()
        {
            if (Upgrades != null)
            {
                Upgrades.UpgradeApplied += OnUpgradeApplied;
                Upgrades.UpgradesCleared += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (Upgrades != null)
            {
                Upgrades.UpgradeApplied -= OnUpgradeApplied;
                Upgrades.UpgradesCleared -= Refresh;
            }
        }

        // Gövde karesi animatörde değişir: aura aynı karenin siluetini çizsin diye sonra çalışır.
        private void LateUpdate() => Tick(Time.deltaTime);
    }

    /// <summary>Son tier efektlerinin görselleri: keskin piksel kenarlı, birkaç saydamlık kademesi; bir kez çizilir.</summary>
    public static partial class MasteryArt
    {
        /// <summary>Halka yarıçapı (piksel): rüzgâr çizgisi bu yarıçapta, +x yönünde ortalanmış bir yay.</summary>
        public const int WindRadius = 30;

        private static Sprite glow;
        private static Sprite windStreak;
        private static Sprite softGlow;

        /// <summary>Eli saran küçük yuvarlak, kenara doğru sönen ışık (beyaz; renk SpriteRenderer'dan).</summary>
        public static Sprite Glow(float ppu) => glow != null ? glow : glow = Draw(17, ppu, (x, y) =>
        {
            var d = Mathf.Sqrt(x * x + y * y);
            return d <= 3f ? 0.6f : d <= 5.5f ? 0.35f : d <= 8f ? 0.15f : 0f;
        });

        /// <summary>Rüzgâr çizgisi: 70°lik yay, ucu (saat tersi yönde önde) parlak, kuyruğu sönük ve ince.</summary>
        public static Sprite WindStreak(float ppu) => windStreak != null ? windStreak : windStreak = Draw(WindRadius * 2 + 4, ppu, (x, y) =>
        {
            var angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            if (angle < -35f || angle > 35f)
                return 0f;
            var s = (angle + 35f) / 70f;
            var thickness = s > 0.5f ? 1.5f : 0.8f;
            if (Mathf.Abs(Mathf.Sqrt(x * x + y * y) - WindRadius) > thickness)
                return 0f;
            return s > 0.75f ? 0.9f : s > 0.4f ? 0.55f : 0.25f;
        }, new Color(0.88f, 0.96f, 1f));

        /// <summary>Kalkanın arkasındaki geniş, yumuşak ışık: karakterle aynı piksel boyunda, 5 kademede söner.</summary>
        public static Sprite SoftGlow(float ppu) => softGlow != null ? softGlow : softGlow = Draw(41, ppu, (x, y) =>
        {
            var d = Mathf.Sqrt(x * x + y * y) / 20f;
            return d > 1f ? 0f : d > 0.85f ? 0.12f : d > 0.68f ? 0.25f : d > 0.5f ? 0.42f : d > 0.3f ? 0.6f : 0.75f;
        });

        public static SpriteRenderer CreateRenderer(string name, Transform parent, Vector3 position, Sprite sprite, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            if (material != null)
                renderer.sharedMaterial = material;
            return renderer;
        }

        /// <summary>size×size kare; alpha(x, y) merkezden piksel uzaklığıyla saydamlığı verir.</summary>
        private static Sprite Draw(int size, float ppu, Func<float, float, float> alpha, Color? tint = null)
        {
            var color = tint ?? Color.white;
            var pixels = new Color32[size * size];
            var c = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var a = alpha(x + 0.5f - c, y + 0.5f - c);
                    if (a > 0f)
                        pixels[y * size + x] = new Color(color.r, color.g, color.b, a);
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
