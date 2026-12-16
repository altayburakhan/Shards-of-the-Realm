using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Sentinel yükseltmelerinin son tier efektleri (UpgradeDefinition.masteryVisual): Sağlam Kalkan'da kalkan
    /// kaldırılınca etrafta dönen 4 yarı saydam, parlayan altın kalkan (PixelLab görseli); Karşı Saldırı buff'ı
    /// sürerken ayakların altından hafif sarı parçacıklar; Yüzyüze'de öldürme sonrası kararma daha koyu; Kaplumbağa
    /// Kalkanı'nda blok yaparken kalkanı siluetiyle saran, arkasından vuran ve nefes alır gibi parlayan hafif yeşil ışık
    /// (eldeki kalkanın çocuğu: blok animasyonuyla birlikte hareket eder). Görseller kodla çizilir, gerekince oluşturulur.
    /// </summary>
    [RequireComponent(typeof(PlayerUpgrades))]
    public partial class SentinelMasteryVisuals : MonoBehaviour
    {
        public const int GuardCount = 4;

        [SerializeField] private Material glowMaterial;
        [Tooltip("Kalkanı saran ışığın malzemesi: görselin yalnızca siluetini renkle çizer (Shards/SpriteSilhouette).")]
        [SerializeField] private Material silhouetteMaterial;
        [Tooltip("Eldeki kalkan: Kaplumbağa ışığı ona bağlanır.")]
        [SerializeField] private SpriteRenderer shield;
        [Tooltip("Sağlam Kalkan'ın etrafta dönen altın kalkan görseli.")]
        [SerializeField] private Sprite guardSprite;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private float pixelsPerUnit = 52f;
        [Tooltip("Siluetlerin ve parçacıkların merkezi (gövdeye göre, birim).")]
        [SerializeField] private Vector2 center = new Vector2(0f, -0.05f);
        [Tooltip("Kalkan siluetlerinin merkeze uzaklığı (birim).")]
        [SerializeField] private float guardRadius = 0.6f;
        [Tooltip("Kalkan siluetlerinin dönüş hızı (tur/sn).")]
        [SerializeField] private float guardTurns = 0.25f;
        [SerializeField] private Vector2 guardAlpha = new Vector2(0.45f, 0.7f);
        [SerializeField] private float guardScale = 0.8f;
        [Tooltip("Ayakların merkeze göre yüksekliği (birim): parçacıklar buradan çıkar.")]
        [SerializeField] private float feetOffset = -0.5f;
        [SerializeField] private float sparksPerSecond = 12f;
        [Tooltip("Kaplumbağa ışığının bir nefes süresi (sn).")]
        [SerializeField] private float turtleBreathSeconds = 2.2f;
        [Tooltip("Kalkanı saran yeşil kenarın kalınlığı (piksel): nefes verirken, alırken.")]
        [SerializeField] private Vector2 turtleReach = new Vector2(1f, 2f);
        [Tooltip("Kenar kopyalarının her birinin saydamlığı (kenarda birkaç kopya üst üste biner).")]
        [SerializeField] private Vector2 turtleEdgeAlpha = new Vector2(0.08f, 0.18f);
        [Tooltip("Kalkanın arkasındaki yumuşak ışığın saydamlığı.")]
        [SerializeField] private Vector2 turtleGlowAlpha = new Vector2(0.12f, 0.3f);
        [SerializeField] private float turtleGlowScale = 1f;
        [SerializeField] private float pulseSpeed = 4f;

        private static readonly Color SparkColor = new Color(1f, 0.92f, 0.55f, 0.35f);
        private static readonly Color TurtleColor = new Color(0.35f, 1f, 0.5f);
        private static readonly Vector2[] EdgeDirections =
        {
            new Vector2(1f, 0f), new Vector2(0.7f, 0.7f), new Vector2(0f, 1f), new Vector2(-0.7f, 0.7f),
            new Vector2(-1f, 0f), new Vector2(-0.7f, -0.7f), new Vector2(0f, -1f), new Vector2(0.7f, -0.7f),
        };

        private readonly SpriteRenderer[] guards = new SpriteRenderer[GuardCount];
        private readonly SpriteRenderer[] turtleEdge = new SpriteRenderer[8];
        private PlayerUpgrades upgrades;
        private PlayerCombat combat;
        private SpriteRenderer turtleGlow;
        private Transform guardRoot;
        private Transform turtleRoot;
        private ParticleSystem sparks;
        private float time;

        public IReadOnlyList<SpriteRenderer> Guards => guards;
        public bool GuardsVisible => guardRoot != null && guardRoot.gameObject.activeSelf;
        public IReadOnlyList<SpriteRenderer> TurtleEdge => turtleEdge;
        public SpriteRenderer TurtleGlow => turtleGlow;
        public bool TurtleVisible => turtleRoot != null && turtleRoot.gameObject.activeSelf;
        public ParticleSystem Sparks => sparks;

        private PlayerUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<PlayerUpgrades>();
        private PlayerCombat Combat => combat != null ? combat : combat = GetComponent<PlayerCombat>();
        public void Configure(Material material, Material silhouette, Sprite guard, SpriteRenderer bodyRenderer,
            SpriteRenderer shieldRenderer, float ppu)
        {
            glowMaterial = material;
            silhouetteMaterial = silhouette;
            shield = shieldRenderer;
            guardSprite = guard;
            body = bodyRenderer;
            pixelsPerUnit = ppu;
        }

        public bool Has(MasteryVisual visual) => Upgrades != null && Upgrades.HasMastery(visual);

        /// <summary>Alınmış son tier'lara göre efektleri hazırlar (yükseltme alınınca; testlerde elle).</summary>
        public void Refresh()
        {
            if (TryGetComponent(out KillShield killShield))
                killShield.Deep = Has(MasteryVisual.DeepKillShield);
            if (Has(MasteryVisual.ShieldGuard) && guardRoot == null)
                CreateGuards();
            if (Has(MasteryVisual.TurtleAura) && turtleRoot == null && shield != null)
                CreateTurtle();
            if (Has(MasteryVisual.CounterSparks) && sparks == null)
                sparks = CreateSparks();
            RefreshMirror();
            Tick(0f);
        }

        /// <summary>Blok ve buff durumuna göre gösterir, döndürür ve nabız verir (LateUpdate'ten; testlerde elle).</summary>
        public void Tick(float deltaTime)
        {
            time += deltaTime;
            var order = body != null ? body.sortingOrder : 5;
            var pulse = 0.5f + 0.5f * Mathf.Sin(time * pulseSpeed);
            var blocking = Combat != null && Combat.IsBlocking;

            if (guardRoot != null)
            {
                var show = blocking && Has(MasteryVisual.ShieldGuard) && guardSprite != null;
                guardRoot.gameObject.SetActive(show);
                if (show)
                    UpdateGuards(Mathf.Lerp(guardAlpha.x, guardAlpha.y, pulse), order);
            }

            if (turtleRoot != null)
            {
                // Kalkan elde görünmüyorsa (ör. duvar olarak dikili) ışık da yok.
                var show = blocking && Has(MasteryVisual.TurtleAura) && shield.enabled && shield.sprite != null;
                turtleRoot.gameObject.SetActive(show);
                if (show)
                    UpdateTurtle(MasteryVisuals.Breath(time, turtleBreathSeconds));
            }

            if (sparks != null)
            {
                var emission = sparks.emission;
                emission.enabled = Has(MasteryVisual.CounterSparks) && TryGetComponent(out CounterAttack counter) &&
                                   counter.IsBuffActive;
                sparks.GetComponent<ParticleSystemRenderer>().sortingOrder = order + 1;
            }
            TickMirror();
        }

        /// <summary>i. kalkan siluetinin merkeze göre açısı (derece): 4'ü eşit aralıklı, zamanla döner.</summary>
        public float GuardAngle(int index) => time * guardTurns * 360f + index * 360f / GuardCount;

        private Vector3 Center => (body != null ? body.transform.localPosition : Vector3.zero) + (Vector3)center;

        // Kalkanlar dik durur, yalnızca konumları merkezin etrafında döner; üst yarıdakiler gövdenin arkasında.
        private void UpdateGuards(float alpha, int order)
        {
            for (var i = 0; i < GuardCount; i++)
            {
                var angle = GuardAngle(i) * Mathf.Deg2Rad;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * guardRadius;
                var guard = guards[i];
                guard.color = new Color(1f, 1f, 1f, alpha);
                guard.transform.localPosition = offset;
                guard.sortingOrder = offset.y > 0f ? order - 1 : order + 3;
            }
        }

        /// <summary>Kalkanı saran yeşil kenarın kalınlığı (tam piksel): nefes verirken ince, alırken kalın.</summary>
        public float TurtleReach(float breath) => Mathf.Round(Mathf.Lerp(turtleReach.x, turtleReach.y, breath));

        // Eldeki kalkanın o anki görünüşü 8 yöne kaydırılıp siluet olarak arkasına çizilir (yeşil kenar); en arkada
        // yumuşak yeşil ışık. İkisi de nefesle genişleyip parlar.
        private void UpdateTurtle(float breath)
        {
            var reach = TurtleReach(breath);
            var edgeAlpha = Mathf.Lerp(turtleEdgeAlpha.x, turtleEdgeAlpha.y, breath);
            for (var i = 0; i < turtleEdge.Length; i++)
            {
                var copy = turtleEdge[i];
                copy.sprite = shield.sprite;
                copy.flipX = shield.flipX;
                copy.sortingOrder = shield.sortingOrder - 1;
                copy.color = new Color(TurtleColor.r, TurtleColor.g, TurtleColor.b, edgeAlpha);
                var direction = EdgeDirections[i];
                copy.transform.localPosition = new Vector3(Mathf.Round(direction.x * reach), Mathf.Round(direction.y * reach), 0f) / pixelsPerUnit;
            }
            turtleGlow.sortingOrder = shield.sortingOrder - 2;
            turtleGlow.color = new Color(TurtleColor.r, TurtleColor.g, TurtleColor.b, Mathf.Lerp(turtleGlowAlpha.x, turtleGlowAlpha.y, breath));
            turtleGlow.transform.localScale = Vector3.one * (turtleGlowScale * (0.9f + 0.2f * breath));
        }

        private void CreateGuards()
        {
            guardRoot = new GameObject("MasteryShieldGuard").transform;
            guardRoot.SetParent(transform, false);
            guardRoot.localPosition = Center;
            for (var i = 0; i < GuardCount; i++)
            {
                guards[i] = MasteryArt.CreateRenderer("Guard" + i, guardRoot, Vector3.zero, guardSprite, glowMaterial);
                guards[i].transform.localScale = Vector3.one * guardScale;
            }
            guardRoot.gameObject.SetActive(false);
        }

        private void CreateTurtle()
        {
            // Eldeki kalkanın çocuğu: kalkanla birlikte (blok animasyonuyla) hareket eder ve döner.
            turtleRoot = new GameObject("MasteryTurtleGlow").transform;
            turtleRoot.SetParent(shield.transform, false);
            turtleGlow = MasteryArt.CreateRenderer("Glow", turtleRoot, Vector3.zero, MasteryArt.SoftGlow(pixelsPerUnit), glowMaterial);
            for (var i = 0; i < turtleEdge.Length; i++)
                turtleEdge[i] = MasteryArt.CreateRenderer("Edge" + i, turtleRoot, Vector3.zero, shield.sprite, silhouetteMaterial);
            turtleRoot.gameObject.SetActive(false);
        }

        // Ayakların altından gövde boyunca yavaşça yükselip sönen, çok soluk sarı kare pikseller; buff yokken üretmez.
        private ParticleSystem CreateSparks()
        {
            var go = new GameObject("MasteryCounterSparks");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Center + new Vector3(0f, feetOffset, 0f);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f / pixelsPerUnit, 2.5f / pixelsPerUnit);
            main.startColor = SparkColor;
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 30;

            var emission = system.emission;
            emission.rateOverTime = sparksPerSecond;
            emission.enabled = false;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            // Kutu yerel +z'ye fırlatır; -90° X dönüşüyle +y'ye (yukarı) fırlatsın. Yerel z ince: ayak hizasında bir çizgi.
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.scale = new Vector3(0.5f, 0.01f, 0.05f);

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;
            system.Play();
            return system;
        }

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

        private void LateUpdate() => Tick(Time.deltaTime);
    }
}
