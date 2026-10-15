using System;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Bölüm çıkışı. "Player" etiketli karakter içine girince Reached olayını bir kez yayar.
    /// Yeni bölüm kurulurken ResetPortal ile tekrar kullanılabilir hale gelir.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ExitPortal : MonoBehaviour
    {
        public const string PlayerTag = "Player";

        public event Action Reached;

        public bool IsActivated { get; private set; }

        public void ResetPortal() => IsActivated = false;

        /// <summary>Çarpışan nesne oyuncu mu? (Collider bir alt nesnede olsa bile gövdeye bakılır.)</summary>
        public static bool IsPlayer(Collider2D other)
        {
            var owner = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            return owner.CompareTag(PlayerTag);
        }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsActivated || !IsPlayer(other))
                return;

            IsActivated = true;
            Reached?.Invoke();
        }
    }
}
