using Unity.Cinemachine;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Boss saldırılarının efektleri. Yere vuruş inince ayak hizasında PixelLab efekti oynar (yer çatlar, toprak
    /// şok dalgası yere vuruşun menziline kadar yayılır, toz ve taşlar kalkar); arkası zeminde, önü boss'un önünde
    /// çizilir. Sersemken başının üstünde yıldızlar döner (PixelLab; önden ve arkadan geçer). Hücum boyunca ayaklardan
    /// toz izi kalır; duvara çarpınca taş ve toz geri seker (kodla çizilen kare parçacıklar). Yer sarsıntısının her
    /// dalgasında sütun boyunca boss'tan uzağa doğru art arda küçük yer patlamaları (çatlak, toz, taş; PixelLab) oynar.
    /// Kareler ayakları ortada olacak şekilde dışa aktarılır (Tools/enemy_art/export_vfx.py).
    /// Dönerken etrafında kasırga döner: yerde toz sarmalı, gövdenin önünden ve arkasından geçen rüzgâr izleri (PixelLab; döngü).
    /// Ağır vuruş (ör. Minotor'un baltası) yere inince kamera kısa ve hafif sarsılır (Cinemachine Impulse; kamerada
    /// CinemachineImpulseListener olmalı).
    /// </summary>
    [RequireComponent(typeof(BossController))]
    public class BossEffects : MonoBehaviour
    {
        public const float SlamFps = 14f;
        public const float StunFps = 12f;
        public const float SpinFps = 16f;
        public const float StompFps = 14f;
        public const float ShakeSeconds = 0.15f;
        /// <summary>Sarsıntı dalgasında sütun boyunca patlamalar arası mesafe (birim) ve gecikme (sn).</summary>
        public const float StompBurstSpacing = 1.5f;
        public const float StompBurstDelay = 0.05f;
        /// <summary>İlk patlamanın ayaklardan uzaklığı (patlama aralığı cinsinden).</summary>
        private const float BurstOffset = 0.65f;
        private const int ImpactDebrisCount = 16;
        private const float TrailPerUnit = 4f;

        private static readonly Color RockLight = new Color(0.62f, 0.55f, 0.47f, 1f);
        private static readonly Color RockDark = new Color(0.36f, 0.31f, 0.27f, 1f);
        private static readonly Color DustColor = new Color(0.78f, 0.7f, 0.58f, 0.45f);

        [SerializeField] private Material material;
        [SerializeField] private float pixelsPerUnit = 52f;
        [Tooltip("Ayakların gövde merkezine göre yeri (birim): efektler buradan çıkar.")]
        [SerializeField] private Vector2 feetOffset = new Vector2(0f, -0.6f);
        [Tooltip("Yere vuruş efektinin zeminde kalan kısmı (ayaklar ortada).")]
        [SerializeField] private Sprite[] slamBehind = new Sprite[0];
        [Tooltip("Yere vuruş efektinin boss'un önünde kalan kısmı (toz, taşlar).")]
        [SerializeField] private Sprite[] slamFront = new Sprite[0];
        [Tooltip("Yere vuruş efektinin ölçeği: şok dalgasının genişliği menzile denk gelsin.")]
        [SerializeField] private float slamScale = 1f;
        [Tooltip("Sersemleme yıldızları: başın arkasından geçen kısım (ayaklar ortada).")]
        [SerializeField] private Sprite[] stunBehind = new Sprite[0];
        [Tooltip("Sersemleme yıldızları: başın önünden geçen kısım.")]
        [SerializeField] private Sprite[] stunFront = new Sprite[0];
        [Tooltip("Dönme kasırgası: gövdenin arkasında kalan kısım (yerdeki toz sarmalı; ayaklar ortada).")]
        [SerializeField] private Sprite[] spinBehind = new Sprite[0];
        [Tooltip("Dönme kasırgası: gövdenin önünden geçen kısım.")]
        [SerializeField] private Sprite[] spinFront = new Sprite[0];
        [Tooltip("Yer sarsıntısı dalgasının bir patlaması (ayaklar ortada).")]
        [SerializeField] private Sprite[] stompBurst = new Sprite[0];
        [Tooltip("Patlamanın ölçeği: sütunun genişliğini doldursun.")]
        [SerializeField] private float stompBurstScale = 1f;
        [Tooltip("Kılıç/balta vuruşu inince kamera sarsıntısının gücü (birim; 0: sarsmaz).")]
        [SerializeField] private float slashShake;
        [Tooltip("Sarsıntının her dalgasında (ayak yere inince) kamera sarsıntısının gücü (birim; 0: sarsmaz).")]
        [SerializeField] private float stompShake;
        [Tooltip("Zeminin üstü, karakterlerin altı.")]
        [SerializeField] private int groundOrder = 2;
        [Tooltip("Boss sprite'ının sırası: önündekiler bir üstünde, arkasındakiler bir altında çizilir.")]
        [SerializeField] private int bodyOrder = 4;

        private BossController boss;
        private CinemachineImpulseSource impulse;
        private ParticleSystem debris;
        private ParticleSystem dust;
        private SpriteRenderer slamBehindRenderer;
        private SpriteRenderer slamFrontRenderer;
        private SpriteRenderer stunBehindRenderer;
        private SpriteRenderer stunFrontRenderer;
        private SpriteRenderer spinBehindRenderer;
        private SpriteRenderer spinFrontRenderer;
        private float slamStartedAt = -1f;
        private bool slamPlaying;
        private Vector2 lastTrailPosition;
        private float trailCarry;
        private readonly System.Collections.Generic.List<(SpriteRenderer renderer, float startsAt)> bursts =
            new System.Collections.Generic.List<(SpriteRenderer, float)>();

        public ParticleSystem Debris => debris;
        public ParticleSystem Dust => dust;
        /// <summary>Şimdiye kadar saçılan taş / toz parçacığı sayısı.</summary>
        public int DebrisEmitted { get; private set; }
        public int DustEmitted { get; private set; }
        public bool HasSlamEffect => slamBehind.Length > 0 || slamFront.Length > 0;
        public bool HasStunEffect => stunBehind.Length > 0 || stunFront.Length > 0;
        public bool HasStompEffect => stompBurst.Length > 0;
        /// <summary>Oynayan ya da sırası gelmeyi bekleyen sarsıntı patlamaları.</summary>
        public int ActiveStompBursts => bursts.Count;
        public bool IsSlamVisible => slamPlaying;
        public bool AreStarsVisible => stunBehindRenderer != null && stunBehindRenderer.enabled;
        public bool HasSpinEffect => spinBehind.Length > 0 || spinFront.Length > 0;
        public bool IsWhirlwindVisible => spinBehindRenderer != null && spinBehindRenderer.enabled;
        public SpriteRenderer SlamBehindRenderer => slamBehindRenderer;
        public float SlashShake => slashShake;
        public float StompShake => stompShake;
        /// <summary>Şimdiye kadar yapılan kamera sarsıntısı sayısı.</summary>
        public int ShakesPlayed { get; private set; }
        public float SlamScale => slamScale;

        public void Configure(Material particleMaterial, float ppu, Vector2 feet)
        {
            material = particleMaterial;
            pixelsPerUnit = Mathf.Max(1f, ppu);
            feetOffset = feet;
        }

        /// <summary>Yere vuruşun PixelLab efekti: zeminde kalan ve önde kalan kareler, ölçek.</summary>
        public void ConfigureSlam(Sprite[] behind, Sprite[] front, float scale)
        {
            slamBehind = behind ?? new Sprite[0];
            slamFront = front ?? new Sprite[0];
            slamScale = Mathf.Max(0.01f, scale);
        }

        /// <summary>Sersemleme yıldızlarının PixelLab efekti (döngü).</summary>
        public void ConfigureStun(Sprite[] behind, Sprite[] front)
        {
            stunBehind = behind ?? new Sprite[0];
            stunFront = front ?? new Sprite[0];
        }

        /// <summary>Kılıç/balta vuruşu ve sarsıntının her dalgası inince kamera sarsıntısının gücü (birim; 0: sarsmaz).</summary>
        public void ConfigureShake(float slash, float stomp = 0f)
        {
            slashShake = Mathf.Max(0f, slash);
            stompShake = Mathf.Max(0f, stomp);
        }

        /// <summary>Dönme kasırgasının PixelLab efekti (döngü): arkada ve önde kalan kareler.</summary>
        public void ConfigureSpin(Sprite[] behind, Sprite[] front)
        {
            spinBehind = behind ?? new Sprite[0];
            spinFront = front ?? new Sprite[0];
        }

        /// <summary>Yer sarsıntısı dalgasının patlama kareleri ve ölçeği.</summary>
        public void ConfigureStomp(Sprite[] burst, float scale)
        {
            stompBurst = burst ?? new Sprite[0];
            stompBurstScale = Mathf.Max(0.01f, scale);
        }

        private BossController Boss => boss != null ? boss : boss = GetComponent<BossController>();

        private Vector2 Feet => (Vector2)transform.position + feetOffset;

        private void Awake() => EnsureCreated();

        private void OnEnable()
        {
            Boss.AttackPerformed += OnAttackPerformed;
            Boss.ChargeEnded += OnChargeEnded;
            Boss.Pulsed += OnPulsed;
        }

        private void OnDisable()
        {
            Boss.AttackPerformed -= OnAttackPerformed;
            Boss.ChargeEnded -= OnChargeEnded;
            Boss.Pulsed -= OnPulsed;
            StopSlam();
            foreach (var burst in bursts)
                Remove(burst.renderer);
            bursts.Clear();
            ShowStars(false);
            ShowWhirlwind(false);
        }

        private void Update()
        {
            UpdateSlam(Time.time);
            UpdateStars(Time.time);
            UpdateWhirlwind(Time.time);
            UpdateStomp(Time.time);
            if (Boss.State == BossState.Charging)
                EmitTrail();
        }

        private void OnAttackPerformed(BossAttack attack)
        {
            if (attack == BossAttack.Slash)
                Shake(slashShake);
            else if (attack == BossAttack.Slam)
                PlaySlam();
            else if (attack == BossAttack.Charge)
            {
                lastTrailPosition = Feet;
                trailCarry = 0f;
            }
        }

        private void OnPulsed(BossAttack attack, int index)
        {
            if (attack != BossAttack.Stomp)
                return;
            PlayStompWave(Boss.Aim, Time.time);
            Shake(stompShake);
        }

        /// <summary>
        /// Sarsıntının bir dalgası: sütun (stompLength × stompWidth) boyunca boss'tan uzağa doğru art arda patlamalar,
        /// her biri sütunun içinde biraz yana kayık.
        /// </summary>
        public void PlayStompWave(Vector2 direction, float now)
        {
            if (!HasStompEffect)
                return;
            var forward = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
            var side = new Vector2(-forward.y, forward.x);
            var tuning = Boss.Tuning;
            var sway = Mathf.Max(0f, tuning.stompWidth * 0.5f - 0.5f);
            var count = Mathf.Max(1, Mathf.FloorToInt(tuning.stompLength / StompBurstSpacing));
            for (var i = 0; i < count; i++)
            {
                var renderer = CreateRenderer("StompBurst", groundOrder, Vector2.zero);
                renderer.transform.SetParent(null, true);
                renderer.transform.position = Feet + forward * (StompBurstSpacing * (i + BurstOffset)) +
                                              side * Random.Range(-sway, sway);
                renderer.transform.localScale = Vector3.one * stompBurstScale;
                bursts.Add((renderer, now + BurstDelay(i, tuning.stompWaveSpeed)));
            }
        }

        /// <summary>
        /// i. patlamanın dalga çıktıktan ne kadar sonra başladığı: dalga ilerliyorsa önü oraya vardığında, yoksa
        /// art arda kısa aralıklarla.
        /// </summary>
        public static float BurstDelay(int index, float waveSpeed) =>
            waveSpeed > 0f ? StompBurstSpacing * (index + BurstOffset) / waveSpeed : index * StompBurstDelay;

        /// <summary>Sarsıntı patlamalarını t anının karesine getirir; bitenleri siler (Update'ten; testlerde elle çağrılabilir).</summary>
        public void UpdateStomp(float now)
        {
            for (var i = bursts.Count - 1; i >= 0; i--)
            {
                var (renderer, startsAt) = bursts[i];
                var frame = Mathf.FloorToInt((now - startsAt) * StompFps);
                if (frame >= stompBurst.Length)
                {
                    Remove(renderer);
                    bursts.RemoveAt(i);
                    continue;
                }
                ShowFrame(renderer, stompBurst, frame);
            }
        }

        private static void Remove(SpriteRenderer renderer)
        {
            if (renderer == null)
                return;
            if (Application.isPlaying)
                Destroy(renderer.gameObject);
            else
                DestroyImmediate(renderer.gameObject);
        }

        private void OnChargeEnded(bool hitWall)
        {
            if (hitWall)
                PlayWallImpact(Boss.Aim);
        }

        /// <summary>Yere vuruş indi: efekt ayak hizasında baştan oynar (boss bu sırada yerinde durur).</summary>
        public void PlaySlam()
        {
            EnsureCreated();
            if (!HasSlamEffect)
                return;
            slamStartedAt = Time.time;
            slamPlaying = true;
            foreach (var renderer in new[] { slamBehindRenderer, slamFrontRenderer })
            {
                renderer.transform.position = Feet;
                renderer.transform.localScale = Vector3.one * slamScale;
            }
            UpdateSlam(slamStartedAt);
        }

        /// <summary>Yere vuruş efektini t anının karesine getirir; bitince gizler (Update'ten; testlerde elle çağrılabilir).</summary>
        public void UpdateSlam(float now)
        {
            if (!slamPlaying)
                return;
            var frame = Mathf.FloorToInt((now - slamStartedAt) * SlamFps);
            var count = Mathf.Max(slamBehind.Length, slamFront.Length);
            if (frame >= count)
            {
                StopSlam();
                return;
            }
            ShowFrame(slamBehindRenderer, slamBehind, frame);
            ShowFrame(slamFrontRenderer, slamFront, frame);
        }

        private void StopSlam()
        {
            slamPlaying = false;
            if (slamBehindRenderer != null)
                slamBehindRenderer.enabled = false;
            if (slamFrontRenderer != null)
                slamFrontRenderer.enabled = false;
        }

        /// <summary>Sersemken başının üstünde dönen yıldızlar (Update'ten; testlerde elle çağrılabilir).</summary>
        public void UpdateStars(float now)
        {
            EnsureCreated();
            var show = Boss.State == BossState.Stunned && HasStunEffect;
            ShowStars(show);
            if (!show)
                return;
            var frame = Mathf.FloorToInt(now * StunFps);
            ShowFrame(stunBehindRenderer, stunBehind, frame % Mathf.Max(1, stunBehind.Length));
            ShowFrame(stunFrontRenderer, stunFront, frame % Mathf.Max(1, stunFront.Length));
        }

        /// <summary>Dönerken etrafında dönen kasırga (Update'ten; testlerde elle çağrılabilir).</summary>
        public void UpdateWhirlwind(float now)
        {
            EnsureCreated();
            var show = Boss.State == BossState.Spinning && HasSpinEffect;
            ShowWhirlwind(show);
            if (!show)
                return;
            var frame = Mathf.FloorToInt(now * SpinFps);
            ShowFrame(spinBehindRenderer, spinBehind, frame % Mathf.Max(1, spinBehind.Length));
            ShowFrame(spinFrontRenderer, spinFront, frame % Mathf.Max(1, spinFront.Length));
        }

        private void ShowWhirlwind(bool show)
        {
            if (spinBehindRenderer != null)
                spinBehindRenderer.enabled = show;
            if (spinFrontRenderer != null)
                spinFrontRenderer.enabled = show;
        }

        private void ShowStars(bool show)
        {
            if (stunBehindRenderer != null)
                stunBehindRenderer.enabled = show;
            if (stunFrontRenderer != null)
                stunFrontRenderer.enabled = show;
        }

        private static void ShowFrame(SpriteRenderer renderer, Sprite[] frames, int frame)
        {
            var visible = frame >= 0 && frame < frames.Length;
            renderer.enabled = visible;
            if (visible)
                renderer.sprite = frames[frame];
        }

        /// <summary>Kamerayı aşağı doğru kısa bir darbeyle sarsar (kısa, sönümlenen "bump").</summary>
        public void Shake(float force)
        {
            if (force <= 0f)
                return;
            if (impulse == null)
            {
                impulse = gameObject.AddComponent<CinemachineImpulseSource>();
                impulse.ImpulseDefinition.ImpulseChannel = 1;
                impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
                impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
                impulse.ImpulseDefinition.ImpulseDuration = ShakeSeconds;
            }
            impulse.GenerateImpulseWithVelocity(Vector3.down * force);
            ShakesPlayed++;
        }

        /// <summary>Hücum duvara çarptı: önden geri seken taşlar ve toz.</summary>
        public void PlayWallImpact(Vector2 chargeDirection)
        {
            EnsureCreated();
            var forward = chargeDirection.sqrMagnitude > 0.0001f ? chargeDirection.normalized : Vector2.down;
            var front = Feet + forward * 0.6f;
            for (var i = 0; i < ImpactDebrisCount; i++)
            {
                // Duvardan geriye doğru, 140°'lik bir yelpaze.
                var direction = Rotate(-forward, Random.Range(-70f, 70f));
                Emit(debris, front, direction * Random.Range(2.5f, 5.5f), Random.Range(0.3f, 0.55f),
                    Random.Range(2f, 4f) / pixelsPerUnit, RockColor());
                if (i % 2 == 0)
                    Emit(dust, front, direction * Random.Range(0.6f, 1.6f), Random.Range(0.5f, 0.8f),
                        Random.Range(4f, 6f) / pixelsPerUnit, DustColor);
            }
        }

        // Hücum boyunca her birimde birkaç toz bulutu: ayak hizasında geride kalır, hafifçe yana dağılır.
        private void EmitTrail()
        {
            var feet = Feet;
            trailCarry += Vector2.Distance(feet, lastTrailPosition) * TrailPerUnit;
            lastTrailPosition = feet;
            for (; trailCarry >= 1f; trailCarry -= 1f)
            {
                var drift = Random.insideUnitCircle * 0.6f - Boss.Aim * 0.4f;
                Emit(dust, feet + Random.insideUnitCircle * 0.2f, drift, Random.Range(0.35f, 0.6f),
                    Random.Range(3f, 6f) / pixelsPerUnit, DustColor);
            }
        }

        private void EnsureCreated()
        {
            if (debris == null)
                debris = CreateSystem("Debris", bodyOrder + 1, 120);
            if (dust == null)
                dust = CreateSystem("Dust", groundOrder, 160);
            if (slamBehindRenderer == null)
                slamBehindRenderer = CreateRenderer("SlamBehind", groundOrder, Vector2.zero);
            if (slamFrontRenderer == null)
                slamFrontRenderer = CreateRenderer("SlamFront", bodyOrder + 1, Vector2.zero);
            if (stunBehindRenderer == null)
                stunBehindRenderer = CreateRenderer("StunStarsBehind", bodyOrder - 1, feetOffset);
            if (stunFrontRenderer == null)
                stunFrontRenderer = CreateRenderer("StunStarsFront", bodyOrder + 1, feetOffset);
            if (spinBehindRenderer == null)
                spinBehindRenderer = CreateRenderer("WhirlwindBehind", bodyOrder - 1, feetOffset);
            if (spinFrontRenderer == null)
                spinFrontRenderer = CreateRenderer("WhirlwindFront", bodyOrder + 1, feetOffset);
        }

        private SpriteRenderer CreateRenderer(string name, int order, Vector2 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPosition;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }

        // Elle (Emit) beslenen, dünya uzayında, giderek küçülüp sönen kare parçacıklar.
        private ParticleSystem CreateSystem(string name, int order, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;

            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            // Yerde sürtünür gibi yavaşlar.
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0f;
            limit.dampen = 0.08f;

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (material != null)
                renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return system;
        }

        private void Emit(ParticleSystem system, Vector2 position, Vector2 velocity, float lifetime, float size,
            Color color)
        {
            var parameters = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startLifetime = lifetime,
                startSize = size,
                startColor = color,
            };
            system.Emit(parameters, 1);
            if (system == debris)
                DebrisEmitted++;
            else
                DustEmitted++;
        }

        private static Color RockColor() => Color.Lerp(RockDark, RockLight, Random.value);

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            var radians = degrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(radians);
            var sin = Mathf.Sin(radians);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
    }
}
