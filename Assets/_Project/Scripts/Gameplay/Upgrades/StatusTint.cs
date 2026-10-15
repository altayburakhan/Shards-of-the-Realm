using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Geçici durumları (Karşı Saldırı hazır, Kana Kana aktif) karakterin rengiyle gösterir.
    /// Birden fazla istek varsa en son gelen görünür; bırakılınca bir öncekine / normale döner.
    /// Vurulma kırmızısıyla çakışmaması için rengi HitFlash üzerinden verir.
    /// </summary>
    public class StatusTint : MonoBehaviour
    {
        private readonly List<(object source, Color color)> requests = new List<(object, Color)>();
        private HitFlash flash;
        private SpriteRenderer sprite;
        private Color normal = Color.white;

        public Color Current => requests.Count > 0 ? requests[requests.Count - 1].color : normal;

        public void Request(object source, Color color)
        {
            requests.RemoveAll(r => r.source == source);
            requests.Add((source, color));
            Apply();
        }

        public void Release(object source)
        {
            if (requests.RemoveAll(r => r.source == source) > 0)
                Apply();
        }

        private void Awake()
        {
            flash = GetComponent<HitFlash>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null)
                normal = sprite.color;
        }

        private void Apply()
        {
            if (flash != null)
                flash.SetBaseColor(Current);
            else if (sprite != null)
                sprite.color = Current;
        }
    }
}
