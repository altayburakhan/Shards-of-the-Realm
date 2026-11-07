using System;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Elit düşman: elementi, biraz büyük boyu (toprak daha da büyük) ve elementinin PixelLab efekti: ateşte gövdede küçük
    /// alevler ve yükselen közler, suda ayak altında halkalar ve kabarcıklar, havada etrafında dönen rüzgâr, toprakta
    /// etrafında dönen taşlar (ve gövde hafif taş renginde). Efekt gövdenin arkasında ve önünde döngüyle oynar, ayakları
    /// gövdenin ayaklarına oturur. En arkada element renginde, kenara doğru yumuşakça sönen çok hafif bir parlama nefes
    /// alır gibi atar. Ölünce hepsi kaybolur.
    /// Elit normalin 2 katı (toprak 2.8 katı) canlıdır. Ateş eliti vuruşuyla yakar (EnemyController.Burns); su eliti her
    /// 0.3 sn'de azami canının %5'ini yeniler; hava eliti %45 hızlı yürür (oyuncunun 1.15 katını geçmez), bekleme ve
    /// toparlanması %40 kısalır (uyarı süresi aynı); toprak eliti vuruşlardan %30 az hasar alır (süreli hasar azalmaz).
    /// Sayılar Unity'den düzenlenir (Resources/EnemyBalance.asset). Değerleri değişen elit, ortak tanımın kendine özel bir
    /// kopyasını kullanır.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyElite : MonoBehaviour, IArmorFilter
    {
        // Değerler Unity'den düzenlenir: Resources/EnemyBalance.asset (EnemyBalance).
        public static float Scale => EnemyBalance.Current.eliteScale;
        public static float EarthScale => EnemyBalance.Current.earthScale;
        /// <summary>Elitin canı normal canın bu katı (Toprak: EarthHealthMultiplier).</summary>
        public static float HealthMultiplier => EnemyBalance.Current.eliteHealthMultiplier;
        /// <summary>Efektler goblin çevresinde çizildi: ayaklar, gövde karesinin ortasının bu kadar altında (birim; 29 px / 52).</summary>
        public const float FeetBelowCentre = 29f / 52f;
        /// <summary>Parlamanın çapı, gövde görselinin büyük kenarının bu katı.</summary>
        public const float GlowSize = 1.5f;
        private const float BreathSeconds = 2f;
        /// <summary>Parlamanın ortasındaki saydamlık (nefes verirken, alırken); kenara doğru sıfıra iner.</summary>
        public static readonly Vector2 GlowAlpha = new Vector2(0.14f, 0.2f);
        private const int GlowTextureSize = 64;
        private static Sprite glowSprite;

        /// <summary>Ateş elitinin bloklanmayan vuruşu (ok dahil) oyuncuyu bu kadar saniye yakar.</summary>
        public static float BurnSeconds => EnemyBalance.Current.burnSeconds;
        public static int BurnDamage => EnemyBalance.Current.burnDamage;
        public static float BurnTickSeconds => EnemyBalance.Current.burnTickSeconds;

        /// <summary>Su eliti her RegenTickSeconds'ta azami canının bu kadarını yeniler (vurulsa da durmaz).</summary>
        public static float RegenFraction => EnemyBalance.Current.regenFraction;
        public static float RegenTickSeconds => EnemyBalance.Current.regenTickSeconds;

        /// <summary>Hava eliti bu kat hızlı yürür, ama oyuncunun temel hızının AirSpeedCap katını geçmez.</summary>
        public static float AirSpeedMultiplier => EnemyBalance.Current.airSpeedMultiplier;
        public const float PlayerBaseSpeed = 4f;
        public static float AirSpeedCap => EnemyBalance.Current.airSpeedCap;
        /// <summary>Hava elitinin saldırı bekleme ve toparlanma süreleri bu katına iner (hazırlık süresi aynı kalır).</summary>
        public static float AirAttackTimeMultiplier => EnemyBalance.Current.airAttackTimeMultiplier;

        /// <summary>Toprak elitinin canı normal canın bu katıdır ve vuruşlardan EarthDamageTaken katı hasar alır (en az 1).</summary>
        public static float EarthHealthMultiplier => EnemyBalance.Current.earthHealthMultiplier;
        public static float EarthDamageTaken => EnemyBalance.Current.earthDamageTaken;

        /// <summary>Toprak elitinin gövdesine verilen taş tonu.</summary>
        public static readonly Color StoneTint = new Color(0.86f, 0.8f, 0.72f);

        /// <summary>Bir elementin efekt kareleri: gövdenin arkasında ve önünde (biri boş olabilir).</summary>
        [Serializable]
        public class AuraFrames
        {
            public EliteElement element;
            public Sprite[] behind = new Sprite[0];
            public Sprite[] front = new Sprite[0];
            public float fps = 12f;

            public int FrameCount => Mathf.Max(behind?.Length ?? 0, front?.Length ?? 0);
        }

        [SerializeField] private EliteElement element;

        private SpriteRenderer body;
        private AuraFrames aura;
        private Transform auraRoot;
        private SpriteRenderer behindRenderer;
        private SpriteRenderer frontRenderer;
        private SpriteRenderer glow;
        private Health health;
        private EnemyDefinition ownDefinition;
        private float regenTimer;
        private float regenCarry;

        public EliteElement Element => element;
        public bool AuraVisible => auraRoot != null && auraRoot.gameObject.activeSelf;
        public SpriteRenderer Behind => behindRenderer;
        public SpriteRenderer Front => frontRenderer;
        public SpriteRenderer Glow => glow;

        /// <summary>Bir su eliti can yeniledi: (kim, yenilenen can). Hasar yazıları "+N" gösterir.</summary>
        public static event Action<Health, int> AnyRegenerated;

        public static Color ColorOf(EliteElement element)
        {
            switch (element)
            {
                case EliteElement.Fire: return new Color(1f, 0.18f, 0.12f);
                case EliteElement.Water: return new Color(0.55f, 0.85f, 1f);
                case EliteElement.Air: return Color.white;
                case EliteElement.Earth: return new Color(0.8f, 0.62f, 0.42f);
                default: return Color.white;
            }
        }

        /// <summary>Merkezden uzaklığa (0 = orta, 1 = kenar) göre parlamanın göreli saydamlığı: yumuşakça söner.</summary>
        public static float GlowFalloff(float distance)
        {
            var t = Mathf.Clamp01(1f - distance);
            return t * t;
        }

        public static string NameOf(EliteElement element)
        {
            switch (element)
            {
                case EliteElement.Fire: return Core.Localization.Loc.Get("elite.fire.name");
                case EliteElement.Water: return Core.Localization.Loc.Get("elite.water.name");
                case EliteElement.Air: return Core.Localization.Loc.Get("elite.air.name");
                case EliteElement.Earth: return Core.Localization.Loc.Get("elite.earth.name");
                default: return string.Empty;
            }
        }

        public static float ScaleOf(EliteElement element) => element == EliteElement.Earth ? EarthScale : Scale;

        /// <summary>Döngüde t anında oynayan kare (frameCount kare, fps hızında).</summary>
        public static int FrameAt(float time, float fps, int frameCount) =>
            frameCount <= 0 ? 0 : (int)Mathf.Repeat(Mathf.Floor(time * fps), frameCount);

        /// <summary>
        /// Bir yenilenme tikinde eklenecek tam can: azami canın RegenFraction'ı, küsurat carry'de birikir (30 canlıda tik başına
        /// 1.8: beş tikte dokuz can). Can doluysa birikmez.
        /// </summary>
        public static int RegenStep(int maxHealth, bool full, ref float carry)
        {
            if (full)
            {
                carry = 0f;
                return 0;
            }
            carry += maxHealth * RegenFraction;
            var whole = Mathf.FloorToInt(carry + 0.0001f);
            carry -= whole;
            return whole;
        }

        /// <summary>Su eliti canını yeniler (Update'ten; testlerde elle çağrılabilir).</summary>
        public void TickRegen(float deltaTime)
        {
            if (element != EliteElement.Water)
                return;
            if (health == null)
                health = GetComponent<Health>();
            if (health == null || health.IsDead)
                return;
            regenTimer += deltaTime;
            while (regenTimer >= RegenTickSeconds - 0.0001f)
            {
                regenTimer -= RegenTickSeconds;
                var amount = RegenStep(health.Max, health.Current >= health.Max, ref regenCarry);
                var healed = amount > 0 ? health.Heal(amount) : 0;
                if (healed > 0)
                {
                    SfxPlayer.Play(SfxId.Regen, transform.position);
                    AnyRegenerated?.Invoke(health, healed);
                }
            }
        }

        private void Update() => TickRegen(Time.deltaTime);

        /// <summary>
        /// Elitin değerlerini tanıma uygular: can (normalin HealthMultiplier katı, toprakta EarthHealthMultiplier katı), havada
        /// hız ve saldırı sıklığı. Değişiklik yaptıysa true.
        /// </summary>
        public static bool ApplyStats(EnemyDefinition definition, EliteElement element)
        {
            if (definition == null || element == EliteElement.None)
                return false;
            var health = element == EliteElement.Earth ? EarthHealthMultiplier : HealthMultiplier;
            definition.maxHealth = Mathf.Max(1, Mathf.RoundToInt(definition.maxHealth * health));
            if (element == EliteElement.Air)
            {
                definition.moveSpeed = Mathf.Min(definition.moveSpeed * AirSpeedMultiplier, PlayerBaseSpeed * AirSpeedCap);
                definition.attackCooldown *= AirAttackTimeMultiplier;
                definition.attackRecovery *= AirAttackTimeMultiplier;
            }
            return true;
        }

        /// <summary>Toprak elitine gelen vuruşun hasarı (en az 1; hasarsız vuruş hasarsız kalır).</summary>
        public static int EarthDamage(int amount) =>
            amount <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(amount * EarthDamageTaken));

        /// <summary>Toprak eliti vuruşlardan az hasar alır (Health, hasarı düşmeden önce sorar).</summary>
        public DamageInfo Filter(DamageInfo hit) =>
            element == EliteElement.Earth ? hit.With(EarthDamage(hit.Amount), hit.Knockback) : hit;

        /// <summary>Değerleri değişen elit, ortak tanımı bozmadan kendine özel kopyayı kullanır.</summary>
        private void ApplyStats()
        {
            var controller = GetComponent<EnemyController>();
            if (controller.Definition == null)
                return;
            var copy = Instantiate(controller.Definition);
            if (!ApplyStats(copy, element))
            {
                DestroyCopy(copy);
                return;
            }
            ownDefinition = copy;
            controller.SetDefinition(copy);
        }

        private static void DestroyCopy(UnityEngine.Object copy)
        {
            if (Application.isPlaying)
                Destroy(copy);
            else
                DestroyImmediate(copy);
        }

        private void OnDestroy()
        {
            if (ownDefinition != null)
                DestroyCopy(ownDefinition);
        }

        /// <summary>Düşmanı bu elementin eliti yapar. auraFrames: elementin efekt kareleri (yoksa efekt çizilmez).</summary>
        public void Configure(EliteElement eliteElement, AuraFrames auraFrames)
        {
            element = eliteElement;
            aura = auraFrames;
            transform.localScale *= ScaleOf(element);
            ApplyStats();
            GetComponent<EnemyController>().ApplyDamageTypes();
            body = GetComponent<EnemyController>().GetComponentInChildren<SpriteRenderer>();

            if (element == EliteElement.Earth)
            {
                if (TryGetComponent(out HitFlash flash))
                    flash.SetBaseColor(StoneTint);
                else if (body != null)
                    body.color = StoneTint;
            }

            if (body != null)
                CreateGlow();
            if (body != null && aura != null && aura.FrameCount > 0)
                CreateAura();
        }

        private void CreateGlow()
        {
            glow = new GameObject("EliteGlow").AddComponent<SpriteRenderer>();
            glow.transform.SetParent(transform, false);
            glow.sprite = GlowSprite();
            glow.sortingLayerID = body.sortingLayerID;
            glow.sortingOrder = body.sortingOrder - 2;
            // Çap, gövde görselinin büyük kenarına göre (yerel ölçüde; düşmanın kendi boyu zaten uygulanıyor).
            var size = body.sprite != null ? body.sprite.bounds.size : Vector3.one;
            glow.transform.localScale = Vector3.one * (Mathf.Max(size.x, size.y) * GlowSize);
            UpdateGlow();
        }

        /// <summary>
        /// Ortası dolu, kenara doğru yumuşakça sönen beyaz daire (renk SpriteRenderer'dan); 1 birim çapında.
        /// Öfkeli boss da kullanır (BossRage).
        /// </summary>
        public static Sprite GlowSprite()
        {
            if (glowSprite != null)
                return glowSprite;

            var texture = new Texture2D(GlowTextureSize, GlowTextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "EliteGlow",
            };
            var half = GlowTextureSize / 2f;
            var pixels = new Color[GlowTextureSize * GlowTextureSize];
            for (var y = 0; y < GlowTextureSize; y++)
            {
                for (var x = 0; x < GlowTextureSize; x++)
                {
                    var dx = (x + 0.5f - half) / half;
                    var dy = (y + 0.5f - half) / half;
                    pixels[y * GlowTextureSize + x] = new Color(1f, 1f, 1f, GlowFalloff(Mathf.Sqrt(dx * dx + dy * dy)));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            glowSprite = Sprite.Create(texture, new Rect(0, 0, GlowTextureSize, GlowTextureSize), new Vector2(0.5f, 0.5f),
                GlowTextureSize);
            glowSprite.name = "EliteGlow";
            return glowSprite;
        }

        private void CreateAura()
        {
            auraRoot = new GameObject("EliteAura").transform;
            auraRoot.SetParent(transform, false);
            auraRoot.localPosition = body.transform.localPosition + Vector3.down * FeetBelowCentre;
            behindRenderer = CreateLayer("Behind", body.sortingOrder - 1, aura.behind);
            frontRenderer = CreateLayer("Front", body.sortingOrder + 1, aura.front);
            UpdateFrames();
        }

        private SpriteRenderer CreateLayer(string name, int order, Sprite[] frames)
        {
            if (frames == null || frames.Length == 0)
                return null;
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(auraRoot, false);
            layer.sortingLayerID = body.sortingLayerID;
            layer.sortingOrder = order;
            return layer;
        }

        private void Awake() => health = GetComponent<Health>();

        private void OnEnable()
        {
            if (health != null)
                health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Died -= OnDied;
        }

        private void OnDied()
        {
            if (auraRoot != null)
                auraRoot.gameObject.SetActive(false);
            if (glow != null)
                glow.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (AuraVisible)
                UpdateFrames();
            if (glow != null && glow.gameObject.activeSelf)
                UpdateGlow();
        }

        // Gövde karesi animatörde değişir: parlama gövdenin o anki ortasına oturur.
        private void UpdateGlow()
        {
            glow.transform.position = body.bounds.center;
            var breath = 0.5f - 0.5f * Mathf.Cos(Time.time * Mathf.PI * 2f / BreathSeconds);
            var color = ColorOf(element);
            color.a = Mathf.Lerp(GlowAlpha.x, GlowAlpha.y, breath);
            glow.color = color;
        }

        private void UpdateFrames()
        {
            var frame = FrameAt(Time.time, aura.fps, aura.FrameCount);
            if (behindRenderer != null)
                behindRenderer.sprite = aura.behind[frame % aura.behind.Length];
            if (frontRenderer != null)
                frontRenderer.sprite = aura.front[frame % aura.front.Length];
        }
    }
}
