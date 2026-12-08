using System;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Havada uçan kılıç ya da kalkan (Ruh Kılıçları, Kalkan Fırlatma): önce kısa süre yükselir (isteğe bağlı), sonra
    /// hedefe uçar; değince Arrived çağrılır ve bir sonraki hedefi döndürür (sekme). Sonraki yoksa sahibine döner (kalkan)
    /// ya da sönerek yok olur (kılıç). Sprite yukarıyı gösterir; uçuş yönüne çevrilir ya da döner.
    /// </summary>
    public class FlyingBlade : MonoBehaviour
    {
        public const float HitDistance = 0.35f;
        public const float MaxLifetime = 5f;
        public const float FadeSeconds = 0.25f;

        private SpriteRenderer sprite;
        private Health target;
        private Transform home;
        private Func<Health, Health> arrived;
        private float speed;
        private float spin;
        private float riseUntil;
        private float bornAt;
        private float fadeFrom = -1f;
        private Color baseColor;
        private Vector2 lastDirection = Vector2.up;
        private float artAngle = 90f;

        /// <summary>
        /// Uçan bıçağı kurar. spin: derece/sn (0 = uçuş yönüne bakar). rise: önce bu kadar sn yükselir. home: sekecek
        /// hedef kalmayınca döneceği yer (null = söner).
        /// </summary>
        public static FlyingBlade Launch(Vector2 from, Sprite art, Color color, Material material, SpriteRenderer sortLike,
            Health first, float speed, float spin, float rise, Transform home, Func<Health, Health> arrived)
        {
            var go = new GameObject(nameof(FlyingBlade));
            go.transform.position = from;
            var blade = go.AddComponent<FlyingBlade>();
            blade.sprite = go.AddComponent<SpriteRenderer>();
            blade.sprite.sprite = art;
            blade.sprite.color = color;
            if (material != null)
                blade.sprite.sharedMaterial = material;
            if (sortLike != null)
            {
                blade.sprite.sortingLayerID = sortLike.sortingLayerID;
                blade.sprite.sortingOrder = sortLike.sortingOrder + 20;
            }
            blade.baseColor = color;
            blade.target = first;
            blade.speed = speed;
            blade.spin = spin;
            blade.home = home;
            blade.arrived = arrived;
            blade.bornAt = Time.time;
            blade.riseUntil = Time.time + rise;
            return blade;
        }

        /// <summary>Görselin baktığı yön (derece; 90 = yukarı, 45 = sağ üst çapraz).</summary>
        public FlyingBlade WithArtAngle(float degrees)
        {
            artAngle = degrees;
            return this;
        }

        private void Update()
        {
            if (fadeFrom >= 0f)
            {
                var k = 1f - (Time.time - fadeFrom) / FadeSeconds;
                if (k <= 0f)
                {
                    Destroy(gameObject);
                    return;
                }
                var c = baseColor;
                c.a *= k;
                sprite.color = c;
                transform.position += (Vector3)(lastDirection * speed * 0.3f * Time.deltaTime);
                return;
            }
            if (Time.time - bornAt > MaxLifetime)
            {
                Fade();
                return;
            }
            if (spin != 0f)
                transform.Rotate(0f, 0f, spin * Time.deltaTime);
            if (Time.time < riseUntil)
            {
                transform.position += Vector3.up * 1.2f * Time.deltaTime;
                if (target != null && spin == 0f)
                    Face((Vector2)target.transform.position - (Vector2)transform.position);
                return;
            }

            Vector2 goal;
            var returning = target == null || target.IsDead;
            if (returning)
            {
                if (home == null)
                {
                    Fade();
                    return;
                }
                goal = home.position;
            }
            else
                goal = target.transform.position;

            var delta = goal - (Vector2)transform.position;
            if (delta.magnitude <= HitDistance)
            {
                if (returning)
                {
                    Destroy(gameObject);
                    return;
                }
                target = arrived?.Invoke(target);
                return;
            }
            lastDirection = delta.normalized;
            if (spin == 0f)
                Face(lastDirection);
            transform.position += (Vector3)(lastDirection * Mathf.Min(speed * Time.deltaTime, delta.magnitude));
        }

        private void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - artAngle);
        }

        private void Fade()
        {
            if (fadeFrom < 0f)
                fadeFrom = Time.time;
        }
    }
}
