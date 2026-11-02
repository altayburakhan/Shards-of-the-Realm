using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Lanetli iz (Lanetli Şövalye'nin hamlesi): yerde mor bir daire; üstünde duran oyuncuya her tickSeconds'ta damage
    /// hasar verir, süresi bitince solarak kaybolur. Düşmanlar boş dolaşırken içine girmez (IHazardZone).
    /// </summary>
    public class CursedGround : MonoBehaviour, IHazardZone
    {
        public static readonly Color TrailColor = new Color(0.55f, 0.15f, 0.75f, 0.5f);
        private const float FadeSeconds = 0.5f;

        private SpriteRenderer sprite;
        private GameObject source;
        private float radius;
        private float remaining;
        private float tickSeconds;
        private float tickTimer;
        private int damage;

        public float Remaining => remaining;
        public int Damage => damage;
        public float Radius => radius;

        public static CursedGround Create(Vector2 position, float radius, float seconds, int damage, float tickSeconds, GameObject source)
        {
            var go = new GameObject("CursedGround");
            go.transform.position = position;
            var ground = go.AddComponent<CursedGround>();
            ground.radius = Mathf.Max(0.1f, radius);
            ground.remaining = Mathf.Max(0f, seconds);
            ground.damage = Mathf.Max(0, damage);
            ground.tickSeconds = Mathf.Max(0.05f, tickSeconds);
            // İlk vuruş bir tick sonra (hamlenin kendi vuruşuyla üst üste binmesin).
            ground.tickTimer = ground.tickSeconds;
            ground.source = source;
            ground.sprite = go.AddComponent<SpriteRenderer>();
            ground.sprite.sprite = TelegraphShapes.Circle;
            ground.sprite.color = TrailColor;
            // Zeminin üstünde, uyarıların altında.
            ground.sprite.sortingOrder = 1;
            go.transform.localScale = Vector3.one * ground.radius * 2f;
            return ground;
        }

        /// <summary>Zamanı ilerletir: tick dolunca içindeki oyuncuya vurur (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime)
        {
            remaining -= deltaTime;
            tickTimer -= deltaTime;
            if (remaining > 0f && tickTimer <= 0f)
            {
                tickTimer += tickSeconds;
                foreach (var collider in Physics2D.OverlapCircleAll(transform.position, radius))
                {
                    var health = collider.GetComponentInParent<Health>();
                    if (health != null && health.Faction == Faction.Player && !health.IsDead)
                        health.TakeDamageOverTime(damage, source);
                }
            }
            if (sprite != null)
                sprite.color = new Color(TrailColor.r, TrailColor.g, TrailColor.b,
                    TrailColor.a * Mathf.Clamp01(remaining / FadeSeconds));
            if (remaining <= 0f)
                Remove();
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
