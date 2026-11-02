using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Fırlatılan kalkan (Lanetli Şövalye öfkeye girerken): düz bir çizgide distance kadar gider, sonra sahibine döner.
    /// Lanetli olduğu için duvarlardan geçer. Gidişte ve dönüşte değdiği oyuncuya birer kez vurur (bloklanabilir:
    /// vuruş yönü kalkanın gidiş yönüdür). Sahibine varınca ya da sahibi yok olunca kaybolur.
    /// </summary>
    public class ShieldBoomerang : MonoBehaviour
    {
        public const float HitRadius = 0.55f;
        public const float SpinDegreesPerSecond = 900f;
        private const float CatchDistance = 0.4f;

        private readonly HashSet<Health> hitThisPass = new HashSet<Health>();
        private Transform owner;
        private Vector2 direction;
        private float distance;
        private float speed;
        private int damage;
        private float knockback;
        private float travelled;

        public bool IsReturning { get; private set; }

        public static ShieldBoomerang Launch(Transform owner, Vector2 direction, float distance, float speed, int damage,
            float knockback, Sprite sprite)
        {
            var go = new GameObject("ThrownShield");
            go.transform.position = owner.position;
            var shield = go.AddComponent<ShieldBoomerang>();
            shield.owner = owner;
            shield.direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.down;
            shield.distance = Mathf.Max(0f, distance);
            shield.speed = Mathf.Max(0.1f, speed);
            shield.damage = damage;
            shield.knockback = knockback;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite != null ? sprite : TelegraphShapes.Circle;
            renderer.color = sprite != null ? Color.white : new Color(0.6f, 0.3f, 0.85f, 0.9f);
            renderer.sortingOrder = 6;
            if (sprite == null)
                go.transform.localScale = Vector3.one * HitRadius * 2f;
            return shield;
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime)
        {
            if (owner == null)
            {
                Remove();
                return;
            }
            var position = (Vector2)transform.position;
            Vector2 move;
            if (!IsReturning)
            {
                var step = Mathf.Min(speed * deltaTime, distance - travelled);
                move = direction * step;
                travelled += step;
                if (travelled >= distance - 0.001f)
                {
                    IsReturning = true;
                    hitThisPass.Clear();
                }
            }
            else
            {
                var toOwner = (Vector2)owner.position - position;
                if (toOwner.magnitude <= CatchDistance + speed * deltaTime)
                {
                    Remove();
                    return;
                }
                move = toOwner.normalized * speed * deltaTime;
            }
            transform.position = position + move;
            transform.Rotate(0f, 0f, SpinDegreesPerSecond * deltaTime);
            HitAround(move.sqrMagnitude > 0f ? move.normalized : direction);
        }

        private void HitAround(Vector2 moving)
        {
            foreach (var collider in Physics2D.OverlapCircleAll(transform.position, HitRadius))
            {
                var health = collider.GetComponentInParent<Health>();
                if (health == null || health.Faction != Faction.Player || health.IsDead || !hitThisPass.Add(health))
                    continue;
                health.TakeDamage(new DamageInfo(damage, moving, knockback, owner != null ? owner.gameObject : null));
            }
        }

        private void Remove()
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void Update() => Tick(Time.deltaTime);
    }
}
