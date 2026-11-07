using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// İki nokta arasında görüş var mı? Görüşü yalnızca duvar gibi sabit, katı şeyler keser (duvar katmanı, sütun,
    /// gizli geçit duvarı, dikilmiş kalkan): tetikleyiciler (çukur, tuzak, çıkış, ok) ve hareket eden gövdeler
    /// (oyuncu, düşmanlar) kesmez.
    /// </summary>
    public static class LineOfSight
    {
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[16];
        private static readonly ContactFilter2D SolidOnly = new ContactFilter2D { useTriggers = false };

        public static bool IsClear(Vector2 from, Vector2 to) => IsClear(from, to, null);

        /// <summary>Arada engel yoksa true; target'ın kendi çarpıştırıcıları engel sayılmaz (ör. kılıçla vurulan gizli duvar).</summary>
        public static bool IsClear(Vector2 from, Vector2 to, Transform target)
        {
            var count = Physics2D.Linecast(from, to, SolidOnly, Hits);
            for (var i = 0; i < count; i++)
            {
                var collider = Hits[i].collider;
                if (target != null && collider != null && collider.transform.IsChildOf(target))
                    continue;
                if (Blocks(collider))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Bu genişlikte bir gövde (yarıçap) aradaki yolu duvara takılmadan geçer mi? Dar tünel ağzında düz gidip köşeye
        /// yüklenen düşmanlar için (SHA-6).
        /// </summary>
        public static bool IsWideClear(Vector2 from, Vector2 to, float radius)
        {
            var delta = to - from;
            var distance = delta.magnitude;
            if (distance < 0.0001f || radius <= 0f)
                return IsClear(from, to);
            var count = Physics2D.CircleCast(from, radius, delta / distance, SolidOnly, Hits, distance);
            for (var i = 0; i < count; i++)
            {
                if (Blocks(Hits[i].collider))
                    return false;
            }
            return true;
        }

        /// <summary>Bu collider görüşü keser mi? (Katı ve hareket etmeyen.)</summary>
        public static bool Blocks(Collider2D collider)
        {
            if (collider == null || collider.isTrigger)
                return false;
            var body = collider.attachedRigidbody;
            return body == null || body.bodyType != RigidbodyType2D.Dynamic;
        }
    }
}
