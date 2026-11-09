using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Çukur katmanı. Bir canlının ayağı (çarpışma merkezi) çukurun FallDepth kadar içine girince düşer (kenardaki şerit
    /// basılabilir; SHA-64: kenarı sıyırmak, takla tam kenarda bitmek öldürmez):
    /// oyuncu düşerse ölür ve oyun biter, düşman düşerse ölür (Kalkan Darbesi ile itilebilir).
    /// Yuvarlanırken çukurun üstünden geçilebilir; yuvarlanma çukurun üstünde biterse düşülür. Uçan düşmanlar düşmez.
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class PitHazard : MonoBehaviour, IHazardZone
    {
        /// <summary>
        /// Ayak çukura en yakın sağlam kenardan bu kadar (birim) girince düşülür. Çukurlar tek hücre (PitCarver): ortadaki
        /// 0.6 x 0.6 alan düşürür, çevresindeki 0.2 birimlik şerit basılabilir.
        /// </summary>
        public const float FallDepth = 0.2f;

        private readonly List<Collider2D> inside = new List<Collider2D>();
        private Tilemap tilemap;

        public event Action<Health> Fell;

        /// <summary>Bu nokta bir çukur hücresinin içinde mi?</summary>
        public static bool IsOverPit(Tilemap pits, Vector3 worldPoint) =>
            pits != null && pits.HasTile(pits.WorldToCell(worldPoint));

        /// <summary>Nokta çukurun düşürecek kadar içinde mi (kenardan FallDepth'ten derin)?</summary>
        public static bool IsDeepInPit(Tilemap pits, Vector3 worldPoint)
        {
            if (!IsOverPit(pits, worldPoint))
                return false;
            return !NearestSafePoint(pits, worldPoint, out _, out var depth) || depth > FallDepth;
        }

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
            if (!IsDeepInPit(Tilemap, feet))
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
