using System;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Bölüm çıkışı. "Player" etiketli karakter içine girince Reached olayını bir kez yayar.
    /// Yeni bölüm kurulurken ResetPortal ile tekrar kullanılabilir (ve kilitsiz) hale gelir.
    /// Kilitliyken görünmez, ışığı söner ve oyuncuyu algılamaz (ör. tüm düşmanlar ölene kadar).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ExitPortal : MonoBehaviour
    {
        public const string PlayerTag = "Player";

        public event Action Reached;

        public bool IsActivated { get; private set; }
        public bool IsLocked { get; private set; }

        public void ResetPortal()
        {
            IsActivated = false;
            SetLocked(false);
        }

        /// <summary>Kilitliyken açılırsa (bölüm temizlendi) açılma sesi çalar; kapı uzakta olsa da duyulsun diye konumsuz.</summary>
        public void SetLocked(bool locked)
        {
            if (IsLocked && !locked)
                SfxPlayer.Play(SfxId.ExitOpen);
            IsLocked = locked;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                renderer.enabled = !locked;
            foreach (var glow in GetComponentsInChildren<Light2D>(true))
                glow.enabled = !locked;
        }

        /// <summary>Çarpışan nesne oyuncu mu? (Collider bir alt nesnede olsa bile gövdeye bakılır.)</summary>
        public static bool IsPlayer(Collider2D other)
        {
            var owner = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            return owner.CompareTag(PlayerTag);
        }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other) => TryActivate(other);

        // Kilit, oyuncu zaten kapının üstündeyken açılırsa Enter bir daha gelmez.
        private void OnTriggerStay2D(Collider2D other) => TryActivate(other);

        private void TryActivate(Collider2D other)
        {
            if (IsActivated || IsLocked || !IsPlayer(other))
                return;

            IsActivated = true;
            Reached?.Invoke();
        }
    }
}
