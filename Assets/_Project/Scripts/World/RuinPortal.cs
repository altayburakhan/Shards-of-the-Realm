using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Kayıp Harabeler (Keşif + Gizem) ışınlanma kapısı: eşiyle birlikte konur; oyuncu üstüne basınca eşinin yanına
    /// ışınlanır. Gidip gelmesin diye iki kapı da kısa bir süre (Cooldown) kapanır. Görseli turkuaz girdaplı taş halka,
    /// ışığı titrer (LightFlicker).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class RuinPortal : MonoBehaviour
    {
        public const float Cooldown = 1.2f;
        public static readonly Color PortalColor = new Color(0.3f, 0.95f, 0.9f);

        private float readyAt;

        public RuinPortal Partner { get; private set; }
        public bool IsReady => Time.time >= readyAt;

        /// <summary>İki kapıyı birbirine bağlar.</summary>
        public static void Link(RuinPortal a, RuinPortal b)
        {
            a.Partner = b;
            b.Partner = a;
        }

        /// <summary>who'yu eşine ışınlar (hazırsa); ışınlandıysa true.</summary>
        public bool Teleport(Transform who)
        {
            if (Partner == null || who == null || !IsReady || !Partner.IsReady)
                return false;
            readyAt = Partner.readyAt = Time.time + Cooldown;
            who.position = Partner.transform.position;
            if (who.TryGetComponent(out Rigidbody2D body))
            {
                body.position = Partner.transform.position;
                body.linearVelocity = Vector2.zero;
            }
            SfxPlayer.Play(SfxId.RoomTransition, Partner.transform.position);
            return true;
        }

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (ExitPortal.IsPlayer(other))
                Teleport(other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform);
        }
    }
}
