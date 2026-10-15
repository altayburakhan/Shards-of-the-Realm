using System;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Gizli odanın kapısını kapatan, normal duvar gibi görünen kırılabilir duvar.
    /// Oyuncunun kılıcı "düşman" sandığı için vurulabilir (Health, Faction.Enemy, 1 can).
    /// Kırılınca odayı saklayan karartmayı kaldırır ve Revealed olayını yayar.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Collider2D))]
    public class SecretWall : MonoBehaviour
    {
        [SerializeField] private GameObject fog;

        public event Action<SecretWall> Revealed;

        public bool IsRevealed { get; private set; }
        public GameObject Fog => fog;

        public void SetFog(GameObject roomFog) => fog = roomFog;

        /// <summary>Duvarı kırar (kılıç vuruşu dışında, ör. testler veya ileride bomba).</summary>
        public void Reveal()
        {
            if (IsRevealed)
                return;

            IsRevealed = true;
            if (fog != null)
                Destroy(fog);
            Revealed?.Invoke(this);
            Destroy(gameObject);
        }

        private void Awake()
        {
            var health = GetComponent<Health>();
            // Tek vuruşta kırılır; kılıç bunu düşman sayar ama düşmanlar oyuncuya vurduğu için ona dokunmaz.
            health.Configure(1, Faction.Enemy, 0f);
        }

        private void OnEnable() => GetComponent<Health>().Died += Reveal;

        private void OnDisable() => GetComponent<Health>().Died -= Reveal;
    }
}
