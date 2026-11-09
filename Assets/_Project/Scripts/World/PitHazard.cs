using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Çukur katmanı. Bir canlının ayağı (çarpışma merkezi) çukur hücresine girince içine düşer:
    /// oyuncu düşerse ölür ve oyun biter, düşman düşerse ölür (Kalkan Darbesi ile itilebilir).
    /// Yuvarlanırken çukurun üstünden geçilebilir; yuvarlanma çukurun üstünde biterse düşülür. Uçan düşmanlar düşmez.
    /// Kenar yardımı (SHA-64): oyuncunun ayağı çukura son sağlam yerinden en çok EdgeGrace kadar girdiyse (hızlıyken
    /// kenarı sıyırmak, takla tam kenarda bitmek) oyuncu o yere geri itilir; yardım EdgeGraceCooldown'da bir işler, yani
    /// bilerek içeri yürüyen ya da çukurun ortasına düşen yine düşer.
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class PitHazard : MonoBehaviour, IHazardZone
    {
        /// <summary>Ayağın son sağlam yerden bu kadar (birim) içerisi kenar sayılır.</summary>
        public const float EdgeGrace = 0.35f;
        /// <summary>Kenar yardımı en sık bu kadar saniyede bir.</summary>
        public const float EdgeGraceCooldown = 0.75f;

        private readonly List<Collider2D> inside = new List<Collider2D>();
        private readonly Dictionary<Rigidbody2D, Vector2> lastSafe = new Dictionary<Rigidbody2D, Vector2>();
        private readonly Dictionary<Rigidbody2D, float> lastRescue = new Dictionary<Rigidbody2D, float>();
        private Tilemap tilemap;

        /// <summary>Kenar yardımı oyuncuyu geri itti.</summary>
        public event Action<Rigidbody2D> Rescued;

        public event Action<Health> Fell;

        /// <summary>Bu nokta bir çukur hücresinin içinde mi?</summary>
        public static bool IsOverPit(Tilemap pits, Vector3 worldPoint) =>
            pits != null && pits.HasTile(pits.WorldToCell(worldPoint));

        /// <summary>Düşmeye uygunsa düşürür ve true döner.</summary>
        public bool TryFall(Collider2D other)
        {
            var body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out Health health) || health.IsDead || health.IsHazardImmune)
                return false;
            if (body.GetComponent<PitFall>() != null)
                return false;
            body.TryGetComponent(out PlayerMovement movement);
            if (movement != null && movement.IsDashing)
                return false;
            if (body.TryGetComponent(out Gameplay.Enemies.EnemyController enemy) && enemy.IsFlying)
                return false;

            var feet = other.bounds.center;
            var isPlayer = movement != null;
            if (!IsOverPit(Tilemap, feet))
            {
                if (isPlayer)
                    lastSafe[body] = body.position;
                return false;
            }
            if (isPlayer && TryRescue(body, feet))
                return false;

            PitFall.Begin(body.gameObject, Tilemap.GetCellCenterWorld(Tilemap.WorldToCell(feet)));
            Fell?.Invoke(health);
            return true;
        }

        /// <summary>Ayak çukura kenardan az girdiyse oyuncuyu son sağlam yerine iter (bekleme süresi dolduysa).</summary>
        private bool TryRescue(Rigidbody2D body, Vector3 feet)
        {
            if (!lastSafe.TryGetValue(body, out var safe))
                return false;
            var now = Time.time;
            if (lastRescue.TryGetValue(body, out var last) && now - last < EdgeGraceCooldown)
                return false;
            var safeFeet = (Vector2)feet - body.position + safe;
            if (Vector2.Distance(feet, safeFeet) > EdgeGrace)
                return false;
            lastRescue[body] = now;
            body.position = safe;
            body.linearVelocity = Vector2.zero;
            Rescued?.Invoke(body);
            return true;
        }

        private Tilemap Tilemap => tilemap != null ? tilemap : tilemap = GetComponent<Tilemap>();

        // Trap'teki gibi: duran gövdelere OnTriggerStay gelmeyebilir; içeridekiler her fizik adımında denenir.
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!inside.Contains(other))
                inside.Add(other);
            TryFall(other);
        }

        private void OnTriggerExit2D(Collider2D other) => inside.Remove(other);

        private void FixedUpdate()
        {
            for (var i = inside.Count - 1; i >= 0; i--)
            {
                if (inside[i] == null || !inside[i].enabled)
                    inside.RemoveAt(i);
                else if (TryFall(inside[i]))
                    inside.RemoveAt(i);
            }
        }
    }
}
