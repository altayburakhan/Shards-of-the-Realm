using System;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Gizli odanın kapısındaki kırılabilir duvar. Görünüşü haritadaki duvar karosudur (kapı hücresi kaya gibi çizilir);
    /// bu nesne yalnızca vuruş alanı ve çok hafif bir çatlak ipucu taşır.
    /// Oyuncunun kılıcı "düşman" sandığı için vurulabilir (Health, Faction.Enemy, 1 can).
    /// Kırılınca Revealed olayını yayar (oda açılır) ve kendini yok eder.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Collider2D))]
    public class SecretWall : MonoBehaviour
    {
        public event Action<SecretWall> Revealed;

        public bool IsRevealed { get; private set; }

        /// <summary>Duvarı kırar (kılıç vuruşu dışında, ör. testler veya ileride bomba).</summary>
        public void Reveal()
        {
            if (IsRevealed)
                return;

            IsRevealed = true;
            SfxPlayer.Play(SfxId.SecretReveal, transform.position);
            Revealed?.Invoke(this);
            Destroy(gameObject);
        }

        private void Awake()
        {
            var health = GetComponent<Health>();
            // Tek vuruşta kırılır; kılıç bunu düşman sayar ama düşmanlar oyuncuya vurduğu için ona dokunmaz.
            health.Configure(1, Faction.Enemy, 0f);
            health.CountsAsKill = false;
        }

        private void OnEnable() => GetComponent<Health>().Died += Reveal;

        private void OnDisable() => GetComponent<Health>().Died -= Reveal;
    }
}
