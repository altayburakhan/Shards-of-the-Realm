using System;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Gölge Avcı (Tehlikeli Labirent): bölüm boyunca oyuncuyu kovalayan, öldürülemeyen karanlık iskelet. Vuruşlar canını
    /// düşürmez ama sayılır; HitsToRepel vuruşta püskürür: FleeSeconds boyunca kaybolur, sonra haritanın uzak bir yerinde
    /// yeniden belirir (Reappear; SpawnDirector yer seçer). Her püskürtmede Repelled (ödül). Bölüm sayısına katılmaz.
    /// </summary>
    public class ShadowHunter : MonoBehaviour, IIncomingDamageFilter, ILethalDamageGuard
    {
        public const int HitsToRepel = Generation.RuleValues.HunterHitsToRepel;
        public const float FleeSeconds = 15f;
        /// <summary>Hızı oyuncunun temel hızının bu katı (yavaş ama ısrarcı).</summary>
        public const float SpeedOfPlayer = 0.85f;
        public const float Scale = 1.3f;
        public static readonly Color ShadowTint = new Color(0.32f, 0.22f, 0.42f);
        public static readonly Color AuraColor = new Color(0.55f, 0.25f, 1f);

        private float returnAt = -1f;
        private Health health;

        public int Hits { get; private set; }
        public int TimesRepelled { get; private set; }
        public bool IsAway => returnAt >= 0f;

        /// <summary>Püskürtüldü (kaçıncı kez, yeri): ödül düşmeli.</summary>
        public event Action<ShadowHunter, int, Vector3> Repelled;
        /// <summary>Kaçışı bitti: yeniden belireceği yer (yoksa olduğu yerde).</summary>
        public Func<Vector3> Reappear { get; set; }

        /// <summary>Görünüşü: koyu mor gövde, iri boy, mor ışık.</summary>
        public void Dress()
        {
            health = GetComponent<Health>();
            if (health != null)
                health.CountsAsKill = false;
            name = "ShadowHunter";
            transform.localScale = Vector3.one * Scale;
            var body = GetComponentInChildren<SpriteRenderer>();
            if (body != null)
                body.color = ShadowTint;
            if (TryGetComponent(out HitFlash flash))
                flash.SetBaseColor(ShadowTint);
            var aura = new GameObject("ShadowAura").AddComponent<Light2D>();
            aura.transform.SetParent(transform, false);
            aura.lightType = Light2D.LightType.Point;
            aura.color = AuraColor;
            aura.intensity = 0.8f;
            aura.pointLightOuterRadius = 2f;
        }

        public DamageInfo Filter(DamageInfo hit)
        {
            if (IsAway || hit.Amount <= 0)
                return hit.With(0, 0f);
            Hits++;
            if (Hits >= HitsToRepel)
                Flee();
            // Vuruş sayılır, can düşmez; geri tepme kalır.
            return hit.With(0, hit.Knockback);
        }

        /// <summary>Süreli hasar da öldüremez.</summary>
        public bool PreventDeath(Health target)
        {
            target.Heal(target.Max);
            return true;
        }

        /// <summary>Püskürür: gizlenir, FleeSeconds sonra döner.</summary>
        public void Flee()
        {
            Hits = 0;
            TimesRepelled++;
            returnAt = Time.time + FleeSeconds;
            SfxPlayer.Play(SfxId.SecretReveal, transform.position);
            Repelled?.Invoke(this, TimesRepelled, transform.position);
            SetPresent(false);
        }

        private void SetPresent(bool present)
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                renderer.enabled = present;
            foreach (var light in GetComponentsInChildren<Light2D>(true))
                light.enabled = present;
            foreach (var collider in GetComponents<Collider2D>())
                collider.enabled = present;
            if (TryGetComponent(out EnemyController controller))
                controller.enabled = present;
            if (TryGetComponent(out Rigidbody2D body))
                body.linearVelocity = Vector2.zero;
        }

        /// <summary>Kaçış süresi bittiyse yeniden belirir (testlerde elle).</summary>
        public void Tick(float now)
        {
            if (!IsAway || now < returnAt)
                return;
            returnAt = -1f;
            if (Reappear != null)
                transform.position = Reappear();
            SetPresent(true);
            if (TryGetComponent(out EnemyController controller))
                controller.Hunt();
        }

        private void Update() => Tick(Time.time);
    }
}
