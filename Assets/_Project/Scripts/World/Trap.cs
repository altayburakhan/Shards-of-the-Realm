using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Zemindeki tuzak: oyuncu üstüne basınca hasar verir, üstünde kaldıkça rearmSeconds'ta bir tekrar vurur.
    /// Canlı düşmanlara da vurur (SHA-54: düşmanı dikenin üstüne çekmek taktik); ölümsüzler, uçanlar ve bosslar etkilenmez.
    /// Bekleme süresi her canlı için ayrı (düşman tetikleyince oyuncu arkasından bedava geçemez). Tetiklenince dikenler kısa süre yukarı çıkar ve kırmızı yanar.
    /// Meteorit Kılıç'ın savurması tuzağı kırar (yok olur).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Trap : MonoBehaviour, IBreakable, IHazardZone
    {
        [SerializeField] private int damage = 8;
        [SerializeField] private float rearmSeconds = 1f;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color firedColor = new Color(1f, 0.4f, 0.4f);
        [SerializeField] private float flashSeconds = 0.2f;
        [SerializeField] private Sprite armedSprite;
        [SerializeField] private Sprite firedSprite;
        [Tooltip("Dikenlerin yukarıda kaldığı süre.")]
        [SerializeField] private float spikeSeconds = 0.5f;

        private readonly List<Collider2D> inside = new List<Collider2D>();
        private readonly Dictionary<Health, float> readyAt = new Dictionary<Health, float>();
        private Color baseColor = Color.white;
        private float flashUntil = float.NegativeInfinity;
        private float spikesUntil = float.NegativeInfinity;

        public event Action<Trap> Fired;
        public event Action<Trap> Broken;

        /// <summary>Herhangi bir tuzak oyuncuya gerçekten hasar verdi (takla ve dokunulmazlıkta değil; ipuçları dinler).</summary>
        public static event Action<Trap> PlayerHurt;

        // Telefonda takla yok (SHA-230): dikenler ortak saatle inip kalkar (aynı tünelin dikenleri birlikte iner), oyuncu
        // inikken geçer. Kalkmadan önce kırmızı yanıp söner.
        public const float MobileUpSeconds = 1.8f;
        public const float MobileDownSeconds = 1.6f;
        public const float MobileWarnSeconds = 0.5f;
        private static readonly Color RetractedTint = new Color(0.55f, 0.55f, 0.6f, 1f);
        private static readonly Color WarnTint = new Color(1f, 0.45f, 0.4f, 1f);

        /// <summary>Saatin o anki evresi (0..Up+Down; Up'tan küçükse dikenler yukarıda).</summary>
        public static float MobilePhase(float time) => Mathf.Repeat(time, MobileUpSeconds + MobileDownSeconds);

        /// <summary>Telefonda dikenler şu an aşağıda mı (geçilir). PC'de hep false.</summary>
        public static bool IsRetracted(float time) => MobileTuning.Active && MobilePhase(time) >= MobileUpSeconds;

        public bool Retracted => IsRetracted(Time.time);

        public int Damage => damage;
        public float RearmSeconds => rearmSeconds;
        public int TriggerCount { get; private set; }
        public bool SpikesUp => Time.time < spikesUntil;
        public bool IsBroken { get; private set; }

        /// <summary>Tuzağı kırar: bir daha vurmaz ve sahneden kalkar.</summary>
        public void Break()
        {
            if (IsBroken)
                return;
            IsBroken = true;
            inside.Clear();
            SfxPlayer.Play(SfxId.Breakable, transform.position);
            Broken?.Invoke(this);
            gameObject.SetActive(false);
            if (Application.isPlaying)
                Destroy(gameObject);
        }

        public void SetSprites(SpriteRenderer target, Sprite armed, Sprite fired)
        {
            spriteRenderer = target;
            armedSprite = armed;
            firedSprite = fired;
            if (target != null && armed != null)
                target.sprite = armed;
        }

        /// <summary>Tuzak bu canlıya vurur mu: oyuncu; ya da ölümsüz ve uçan olmayan sıradan düşman (boss değil).</summary>
        public static bool Hurts(Health health)
        {
            if (health == null)
                return false;
            if (health.Faction == Faction.Player)
                return true;
            if (health.Faction != Faction.Enemy || !health.TryGetComponent(out Gameplay.Enemies.EnemyController enemy))
                return false;
            return !enemy.IsUndead && !enemy.IsFlying;
        }

        /// <summary>Çarpışan canlıya (Hurts) kendi bekleme süresi dolduysa vurur.</summary>
        public bool TryHit(Collider2D other)
        {
            var health = other.GetComponentInParent<Health>();
            if (IsBroken || Retracted || health == null || health.IsDead || health.IsHazardImmune || !Hurts(health))
                return false;
            var now = Time.time;
            if (readyAt.TryGetValue(health, out var ready) && now < ready)
                return false;
            readyAt[health] = now + rearmSeconds;

            if (health.TakeDamage(new DamageInfo(damage, Vector2.zero, 0f, gameObject)) > 0 && health.Faction == Faction.Player)
                PlayerHurt?.Invoke(this);
            TriggerCount++;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = firedColor;
                flashUntil = Time.time + flashSeconds;
                if (firedSprite != null)
                    spriteRenderer.sprite = firedSprite;
            }
            spikesUntil = Time.time + spikeSeconds;

            SfxPlayer.Play(SfxId.TrapFire, transform.position);
            Fired?.Invoke(this);
            return true;
        }

        /// <summary>Telefonda: yukarıdayken dikenler görünür, aşağıdayken soluk; kalkmadan önce yanıp söner.</summary>
        private void ShowMobileCycle()
        {
            var phase = MobilePhase(Time.time);
            if (phase < MobileUpSeconds)
            {
                if (firedSprite != null)
                    spriteRenderer.sprite = firedSprite;
                spriteRenderer.color = Time.time < flashUntil ? firedColor : baseColor;
                return;
            }
            if (armedSprite != null)
                spriteRenderer.sprite = armedSprite;
            var untilUp = MobileUpSeconds + MobileDownSeconds - phase;
            var warn = untilUp <= MobileWarnSeconds && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;
            spriteRenderer.color = (warn ? WarnTint : RetractedTint) * baseColor;
        }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        // Telefonda Meteorit Kılıcı takılıyken kendiliğinden vurulsun (SHA-213).
        private void OnEnable() => AutoTargetProps.RegisterTrap(this);

        private void OnDisable() => AutoTargetProps.UnregisterTrap(this);

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
                baseColor = spriteRenderer.color;
        }

        // Unity, hareketsiz gövdeleri uyutunca OnTriggerStay göndermeyi keser; bu yüzden içeridekiler
        // giriş/çıkışla takip edilir ve her fizik adımında denenir (bekleme süresi tekrar vurmayı sınırlar).
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!inside.Contains(other))
                inside.Add(other);
            TryHit(other);
        }

        private void OnTriggerExit2D(Collider2D other) => inside.Remove(other);

        private void FixedUpdate()
        {
            for (var i = inside.Count - 1; i >= 0; i--)
            {
                if (inside[i] == null || !inside[i].enabled)
                    inside.RemoveAt(i);
                else
                    TryHit(inside[i]);
            }
        }

        private void Update()
        {
            if (spriteRenderer == null)
                return;
            if (MobileTuning.Active)
            {
                ShowMobileCycle();
                return;
            }
            if (Time.time >= flashUntil && spriteRenderer.color == firedColor)
                spriteRenderer.color = baseColor;
            if (!SpikesUp && armedSprite != null && spriteRenderer.sprite != armedSprite)
                spriteRenderer.sprite = armedSprite;
        }
    }
}
