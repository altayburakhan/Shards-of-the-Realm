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
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class PitHazard : MonoBehaviour, IHazardZone
    {
        private readonly List<Collider2D> inside = new List<Collider2D>();
        private Tilemap tilemap;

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
            if (body.TryGetComponent(out PlayerMovement movement) && movement.IsDashing)
                return false;
            if (body.TryGetComponent(out Gameplay.Enemies.EnemyController enemy) && enemy.IsFlying)
                return false;

            var feet = other.bounds.center;
            if (!IsOverPit(Tilemap, feet))
                return false;

            PitFall.Begin(body.gameObject, Tilemap.GetCellCenterWorld(Tilemap.WorldToCell(feet)));
            Fell?.Invoke(health);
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
