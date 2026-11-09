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
    /// Düşmanlara zarar vermez. Tetiklenince dikenler kısa süre yukarı çıkar ve kırmızı yanar.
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
        private Cooldown rearm;
        private Color baseColor = Color.white;
        private float flashUntil = float.NegativeInfinity;
        private float spikesUntil = float.NegativeInfinity;

        public event Action<Trap> Fired;
        public event Action<Trap> Broken;

        /// <summary>Herhangi bir tuzak oyuncuya gerçekten hasar verdi (takla ve dokunulmazlıkta değil; ipuçları dinler).</summary>
        public static event Action<Trap> PlayerHurt;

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

        private Cooldown Rearm => rearm ??= new Cooldown(rearmSeconds);

        /// <summary>Çarpışan nesne canlı oyuncuysa ve tuzak kurulduysa vurur.</summary>
        public bool TryHit(Collider2D other)
        {
            var health = other.GetComponentInParent<Health>();
            if (IsBroken || health == null || health.IsDead || health.Faction != Faction.Player || health.IsHazardImmune)
                return false;
            if (!Rearm.TryUse(Time.time))
                return false;

            if (health.TakeDamage(new DamageInfo(damage, Vector2.zero, 0f, gameObject)) > 0)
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

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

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
            if (Time.time >= flashUntil && spriteRenderer.color == firedColor)
                spriteRenderer.color = baseColor;
            if (!SpikesUp && armedSprite != null && spriteRenderer.sprite != armedSprite)
                spriteRenderer.sprite = armedSprite;
        }
    }
}
