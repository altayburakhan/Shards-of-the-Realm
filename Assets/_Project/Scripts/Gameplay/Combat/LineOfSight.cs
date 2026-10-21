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

        public static bool IsClear(Vector2 from, Vector2 to)
        {
            var count = Physics2D.Linecast(from, to, SolidOnly, Hits);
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
