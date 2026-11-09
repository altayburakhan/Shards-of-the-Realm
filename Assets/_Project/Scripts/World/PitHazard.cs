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
    /// Kenar yardımı (SHA-64): oyuncunun ayağı çukura en yakın sağlam kenardan en çok EdgeGrace kadar girdiyse (hızlıyken
    /// kenarı sıyırmak, takla tam kenarda bitmek) oyuncu o kenarın EdgeMargin kadar dışına itilir. Nereden gelindiğine
    /// bakılmaz, yalnız ne kadar içeri girildiğine: takla ortasında başlayıp kenarda biten de kurtulur. Çukurun çevresi
    /// hep zemindir (PitCarver), itilen yer yürünebilir. Yardım EdgeGraceCooldown'da bir işler: bilerek içeri yürüyen ya
    /// da çukurun ortasına düşen yine düşer.
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class PitHazard : MonoBehaviour, IHazardZone
    {
        /// <summary>
        /// Ayağın en yakın sağlam kenardan bu kadar (birim) içerisi kenar sayılır. Çukurlar tek hücre (PitCarver): ortadaki
        /// 0.6 x 0.6 alan kesin düşürür, çevresindeki 0.2 birimlik şerit kurtarır.
        /// </summary>
        public const float EdgeGrace = 0.2f;
        /// <summary>İtilen ayak kenarın bu kadar dışında durur (hemen yeniden içeri kaymasın).</summary>
        public const float EdgeMargin = 0.08f;
        /// <summary>Kenar yardımı en sık bu kadar saniyede bir.</summary>
        public const float EdgeGraceCooldown = 0.5f;

        private readonly List<Collider2D> inside = new List<Collider2D>();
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
                return false;
            if (isPlayer && TryRescue(body, feet))
                return false;

            PitFall.Begin(body.gameObject, Tilemap.GetCellCenterWorld(Tilemap.WorldToCell(feet)));
            Fell?.Invoke(health);
            return true;
        }

        /// <summary>
        /// Çukurdaki noktaya en yakın sağlam (çukursuz) yer: komşu 8 hücreden çukur olmayanların en yakın noktası.
        /// depth: o noktaya uzaklık (ayağın çukura ne kadar girdiği). Çevrede sağlam hücre yoksa false.
        /// </summary>
        public static bool NearestSafePoint(Tilemap pits, Vector3 worldPoint, out Vector2 point, out float depth)
        {
            point = worldPoint;
            depth = float.PositiveInfinity;
            if (pits == null)
                return false;
            var cell = pits.WorldToCell(worldPoint);
            var size = (Vector2)pits.layoutGrid.cellSize;
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    var next = cell + new Vector3Int(dx, dy, 0);
                    if ((dx == 0 && dy == 0) || pits.HasTile(next))
                        continue;
                    Vector2 min = pits.CellToWorld(next);
                    var nearest = new Vector2(Mathf.Clamp(worldPoint.x, min.x, min.x + size.x),
                        Mathf.Clamp(worldPoint.y, min.y, min.y + size.y));
                    var distance = Vector2.Distance(worldPoint, nearest);
                    if (distance < depth)
                    {
                        depth = distance;
                        point = nearest;
                    }
                }
            }
            return !float.IsPositiveInfinity(depth);
        }

        /// <summary>Ayak çukura kenardan az girdiyse oyuncuyu en yakın kenarın biraz dışına iter (bekleme süresi dolduysa).</summary>
        private bool TryRescue(Rigidbody2D body, Vector3 feet)
        {
            var now = Time.time;
            if (lastRescue.TryGetValue(body, out var last) && now - last < EdgeGraceCooldown)
                return false;
            if (!NearestSafePoint(Tilemap, feet, out var edge, out var depth) || depth > EdgeGrace)
                return false;
            var outward = depth > 1e-4f ? (edge - (Vector2)feet) / depth : Vector2.zero;
            var target = edge + outward * EdgeMargin;
            lastRescue[body] = now;
            body.position += target - (Vector2)feet;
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
