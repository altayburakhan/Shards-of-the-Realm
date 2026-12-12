using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>Oyuncunun yanına gelip tuşla kullanabildiği şey (ör. yerdeki silah).</summary>
    public interface IInteractable
    {
        bool CanInteract { get; }
        Vector2 Position { get; }
        /// <summary>En yakın etkileşilebilir nesne oyuncuya göre bu olunca true (ör. "[E] Al" yazısını göster).</summary>
        void SetFocused(bool focused);
        void Interact(GameObject player);
    }

    /// <summary>Telefonda yanında durunca kendiliğinden kullanılmaz (ör. kendi dikilmiş kalkan duvarı; SHA-153).</summary>
    public interface INoAutoInteract
    {
    }

    /// <summary>
    /// Telefonda yalnız yakında düşman yokken kendiliğinden kullanılır (SHA-222; ör. dikilmiş kalkan duvarı: savaşta
    /// sökülmesin ama savaş bitince geri alınabilsin).
    /// </summary>
    public interface ICalmAutoInteract
    {
    }

    /// <summary>Yakında kullanılacak bir şey yokken etkileşim tuşunun yaptığı iş (ör. kalkanı duvar olarak dikmek).</summary>
    public interface IInteractFallback
    {
        bool TryUse();
    }

    /// <summary>
    /// Yakındaki etkileşilebilir nesnelerden en yakınını odaklar (üstünde tuş ipucu çıkar);
    /// TryInteract (etkileşim tuşu) onu kullanır.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float radius = 0.8f;

        private readonly Collider2D[] hits = new Collider2D[16];
        // Tetikleyiciler dahil her şey (yerdeki eşyaların çarpıştırıcısı tetikleyicidir).
        private static readonly ContactFilter2D AllColliders = ContactFilter2D.noFilter;
        private readonly List<IInteractable> nearby = new List<IInteractable>();
        private IInteractable focused;

        public IInteractable Focused => focused;
        public float Radius => radius;

        /// <summary>Konuma en yakın, kullanılabilir nesne (yoksa null).</summary>
        public static IInteractable Nearest(IReadOnlyList<IInteractable> candidates, Vector2 from)
        {
            IInteractable best = null;
            var bestDistance = float.MaxValue;
            // Dizinle: arayüz listesinde foreach sayacı kutulayıp her kare çöp üretiyordu.
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate == null || !candidate.CanInteract)
                    continue;
                var distance = (candidate.Position - from).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private void Update() => Refresh();

        /// <summary>Odaklanan nesneyi günceller (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Refresh()
        {
            nearby.Clear();
            var count = Physics2D.OverlapCircle(transform.position, radius, AllColliders, hits);
            for (var i = 0; i < count; i++)
            {
                if (hits[i] != null && hits[i].TryGetComponent(out IInteractable interactable))
                    nearby.Add(interactable);
            }
            Focus(Nearest(nearby, transform.position));
        }

        /// <summary>Odaktaki nesneyi kullanır; kullandıysa true.</summary>
        public bool TryInteract()
        {
            if (focused == null || !focused.CanInteract)
                return false;
            focused.Interact(gameObject);
            Refresh();
            return true;
        }

        private void Focus(IInteractable next)
        {
            if (ReferenceEquals(next, focused))
                return;
            if (focused is Object alive && alive != null)
                focused.SetFocused(false);
            focused = next;
            focused?.SetFocused(true);
        }

        private void OnDisable() => Focus(null);
    }
}
